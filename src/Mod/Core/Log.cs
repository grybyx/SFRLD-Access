using System;
using System.Globalization;
using System.IO;

namespace SkyForceAccess
{
    /// <summary>Eigenes Protokoll im Mod-Ordner (SkyForceAccess.log).</summary>
    internal static class Log
    {
        private static StreamWriter _writer;
        private static readonly object Lock = new object();

        public static void Init(string folder)
        {
            try
            {
                string path = Path.Combine(folder, "SkyForceAccess.log");
                string old = Path.Combine(folder, "SkyForceAccess_vorher.log");
                try
                {
                    if (File.Exists(path))
                    {
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(path, old);
                    }
                }
                catch { }
                _writer = new StreamWriter(path, false, new System.Text.UTF8Encoding(false));
                _writer.AutoFlush = true;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.Log("[SkyForceAccess] Log nicht möglich: " + ex.Message);
            }
        }

        public static void Write(string line)
        {
            lock (Lock)
            {
                try
                {
                    string stamp = DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
                    if (_writer != null) _writer.WriteLine(stamp + " " + line);
                }
                catch { }
            }
        }

        private static readonly System.Collections.Generic.HashSet<string> Once = new System.Collections.Generic.HashSet<string>();

        /// <summary>Schreibt eine Zeile nur beim ersten Mal (gegen Protokollfluten).</summary>
        public static void WriteOnce(string line)
        {
            lock (Lock)
            {
                if (Once.Count > 2000) return;
                if (!Once.Add(line)) return;
            }
            Write(line);
        }

        public static void Verbose(string line)
        {
            if (Settings.Current != null && Settings.Current.VerboseLog) Write(line);
        }

        public static void Error(string where, Exception ex)
        {
            Write("FEHLER in " + where + ": " + (ex == null ? "?" : ex.ToString()));
        }

        public static void Close()
        {
            lock (Lock)
            {
                try { if (_writer != null) _writer.Close(); } catch { }
                _writer = null;
            }
        }
    }
}
