using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace SceneAI
{
    /// <summary>Kleine Helfer um JavaScriptSerializer. Unbekannte Felder bleiben beim Zurueckschreiben erhalten.</summary>
    internal static class Json
    {
        private static JavaScriptSerializer New()
        {
            JavaScriptSerializer s = new JavaScriptSerializer();
            s.MaxJsonLength = 64 * 1024 * 1024;
            return s;
        }

        public static Dictionary<string, object> Parse(string text)
        {
            return New().DeserializeObject(text) as Dictionary<string, object>;
        }

        public static string Write(object o)
        {
            return New().Serialize(o);
        }

        public static object Get(object o, string key)
        {
            Dictionary<string, object> d = o as Dictionary<string, object>;
            object v;
            return d != null && d.TryGetValue(key, out v) ? v : null;
        }

        public static string Str(object o, string key)
        {
            object v = Get(o, key);
            return v == null ? string.Empty : Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        public static long Num(object o, string key, long fallback)
        {
            object v = Get(o, key);
            if (v == null) return fallback;
            try { return Convert.ToInt64(v, CultureInfo.InvariantCulture); } catch { return fallback; }
        }

        public static Dictionary<string, object> Obj(object o, string key)
        {
            return Get(o, key) as Dictionary<string, object>;
        }

        /// <summary>Liste als veraenderbare Kopie; leer, wenn das Feld fehlt.</summary>
        public static List<object> List(object o, string key)
        {
            List<object> r = new List<object>();
            IEnumerable e = Get(o, key) as IEnumerable;
            if (e == null || e is string) return r;
            foreach (object x in e) r.Add(x);
            return r;
        }

        public static Dictionary<string, object> Load(string path)
        {
            try { return File.Exists(path) ? Parse(File.ReadAllText(path, Encoding.UTF8)) : null; }
            catch (Exception ex) { Log.Write("Nicht lesbar: " + path + ": " + ex.Message); return null; }
        }

        /// <summary>Erst in eine Nebendatei, dann umbenennen: ein Absturz hinterlaesst nie eine halbe Datei.</summary>
        public static void Save(string path, object o)
        {
            WriteText(path, Write(o));
        }

        public static void WriteText(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }
    }

    internal static class Log
    {
        private static readonly object Lock = new object();
        public static string File_;

        public static void Write(string text)
        {
            string p = File_;
            if (p == null) return;
            lock (Lock)
            {
                try
                {
                    if (!Directory.Exists(Path.GetDirectoryName(p))) return;
                    FileInfo fi = new FileInfo(p);
                    if (fi.Exists && fi.Length > 2 * 1024 * 1024) fi.Delete();
                    File.AppendAllText(p, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " [" + Program.ModName + "] " + text + "\r\n", new UTF8Encoding(false));
                }
                catch { }
            }
        }
    }
}
