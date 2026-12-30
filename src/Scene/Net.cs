using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace SceneAI
{
    /// <summary>Abbruch mit Grund, den der Mod in Worte fasst (net, space, hash, cancel, busy, os, start, selftest, disk).</summary>
    internal sealed class FailException : Exception
    {
        public readonly string Code;
        public FailException(string code, string detail) : base(detail) { Code = code; }
    }

    internal static class Net
    {
        public static void Init()
        {
            // TLS 1.2 und, wenn Windows es kennt, 1.3; .NET 4 nimmt sonst nur alte Fassungen
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 12288); }
            catch { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; }
            ServicePointManager.Expect100Continue = false;
            ServicePointManager.DefaultConnectionLimit = 8;
        }

        public static byte[] ReadAll(Stream s, int max)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buf = new byte[32768];
                int n;
                while ((n = s.Read(buf, 0, buf.Length)) > 0)
                {
                    ms.Write(buf, 0, n);
                    if (ms.Length > max) throw new Exception("Antwort zu groß");
                }
                return ms.ToArray();
            }
        }

        /// <summary>Folgt Weiterleitungen selbst und nur ueber HTTPS. Die Pruefsumme entscheidet am Ende ueber den Inhalt.</summary>
        private static HttpWebResponse Open(string url, long offset)
        {
            for (int hop = 0; hop < 8; hop++)
            {
                Uri u = new Uri(url);
                if (u.Scheme != "https") throw new FailException("net", "Weiterleitung ohne HTTPS abgelehnt: " + u.Host);
                HttpWebRequest r = (HttpWebRequest)WebRequest.Create(u);
                r.UserAgent = "SceneAI";
                r.Timeout = 30000;
                r.ReadWriteTimeout = 30000;
                r.AllowAutoRedirect = false;
                if (offset > 0) r.AddRange(offset);
                HttpWebResponse resp = (HttpWebResponse)r.GetResponse();
                int code = (int)resp.StatusCode;
                if (code >= 300 && code < 400)
                {
                    string loc = resp.Headers["Location"];
                    resp.Close();
                    if (string.IsNullOrEmpty(loc)) throw new Exception("Weiterleitung ohne Ziel");
                    url = new Uri(u, loc).ToString();
                    continue;
                }
                return resp;
            }
            throw new Exception("zu viele Weiterleitungen");
        }

        public static byte[] Small(string url, int max)
        {
            using (HttpWebResponse resp = Open(url, 0))
            using (Stream s = resp.GetResponseStream())
                return ReadAll(s, max);
        }

        /// <summary>Laedt nach .part, setzt einen frueheren Rest fort, prueft Groesse und SHA-256 und benennt dann um.</summary>
        public static void Download(string url, string path, long size, string sha, Func<bool> cancelled, Action<long> progress)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string part = path + ".part";
            int failures = 0;
            while (true)
            {
                long have = File.Exists(part) ? new FileInfo(part).Length : 0;
                if (have > size) { File.Delete(part); have = 0; }
                if (have == size) break;
                try
                {
                    using (HttpWebResponse resp = Open(url, have))
                    {
                        bool append = have > 0 && resp.StatusCode == HttpStatusCode.PartialContent;
                        if (!append) have = 0;
                        using (Stream s = resp.GetResponseStream())
                        using (FileStream f = new FileStream(part, append ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read))
                        {
                            byte[] buf = new byte[131072];
                            int n;
                            while ((n = s.Read(buf, 0, buf.Length)) > 0)
                            {
                                if (cancelled()) throw new FailException("cancel", "abgebrochen");
                                f.Write(buf, 0, n);
                                have += n;
                                if (have > size) throw new FailException("hash", "Datei größer als erwartet: " + Path.GetFileName(path));
                                failures = 0;
                                progress(have);
                            }
                        }
                    }
                }
                catch (FailException) { throw; }
                catch (Exception ex)
                {
                    if (cancelled()) throw new FailException("cancel", "abgebrochen");
                    if (IsDiskFull(ex)) throw new FailException("space", ex.Message);
                    if (ex is UnauthorizedAccessException) throw new FailException("disk", ex.Message);
                    failures++;
                    Log.Write("Download unterbrochen (" + failures + "): " + ex.Message);
                    if (failures >= 6) throw new FailException("net", ex.Message);
                    for (int i = 0; i < failures * 10; i++)
                    {
                        if (cancelled()) throw new FailException("cancel", "abgebrochen");
                        Thread.Sleep(300);
                    }
                }
            }
            string got = Sha(part, cancelled);
            if (got != sha)
            {
                File.Delete(part);
                throw new FailException("hash", "Prüfsumme falsch: " + Path.GetFileName(path) + " " + got);
            }
            if (File.Exists(path)) File.Delete(path);
            File.Move(part, path);
        }

        private static bool IsDiskFull(Exception ex)
        {
            if (!(ex is IOException) || ex is FileNotFoundException) return false;
            int hr = System.Runtime.InteropServices.Marshal.GetHRForException(ex) & 0xFFFF;
            return hr == 0x70 || hr == 0x27;
        }

        public static string Sha(string path, Func<bool> cancelled)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
            {
                byte[] buf = new byte[1 << 20];
                int n;
                while ((n = f.Read(buf, 0, buf.Length)) > 0)
                {
                    if (cancelled != null && cancelled()) throw new FailException("cancel", "abgebrochen");
                    sha.TransformBlock(buf, 0, n, null, 0);
                }
                sha.TransformFinalBlock(buf, 0, 0);
                return Hex(sha.Hash);
            }
        }

        public static string Sha(byte[] data)
        {
            using (SHA256 sha = SHA256.Create()) return Hex(sha.ComputeHash(data));
        }

        private static string Hex(byte[] b)
        {
            StringBuilder sb = new StringBuilder(64);
            foreach (byte x in b) sb.Append(x.ToString("x2"));
            return sb.ToString();
        }
    }
}
