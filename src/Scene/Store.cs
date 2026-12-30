using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;

namespace SceneAI
{
    /// <summary>
    /// Gemeinsamer Ordner aller Mods: %LOCALAPPDATA%\Grybyx\SceneAI, oder der Pfad aus location.txt dort.
    /// engine\Fassung, models\Kennung\Commit, licenses, manifest.json, accepted.json, catalog.json, SceneAI.log.
    /// Geladen wird nach .part, geprueft, umbenannt und erst dann ins Manifest eingetragen.
    /// </summary>
    internal static class Store
    {
        public const int ManifestSchema = 1;
        private const string InstallMutex = "Local\\Grybyx.SceneAI.Install";
        private const string ManifestMutex = "Local\\Grybyx.SceneAI.Manifest";
        private const long Reserve = 400L * 1024 * 1024;

        public static string Base;
        public static string Root;

        public static void Init()
        {
            Base = null;
#if TEST
            Base = Environment.GetEnvironmentVariable("SCENEAI_ROOT");
#endif
            if (string.IsNullOrEmpty(Base))
                Base = Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Grybyx"), "SceneAI");
            Root = Base;
            try
            {
                string loc = Path.Combine(Base, "location.txt");
                if (File.Exists(loc))
                {
                    string p = File.ReadAllText(loc, Encoding.UTF8).Trim().Trim('\uFEFF', '"');
                    if (p.Length > 0 && Path.IsPathRooted(p)) Root = p;
                }
            }
            catch { }
            Log.File_ = Path.Combine(Root, "SceneAI.log");
        }

        private static string P(string name) { return Path.Combine(Root, name); }
        public static string CatalogPath { get { return P("catalog.json"); } }
        private static string ManifestPath { get { return P("manifest.json"); } }
        private static string AcceptedPath { get { return P("accepted.json"); } }
        public static string LicensePath(ModelSpec m) { return Path.Combine(P("licenses"), m.Id + "-" + m.LicenseSha.Substring(0, 12) + ".txt"); }

        // ------------------------------------------------------------------ Manifest

        public static Dictionary<string, object> Manifest()
        {
            return Json.Load(ManifestPath) ?? NewManifest();
        }

        private static Dictionary<string, object> NewManifest()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["schema"] = ManifestSchema;
            return d;
        }

        /// <summary>Manifest unter dem Mutex neu lesen, aendern, schreiben. Unbekannte Felder bleiben erhalten.</summary>
        public static void Change(Action<Dictionary<string, object>> edit)
        {
            using (Mutex mx = new Mutex(false, ManifestMutex))
            {
                bool own = Take(mx, 10000);
                if (!own) throw new FailException("busy", "Manifest gesperrt");
                try
                {
                    Dictionary<string, object> d = Manifest();
                    edit(d);
                    Json.Save(ManifestPath, d);
                }
                finally { mx.ReleaseMutex(); }
            }
        }

        private static bool Take(Mutex mx, int ms)
        {
            try { return mx.WaitOne(ms); }
            catch (AbandonedMutexException) { return true; }
        }

        private static string Dir(object entry)
        {
            string rel = Json.Str(entry, "dir").Replace('\\', Path.DirectorySeparatorChar);
            if (rel.Length == 0 || Path.IsPathRooted(rel) || rel.IndexOf("..", StringComparison.Ordinal) >= 0) return null;
            return Path.Combine(Root, rel);
        }

        /// <summary>Dateien da und Groessen richtig. Die volle Pruefsumme nur nach dem Laden, sonst dauert es zu lange.</summary>
        private static bool Complete(object entry)
        {
            string dir = Dir(entry);
            if (dir == null) return false;
            List<object> files = Json.List(entry, "files");
            if (files.Count == 0) return false;
            foreach (object f in files)
            {
                FileInfo fi = new FileInfo(Path.Combine(dir, Json.Str(f, "name")));
                if (!fi.Exists || fi.Length != Json.Num(f, "size", -1)) return false;
            }
            return true;
        }

        public static object ModelEntry(string id, string commit)
        {
            foreach (object e in Json.List(Manifest(), "models"))
                if (Json.Str(e, "id") == id && (commit == null || Json.Str(e, "commit") == commit) && Complete(e)) return e;
            return null;
        }

