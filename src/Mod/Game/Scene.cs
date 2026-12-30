using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Szenenbeschreibung auf Abruf: Auf Tastendruck nimmt der Mod das Bild auf, haelt das Spiel an und laesst eine
    /// KI auf dem PC das Bild beschreiben. Download, Lizenz, gemeinsamer Ordner und KI-Aufruf laufen im 64-Bit-
    /// Hilfsprozess SkyForceAccessScene.exe (Quelltext src/Scene); hier sind Bild, Anhalten, Tasten und Ansagen.
    /// </summary>
    internal static class Scene
    {
        public sealed class Model
        {
            public string Id, Name, Desc, License, LicenseSummary, LicenseUrl, Source;
            public string DescDe, DescEn, SumDe, SumEn;
            public long Missing, Total, MemoryMb;
            public bool Installed, Accepted;
        }

        // ------------------------------------------------------------------ Zustand laut Hilfsprozess

        public static readonly List<Model> Models = new List<Model>();
        public static string Selected = string.Empty;
        public static bool Ready;
        public static string Root = string.Empty;
        public static long Free, Used, OldSize;
        public static bool Empty = true;
        public static bool Installing;
        public static int Percent;
        /// <summary>Neue Modellfassung, nach der beim Oeffnen des Mod-Menues einmal gefragt wird.</summary>
        public static string UpdateId;
        public static long UpdateBytes;

        private static Process _proc;
        private static StreamWriter _stdin;
        private static readonly Queue<string> Incoming = new Queue<string>();
        private static readonly object Lock = new object();
        private static string _folder;
        private static Action _onState;
        private static float _stateDeadline;
        private static Action<string> _onLicense;
        private static Action<string[]> _onDrives;
        private static bool _askedCheck;
        private static bool _manualCheck;
        private static int _announced;
        private static readonly List<Model> Building = new List<Model>();

        private static Settings S { get { return Settings.Current; } }
        private static float Now { get { return Time.realtimeSinceStartup; } }

        public static void Init(string folder)
        {
            _folder = folder;
        }

        public static Model Find(string id)
        {
            foreach (Model m in Models) if (m.Id == id) return m;
            return null;
        }

        // ------------------------------------------------------------------ Hilfsprozess

        public static bool EnsureStarted()
        {
            if (_proc != null && _stdin != null) return true;
            string exe = Path.Combine(_folder, "SkyForceAccessScene.exe");
            if (!File.Exists(exe)) { Log.Write("Szenen-Hilfsprogramm fehlt: " + exe); return false; }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exe;
                psi.Arguments = Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture) + " SkyForceAccess";
                psi.UseShellExecute = false;
                psi.RedirectStandardInput = true;
                psi.RedirectStandardOutput = true;
                psi.CreateNoWindow = true;
                psi.WorkingDirectory = _folder;
                Process p = Process.Start(psi);
                _proc = p;
                _stdin = p.StandardInput;
                _stdin.AutoFlush = true;
                Thread t = new Thread(delegate() { ReadLoop(p); });
                t.IsBackground = true;
                t.Start();
                Log.Write("Szenen-Hilfsprogramm gestartet, Prozess " + p.Id);
                return true;
            }
            catch (Exception ex)
            {
                Log.Error("Scene.Start", ex);
                _proc = null;
                _stdin = null;
                return false;
            }
        }

        private static void ReadLoop(Process p)
        {
            try
            {
                StreamReader r = p.StandardOutput;
                string line;
                while ((line = r.ReadLine()) != null) lock (Lock) { Incoming.Enqueue(line); }
            }
            catch { }
            lock (Lock) { Incoming.Enqueue("GONE"); }
        }

        public static void Send(string cmd)
        {
            if (!EnsureStarted()) return;
            try { _stdin.WriteLine(cmd); }
            catch (Exception ex) { Log.Write("Szenen-Hilfsprogramm nimmt nichts an: " + ex.Message); Gone(); }
        }

        public static void Shutdown()
        {
            try { if (_stdin != null) { _stdin.WriteLine("quit"); _stdin.Close(); } } catch { }
            _stdin = null;
            _proc = null;
        }

        private static void Gone()
        {
            if (_proc == null) return;
            _proc = null;
            _stdin = null;
            Log.Write("Szenen-Hilfsprogramm beendet.");
            _onLicense = null;
            _onDrives = null;
            _onState = null;
            if (Installing) { Installing = false; Speech.Queue(L.T("Der KI-Download wurde unterbrochen. Beim nächsten Einschalten geht er weiter.", "The AI download was interrupted. It continues the next time you turn the feature on.")); }
            if (_active && _phase == 0) Failed("start");
            _menuTest = false;
        }

        /// <summary>Stand abfragen und danach weitermachen. Kommt nach 10 Sekunden nichts, sagt der Mod das.</summary>
        public static void Refresh(Action then)
        {
            if (!EnsureStarted())
            {
                Speech.Say(L.T("Das Hilfsprogramm für die Szenenbeschreibung fehlt oder startet nicht. Bitte den Mod neu installieren.", "The helper program for scene description is missing or does not start. Please reinstall the mod."), true);
                return;
            }
            _onState = then;
            _stateDeadline = Now + 10f;
            Send("status");
        }

        public static void RequestLicense(string id, Action<string> then) { _onLicense = then; Send("license|" + id); }
        public static void RequestDrives(long bytes, Action<string[]> then) { _onDrives = then; Send("drives|" + bytes.ToString(CultureInfo.InvariantCulture)); }

        public static void Install(string id)
        {
            Installing = true;
            Percent = 0;
            _announced = 0;
            Send("install|" + id);
        }

        public static void CheckNow() { _manualCheck = true; Send("check|1"); }

        public static void TestImage()
        {
            _menuTest = true;
            Send("testimage|" + (L.En ? "en" : "de"));
        }

        private static bool _menuTest;

        /// <summary>Auch bei offenem Mod-Menue jeden Frame: Meldungen des Hilfsprozesses abarbeiten.</summary>
        public static void Pump()
        {
            while (true)
            {
                string line = null;
                lock (Lock) { if (Incoming.Count > 0) line = Incoming.Dequeue(); }
                if (line == null) break;
                try { Handle(line.Split('|')); }
                catch (Exception ex) { Log.Error("Scene.Handle", ex); }
            }
            if (_onState != null && Now > _stateDeadline)
            {
                _onState = null;
                Speech.Say(L.T("Das Hilfsprogramm für die Szenenbeschreibung antwortet nicht.", "The helper program for scene description does not respond."), true);
            }
            if (!_askedCheck && S != null && S.SceneEnabled && S.FirstStartDone && Now > 20f)
            {
                _askedCheck = true;
                if (EnsureStarted())
                {
                    Send("status");
                    if (S.SceneAutoUpdate) Send("check|0");
                }
            }
        }

        private static void Handle(string[] p)
        {
            switch (p[0])
            {
                case "READY":
                    Log.Write("Szenen-Hilfsprogramm bereit, Katalog Nummer " + p[1]);
                    break;
                case "MODEL":
                    {
                        Model m = new Model();
                        m.Id = p[1]; m.Name = U(p[2]); m.DescDe = U(p[3]); m.DescEn = U(p[4]);
                        m.Missing = N(p[5]); m.Total = N(p[6]);
                        m.Installed = p[7] == "1"; m.Accepted = p[8] == "1";
                        m.License = U(p[9]); m.SumDe = U(p[10]); m.SumEn = U(p[11]); m.LicenseUrl = U(p[12]); m.Source = U(p[13]);
                        m.MemoryMb = N(p[14]);
                        Building.Add(m);
                    }
                    break;
                case "STATE":
                    Models.Clear();
                    Models.AddRange(Building);
                    Building.Clear();
                    foreach (Model m in Models) { m.Desc = L.En ? m.DescEn : m.DescDe; m.LicenseSummary = L.En ? m.SumEn : m.SumDe; }
                    Selected = p[1];
                    Ready = p[2] == "1";
                    Root = U(p[3]);
                    Free = N(p[4]); Used = N(p[5]); OldSize = N(p[6]); Empty = p[7] == "1";
                    if (_onState != null) { Action a = _onState; _onState = null; a(); }
                    break;
                case "LICENSE":
                    if (_onLicense != null) { Action<string> a = _onLicense; _onLicense = null; a(U(p[2])); }
                    break;
                case "DRIVES":
                    if (_onDrives != null)
                    {
                        Action<string[]> a = _onDrives; _onDrives = null;
                        List<string> d = new List<string>();
                        for (int i = 1; i < p.Length; i++) if (p[i].Length > 0) d.Add(p[i]);
                        a(d.ToArray());
                    }
                    break;
                case "PROG":
                    Installing = true;
                    Percent = (int)N(p[2]);
                    if (Percent < 100 && Percent / 25 > _announced)
                    {
                        _announced = Percent / 25;
                        Speech.Queue(L.F("KI-Download: {0} Prozent.", "AI download: {0} percent.", _announced * 25));
                    }
                    break;
                case "PHASE":
                    Speech.Queue(L.T("Download fertig. Ich teste die KI mit einem Testbild, das kann eine Minute dauern.", "Download complete. I am testing the AI with a test picture, this can take a minute."));
                    break;
                case "INSTALLED":
                    Installing = false;
                    UpdateId = null;
                    ModMenu.SetSceneEnabled(true);
                    Log.Write("Szenenbeschreibung bereit, Modell " + p[1]);
                    Speech.Queue(L.T("Szenenbeschreibung ist bereit. ", "Scene description is ready. ") + KeyText());
                    break;
                case "DELETED":
                    if (p[1] == "all") ModMenu.SetSceneEnabled(false);
                    Speech.Queue(p[1] == "all" ? L.T("Alle KI-Dateien sind gelöscht. Die Szenenbeschreibung ist aus.", "All AI files have been deleted. Scene description is off.") : L.T("Alte Fassungen gelöscht.", "Old versions deleted."));
                    break;
                case "SENT":
                    Sentence(U(p[1]));
                    break;
                case "DONE":
                    Done(N(p[1]), p[2]);
                    break;
                case "UPDATE":
                    Update_(p);
                    break;
                case "FAIL":
                    Fail(p[1], p[2], U(p[3]));
                    break;
                case "GONE":
                    Gone();
                    break;
            }
        }

        private static void Update_(string[] p)
        {
            bool manual = _manualCheck;
            _manualCheck = false;
            if (p[1] == "new")
            {
                UpdateId = p[2];
                UpdateBytes = N(p[3]);
                if (manual) ModMenu.OfferSceneUpdate(true);
                return;
            }
            if (!manual) return;
            Speech.Say(p[1] == "error" ? L.T("Der Katalog ließ sich nicht laden. Bitte die Internetverbindung prüfen.", "The catalog could not be loaded. Please check your internet connection.")
                : L.T("Es gibt keine neuere Modellfassung.", "There is no newer model version."), true);
        }

        private static void Fail(string op, string code, string detail)
        {
            Log.Write("Szenenbeschreibung, Fehler bei " + op + " (" + code + "): " + detail);
            if (op == "describe") { if (_active) Failed(code); return; }
            if (op == "testimage") { _menuTest = false; if (code != "cancel") Speech.Say(Reason(code), true); return; }
            if (op == "install")
            {
                Installing = false;
                if (code == "cancel") Speech.Queue(L.T("Download abgebrochen. Beim nächsten Mal geht er an dieser Stelle weiter.", "Download cancelled. Next time it continues from this point."));
                else Speech.Queue(L.T("Die KI ist nicht einsatzbereit. ", "The AI is not ready. ") + Reason(code) + (S.SceneEnabled ? L.T(" Das bisherige Modell bleibt aktiv.", " The previous model stays active.") : L.T(" Der Schalter bleibt aus.", " The switch stays off.")));
                return;
            }
            if (op == "license") _onLicense = null;
            if (op == "status") _onState = null;
            Speech.Say(Reason(code), true);
        }

        private static string Reason(string code)
        {
            switch (code)
            {
                case "net": return L.T("Keine Verbindung zur Download-Quelle. Bitte die Internetverbindung prüfen. Schon geladene Teile bleiben erhalten.", "No connection to the download source. Please check your internet connection. Parts already downloaded are kept.");
                case "space": return L.T("Auf dem Laufwerk ist nicht genug Platz frei.", "There is not enough free space on the drive.");
                case "disk": return L.T("Der gemeinsame Ordner lässt sich nicht beschreiben, oder eine Datei ist in Benutzung.", "The shared folder cannot be written, or a file is in use.");
                case "hash": return L.T("Eine Datei ist beschädigt, ihre Prüfsumme stimmt nicht. Sie wurde nicht übernommen. Bitte noch einmal versuchen.", "A file is damaged, its checksum does not match. It was not used. Please try again.");
                case "busy": return L.T("Die KI ist gerade beschäftigt, oder ein anderer Mod lädt gerade. Bitte später noch einmal versuchen.", "The AI is busy, or another mod is downloading. Please try again later.");
                case "os": return L.T("Die KI braucht ein 64-Bit-Windows.", "The AI needs 64-bit Windows.");
                case "selftest": return L.T("Der Selbsttest mit dem Testbild ist fehlgeschlagen.", "The self-test with the test picture failed.");
                case "timeout": return L.T("Die KI hat nicht rechtzeitig geantwortet.", "The AI did not answer in time.");
                case "start": return L.T("Das KI-Programm ist abgestürzt oder startet nicht.", "The AI program crashed or does not start.");
                case "missing":
                case "license": return L.T("Die KI ist nicht installiert. Bitte im Mod-Menü die Szenenbeschreibung einschalten.", "The AI is not installed. Please turn on scene description in the mod menu.");
                case "catalog": return L.T("Der Modell-Katalog ist nicht lesbar. Bitte den Mod neu installieren.", "The model catalog cannot be read. Please reinstall the mod.");
            }
            return L.T("Unerwarteter Fehler. Einzelheiten stehen im Protokoll.", "Unexpected error. Details are in the log.");
        }

        private static long N(string s) { long n; long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n); return n; }

        private static string U(string s)
        {
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(s)); } catch { return string.Empty; }
        }

        /// <summary>Groesse gesprochen: "1,3 Gigabyte" oder "480 Megabyte".</summary>
        public static string Size(long bytes)
        {
            if (bytes >= 1000000000L)
            {
                string g = (bytes / 1000000000.0).ToString("0.0", CultureInfo.InvariantCulture);
                return (L.En ? g : g.Replace('.', ',')) + L.T(" Gigabyte", " gigabytes");
            }
            return ((bytes + 999999) / 1000000).ToString(CultureInfo.InvariantCulture) + L.T(" Megabyte", " megabytes");
        }

        /// <summary>Tasten in einem Satz, fuer Hilfe, Steuerungsansage und die Bereit-Meldung.</summary>
        public static string KeyText()
        {
            string t = string.Empty;
            if (S.SceneKey == 0) t = L.T("Szene beschreiben: Umschalt F11", "Describe the scene: Shift F11");
            if (S.SceneKey == 1) t = L.T("Szene beschreiben: Strg Umschalt F5", "Describe the scene: Control Shift F5");
            if (S.ScenePad != 0)
            {
                string pad = S.ScenePad == 1 ? L.T("beide Sticks drücken, dann LB und RB dazu, bei PlayStation L1 und R1", "press both sticks, then add LB and RB, L1 and R1 on PlayStation")
                    : L.T("beide Sticks drücken, dann LT und RT dazu, bei PlayStation L2 und R2", "press both sticks, then add LT and RT, L2 and R2 on PlayStation");
                t = t.Length == 0 ? L.T("Szene beschreiben: ", "Describe the scene: ") + pad : t + L.T(", oder am Controller ", ", or on the controller ") + pad;
            }
            return t.Length == 0 ? L.T("Es ist keine Taste zum Beschreiben gewählt. ", "No key for describing is selected. ") : t + ". ";
        }

        // ------------------------------------------------------------------ Tasten

        private static bool _chordLock;
        private static bool _hid;

        private static bool BothSticks { get { return Pad.Held(Pad.LStick) && Pad.Held(Pad.RStick); } }

        /// <summary>Beide Sticks gedrueckt oder Akkord noch nicht losgelassen: keine Einzelfunktion ausloesen.</summary>
        public static bool ChordBusy { get { return _chordLock || BothSticks; } }

        /// <summary>Vor den uebrigen Tasten aufrufen. true = Akkord oder Taste wurde gerade gedrueckt.</summary>
        private static bool Triggered()
        {
            int pair = S.ScenePad == 2 ? (Pad.LT | Pad.RT) : (Pad.LB | Pad.RB);
            int a = S.ScenePad == 2 ? Pad.LT : Pad.LB, b = S.ScenePad == 2 ? Pad.RT : Pad.RB;
            bool any = Pad.Held(Pad.LStick) || Pad.Held(Pad.RStick) || Pad.Held(a) || Pad.Held(b);
            if (_chordLock && !any) _chordLock = false;

            // Sobald beide Sticks gedrueckt sind, sieht das Spiel LB und RB nicht (LB loest sonst Fury aus)
            if (S.SceneEnabled && S.ScenePad != 0 && BothSticks && !_hid && GameInput.IsActive) { GameInput.IsActive = false; _hid = true; }
            else if (_hid && !BothSticks && (Pad.Buttons & pair) == 0) { _hid = false; if (!_active && !ModMenu.IsOpen && !ModPause.IsOn) GameInput.IsActive = true; }

            bool hit = false;
            if (S.ScenePad != 0 && !_chordLock && BothSticks && Pad.Held(a) && Pad.Held(b)) { _chordLock = true; hit = true; }
            if (S.SceneKey == 0 && Input.GetKeyDown(KeyCode.F11) && Keys.Shift && !Keys.Ctrl && !Keys.Alt) hit = true;
            if (S.SceneKey == 1 && Input.GetKeyDown(KeyCode.F5) && Keys.Shift && Keys.Ctrl && !Keys.Alt) hit = true;
            return hit;
        }

        // ------------------------------------------------------------------ Ablauf im Spiel

        private static bool _active;
        private static bool _capturing;
        private static int _phase;              // 0 KI arbeitet, 1 fertig oder fehlgeschlagen, 2 warten bis alles losgelassen ist
        private static float _since;
        private static float _oldTimeScale = 1f;
        private static bool _pausedTime;
        private static bool _blockedInput;
        private static string _text = string.Empty;
        private static bool _toneAtEnd;
        private static bool _stopped;
        private static string _picture = string.Empty;

        /// <summary>Spiel steht fuer eine Beschreibung.</summary>
        public static bool Active { get { return _active; } }

        /// <summary>Jeden Frame, wenn weder Mod-Menue noch Steuerungsansage offen sind.</summary>
        public static void Update()
        {
            if (_active) { UpdateActive(); return; }
            if (!Triggered() || _capturing) return;
            if (!S.SceneEnabled && !Installing)
            {
                Speech.Say(L.T("Die Szenenbeschreibung ist aus. Du schaltest sie auf der Hauptebene des Mod-Menüs ein.", "Scene description is off. You turn it on at the main level of the mod menu."), true);
                return;
            }
            if (Installing)
            {
                Speech.Say(L.F("Die KI wird noch geladen, {0} Prozent.", "The AI is still downloading, {0} percent.", Percent), true);
                return;
            }
            if (!EnsureStarted()) { Speech.Say(Reason("missing"), true); return; }
            Tones.SceneStart();
            _capturing = true;
            Plugin.Instance.StartCoroutine(Capture());
        }

        /// <summary>Erst das fertige Bild aufnehmen, dann das Spiel anhalten.</summary>
        private static IEnumerator Capture()
        {
            yield return new WaitForEndOfFrame();
            _capturing = false;
            string path = null;
            string flat = null;
            try { path = Grab(out flat); }
            catch (Exception ex) { Log.Error("Scene.Capture", ex); }
            if (flat != null) Speech.Say(flat, true);
            else if (path == null) Speech.Say(L.T("Das Bild ließ sich nicht aufnehmen.", "The picture could not be captured."), true);
            else Begin(path);
        }

        /// <summary>Bild des Spiels, hoechstens 1024 Pixel breit, als JPG. flat = Meldung bei schwarzem oder einfarbigem Bild.</summary>
        private static string Grab(out string flat)
        {
            flat = null;
            int w = Screen.width, h = Screen.height;
            RenderTexture.active = null;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Texture2D small = null;
            try
            {
                tex.ReadPixels(new Rect(0f, 0f, w, h), 0, 0, false);
                Color32[] src = tex.GetPixels32();

                // Schwarze oder einfarbige Bilder nie an die KI geben: sie erfindet sonst etwas dazu
                int dark = 0, n = 0, min = 255, max = 0;
                int step = Math.Max(1, src.Length / 40000);
                for (int i = 0; i < src.Length; i += step)
                {
                    Color32 c = src[i];
                    int lum = (c.r * 3 + c.g * 6 + c.b) / 10;
                    if (lum < 16) dark++;
                    if (lum < min) min = lum;
                    if (lum > max) max = lum;
                    n++;
                }
                if (dark > n * 0.995f) flat = L.T("Das Bild ist gerade schwarz.", "The picture is black right now.");
                else if (max - min < 12) flat = L.T("Das Bild ist gerade einfarbig, es ist nichts zu sehen.", "The picture is a single colour right now, there is nothing to see.");
                if (flat != null)
                {
                    Protocol("Bild " + w + "x" + h + " nicht beschrieben: " + flat);
                    return null;
                }

                int nw = Math.Min(1024, w), nh = Math.Max(1, h * nw / w);
                small = tex;
                if (nw < w)
                {
                    small = new Texture2D(nw, nh, TextureFormat.RGB24, false);
                    small.SetPixels32(Shrink(src, w, h, nw, nh));
                    small.Apply(false);
                }
                string path = Path.Combine(Path.GetTempPath(), "SkyForceAccess_Szene.jpg");
                File.WriteAllBytes(path, small.EncodeToJPG(92));
                _picture = w + "x" + h + " -> " + nw + "x" + nh;
                return path;
            }
            finally
            {
                if (small != null && small != tex) UnityEngine.Object.Destroy(small);
                UnityEngine.Object.Destroy(tex);
            }
        }

        /// <summary>Verkleinern mit Mittelwert je Zielpunkt, damit kleine Dinge erkennbar bleiben.</summary>
        private static Color32[] Shrink(Color32[] src, int w, int h, int nw, int nh)
        {
            Color32[] dst = new Color32[nw * nh];
            for (int y = 0; y < nh; y++)
            {
                int y0 = y * h / nh, y1 = Math.Max(y0 + 1, (y + 1) * h / nh);
                for (int x = 0; x < nw; x++)
                {
                    int x0 = x * w / nw, x1 = Math.Max(x0 + 1, (x + 1) * w / nw);
                    int r = 0, g = 0, b = 0, n = 0;
                    for (int yy = y0; yy < y1; yy++)
                        for (int xx = x0; xx < x1; xx++)
                        {
                            Color32 c = src[yy * w + xx];
                            r += c.r; g += c.g; b += c.b; n++;
                        }
                    dst[y * nw + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                }
            }
            return dst;
        }

        private static void Begin(string path)
        {
            _active = true;
            _phase = 0;
            _since = Now;
            _text = string.Empty;
            _toneAtEnd = false;
            _stopped = false;
            _menuTest = false;
            _blockedInput = GameInput.IsActive || _hid;
            _hid = false;
            if (Time.timeScale > 0f)
            {
                _oldTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                _pausedTime = true;
            }
            else _pausedTime = false;
            if (GameInput.IsActive) GameInput.IsActive = false;
            Log.Write("Szenenbeschreibung: Spiel angehalten.");
            string note = string.Empty;
            if (!S.SceneNoteShown)
            {
                S.SceneNoteShown = true;
                Settings.Save();
                note = L.T(" Die Beschreibung kommt von einer KI und kann falsch sein.", " The description comes from an AI and can be wrong.");
            }
            Speech.Say(L.T("Einen Moment.", "One moment.") + note, true);
            Send("describe|" + Convert.ToBase64String(Encoding.UTF8.GetBytes(path)) + "|" + (L.En ? "en" : "de"));
        }

        private static void Sentence(string s)
        {
            if (_menuTest) { Speech.Queue(s); return; }
            if (!_active || _phase != 0) return;
            _text = _text.Length == 0 ? s : _text + " " + s;
            if (!_stopped) Speech.Queue(s);
        }

        private static void Done(long ms, string mode)
        {
            if (_menuTest) { _menuTest = false; return; }
            if (!_active || _phase != 0) return;
            _phase = 1;
            Protocol("Bild " + _picture + ", Modell " + Selected + ", Weg " + mode + ", " + ms + " ms, Sprache " + (L.En ? "en" : "de") + ": " + _text);
            Finish();
        }

        private static void Failed(string code)
        {
            if (_phase != 0) return;
            _phase = 1;
            Protocol("Bild " + _picture + ", Modell " + Selected + ", fehlgeschlagen (" + code + ") nach " + (int)((Now - _since) * 1000f) + " ms: " + _text);
            if (code == "missing" || code == "license" || code == "hash")
            {
                // Dateien fehlen oder sind beschaedigt: Schalter aus, beim Einschalten laedt der Mod nur das Fehlende nach
                ModMenu.SetSceneEnabled(false);
                Speech.Queue(L.T("Die KI-Dateien fehlen oder sind beschädigt. Die Szenenbeschreibung ist jetzt aus. Schalte sie im Mod-Menü wieder ein, dann wird nur das Fehlende geladen.",
                    "The AI files are missing or damaged. Scene description is now off. Turn it on again in the mod menu, then only what is missing is downloaded."));
            }
            else Speech.Queue(Reason(code));
            Finish();
        }

        /// <summary>"Weiter mit beliebiger Taste", nach dreimal nur noch ein Ton.</summary>
        private static void Finish()
        {
            if (S.SceneCount < 3)
            {
                S.SceneCount++;
                Settings.Save();
                Speech.Queue(L.T("Weiter mit beliebiger Taste.", "Continue with any key."));
            }
            else _toneAtEnd = true;
        }

        private static void UpdateActive()
        {
            if (_pausedTime && Time.timeScale != 0f) Time.timeScale = 0f;
            if (GameInput.IsActive) GameInput.IsActive = false;
            if ((S.CtrlStopsSpeech && Keys.CtrlPressedAlone()) || Plugin.PadButton(S.PadStopSpeech)) { Speech.Stop(); _stopped = true; }
            if (_phase == 2)
            {
                if (Pad.Buttons == 0 && !Input.anyKey) End();
                return;
            }
            if (_phase == 0 && Now - _since > 60f)
            {
                Send("stop");
                Failed("timeout");
            }
            if (_toneAtEnd && !Speech.IsSpeaking) { _toneAtEnd = false; Tones.SceneDone(); }
            if (Now - _since < 0.5f) return;
            if (Pad.Pressed(Pad.RStick) || Keys.Plain(KeyCode.F9))
            {
                _stopped = false;
                Speech.Say(_text.Length > 0 ? _text : L.T("Die KI arbeitet noch.", "The AI is still working."), true);
                return;
            }
            if (Keys.Alt) return;                       // Alt+F4 gehoert Windows und dem Spiel
            bool ctrlOnly = Keys.Ctrl;
            if ((Input.anyKeyDown && !ctrlOnly) || Pad.AnyNewPress)
            {
                if (_phase == 0) { Send("stop"); Protocol("Bild " + _picture + ", vom Spieler abgebrochen nach " + (int)((Now - _since) * 1000f) + " ms: " + _text); }
                _phase = 2;
                _toneAtEnd = false;
                Speech.Stop();
            }
        }

        private static void End()
        {
            _active = false;
            _chordLock = false;
            if (_pausedTime && Time.timeScale == 0f) Time.timeScale = _oldTimeScale;
            if (_blockedInput) GameInput.IsActive = true;
            Log.Write("Szenenbeschreibung beendet, Spiel läuft weiter.");
        }

        /// <summary>Eigenes Protokoll: Dauer, Weg, Bildgroesse und Antwort jeder Beschreibung.</summary>
        private static void Protocol(string text)
        {
            Log.Write("Szenenbild: " + text);
            try
            {
                File.AppendAllText(Path.Combine(_folder, "SkyForceAccess_szenenbild.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " " + text + "\r\n", new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
