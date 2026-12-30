using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace SkyForceAccess
{
    /// <summary>
    /// Verbindung zum 32-Bit-Sprachserver (SkyForceAccessSpeech.exe).
    /// Sprache und Toene laufen dort, ein Absturz reisst das Spiel nicht mit.
    /// </summary>
    internal static class Speech
    {
        private static Process _proc;
        private static StreamWriter _stdin;
        private static Thread _reader;
        private static readonly Queue<string> Incoming = new Queue<string>();
        private static readonly object IncomingLock = new object();
        private static string _folder;
        private static string _exe;
        private static int _restarts;
        private static float _nextRestartTime;
        private static bool _speaking;
        private static string _last = string.Empty;
        private static readonly List<string> History = new List<string>();

        public static bool Ready;
        public static bool SapiOk;
        public static bool MixerOk;
        public static string[] Voices = new string[0];
        /// <summary>Hauptsprache je Stimme: 7 Deutsch, 9 Englisch, 0 unbekannt.</summary>
        public static int[] VoiceLanguages = new int[0];
        public const int LangGerman = 0x07;
        public const int LangEnglish = 0x09;

        private static int PrimaryLanguage(string attr)
        {
            if (string.IsNullOrEmpty(attr)) return 0;
            string first = attr.Split(';', ',')[0].Trim();
            int lcid;
            if (int.TryParse(first, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out lcid)) return lcid & 0x3FF;
            return 0;
        }

        /// <summary>Erste installierte Stimme einer Sprache, sonst -1.</summary>
        public static int FirstVoiceOf(int primaryLang)
        {
            for (int i = 0; i < VoiceLanguages.Length; i++)
            {
                if (VoiceLanguages[i] == primaryLang) return i;
            }
            return -1;
        }

        /// <summary>Stimme, die jetzt sprechen soll (-1 = Windows-Standardstimme).</summary>
        public static int ActiveVoice()
        {
            Settings s = Settings.Current;
            if (s == null) return -1;
            if (L.En)
            {
                if (s.VoiceEnglish >= 0 && s.VoiceEnglish < Voices.Length) return s.VoiceEnglish;
                int en = FirstVoiceOf(LangEnglish);
                if (en >= 0) return en;
                return s.VoiceIndex;
            }
            if (s.VoiceIndex >= 0 && s.VoiceIndex < Voices.Length) return s.VoiceIndex;
            int de = FirstVoiceOf(LangGerman);
            return de;
        }
        public static int ServerVoiceIndex = -1;

        /// <summary>Echtzeit, bis zu der noch ein Ton des Mods klingt (fuer Ducking bei Toenen).</summary>
        public static float ToneUntil;

        public static bool IsSpeaking { get { return _speaking; } }
        public static string Last { get { return _last; } }

        public static void Start(string folder)
        {
            _folder = folder;
            _exe = Path.Combine(folder, "SkyForceAccessSpeech.exe");
            Launch();
        }

        private static void Launch()
        {
            try
            {
                if (!File.Exists(_exe))
                {
                    Log.Write("Sprachserver fehlt: " + _exe);
                    return;
                }
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = _exe;
                psi.Arguments = Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture);
                psi.UseShellExecute = false;
                psi.RedirectStandardInput = true;
                psi.RedirectStandardOutput = true;
                psi.CreateNoWindow = true;
                psi.WorkingDirectory = _folder;
                _proc = Process.Start(psi);
                _stdin = _proc.StandardInput;
                _stdin.AutoFlush = true;
                _reader = new Thread(ReadLoop);
                _reader.IsBackground = true;
                _reader.Start();
                Log.Write("Sprachserver gestartet, Prozess " + _proc.Id);
                ApplySettings();
                Send("V");
            }
            catch (Exception ex)
            {
                Log.Error("Speech.Launch", ex);
                _proc = null;
                _stdin = null;
            }
        }

        private static void ReadLoop()
        {
            try
            {
                StreamReader r = _proc.StandardOutput;
                string line;
                while ((line = r.ReadLine()) != null)
                {
                    lock (IncomingLock) { Incoming.Enqueue(line); }
                }
            }
            catch (Exception ex)
            {
                lock (IncomingLock) { Incoming.Enqueue("ERR|" + ex.Message); }
            }
        }

        /// <summary>Im Unity-Hauptthread aufrufen.</summary>
        public static void Update()
        {
            while (true)
            {
                string line = null;
                lock (IncomingLock)
                {
                    if (Incoming.Count > 0) line = Incoming.Dequeue();
                }
                if (line == null) break;
                Handle(line);
            }

            if (_proc != null)
            {
                bool exited = false;
                try { exited = _proc.HasExited; } catch { exited = true; }
                if (exited)
                {
                    Log.Write("Sprachserver beendet.");
                    _proc = null;
                    _stdin = null;
                    _speaking = false;
                    Ready = false;
                }
            }
            if (_proc == null && _restarts < 3 && UnityEngine.Time.realtimeSinceStartup > _nextRestartTime && _exe != null && File.Exists(_exe))
            {
                _restarts++;
                _nextRestartTime = UnityEngine.Time.realtimeSinceStartup + 5f;
                Log.Write("Starte Sprachserver neu, Versuch " + _restarts);
                Launch();
            }
        }

        private static void Handle(string line)
        {
            string[] p = line.Split('|');
            switch (p[0])
            {
                case "READY":
                    Ready = true;
                    SapiOk = p.Length > 1 && p[1] == "1";
                    MixerOk = p.Length > 2 && p[2] == "1";
                    Log.Write("Sprachserver bereit. SAPI " + (SapiOk ? "ok" : "fehlt") + ", Töne " + (MixerOk ? "ok" : "fehlen"));
                    break;
                case "SPK":
                    _speaking = p.Length > 1 && p[1] == "1";
                    break;
                case "VOICES":
                    {
                        List<string> list = new List<string>();
                        List<int> langs = new List<int>();
                        for (int i = 1; i < p.Length; i++)
                        {
                            string entry = p[i];
                            int semi = entry.IndexOf(';');
                            string name = FromB64(semi >= 0 ? entry.Substring(0, semi) : entry);
                            string lang = semi >= 0 ? entry.Substring(semi + 1) : string.Empty;
                            list.Add(name);
                            langs.Add(PrimaryLanguage(lang));
                        }
                        Voices = list.ToArray();
                        VoiceLanguages = langs.ToArray();
                        Log.Write("Stimmen: " + string.Join(", ", Voices));
                        ApplySettings();
                    }
                    break;
                case "VOICE":
                    {
                        int n;
                        if (p.Length > 1 && int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) ServerVoiceIndex = n;
                    }
                    break;
                case "ERR":
                    Log.Write("Sprachserver-Lesefehler: " + (p.Length > 1 ? p[1] : "?"));
                    break;
            }
        }

        public static void ApplySettings()
        {
            Settings s = Settings.Current;
            if (s == null) return;
            Send("C|rate|" + s.Rate.ToString(CultureInfo.InvariantCulture));
            Send("C|volume|" + s.Volume.ToString(CultureInfo.InvariantCulture));
            int voice = ActiveVoice();
            Send("C|voice|" + voice.ToString(CultureInfo.InvariantCulture));
            if (voice != _lastVoiceLogged)
            {
                _lastVoiceLogged = voice;
                Log.Write("Aktive Stimme: " + (voice >= 0 && voice < Voices.Length ? Voices[voice] : "Windows-Standard"));
            }
        }

        private static int _lastVoiceLogged = -2;

        /// <summary>Sprechen. interrupt = laufende Ansage abbrechen.</summary>
        public static void Say(string text, bool interrupt)
        {
            text = Clean(text);
            if (text.Length == 0) return;
            _last = text;
            History.Add(text);
            if (History.Count > 30) History.RemoveAt(0);
            Log.Write("Sage" + (interrupt ? "" : "+") + ": " + text);
            Send("S|" + (interrupt ? "i" : "q") + "|" + ToB64(text));
        }

        public static void Say(string text)
        {
            Say(text, true);
        }

        /// <summary>An die laufende Ansage anhaengen.</summary>
        public static void Queue(string text)
        {
            Say(text, false);
        }

        /// <summary>Langen fremdsprachigen Text absatzweise vorlesen, mit einer Stimme dieser Sprache (SAPI-Kennung, z. B. "409").</summary>
        public static void ReadForeign(string text, string lang)
        {
            Log.Write("Lese Text vor, " + text.Length + " Zeichen, Sprache " + lang);
            bool first = true;
            StringBuilder para = new StringBuilder();
            foreach (string raw in (text.Replace("\r", string.Empty) + "\n\n").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length > 0) { para.Append(line).Append(' '); continue; }
                string p = Clean(para.ToString());
                para.Length = 0;
                if (p.Length == 0) continue;
                Send("S|" + (first ? "i" : "q") + "|" + ToB64(p) + "|" + lang);
                first = false;
            }
        }

        public static void Stop()
        {
            Send("X");
        }

        public static void Repeat()
        {
            if (_last.Length > 0) Send("S|i|" + ToB64(_last));
        }

        /// <summary>
        /// Ton abspielen. pan -1 links bis 1 rechts, vol 0..2 (wird mit der Ton-Lautstaerke verrechnet),
        /// wave 0 Sinus, 1 Dreieck, 2 Rechteck, 3 Rauschen.
        /// </summary>
        public static void Tone(float freq, float ms, float pan, float vol, int wave, float endFreq, float delayMs)
        {
            Settings s = Settings.Current;
            float master = s == null ? 0.7f : s.ToneVolume / 100f;
            float v = vol * master;
            if (v <= 0.001f) return;
            float end = UnityEngine.Time.realtimeSinceStartup + (delayMs + ms) / 1000f;
            if (end > ToneUntil) ToneUntil = end;
            StringBuilder sb = new StringBuilder("B|");
            sb.Append(F(freq)).Append('|').Append(F(ms)).Append('|').Append(F(pan)).Append('|').Append(F(v)).Append('|')
              .Append(wave.ToString(CultureInfo.InvariantCulture)).Append('|').Append(F(endFreq)).Append('|').Append(F(delayMs));
            Send(sb.ToString());
        }

        public static void Tone(float freq, float ms, float pan, float vol, int wave)
        {
            Tone(freq, ms, pan, vol, wave, freq, 0f);
        }

        public static void ServerLog(string text)
        {
            Send("L|" + ToB64(text));
        }

        public static void Shutdown()
        {
            try
            {
                Send("Q");
                if (_proc != null && !_proc.WaitForExit(300))
                {
                    _proc.Kill();
                }
            }
            catch { }
            _proc = null;
            _stdin = null;
        }

        private static void Send(string cmd)
        {
            if (_stdin == null) return;
            try
            {
                _stdin.WriteLine(cmd);
            }
            catch (Exception ex)
            {
                Log.Write("Senden an Sprachserver fehlgeschlagen: " + ex.Message);
                _stdin = null;
            }
        }

        private static string F(float f)
        {
            return f.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static string ToB64(string s)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(s ?? string.Empty));
        }

        private static string FromB64(string s)
        {
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(s)); }
            catch { return string.Empty; }
        }

        /// <summary>Text fuer die Sprachausgabe saeubern: Steuerzeichen, Tags, doppelte Leerzeichen.</summary>
        public static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            StringBuilder sb = new StringBuilder(text.Length);
            bool inTag = false;
            bool lastSpace = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<')
                {
                    int close = text.IndexOf('>', i);
                    // nur echte Formatierungs-Tags entfernen (<color=..>, </b>, <size=..> ...)
                    if (close > i && close - i < 40 && LooksLikeTag(text.Substring(i + 1, close - i - 1)))
                    {
                        inTag = true;
                    }
                }
                if (inTag)
                {
                    if (c == '>') inTag = false;
                    continue;
                }
                if (char.IsControl(c) || char.IsWhiteSpace(c) || c == ' ')
                {
                    if (!lastSpace && sb.Length > 0) { sb.Append(' '); lastSpace = true; }
                    continue;
                }
                // private Unicode-Bereiche sind meist Symbole aus Spiel-Schriften
                if (c >= '' && c <= '') continue;
                sb.Append(c);
                lastSpace = false;
            }
            return sb.ToString().Trim();
        }

        /// <summary>
        /// Woerter in GROSSBUCHSTABEN (ab 4 Buchstaben) normal schreiben, damit die Stimme sie
        /// nicht buchstabiert: "SCHIESSEN" wird zu "Schiessen".
        /// </summary>
        private static readonly System.Text.RegularExpressions.Regex DigitGroups =
            new System.Text.RegularExpressions.Regex(@"\b\d{1,3}(?: \d{3})+\b");

        /// <summary>"1/10" wird zu "1 von 10".</summary>
        private static readonly System.Text.RegularExpressions.Regex Fraction =
            new System.Text.RegularExpressions.Regex(@"\b(\d+)\s*/\s*(\d+)\b");

        /// <summary>"x2" oder "*2" wird zu "2 mal".</summary>
        private static readonly System.Text.RegularExpressions.Regex Times =
            new System.Text.RegularExpressions.Regex(@"(?<![\w])[xX\*×](\d+)\b");

        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            // Punktestaende wie "000 035 450" als Zahl sprechen: "35450"
            text = DigitGroups.Replace(text, delegate(System.Text.RegularExpressions.Match m)
            {
                string digits = m.Value.Replace(" ", string.Empty).TrimStart('0');
                return digits.Length == 0 ? "0" : digits;
            });
            // Spielbegriffe in Worte: "1/10" -> "1 von 10", "x2" -> "2 mal"
            text = Fraction.Replace(text, L.En ? "$1 of $2" : "$1 von $2");
            text = Times.Replace(text, L.En ? "$1 times" : "$1 mal");
            // Ganzer Text in Grossbuchstaben ("SCHIEßE LEUCHTENDE FLUGZEUGE AB"): klein schreiben, erster Buchstabe gross
            int upper = 0, lower = 0;
            foreach (char ch in text)
            {
                if (!char.IsLetter(ch) || ch == '\u00DF') continue;
                if (char.IsUpper(ch)) upper++; else if (char.IsLower(ch)) lower++;
            }
            if (upper >= 4 && upper > lower * 2)
            {
                string low = text.ToLowerInvariant();
                int first = 0;
                while (first < low.Length && !char.IsLetter(low[first])) first++;
                if (first < low.Length) low = low.Substring(0, first) + char.ToUpperInvariant(low[first]) + low.Substring(first + 1);
                return low;
            }
            StringBuilder sb = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                if (!char.IsLetter(text[i]))
                {
                    sb.Append(text[i]);
                    i++;
                    continue;
                }
                int start = i;
                bool anyLower = false;
                while (i < text.Length && char.IsLetter(text[i]))
                {
                    if (char.IsLower(text[i])) anyLower = true;
                    i++;
                }
                string word = text.Substring(start, i - start);
                if (!anyLower && word.Length >= 3)
                {
                    sb.Append(word[0]).Append(word.Substring(1).ToLowerInvariant());
                }
                else
                {
                    sb.Append(word);
                }
            }
            return sb.ToString();
        }

        private static bool LooksLikeTag(string inner)
        {
            string t = inner.ToLowerInvariant().TrimStart('/');
            return t == "b" || t == "i" || t.StartsWith("color") || t.StartsWith("size") || t.StartsWith("material") || t.StartsWith("quad");
        }
    }
}