        /// <summary>"b13810" als Zahl; 0, wenn die Fassung anders aussieht.</summary>
        private static long VersionNumber(string v)
        {
            long n;
            return long.TryParse(v.TrimStart('b', 'v'), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : 0;
        }

        /// <summary>Neueste vollstaendige Programmfassung, die mindestens die verlangte ist.</summary>
        public static object EngineEntry(string min)
        {
            object best = null;
            foreach (object e in Json.List(Manifest(), "engines"))
            {
                if (VersionNumber(Json.Str(e, "version")) < VersionNumber(min) || !Complete(e)) continue;
                if (best == null || VersionNumber(Json.Str(e, "version")) > VersionNumber(Json.Str(best, "version"))) best = e;
            }
            return best;
        }

        public static string EntryDir(object e) { return Dir(e); }

        public static string Selected { get { return Json.Str(Manifest(), "selected"); } }

        /// <summary>Gewaehltes und benutzbares Modell, sonst null.</summary>
        public static object ActiveEntry()
        {
            Dictionary<string, object> d = Manifest();
            string id = Json.Str(d, "selected");
            if (id.Length == 0) return null;
            string commit = Json.Str(d, "selected_commit");
            return ModelEntry(id, commit.Length > 0 ? commit : null);
        }

        public static void Select(string id, string commit)
        {
            Change(delegate(Dictionary<string, object> d) { d["selected"] = id; d["selected_commit"] = commit; });
            Log.Write("Modell gewählt: " + id + " " + commit);
        }

        // ------------------------------------------------------------------ Lizenz

        public static bool Accepted(ModelSpec m)
        {
            foreach (object a in Json.List(Json.Load(AcceptedPath), "accepted"))
                if (Json.Str(a, "model") == m.Id && Json.Str(a, "license_sha256") == m.LicenseSha) return true;
            return false;
        }

        /// <summary>Irgendeine Fassung der Lizenz dieses Modells angenommen: die installierte Fassung bleibt benutzbar.</summary>
        public static bool AcceptedAny(string id)
        {
            foreach (object a in Json.List(Json.Load(AcceptedPath), "accepted")) if (Json.Str(a, "model") == id) return true;
            return false;
        }

        public static void Accept(ModelSpec m)
        {
            if (Accepted(m)) return;
            Dictionary<string, object> d = Json.Load(AcceptedPath) ?? NewManifest();
            List<object> l = Json.List(d, "accepted");
            Dictionary<string, object> a = new Dictionary<string, object>();
            a["model"] = m.Id;
            a["license"] = m.LicenseName;
            a["license_sha256"] = m.LicenseSha;
            a["date"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            a["mod"] = Program.ModName;
            l.Add(a);
            d["accepted"] = l;
            Json.Save(AcceptedPath, d);
            Log.Write("Lizenz angenommen: " + m.Id + ", " + m.LicenseName);
        }

        /// <summary>Lizenztext von der Quelle holen, Pruefsumme vergleichen und im gemeinsamen Ordner ablegen.</summary>
        public static string LicenseText(ModelSpec m)
        {
            string path = LicensePath(m);
            if (File.Exists(path))
            {
                byte[] old = File.ReadAllBytes(path);
                if (Net.Sha(old) == m.LicenseSha) return Encoding.UTF8.GetString(old);
            }
            byte[] data;
            try { data = Net.Small(m.LicenseUrl, 1024 * 1024); }
            catch (Exception ex) { throw new FailException("net", ex.Message); }
            if (Net.Sha(data) != m.LicenseSha) throw new FailException("hash", "Lizenztext weicht ab");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, data);
            return Encoding.UTF8.GetString(data);
        }

        // ------------------------------------------------------------------ Platz

        public static long Free(string path)
        {
            try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(path))).AvailableFreeSpace; }
            catch { return -1; }
        }

        /// <summary>Noch zu ladende Bytes fuer dieses Modell samt Programm; bereits Geladenes zaehlt nicht.</summary>
        public static long Missing(Catalog c, ModelSpec m)
        {
            long n = 0;
            if (ModelEntry(m.Id, m.Commit) == null)
                foreach (FileSpec f in m.Files)
                {
                    string p = Path.Combine(ModelDir(m), f.Name);
                    if (!Has(p, f.Size)) n += f.Size - PartSize(p, f.Size);
                }
            if (EngineEntry(m.EngineMin) == null) n += c.EngineSize;
            return n;
        }

        private static bool Has(string p, long size) { FileInfo i = new FileInfo(p); return i.Exists && i.Length == size; }
        private static long PartSize(string p, long size) { FileInfo i = new FileInfo(p + ".part"); return i.Exists && i.Length <= size ? i.Length : 0; }
        private static string ModelDir(ModelSpec m) { return Path.Combine(Path.Combine(P("models"), m.Id), m.Commit); }

        public static bool Empty
        {
            get { Dictionary<string, object> d = Manifest(); return Json.List(d, "models").Count == 0 && Json.List(d, "engines").Count == 0; }
        }

        public static List<string> Drives(long need)
        {
            List<string> r = new List<string>();
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady || d.AvailableFreeSpace < need) continue;
                    r.Add(d.Name + ";" + (d.AvailableFreeSpace / 1048576).ToString(CultureInfo.InvariantCulture));
                }
                catch { }
            }
            return r;
        }

        /// <summary>Anderes Laufwerk fuer alle Mods. Nur solange noch nichts installiert ist.</summary>
        public static void SetDrive(string drive)
        {
            if (!Empty) throw new FailException("busy", "Es ist schon etwas installiert");
            string target = Path.Combine(Path.Combine(drive, "Grybyx"), "SceneAI");
            try
            {
                Directory.CreateDirectory(target);
                Json.WriteText(Path.Combine(Base, "location.txt"), target);
            }
            catch (Exception ex) { throw new FailException("disk", ex.Message); }
            Init();
            Log.Write("Speicherort gewählt: " + target);
        }

        public static long Used()
        {
            long n = 0;
            foreach (string sub in new string[] { "engine", "models" })
            {
                if (!Directory.Exists(P(sub))) continue;
                foreach (string f in Directory.GetFiles(P(sub), "*", SearchOption.AllDirectories))
                    try { n += new FileInfo(f).Length; } catch { }
            }
            return n;
        }

        // ------------------------------------------------------------------ Installieren

        public static void Install(Catalog c, ModelSpec m, Func<bool> cancelled, Action<int> percent, Action<string> phase)
        {
            if (!Environment.Is64BitOperatingSystem) throw new FailException("os", "Windows ist 32 Bit");
            if (!Accepted(m)) throw new FailException("license", "Lizenz nicht angenommen");
            using (Mutex mx = new Mutex(false, InstallMutex))
            {
                if (!Take(mx, 0)) throw new FailException("busy", "Ein anderer Mod lädt gerade");
                try
                {
                    long need = Missing(c, m);
                    bool engine = EngineEntry(m.EngineMin) == null;
                    long free = Free(Root);
                    if (free >= 0 && need > 0 && free < need + Reserve) throw new FailException("space", (free / 1048576).ToString(CultureInfo.InvariantCulture));
                    Directory.CreateDirectory(Root);
                    KeepCatalog(c);
                    Log.Write("Installation: " + m.Id + " " + m.Commit + ", noch " + need / 1048576 + " MB, frei " + free / 1048576 + " MB");

                    long total = engine ? c.EngineSize : 0;
                    foreach (FileSpec f in m.Files) total += f.Size;
                    long done = 0;
                    int last = -1;
                    Action<long> report = delegate(long part)
                    {
                        int p = (int)((done + part) * 100 / total);
                        if (p != last) { last = p; percent(p); }
                    };
                    if (engine) { InstallEngine(c, cancelled, report); done += c.EngineSize; }
                    if (ModelEntry(m.Id, m.Commit) == null)
                    {
                        List<object> files = new List<object>();
                        foreach (FileSpec f in m.Files)
                        {
                            string path = Path.Combine(ModelDir(m), f.Name);
                            // vorhandene Datei ohne Manifest-Eintrag nur mit richtiger Pruefsumme uebernehmen
                            if (!Has(path, f.Size) || Net.Sha(path, cancelled) != f.Sha256)
                                Net.Download(f.Url, path, f.Size, f.Sha256, cancelled, report);
                            done += f.Size;
                            report(0);
                            files.Add(FileEntry(f.Role, f.Name, f.Size, f.Sha256));
                        }
                        Change(delegate(Dictionary<string, object> d)
                        {
                            List<object> l = Json.List(d, "models");
                            l.RemoveAll(delegate(object o) { return Json.Str(o, "id") == m.Id && Json.Str(o, "commit") == m.Commit; });
                            Dictionary<string, object> e = new Dictionary<string, object>();
                            e["id"] = m.Id;
                            e["commit"] = m.Commit;
                            e["revision"] = m.Revision;
                            e["dir"] = "models\\" + m.Id + "\\" + m.Commit;
                            e["files"] = files;
                            l.Add(e);
                            d["models"] = l;
                        });
                    }
                    phase("test");
                }
                finally { mx.ReleaseMutex(); }
            }
        }

        private static Dictionary<string, object> FileEntry(string role, string name, long size, string sha)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            if (role != null) d["role"] = role;
            d["name"] = name;
            d["size"] = size;
            if (sha != null) d["sha256"] = sha;
            return d;
        }

        private static void InstallEngine(Catalog c, Func<bool> cancelled, Action<long> report)
        {
            string dir = Path.Combine(P("engine"), c.EngineVersion);
            string zip = Path.Combine(P("engine"), "llama-" + c.EngineVersion + ".zip");
            Net.Download(c.EngineUrl, zip, c.EngineSize, c.EngineSha, cancelled, report);
            string tmp = dir + ".tmp";
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
            Directory.CreateDirectory(tmp);
            string full = Path.GetFullPath(tmp) + Path.DirectorySeparatorChar;
            using (ZipArchive z = ZipFile.OpenRead(zip))
            {
                foreach (ZipArchiveEntry e in z.Entries)
                {
                    if (e.Name.Length == 0) continue;
                    string target = Path.GetFullPath(Path.Combine(tmp, e.FullName));
                    if (!target.StartsWith(full, StringComparison.OrdinalIgnoreCase)) throw new FailException("hash", "Unzulässiger Pfad im Paket");
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    e.ExtractToFile(target, true);
                }
            }
            if (!File.Exists(Path.Combine(tmp, "llama-server.exe"))) throw new FailException("hash", "llama-server.exe fehlt im Paket");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.Move(tmp, dir);
            try { File.Delete(zip); } catch { }
            try
            {
                if (c.EngineLicenseUrl.Length > 0)
                {
                    Directory.CreateDirectory(P("licenses"));
                    File.WriteAllBytes(Path.Combine(P("licenses"), "llama.cpp-" + c.EngineVersion + ".txt"), Net.Small(c.EngineLicenseUrl, 1024 * 1024));
                }
            }
            catch (Exception ex) { Log.Write("Lizenztext von llama.cpp nicht geladen: " + ex.Message); }
            List<object> files = new List<object>();
            foreach (string f in Directory.GetFiles(dir)) files.Add(FileEntry(null, Path.GetFileName(f), new FileInfo(f).Length, null));
            Change(delegate(Dictionary<string, object> d)
            {
                List<object> l = Json.List(d, "engines");
                l.RemoveAll(delegate(object o) { return Json.Str(o, "version") == c.EngineVersion; });
                Dictionary<string, object> e = new Dictionary<string, object>();
                e["version"] = c.EngineVersion;
                e["dir"] = "engine\\" + c.EngineVersion;
                e["sha256"] = c.EngineSha;
                e["files"] = files;
                l.Add(e);
                d["engines"] = l;
            });
        }

        /// <summary>Neueren Katalog fuer alle Mods ablegen.</summary>
        public static void KeepCatalog(Catalog c)
        {
            if (!Directory.Exists(Root)) return;
            Catalog shared = Catalog.Best(CatalogPath, CatalogPath);
            if (shared != null && shared.Number >= c.Number) return;
            Json.WriteText(CatalogPath, c.Raw);
            Log.Write("Katalog Nummer " + c.Number + " im gemeinsamen Ordner abgelegt.");
        }

        /// <summary>Funktionierenden Weg (gpu, cpu, haswell) merken.</summary>
        public static void RememberMode(string version, string mode)
        {
            Change(delegate(Dictionary<string, object> d)
            {
                foreach (object e in Json.List(d, "engines"))
                    if (Json.Str(e, "version") == version) ((Dictionary<string, object>)e)["mode"] = mode;
            });
        }

        /// <summary>Volle Pruefung, wenn das Modell nicht startet. Eine beschaedigte Datei wird entfernt und spaeter neu geladen.</summary>
        public static bool Verify(object model, Func<bool> cancelled)
        {
            string dir = Dir(model);
            bool ok = true;
            foreach (object f in Json.List(model, "files"))
            {
                string p = Path.Combine(dir, Json.Str(f, "name"));
                if (File.Exists(p) && Net.Sha(p, cancelled) == Json.Str(f, "sha256")) continue;
                Log.Write("Datei beschädigt: " + p);
                try { File.Delete(p); } catch { }
                ok = false;
            }
            return ok;
        }

        // ------------------------------------------------------------------ Loeschen

        private static void Exclusive(Action a)
        {
            using (Mutex mx = new Mutex(false, InstallMutex))
            {
                if (!Take(mx, 0)) throw new FailException("busy", "Ein anderer Mod lädt gerade");
                try { a(); }
                catch (IOException ex) { throw new FailException("disk", ex.Message); }
                catch (UnauthorizedAccessException ex) { throw new FailException("disk", ex.Message); }
                finally { mx.ReleaseMutex(); }
            }
        }

        /// <summary>KI-Programm, Modelle, Lizenztexte und Zustimmungen entfernen. Katalog, Protokoll und Speicherort bleiben.</summary>
        public static void DeleteAll()
        {
            Exclusive(delegate
            {
                foreach (string sub in new string[] { "engine", "models", "licenses" })
                    if (Directory.Exists(P(sub))) Directory.Delete(P(sub), true);
                File.Delete(ManifestPath);
                File.Delete(AcceptedPath);
                Log.Write("KI-Dateien gelöscht.");
            });
        }

        /// <summary>Eintraege, die eine neuere installierte Fassung ersetzt. Das gewaehlte Modell zaehlt nie dazu.</summary>
        private static List<object> Outdated(Dictionary<string, object> d)
        {
            List<object> r = new List<object>();
            string id = Json.Str(d, "selected"), commit = Json.Str(d, "selected_commit");
            List<object> models = Json.List(d, "models");
            foreach (object e in models)
            {
                if (Json.Str(e, "id") == id && Json.Str(e, "commit") == commit) continue;
                foreach (object o in models)
                    if (Json.Str(o, "id") == Json.Str(e, "id") && Json.Num(o, "revision", 0) > Json.Num(e, "revision", 0) && Complete(o)) { r.Add(e); break; }
            }
            return r;
        }

        public static long OldSize()
        {
            long n = 0;
            foreach (object e in Outdated(Manifest())) foreach (object f in Json.List(e, "files")) n += Json.Num(f, "size", 0);
            return n;
        }

        public static void DeleteOld()
        {
            Exclusive(delegate
            {
                foreach (object e in Outdated(Manifest()))
                {
                    string id = Json.Str(e, "id"), commit = Json.Str(e, "commit"), dir = Dir(e);
                    if (dir != null && Directory.Exists(dir)) Directory.Delete(dir, true);
                    Change(delegate(Dictionary<string, object> d)
                    {
                        List<object> l = Json.List(d, "models");
                        l.RemoveAll(delegate(object o) { return Json.Str(o, "id") == id && Json.Str(o, "commit") == commit; });
                        d["models"] = l;
                    });
                    Log.Write("Alte Fassung gelöscht: " + id + " " + commit);
                }
            });
        }

        // ------------------------------------------------------------------ Updates

        /// <summary>Neue Fassung des gewaehlten Modells laut Katalog, sonst null.</summary>
        public static ModelSpec UpdateFor(Catalog c, bool alsoDeclined)
        {
            object a = ActiveEntry();
            if (a == null) return null;
            ModelSpec m = c.Find(Json.Str(a, "id"));
            if (m == null || m.Commit == Json.Str(a, "commit") || m.Revision <= Json.Num(a, "revision", 0)) return null;
            if (!alsoDeclined)
                foreach (object x in Json.List(Manifest(), "declined"))
                    if (Convert.ToString(x) == m.Id + "@" + m.Commit) return null;
            return m;
        }

        public static void Decline(ModelSpec m)
        {
            Change(delegate(Dictionary<string, object> d)
            {
                List<object> l = Json.List(d, "declined");
                string key = m.Id + "@" + m.Commit;
                if (!l.Contains(key)) l.Add(key);
                d["declined"] = l;
            });
        }

        /// <summary>Hoechstens einmal in 7 Tagen fuer alle Mods zusammen.</summary>
        public static bool CheckDue()
        {
            DateTime last;
            string s = Json.Str(Manifest(), "last_update_check");
            if (!DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out last)) return true;
            TimeSpan age = DateTime.UtcNow - last;
            return age.TotalDays >= 7 || age.TotalDays < 0;
        }

        public static void Checked()
        {
            Change(delegate(Dictionary<string, object> d) { d["last_update_check"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture); });
        }
    }
}
