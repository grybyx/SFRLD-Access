using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace SceneAI
{
    /// <summary>
    /// Ein Lauf des KI-Programms (llama-server aus dem offiziellen Paket): nur an 127.0.0.1, zufaelliger Port,
    /// zufaelliger Zugriffsschluessel. Je Abfrage gestartet und danach beendet, damit der Speicher fuers Spiel frei bleibt.
    /// </summary>
    internal sealed class Engine : IDisposable
    {
        public static readonly string[] Modes = { "gpu", "cpu", "haswell" };

        private Process _proc;
        private IntPtr _job;
        private int _port;
        private string _key;
        private readonly Func<bool> _cancelled;
        private readonly StringBuilder _tail = new StringBuilder();

        private Engine(Func<bool> cancelled) { _cancelled = cancelled; }

        /// <summary>Beschreibt ein Bild. Probiert den gemerkten Weg zuerst, dann die uebrigen. Liefert den benutzten Weg.</summary>
        public static string Run(Catalog c, object model, object engine, byte[] image, string mime, string prompt, int loadSeconds, bool fixedMode, string startMode, Func<bool> cancelled, Action<string> sentence)
        {
            string remembered = startMode ?? Json.Str(engine, "mode");
            List<string> order = new List<string>();
            int first = Math.Max(0, Array.IndexOf(Modes, remembered));
            for (int i = first; i < Modes.Length; i++) order.Add(Modes[i]);
            if (fixedMode) order.RemoveRange(1, order.Count - 1);
            Exception lastError = null;
            foreach (string mode in order)
            {
                int spoken = 0;
                try
                {
                    using (Engine e = new Engine(cancelled))
                    {
                        Stopwatch sw = Stopwatch.StartNew();
                        e.Start(Store.EntryDir(engine), mode, model, c.Find(Json.Str(model, "id")));
                        e.WaitReady(loadSeconds);
                        long loaded = sw.ElapsedMilliseconds;
                        e.Ask(c.Find(Json.Str(model, "id")), image, mime, prompt, delegate(string s) { spoken++; sentence(s); });
                        Log.Write("Beschreibung fertig: Weg " + mode + ", Laden " + loaded + " ms, gesamt " + sw.ElapsedMilliseconds + " ms, Sätze " + spoken);
                    }
                    if (spoken == 0) throw new Exception("leere Antwort");
                    return mode;
                }
                catch (FailException) { throw; }
                catch (Exception ex)
                {
                    if (cancelled()) throw new FailException("cancel", "abgebrochen");
                    Log.Write("Weg " + mode + " fehlgeschlagen: " + ex.Message);
                    lastError = ex;
                    // schon Gesprochenes nicht mit einem zweiten Lauf wiederholen
                    if (spoken > 0) throw new FailException("start", ex.Message);
                }
            }
            throw new FailException("start", lastError == null ? "?" : lastError.Message);
        }

        private void Start(string dir, string mode, object model, ModelSpec spec)
        {
            string exe = Path.Combine(mode == "haswell" ? HaswellDir(dir) : dir, "llama-server.exe");
#if TEST
            string over = Environment.GetEnvironmentVariable("SCENEAI_SERVER");
            if (!string.IsNullOrEmpty(over)) exe = over;
#endif
            string mdir = Store.EntryDir(model), gguf = null, proj = null;
            foreach (object f in Json.List(model, "files"))
            {
                if (Json.Str(f, "role") == "model") gguf = Path.Combine(mdir, Json.Str(f, "name"));
                if (Json.Str(f, "role") == "mmproj") proj = Path.Combine(mdir, Json.Str(f, "name"));
            }
            TcpListener l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            _port = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            byte[] rnd = new byte[24];
            using (RandomNumberGenerator g = RandomNumberGenerator.Create()) g.GetBytes(rnd);
            _key = BitConverter.ToString(rnd).Replace("-", "").ToLowerInvariant();

            ProcessStartInfo p = new ProcessStartInfo(exe);
            p.WorkingDirectory = Path.GetDirectoryName(exe);
            p.Arguments = "-m \"" + gguf + "\" --mmproj \"" + proj + "\" --host 127.0.0.1 --port " + _port.ToString(CultureInfo.InvariantCulture) +
                " -c 4096 --parallel 1 --image-max-tokens " + (spec == null ? 256 : spec.ImageTokens).ToString(CultureInfo.InvariantCulture) +
                " --cache-ram 0 --no-slots --no-ui --offline" + (mode == "gpu" ? "" : " --device none --no-mmproj-offload");
            p.UseShellExecute = false;
            p.CreateNoWindow = true;
            p.RedirectStandardError = true;
            p.RedirectStandardOutput = true;
            // Umgebung bereinigen: Steam-Overlay und Einstellungen des Spiels gehoeren nicht in dieses Programm
            List<string> drop = new List<string>();
            foreach (string k in p.EnvironmentVariables.Keys)
            {
                string u = k.ToUpperInvariant();
                if (u.StartsWith("STEAM") || u.StartsWith("SDL_") || u.StartsWith("ENABLE_VK_LAYER") || u.StartsWith("LLAMA_") || u.StartsWith("GGML_") || u.StartsWith("DOORSTOP")) drop.Add(k);
            }
            foreach (string k in drop) p.EnvironmentVariables.Remove(k);
            p.EnvironmentVariables["DISABLE_VK_LAYER_VALVE_steam_overlay_1"] = "1";
            p.EnvironmentVariables["LLAMA_API_KEY"] = _key;

            _proc = new Process();
            _proc.StartInfo = p;
            _proc.ErrorDataReceived += OnLine;
            _proc.OutputDataReceived += OnLine;
            _proc.Start();
            _job = Job.Attach(_proc);
            _proc.BeginErrorReadLine();
            _proc.BeginOutputReadLine();
        }

        private void OnLine(object sender, DataReceivedEventArgs e)
        {
            if (e.Data == null) return;
            lock (_tail)
            {
                _tail.Append(e.Data).Append('\n');
                if (_tail.Length > 6000) _tail.Remove(0, _tail.Length - 4000);
            }
            string s = e.Data;
            if (s.IndexOf("offloaded", StringComparison.Ordinal) >= 0 || s.IndexOf("using device", StringComparison.Ordinal) >= 0 || s.IndexOf("loaded CPU backend", StringComparison.Ordinal) >= 0)
                Log.Write("KI: " + s.Trim());
        }

        /// <summary>
        /// Ersatzweg: Kopie des Programms ohne Grafikkarte und nur mit der Haswell-Fassung. Hilft, wenn die
        /// automatisch gewaehlte Prozessor-Fassung mit "ungueltiger Befehl" abstuerzt.
        /// </summary>
        private static string HaswellDir(string dir)
        {
            string target = Path.Combine(dir, "haswell");
            if (File.Exists(Path.Combine(target, "llama-server.exe"))) return target;
            string tmp = target + ".tmp";
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
            Directory.CreateDirectory(tmp);
            foreach (string f in Directory.GetFiles(dir))
            {
                string n = Path.GetFileName(f).ToLowerInvariant();
                if (n.StartsWith("ggml-cpu-") && n != "ggml-cpu-haswell.dll") continue;
                if (n == "ggml-vulkan.dll" || n == "ggml-rpc.dll") continue;
                if (n.EndsWith(".exe") && n != "llama-server.exe") continue;
                File.Copy(f, Path.Combine(tmp, Path.GetFileName(f)));
            }
            Directory.Move(tmp, target);
            return target;
        }

        private HttpWebRequest Request(string path, int timeout)
        {
            HttpWebRequest r = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + _port.ToString(CultureInfo.InvariantCulture) + path);
            r.Proxy = null;
            r.Timeout = timeout;
            r.ReadWriteTimeout = timeout;
            r.Headers["Authorization"] = "Bearer " + _key;
            return r;
        }

        private void WaitReady(int seconds)
        {
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalSeconds < seconds)
            {
                if (_cancelled()) throw new FailException("cancel", "abgebrochen");
                if (_proc.HasExited) throw new Exception("KI-Programm beendet, Code " + _proc.ExitCode + ": " + Tail());
                try
                {
                    using (HttpWebResponse r = (HttpWebResponse)Request("/health", 2000).GetResponse())
                        if (r.StatusCode == HttpStatusCode.OK) return;
                }
                catch (WebException) { }
                Thread.Sleep(100);
            }
            throw new FailException("timeout", "KI-Programm nicht rechtzeitig bereit: " + Tail());
        }

        private string Tail()
        {
            lock (_tail)
            {
                string s = _tail.ToString().Trim();
                return s.Length > 600 ? s.Substring(s.Length - 600) : s;
            }
        }

        private void Ask(ModelSpec spec, byte[] image, string mime, string prompt, Action<string> sentence)
        {
            Dictionary<string, object> body = new Dictionary<string, object>();
            Dictionary<string, object> img = new Dictionary<string, object>();
            img["type"] = "image_url";
            img["image_url"] = new Dictionary<string, object> { { "url", "data:" + mime + ";base64," + Convert.ToBase64String(image) } };
            Dictionary<string, object> txt = new Dictionary<string, object>();
            txt["type"] = "text";
            txt["text"] = prompt;
            Dictionary<string, object> msg = new Dictionary<string, object>();
            msg["role"] = "user";
            msg["content"] = new object[] { img, txt };
            body["messages"] = new object[] { msg };
            body["stream"] = true;
            body["temperature"] = spec == null ? 0.1 : spec.Temperature;
            body["max_tokens"] = spec == null ? 220 : spec.MaxTokens;
            body["chat_template_kwargs"] = new Dictionary<string, object> { { "enable_thinking", false } };
            byte[] data = Encoding.UTF8.GetBytes(Json.Write(body));

            HttpWebRequest r = Request("/v1/chat/completions", 180000);
            r.Method = "POST";
            r.ContentType = "application/json";
            r.ContentLength = data.Length;
            // Abbruch waehrend des Wartens: das Beenden des Programms loest den blockierten Aufruf
            using (new Timer(delegate { if (_cancelled()) Kill(); }, null, 100, 100))
            {
                using (Stream s = r.GetRequestStream()) s.Write(data, 0, data.Length);
                Sentences split = new Sentences(sentence);
                string finish = string.Empty;
                using (HttpWebResponse resp = (HttpWebResponse)r.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (_cancelled()) throw new FailException("cancel", "abgebrochen");
                        if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;
                        string js = line.Substring(5).Trim();
                        if (js == "[DONE]") break;
                        Dictionary<string, object> d = Json.Parse(js);
                        if (Json.Get(d, "error") != null) throw new Exception("KI-Programm meldet: " + js);
                        List<object> ch = Json.List(d, "choices");
                        if (ch.Count == 0) continue;
                        split.Add(Json.Str(Json.Get(ch[0], "delta"), "content"));
                        string f = Json.Str(ch[0], "finish_reason");
                        if (f.Length > 0) finish = f;
                    }
                }
                split.End(finish == "length");
            }
        }

        private void Kill()
        {
            try { if (_proc != null && !_proc.HasExited) _proc.Kill(); } catch { }
        }

        public void Dispose()
        {
            Kill();
            try { if (_proc != null) { _proc.WaitForExit(3000); _proc.Dispose(); } } catch { }
            Job.Close(_job);
        }
    }

    /// <summary>Zerlegt den Textstrom in ganze Saetze und entfernt Formatzeichen. Abgeschnittene letzte Saetze entfallen.</summary>
    internal sealed class Sentences
    {
        private readonly Action<string> _out;
        private readonly StringBuilder _buf = new StringBuilder();
        private int _count;

        public Sentences(Action<string> output) { _out = output; }

        public void Add(string piece)
        {
            _buf.Append(piece);
            while (true)
            {
                string s = _buf.ToString();
                // Ueberlegungen des Modells nie sprechen
                int open = s.IndexOf("<think>", StringComparison.Ordinal);
                if (open >= 0)
                {
                    int close = s.IndexOf("</think>", open, StringComparison.Ordinal);
                    if (close < 0) return;
                    _buf.Remove(open, close + 8 - open);
                    continue;
                }
                int cut = Cut(s);
                if (cut < 0) return;
                Emit(s.Substring(0, cut));
                _buf.Remove(0, cut);
            }
        }

        /// <summary>Satzende: Satzzeichen, Leerraum, dann ein Zeichen, das keinen Kleinbuchstaben beginnt. Zeilenende zaehlt immer.</summary>
        private static int Cut(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\n' && s.Substring(0, i).Trim().Length > 0) return i + 1;
                if (s[i] != '.' && s[i] != '!' && s[i] != '?') continue;
                int j = i + 1;
                while (j < s.Length && (s[j] == '"' || s[j] == ')' || s[j] == '\u201C' || s[j] == '*')) j++;
                if (j >= s.Length || !char.IsWhiteSpace(s[j])) continue;
                int k = j;
                while (k < s.Length && char.IsWhiteSpace(s[k])) k++;
                if (k >= s.Length) continue;
                // "1. ", "z. B." und Abkuerzungen mit einem Buchstaben sind kein Satzende
                int w = i - 1;
                while (w >= 0 && char.IsLetterOrDigit(s[w])) w--;
                string word = s.Substring(w + 1, i - w - 1);
                if (s[i] == '.' && (word.Length < 2 || IsNumber(word)) || char.IsLower(s[k])) continue;
                return j;
            }
            return -1;
        }

        private static bool IsNumber(string w)
        {
            foreach (char c in w) if (!char.IsDigit(c)) return false;
            return w.Length > 0;
        }

        public void End(bool cutOff)
        {
            string rest = _buf.ToString();
            _buf.Length = 0;
            if (rest.IndexOf("<think>", StringComparison.Ordinal) >= 0) return;
            string t = rest.Trim();
            bool complete = t.EndsWith(".") || t.EndsWith("!") || t.EndsWith("?");
            if (cutOff && !complete && _count > 0) return;
            Emit(rest);
        }

        private void Emit(string s)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in s) if (c != '*' && c != '#' && c != '`') sb.Append(char.IsControl(c) ? ' ' : c);
            string t = sb.ToString().Trim();
            if (t.StartsWith("- ")) t = t.Substring(2).Trim();
            bool any = false;
            foreach (char c in t) if (char.IsLetter(c)) { any = true; break; }
            if (!any) return;
            _count++;
            _out(t);
        }
    }

    /// <summary>Windows-Auftrag: endet dieser Prozess, endet auch das KI-Programm.</summary>
    internal static class Job
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Basic
        {
            public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinWorkingSet, MaxWorkingSet;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass, SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Extended
        {
            public Basic BasicLimit;
            public ulong Io1, Io2, Io3, Io4, Io5, Io6;
            public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemory, PeakJobMemory;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateJobObject(IntPtr attr, string name);
        [DllImport("kernel32.dll")]
        private static extern bool SetInformationJobObject(IntPtr job, int cls, ref Extended info, int size);
        [DllImport("kernel32.dll")]
        private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr h);

        public static IntPtr Attach(Process p)
        {
            try
            {
                IntPtr job = CreateJobObject(IntPtr.Zero, null);
                Extended e = new Extended();
                e.BasicLimit.LimitFlags = 0x2000; // KILL_ON_JOB_CLOSE
                SetInformationJobObject(job, 9, ref e, Marshal.SizeOf(typeof(Extended)));
                AssignProcessToJobObject(job, p.Handle);
                return job;
            }
            catch { return IntPtr.Zero; }
        }

        public static void Close(IntPtr job)
        {
            if (job == IntPtr.Zero) return;
            try { CloseHandle(job); } catch { }
        }
    }
}
