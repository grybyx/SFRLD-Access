// Szenenbeschreibung auf Abruf (On Demand Scene Description): Hilfsprozess fuer die Mods by Grybyx.
// Verwaltet Katalog, gemeinsamen Ordner, Download, Lizenz und Updates und startet das KI-Programm je Abfrage.
// Aufruf: <exe> <Prozessnummer des Spiels> <Modname>. Befehle zeilenweise auf der Standardeingabe:
//   status                     -> MODEL|..., STATE|..., STATEEND
//   license|id                 -> LICENSE|id|b64
//   accept|id   select|id   decline|id
//   install|id                 -> PROG|id|prozent, PHASE|id|test, INSTALLED|id
//   cancel                     laufenden Download abbrechen (spaeter fortsetzbar)
//   describe|b64pfad|de/en     -> SENT|b64 ..., DONE|ms|weg
//   testimage|de/en            wie describe, mit eingebautem Testbild
//   stop                       laufende Beschreibung abbrechen
//   check|0/1                  -> UPDATE|none/new/off/error|id|bytes   (1 = sofort, sonst hoechstens alle 7 Tage)
//   drives|bytes               -> DRIVES|name;MB|...      drive|D:\      deleteall   deleteold   quit
// Fehler: FAIL|vorgang|code|b64-Einzelheit
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.5")]

namespace SceneAI
{
    internal static class Program
    {
        public static string ModName = "Mod";
        private static StreamWriter _out;
        private static readonly object OutLock = new object();
        private static volatile bool _cancelInstall;
        private static volatile bool _cancelDescribe;
        private static Thread _install;
        private static Thread _describe;
        private static volatile Catalog _catalog;

        private static int Main(string[] args)
        {
            _out = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false));
            _out.AutoFlush = true;
            int parent = 0;
            if (args.Length > 0) int.TryParse(args[0], out parent);
            if (args.Length > 1) ModName = args[1];
            try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
            Net.Init();
            Store.Init();
            LoadCatalog();
            if (parent > 0) StartWatch(parent);
            Send("READY|" + (_catalog == null ? "0" : _catalog.Number.ToString(CultureInfo.InvariantCulture)));

