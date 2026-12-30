using System;
using System.Collections.Generic;
using System.Reflection;

namespace SkyForceAccessSpeech
{
    /// <summary>
    /// SAPI 5 ueber das COM-Objekt SAPI.SpVoice (spaet gebunden, ohne Interop-Assembly).
    /// Laeuft im 32-Bit-Prozess und sieht daher die 32-Bit-SAPI-Stimmen.
    /// </summary>
    internal sealed class Sapi
    {
        private const int SvsfAsync = 1;
        private const int SvsfPurge = 2;
        private const int SvsfIsXml = 8;
        private const int SvsfIsNotXml = 16;
        private const int SrseIsSpeaking = 2;

        private readonly object _voice;
        private readonly object _defaultToken;
        public readonly bool Ok;

        public Sapi()
        {
            try
            {
                Type t = Type.GetTypeFromProgID("SAPI.SpVoice");
                if (t == null)
                {
                    Program.Log("SAPI.SpVoice ist nicht registriert.");
                    return;
                }
                _voice = Activator.CreateInstance(t);
                Ok = _voice != null;
                if (Ok)
                {
                    try { _defaultToken = Get(_voice, "Voice"); } catch { _defaultToken = null; }
                    SetRate(2);
                    SetVolume(100);
                }
            }
            catch (Exception ex)
            {
                Program.Log("SAPI konnte nicht gestartet werden: " + ex.Message);
            }
        }

        private static object Get(object o, string name)
        {
            return o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null);
        }

        private static void Set(object o, string name, object value)
        {
            o.GetType().InvokeMember(name, BindingFlags.SetProperty, null, o, new object[] { value });
        }

        private static object Call(object o, string name, params object[] args)
        {
            return o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, args);
        }

        public void Speak(string text, bool interrupt, string lang)
        {
            if (!Ok) return;
            if (text == null) text = string.Empty;
            int flags = SvsfAsync | SvsfIsNotXml;
            if (!string.IsNullOrEmpty(lang))
            {
                // nur diese Aeusserung mit einer Stimme der anderen Sprache; fehlt sie, spricht die eingestellte
                flags = SvsfAsync | SvsfIsXml;
                text = "<voice optional=\"Language=" + lang.Replace("\"", string.Empty) + "\">" +
                    text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;") + "</voice>";
            }
            if (interrupt) flags |= SvsfPurge;
            try
            {
                Call(_voice, "Speak", text, flags);
            }
            catch (Exception ex)
            {
                Program.Log("Speak: " + ex.Message);
            }
        }

        public void Stop()
        {
            if (!Ok) return;
            try { Call(_voice, "Speak", string.Empty, SvsfAsync | SvsfPurge); }
            catch (Exception ex) { Program.Log("Stop: " + ex.Message); }
        }

        public bool IsSpeaking()
        {
            if (!Ok) return false;
            try
            {
                object status = Get(_voice, "Status");
                int state = Convert.ToInt32(Get(status, "RunningState"));
                return state == SrseIsSpeaking;
            }
            catch
            {
                return false;
            }
        }

        public void SetRate(int rate)
        {
            if (!Ok) return;
            rate = Math.Max(-10, Math.Min(10, rate));
            try { Set(_voice, "Rate", rate); }
            catch (Exception ex) { Program.Log("Rate: " + ex.Message); }
        }

        public void SetVolume(int volume)
        {
            if (!Ok) return;
            volume = Math.Max(0, Math.Min(100, volume));
            try { Set(_voice, "Volume", volume); }
            catch (Exception ex) { Program.Log("Volume: " + ex.Message); }
        }

        private List<object> Tokens()
        {
            List<object> list = new List<object>();
            if (!Ok) return list;
            try
            {
                object tokens = Call(_voice, "GetVoices", string.Empty, string.Empty);
                int count = Convert.ToInt32(Get(tokens, "Count"));
                for (int i = 0; i < count; i++)
                {
                    list.Add(Call(tokens, "Item", i));
                }
            }
            catch (Exception ex)
            {
                Program.Log("GetVoices: " + ex.Message);
            }
            return list;
        }

        private static string Describe(object token)
        {
            try { return Convert.ToString(Call(token, "GetDescription", 0)); }
            catch { return "?"; }
        }

        public string[] GetVoices()
        {
            List<object> tokens = Tokens();
            string[] names = new string[tokens.Count];
            for (int i = 0; i < tokens.Count; i++) names[i] = Describe(tokens[i]);
            return names;
        }

        /// <summary>Sprachkennungen der Stimmen (SAPI-Attribut Language, z. B. "407" Deutsch, "409" Englisch).</summary>
        public string[] GetVoiceLanguages()
        {
            List<object> tokens = Tokens();
            string[] langs = new string[tokens.Count];
            for (int i = 0; i < tokens.Count; i++)
            {
                try { langs[i] = Convert.ToString(Call(tokens[i], "GetAttribute", "Language")); }
                catch { langs[i] = string.Empty; }
            }
            return langs;
        }

        public int CurrentVoiceIndex()
        {
            if (!Ok) return -1;
            try
            {
                string current = Describe(Get(_voice, "Voice"));
                string[] names = GetVoices();
                for (int i = 0; i < names.Length; i++)
                {
                    if (names[i] == current) return i;
                }
            }
            catch { }
            return -1;
        }

        public void SetVoice(int index)
        {
            if (!Ok) return;
            object token;
            if (index < 0)
            {
                token = _defaultToken;
            }
            else
            {
                List<object> tokens = Tokens();
                if (index >= tokens.Count) return;
                token = tokens[index];
            }
            if (token == null) return;
            try
            {
                // nur umstellen, wenn sich die Stimme wirklich aendert
                if (Describe(Get(_voice, "Voice")) == Describe(token)) return;
                _voice.GetType().InvokeMember("Voice", BindingFlags.PutRefDispProperty, null, _voice, new object[] { token });
                Program.Log("Stimme: " + Describe(token));
            }
            catch (Exception ex)
            {
                Program.Log("SetVoice: " + ex.Message);
            }
        }
    }
}
