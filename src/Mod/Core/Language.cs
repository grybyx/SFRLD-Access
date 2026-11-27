using System;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Zweisprachige Texte des Mods: an jeder Stelle stehen Deutsch und Englisch direkt nebeneinander.
    /// L.En entscheidet, welche Fassung gesprochen wird.
    /// </summary>
    internal static class L
    {
        public static bool En;

        public static string T(string de, string en)
        {
            return En ? en : de;
        }

        public static string F(string de, string en, params object[] args)
        {
            try { return string.Format(En ? en : de, args); }
            catch { return En ? en : de; }
        }
    }

    /// <summary>
    /// Erkennt die Sprache des Spiels und schaltet Mod-Texte und Stimme um.
    /// Einstellung ModLanguage: 0 automatisch wie das Spiel, 1 immer Deutsch, 2 immer Englisch.
    /// Spielsprachen ohne eigene Mod-Texte bekommen Englisch. Solange das Spiel seine Sprache
    /// noch nicht kennt, gilt die Sprache von Windows. Ein neuer Wert gilt erst, wenn er 1,2 Sekunden stabil ist.
    /// </summary>
    internal static class Language
    {
        private static float _next;
        private static string _game = string.Empty;
        private static string _candidate = string.Empty;
        private static float _candidateSince;
        private static bool _initialized;

        public static string GameLanguage { get { return _game; } }

        public static readonly string[] ModeNamesDe = { "Automatisch wie das Spiel", "Immer Deutsch", "Immer Englisch" };
        public static readonly string[] ModeNamesEn = { "Automatic, like the game", "Always German", "Always English" };

        public static string[] ModeNames { get { return L.En ? ModeNamesEn : ModeNamesDe; } }

        private static string ReadGameLanguage()
        {
            try
            {
                if (TSingleton<LocalizationManager>.IsSingletonCreated)
                {
                    LocalizationManager lm = TSingleton<LocalizationManager>.singleton;
                    if (lm != null) return lm.SelectedLanguage.ToString();
                }
            }
            catch { }
            // Erst wenn das Spiel seine Sprache geladen hat, gibt es eine verlaessliche Antwort.
            return string.Empty;
        }

        /// <summary>Beim Start, bevor irgendetwas gesprochen wird: Einstellung oder Windows-Sprache.</summary>
        public static void InitFromSystem()
        {
            Settings s = Settings.Current;
            if (s != null && s.ModLanguage == 1) L.En = false;
            else if (s != null && s.ModLanguage == 2) L.En = true;
            else L.En = !WindowsIsGerman();
            Log.Write("Windows-Sprache: " + SafeSystemLanguage() + ", Mod startet auf " + (L.En ? "Englisch" : "Deutsch"));
        }

        private static string SafeSystemLanguage()
        {
            try { return Application.systemLanguage.ToString(); } catch { return "?"; }
        }

        private static bool WindowsIsGerman()
        {
            try { return Application.systemLanguage == SystemLanguage.German; }
            catch { return true; }
        }

        /// <summary>Jeden Frame aufrufen; prueft alle 0,3 Sekunden. force = sofort neu anwenden.</summary>
        public static void Update(bool force)
        {
            float now = Time.realtimeSinceStartup;
            if (!force && now < _next) return;
            _next = now + 0.3f;

            string read = ReadGameLanguage();
            if (read != _candidate)
            {
                _candidate = read;
                _candidateSince = now;
            }
            // neuer Wert erst nach 1,2 Sekunden Stabilitaet (manche Spiele wechseln beim Start kurz)
            if (_candidate != _game && (now - _candidateSince >= 1.2f || !_initialized && _candidate.Length == 0))
            {
                _game = _candidate;
            }
            string game = _game;

            Settings s = Settings.Current;
            bool en;
            if (s.ModLanguage == 1) en = false;
            else if (s.ModLanguage == 2) en = true;
            else if (game.Length > 0) en = game != "GERMAN";
            else en = !WindowsIsGerman();

            bool langChanged = en != L.En;
            if (!langChanged && !force && _initialized && game == _lastLogged) return;
            _lastLogged = game;
            L.En = en;
            Log.Write("Sprache des Spiels: " + (game.Length > 0 ? game : "noch unbekannt, Windows-Sprache gilt") + ", Mod spricht " + (en ? "Englisch" : "Deutsch"));
            Speech.ApplySettings();
            // Wechsel nur ansagen, wenn er nicht in den ersten Sekunden nach dem Start passiert
            if (langChanged && _initialized && !force && now > 15f)
            {
                Speech.Say(L.T("Mod spricht jetzt Deutsch.", "The mod now speaks English.") + MissingVoiceNote(), true);
            }
            else if (langChanged && _initialized && force)
            {
                string note = MissingVoiceNote();
                if (note.Length > 0) Speech.Queue(note);
            }
            _initialized = true;
        }

        private static string _lastLogged = "?";

        /// <summary>Hinweis, wenn fuer die Sprache des Mods keine Stimme installiert ist.</summary>
        public static string MissingVoiceNote()
        {
            if (Speech.Voices.Length == 0) return string.Empty;
            int lang = L.En ? Speech.LangEnglish : Speech.LangGerman;
            if (Speech.FirstVoiceOf(lang) >= 0) return string.Empty;
            Settings s = Settings.Current;
            int chosen = L.En ? s.VoiceEnglish : s.VoiceIndex;
            if (chosen >= 0) return string.Empty;
            Log.Write("Keine Stimme für " + (L.En ? "Englisch" : "Deutsch") + " installiert.");
            return L.T(" Keine deutsche Stimme installiert, es spricht eine andere Stimme.",
                       " No English voice is installed, another voice is speaking.");
        }
    }
}
