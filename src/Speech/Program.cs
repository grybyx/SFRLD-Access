// SkyForceAccessSpeech - 32-Bit-Sprachserver fuer den Sky-Force-Zugaenglichkeits-Mod.
// Wird als x86 (.NET Framework 4) gebaut, damit die 32-Bit-SAPI-Stimmen genutzt werden.
// Befehle kommen zeilenweise ueber die Standardeingabe, Texte Base64 (UTF-8) kodiert:
//   S|i|<b64>   sprechen, Laufendes abbrechen      S|q|<b64>  anhaengen
//   S|..|<b64>|409   dasselbe mit einer Stimme dieser Sprache (SAPI-Kennung), fuer fremdsprachige Texte
//   X           Sprache stoppen
//   C|rate|n    C|volume|n   C|voice|n (Index)
//   V           Stimmenliste anfordern -> "VOICES|<b64>|<b64>..."
//   B|freq|dauerMs|pan|vol|welle|endFreq|verzoegerungMs   Ton (welle 0 Sinus,1 Dreieck,2 Rechteck,3 Rauschen)
//   T|0/1       alle Toene stoppen (0)
//   L|<b64>     Protokollzeile
//   Q           beenden
// Antworten: "READY|sapi|mixer", "SPK|1"/"SPK|0", "VOICES|..."
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace SkyForceAccessSpeech
{
    internal static class Program
    {
        private static readonly ConcurrentQueue<string> Commands = new ConcurrentQueue<string>();
        private static volatile bool _running = true;
        private static StreamWriter _out;
        private static readonly object OutLock = new object();
        private static readonly object LogLock = new object();
        private static string _logPath;
        private static Sapi _sapi;
        private static Mixer _mixer;
        private static int _parentPid;

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                _logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SkyForceAccessSpeech.log");
                try { File.WriteAllText(_logPath, "Sprachserver gestartet " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + Environment.NewLine); }
                catch { }

                if (args.Length > 0)
                {
                    int.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out _parentPid);
                }

                _out = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false));
                _out.AutoFlush = true;

                Thread reader = new Thread(ReadInput);
                reader.IsBackground = true;
                reader.Start();

                _sapi = new Sapi();
                _mixer = new Mixer();
                Send("READY|" + (_sapi.Ok ? "1" : "0") + "|" + (_mixer.Ok ? "1" : "0"));
                Log("SAPI: " + (_sapi.Ok ? "ok" : "FEHLER") + ", Mixer: " + (_mixer.Ok ? "ok" : "FEHLER") + ", 32 Bit: " + (IntPtr.Size == 4));

                bool lastSpeaking = false;
                int tick = 0;
                while (_running)
                {
                    string cmd;
                    while (Commands.TryDequeue(out cmd))
                    {
                        try { Handle(cmd); }
                        catch (Exception ex) { Log("Befehl fehlgeschlagen (" + Short(cmd) + "): " + ex.Message); }
                    }

                    tick++;
                    if (tick % 3 == 0)
                    {
                        bool speaking = _sapi.IsSpeaking();
                        if (speaking != lastSpeaking)
                        {
                            lastSpeaking = speaking;
                            Send(speaking ? "SPK|1" : "SPK|0");
                        }
                    }
                    if (tick % 100 == 0 && _parentPid > 0 && !ParentAlive())
                    {
                        Log("Spiel beendet, Sprachserver endet.");
                        break;
                    }
                    Thread.Sleep(10);
                }
            }
            catch (Exception ex)
            {
                Log("Absturz: " + ex);
            }
            try { if (_mixer != null) _mixer.Dispose(); } catch { }
            try { if (_sapi != null) _sapi.Stop(); } catch { }
            return 0;
        }

        private static bool ParentAlive()
        {
            try
            {
                Process p = Process.GetProcessById(_parentPid);
                return !p.HasExited;
            }
            catch
            {
                return false;
            }
        }

        private static void ReadInput()
        {
            try
            {
                StreamReader stdin = new StreamReader(Console.OpenStandardInput(), Encoding.ASCII);
                string line;
                while ((line = stdin.ReadLine()) != null)
                {
                    Commands.Enqueue(line);
                }
            }
            catch (Exception ex)
            {
                Log("Eingabe: " + ex.Message);
            }
            Commands.Enqueue("Q");
        }

        private static void Handle(string cmd)
        {
            if (string.IsNullOrEmpty(cmd)) return;
            string[] p = cmd.Split('|');
            switch (p[0])
            {
                case "S":
                    if (p.Length >= 3)
                    {
                        string text = FromB64(p[2]);
                        _sapi.Speak(text, p[1].IndexOf('i') >= 0, p.Length > 3 ? p[3] : null);
                    }
                    break;
                case "X":
                    _sapi.Stop();
                    break;
                case "C":
                    if (p.Length >= 3) Configure(p[1], p[2]);
                    break;
                case "V":
                    {
                        string[] voices = _sapi.GetVoices();
                        string[] langs = _sapi.GetVoiceLanguages();
                        StringBuilder sb = new StringBuilder("VOICES");
                        for (int i = 0; i < voices.Length; i++)
                        {
                            string lang = i < langs.Length && langs[i] != null ? langs[i].Replace("|", ",") : string.Empty;
                            sb.Append('|').Append(ToB64(voices[i])).Append(';').Append(lang);
                            Log("Stimme " + i + ": " + voices[i] + " Sprache " + lang);
                        }
                        Send(sb.ToString());
                        sb = new StringBuilder("VOICE|");
                        sb.Append(_sapi.CurrentVoiceIndex().ToString(CultureInfo.InvariantCulture));
                        Send(sb.ToString());
                    }
                    break;
                case "B":
                    if (p.Length >= 8)
                    {
                        _mixer.Play(F(p[1]), F(p[2]) / 1000f, F(p[3]), F(p[4]), (int)F(p[5]), F(p[6]), F(p[7]) / 1000f);
                    }
                    break;
                case "T":
                    _mixer.StopAll();
                    break;
                case "L":
                    if (p.Length >= 2) Log("Mod: " + FromB64(p[1]));
                    break;
                case "Q":
                    _running = false;
                    break;
            }
        }

        private static void Configure(string key, string value)
        {
            int n;
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
            switch (key)
            {
                case "rate": _sapi.SetRate(n); break;
                case "volume": _sapi.SetVolume(n); break;
                case "voice": _sapi.SetVoice(n); break;
                case "tonevolume": _mixer.MasterVolume = Math.Max(0, Math.Min(200, n)) / 100f; break;
            }
        }

        private static float F(string s)
        {
            float f;
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f);
            return f;
        }

        private static string FromB64(string s)
        {
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(s)); }
            catch { return string.Empty; }
        }

        private static string ToB64(string s)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(s ?? string.Empty));
        }

        private static string Short(string s)
        {
            return s.Length > 40 ? s.Substring(0, 40) : s;
        }

        internal static void Send(string line)
        {
            lock (OutLock)
            {
                try { _out.WriteLine(line); }
                catch { _running = false; }
            }
        }

        internal static void Log(string line)
        {
            lock (LogLock)
            {
                try
                {
                    File.AppendAllText(_logPath, DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + " " + line + Environment.NewLine);
                }
                catch { }
            }
        }
    }
}