            StreamReader inp = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8);
            string line;
            while ((line = inp.ReadLine()) != null)
            {
                string[] p = line.Split('|');
                if (p[0] == "quit") break;
                try { Handle(p); }
                catch (FailException ex) { Fail(p[0], ex.Code, ex.Message); }
                catch (Exception ex) { Fail(p[0], "error", ex.Message); }
            }
            _cancelInstall = true;
            _cancelDescribe = true;
            if (_describe != null) _describe.Join(3000);
            if (_install != null) _install.Join(3000);
            Environment.Exit(0);
            return 0;
        }

        private static void StartWatch(int parent)
        {
            Thread t = new Thread(delegate()
            {
                try { Process.GetProcessById(parent).WaitForExit(); } catch { }
                _cancelInstall = true;
                _cancelDescribe = true;
                Thread.Sleep(2000);
                Environment.Exit(0);
            });
            t.IsBackground = true;
            t.Start();
        }

        private static void LoadCatalog()
        {
            string bundled = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "catalog.json");
            _catalog = Catalog.Best(bundled, Store.CatalogPath);
            if (_catalog != null && !Store.Empty) Store.KeepCatalog(_catalog);
        }

        private static ModelSpec Model(string[] p)
        {
            ModelSpec m = _catalog == null || p.Length < 2 ? null : _catalog.Find(p[1]);
            if (m == null) throw new FailException("catalog", "Modell nicht im Katalog");
            return m;
        }

        private static void Handle(string[] p)
        {
            switch (p[0])
            {
                case "status": Status(); break;
                case "license":
                    {
                        ModelSpec m = Model(p);
                        Background("license", delegate { Send("LICENSE|" + m.Id + "|" + B64(Store.LicenseText(m))); });
                        break;
                    }
                case "accept": Store.Accept(Model(p)); Status(); break;
                case "decline": Store.Decline(Model(p)); break;
                case "select":
                    {
                        ModelSpec m = Model(p);
                        object e = Store.ModelEntry(m.Id, m.Commit) ?? Store.ModelEntry(m.Id, null);
                        if (e == null || !Store.AcceptedAny(m.Id)) throw new FailException("missing", "nicht installiert");
                        Store.Select(m.Id, Json.Str(e, "commit"));
                        Status();
                        break;
                    }
                case "install": Install(Model(p)); break;
                case "cancel": _cancelInstall = true; break;
                case "describe": Describe("describe", Unb64(p[1]), p.Length > 2 && p[2] == "en"); break;
                case "testimage": Describe("testimage", null, p.Length > 1 && p[1] == "en"); break;
                case "stop": _cancelDescribe = true; break;
                case "check": { bool now = p.Length > 1 && p[1] == "1"; Background("check", delegate { Check(now); }); break; }
                case "drives": Send("DRIVES|" + string.Join("|", Store.Drives(long.Parse(p[1], CultureInfo.InvariantCulture)).ToArray())); break;
                case "drive": Store.SetDrive(p[1]); LoadCatalog(); Status(); break;
                case "deleteall": Idle(); Store.DeleteAll(); Send("DELETED|all"); Status(); break;
                case "deleteold": Idle(); Store.DeleteOld(); Send("DELETED|old"); Status(); break;
            }
        }

        private static void Idle()
        {
            if (Running(_install) || Running(_describe)) throw new FailException("busy", "Die KI arbeitet gerade");
        }

        private static bool Running(Thread t) { return t != null && t.IsAlive; }

        private static Thread Background(string op, Action a)
        {
            Thread t = new Thread(delegate()
            {
                try { a(); }
                catch (FailException ex) { Fail(op, ex.Code, ex.Message); }
                catch (Exception ex) { Fail(op, "error", ex.Message); }
            });
            t.IsBackground = true;
            t.Start();
            return t;
        }

        private static void Status()
        {
            Catalog c = _catalog;
            if (c == null) throw new FailException("catalog", "Kein gültiger Katalog");
            object active = Store.ActiveEntry();
            bool ready = false;
            foreach (ModelSpec m in c.Models)
            {
                bool installed = Store.ModelEntry(m.Id, null) != null && Store.EngineEntry(m.EngineMin) != null;
                bool accepted = Store.Accepted(m);
                if (active != null && Json.Str(active, "id") == m.Id) ready = installed && Store.AcceptedAny(m.Id);
                Send("MODEL|" + m.Id + "|" + B64(m.Name) + "|" + B64(m.DescDe) + "|" + B64(m.DescEn) + "|" + N(Store.Missing(c, m)) + "|" + N(m.Size + c.EngineSize) + "|" +
                    (installed ? "1" : "0") + "|" + (accepted ? "1" : "0") + "|" + B64(m.LicenseName) + "|" + B64(m.LicenseDe) + "|" + B64(m.LicenseEn) + "|" +
                    B64(m.LicenseUrl) + "|" + B64(m.Source) + "|" + N(m.MemoryMb));
            }
            Send("STATE|" + Store.Selected + "|" + (ready ? "1" : "0") + "|" + B64(Store.Root) + "|" + N(Store.Free(Store.Root)) + "|" + N(Store.Used()) + "|" + N(Store.OldSize()) + "|" + (Store.Empty ? "1" : "0"));
        }

        private static void Install(ModelSpec m)
        {
            if (Running(_install)) throw new FailException("busy", "Es läuft schon ein Download");
            _cancelInstall = false;
            Catalog c = _catalog;
            _install = Background("install", delegate
            {
                Store.Install(c, m, delegate { return _cancelInstall; },
                    delegate(int pct) { Send("PROG|" + m.Id + "|" + pct); },
                    delegate(string phase) { Send("PHASE|" + m.Id + "|" + phase); });
                SelfTest(c, m);
                Store.Select(m.Id, m.Commit);
                Status();
                Send("INSTALLED|" + m.Id);
            });
        }

        /// <summary>
        /// Selbsttest mit einem eindeutigen Testbild (roter Kreis links, blaues Quadrat rechts). Der erste Weg, der
        /// davon etwas nennt, wird gemerkt. Antwortet einer nur Unsinn, kommt der naechste an die Reihe.
        /// </summary>
        private static void SelfTest(Catalog c, ModelSpec m)
        {
            object model = Store.ModelEntry(m.Id, m.Commit);
            object engine = Store.EngineEntry(m.EngineMin);
            if (model == null || engine == null) throw new FailException("missing", "Dateien fehlen nach dem Laden");
            byte[] img = TestImage();
            string version = Json.Str(engine, "version"), detail = "keine sinnvolle Antwort";
            foreach (string mode in Engine.Modes)
            {
                StringBuilder sb = new StringBuilder();
                try
                {
                    Engine.Run(c, model, engine, img, "image/png", c.PromptEn, 240, true, mode, delegate { return _cancelInstall; },
                        delegate(string s) { sb.Append(s).Append(' '); });
                }
                catch (FailException ex)
                {
                    if (ex.Code == "cancel") throw;
                    detail = ex.Message;
                    continue;
                }
                string t = sb.ToString().ToLowerInvariant();
                Log.Write("Selbsttest " + mode + ": " + sb);
                if (t.Contains("red") || t.Contains("blue") || t.Contains("circle") || t.Contains("square"))
                {
                    Store.RememberMode(version, mode);
                    return;
                }
            }
            throw new FailException("selftest", detail);
        }

        private static void Describe(string op, string path, bool en)
        {
            if (Running(_describe)) throw new FailException("busy", "Es läuft schon eine Beschreibung");
            _cancelDescribe = false;
            Catalog c = _catalog;
            _describe = Background(op, delegate
            {
                Stopwatch sw = Stopwatch.StartNew();
                byte[] img;
                string mime = "image/png";
                if (path == null) img = TestImage();
                else
                {
                    img = File.ReadAllBytes(path);
                    if (path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)) mime = "image/jpeg";
                    try { File.Delete(path); } catch { }
                }
                object model = Store.ActiveEntry();
                ModelSpec spec = model == null ? null : c.Find(Json.Str(model, "id"));
                object engine = model == null ? null : Store.EngineEntry(spec == null ? "" : spec.EngineMin);
                if (engine == null) throw new FailException("missing", "Modell oder Programm fehlt");
                if (!Store.AcceptedAny(Json.Str(model, "id"))) throw new FailException("license", "Lizenz nicht angenommen");
                string mode;
                try
                {
                    mode = Engine.Run(c, model, engine, img, mime, en ? c.PromptEn : c.PromptDe, 60, false, null,
                        delegate { return _cancelDescribe; }, delegate(string s) { Send("SENT|" + B64(s)); });
                }
                catch (FailException ex)
                {
                    if (ex.Code != "start") throw;
                    if (!Store.Verify(model, delegate { return _cancelDescribe; })) throw new FailException("hash", ex.Message);
                    throw;
                }
                Send("DONE|" + sw.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + "|" + mode);
            });
        }

        private static void Check(bool now)
        {
            if (!now && !Store.CheckDue()) { Report(false); return; }
            try
            {
                Catalog g = Catalog.Fetch();
                if (g != null && (_catalog == null || g.Number > _catalog.Number))
                {
                    _catalog = g;
                    Store.KeepCatalog(g);
                }
                if (g == null) throw new Exception("Katalog von GitHub ungültig");
                Store.Checked();
            }
            catch (Exception ex)
            {
                Log.Write("Katalog von GitHub nicht geladen: " + ex.Message);
                if (now) { Send("UPDATE|error||0"); return; }
            }
            Report(now);
        }

        private static void Report(bool now)
        {
            ModelSpec m = _catalog == null ? null : Store.UpdateFor(_catalog, now);
            if (m == null) Send("UPDATE|none||0");
            else { Status(); Send("UPDATE|new|" + m.Id + "|" + N(Store.Missing(_catalog, m))); }
        }

        private static byte[] TestImage()
        {
            using (Bitmap b = new Bitmap(640, 360))
            using (Graphics g = Graphics.FromImage(b))
            using (MemoryStream ms = new MemoryStream())
            {
                g.Clear(Color.White);
                g.FillEllipse(Brushes.Red, 60, 90, 180, 180);
                g.FillRectangle(Brushes.Blue, 400, 90, 180, 180);
                b.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        private static string N(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string B64(string s) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(s ?? string.Empty)); }
        private static string Unb64(string s) { return Encoding.UTF8.GetString(Convert.FromBase64String(s)); }

        private static void Fail(string op, string code, string detail)
        {
            Log.Write("Fehler bei " + op + " (" + code + "): " + detail);
            Send("FAIL|" + op + "|" + code + "|" + B64(detail));
        }

        private static void Send(string line)
        {
            lock (OutLock)
            {
                try { _out.WriteLine(line); } catch { }
            }
        }
    }
}
