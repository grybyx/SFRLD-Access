using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace SceneAI
{
    internal sealed class FileSpec
    {
        public string Role, Name, Url, Sha256;
        public long Size;
    }

    internal sealed class ModelSpec
    {
        public string Id, Name, FullName, DescDe, DescEn, Source, Commit, EngineMin;
        public string LicenseName, LicenseUrl, LicenseSha, LicenseDe, LicenseEn;
        public long Revision, MemoryMb;
        public int ImageTokens, MaxTokens;
        public double Temperature;
        public readonly List<FileSpec> Files = new List<FileSpec>();

        public long Size
        {
            get { long n = 0; foreach (FileSpec f in Files) n += f.Size; return n; }
        }
    }

    /// <summary>
    /// Modell-Katalog. Vorlage ist github.com/grybyx/SceneAI; der Mod bringt den Stand seines Baus mit.
    /// Es gilt die hoechste Nummer aus Mod, gemeinsamem Ordner und GitHub.
    /// </summary>
    internal sealed class Catalog
    {
        /// <summary>Feste Adresse (Leitfaden): Name, Branch und Dateiname nie aendern.</summary>
        public const string Address = "https://raw.githubusercontent.com/grybyx/SceneAI/main/catalog.json";
        public const int Schema = 1;

        public string Raw;
        public long Number;
        public string EngineVersion, EngineUrl, EngineSha, EngineLicenseUrl;
        public long EngineSize;
        public string PromptDe, PromptEn;
        public readonly List<ModelSpec> Models = new List<ModelSpec>();

        private static readonly Regex Safe = new Regex(@"^[A-Za-z0-9][A-Za-z0-9._-]*$");
        private static readonly Regex Hash = new Regex("^[0-9a-f]{64}$");

        private static bool SafeName(string s)
        {
            return Safe.IsMatch(s) && s.IndexOf("..", StringComparison.Ordinal) < 0;
        }

        // Fest hinterlegte Quellen. Alles andere im Katalog wird abgelehnt.
        private const string HuggingFace = "https://huggingface.co/";
        private const string LlamaReleases = "https://github.com/ggml-org/llama.cpp/releases/download/";
        private const string LlamaRaw = "https://raw.githubusercontent.com/ggml-org/llama.cpp/";

        public static Catalog Parse(string text, string origin)
        {
            try
            {
                Dictionary<string, object> d = Json.Parse(text);
                if (d == null) throw new Exception("kein JSON-Objekt");
                if (Json.Num(d, "schema", -1) != Schema) throw new Exception("unbekannte Schemafassung " + Json.Str(d, "schema"));
                Catalog c = new Catalog();
                c.Raw = text;
                c.Number = Json.Num(d, "number", 0);
                if (c.Number < 1) throw new Exception("Nummer fehlt");
                object e = Json.Get(d, "engine");
                c.EngineVersion = Json.Str(e, "version");
                c.EngineUrl = Json.Str(e, "url");
                c.EngineSize = Json.Num(e, "size", 0);
                c.EngineSha = Json.Str(e, "sha256").ToLowerInvariant();
                c.EngineLicenseUrl = Json.Str(Json.Get(e, "license"), "url");
                if (!SafeName(c.EngineVersion) || !From(c.EngineUrl, LlamaReleases) || !Hash.IsMatch(c.EngineSha) || c.EngineSize <= 0)
                    throw new Exception("KI-Programm: Adresse, Größe oder Prüfsumme ungültig");
                if (!From(c.EngineLicenseUrl, LlamaRaw)) c.EngineLicenseUrl = string.Empty;
                foreach (object m in Json.List(d, "models"))
                {
                    ModelSpec s = ParseModel(m);
                    if (s != null) c.Models.Add(s);
                }
                if (c.Models.Count == 0) throw new Exception("kein gültiges Modell");
                object p = Json.Get(d, "prompts");
                c.PromptEn = Json.Str(p, "en");
                c.PromptDe = Json.Str(p, "de");
                if (c.PromptEn.Length == 0) throw new Exception("Frage ans Modell fehlt");
                if (c.PromptDe.Length == 0) c.PromptDe = c.PromptEn;
                return c;
            }
            catch (Exception ex)
            {
                Log.Write("Katalog verworfen (" + origin + "): " + ex.Message);
                return null;
            }
        }

        private static bool From(string url, string prefix)
        {
            return url.StartsWith(prefix, StringComparison.Ordinal) && url.IndexOf("..", StringComparison.Ordinal) < 0;
        }

        private static ModelSpec ParseModel(object m)
        {
            ModelSpec s = new ModelSpec();
            s.Id = Json.Str(m, "id");
            s.Revision = Json.Num(m, "revision", 1);
            s.Name = Json.Str(m, "name");
            s.FullName = Json.Str(m, "full_name");
            s.DescEn = Json.Str(Json.Get(m, "description"), "en");
            s.DescDe = Json.Str(Json.Get(m, "description"), "de");
            s.Source = Json.Str(m, "source");
            s.Commit = Json.Str(m, "commit");
            s.MemoryMb = Json.Num(m, "memory_mb", 0);
            s.EngineMin = Json.Str(m, "engine_min");
            object l = Json.Get(m, "license");
            s.LicenseName = Json.Str(l, "name");
            s.LicenseUrl = Json.Str(l, "url");
            s.LicenseSha = Json.Str(l, "sha256").ToLowerInvariant();
            s.LicenseEn = Json.Str(Json.Get(l, "summary"), "en");
            s.LicenseDe = Json.Str(Json.Get(l, "summary"), "de");
            object p = Json.Get(m, "parameters");
            s.ImageTokens = (int)Json.Num(p, "image_max_tokens", 256);
            s.MaxTokens = (int)Json.Num(p, "max_tokens", 220);
            try { s.Temperature = Convert.ToDouble(Json.Get(p, "temperature") ?? 0.1, CultureInfo.InvariantCulture); } catch { s.Temperature = 0.1; }
            string bad = null;
            if (!SafeName(s.Id) || !SafeName(s.Commit)) bad = "Kennung";
            if (!From(s.LicenseUrl, HuggingFace) || !Hash.IsMatch(s.LicenseSha)) bad = "Lizenz";
            foreach (object f in Json.List(m, "files"))
            {
                FileSpec fs = new FileSpec();
                fs.Role = Json.Str(f, "role");
                fs.Name = Json.Str(f, "name");
                fs.Url = Json.Str(f, "url");
                fs.Size = Json.Num(f, "size", 0);
                fs.Sha256 = Json.Str(f, "sha256").ToLowerInvariant();
                if (!SafeName(fs.Name) || !From(fs.Url, HuggingFace) || !Hash.IsMatch(fs.Sha256) || fs.Size <= 0) bad = "Datei " + fs.Name;
                s.Files.Add(fs);
            }
            if (ExtFile.File(s, "model") == null || ExtFile.File(s, "mmproj") == null) bad = "Modelldateien unvollständig";
            if (bad != null)
            {
                Log.Write("Katalog: Modell " + s.Id + " abgelehnt: " + bad);
                return null;
            }
            return s;
        }

        public ModelSpec Find(string id)
        {
            foreach (ModelSpec m in Models) if (m.Id == id) return m;
            return null;
        }

        /// <summary>Hoechste Nummer aus mitgebrachtem Katalog und gemeinsamem Ordner.</summary>
        public static Catalog Best(string bundledPath, string sharedPath)
        {
            Catalog a = ReadFile(bundledPath, "Mod");
            Catalog b = ReadFile(sharedPath, "gemeinsamer Ordner");
            if (a == null) return b;
            if (b == null) return a;
            return b.Number >= a.Number ? b : a;
        }

        private static Catalog ReadFile(string path, string origin)
        {
            try { return File.Exists(path) ? Parse(File.ReadAllText(path, Encoding.UTF8), origin) : null; }
            catch (Exception ex) { Log.Write("Katalog nicht lesbar (" + origin + "): " + ex.Message); return null; }
        }

        /// <summary>Katalog von GitHub, Zeitgrenze 5 s. null bei fehlendem Internet oder ungueltiger Datei.</summary>
        public static Catalog Fetch()
        {
            HttpWebRequest r = (HttpWebRequest)WebRequest.Create(Address);
            r.UserAgent = "SceneAI";
            r.Timeout = 5000;
            r.ReadWriteTimeout = 5000;
            r.AllowAutoRedirect = false;
            using (HttpWebResponse resp = (HttpWebResponse)r.GetResponse())
            {
                if (resp.StatusCode != HttpStatusCode.OK) throw new Exception("HTTP " + (int)resp.StatusCode);
                using (Stream st = resp.GetResponseStream())
                {
                    byte[] data = Net.ReadAll(st, 1024 * 1024);
                    return Parse(Encoding.UTF8.GetString(data), "GitHub");
                }
            }
        }
    }

    internal static class ExtFile
    {
        public static FileSpec File(this ModelSpec m, string role)
        {
            foreach (FileSpec f in m.Files) if (f.Role == role) return f;
            return null;
        }
    }
}
