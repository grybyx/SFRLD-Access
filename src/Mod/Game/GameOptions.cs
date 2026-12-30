using System;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Spieleinstellungen, die dem Spieler helfen (Leitfaden): Dauerfeuer fuer Controller und Tastatur.
    /// Gesetzt ueber die Eigenschaften des Spiels (GameInput.P1AutofirePad / P1Autofire, gespeichert in den
    /// PlayerPrefs des Spiels), erst wenn GameInput gestartet ist und das Erststart-Menue gespeichert wurde.
    /// Die Originalwerte merkt sich der Mod; schaltet der Spieler den Eintrag aus, stellt er sie wieder her.
    /// Der Mod handelt nur beim Umschalten, eigene Aenderungen im Optionsmenue des Spiels bleiben erhalten.
    /// </summary>
    internal static class GameOptions
    {
        private static float _next;
        private static float _inputSeenAt = -1f;

        private static Settings S { get { return Settings.Current; } }

        public static bool AutofireOn
        {
            get { try { return GameInput.AutoFire(0); } catch { return false; } }
        }

        public static void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (now < _next) return;
            _next = now + 1f;
            Settings s = S;
            // erst wenn der Spieler das (Erststart- bzw. Neuigkeiten-)Menue gesehen und gespeichert hat
            if (s == null || !s.FirstStartDone || s.MenuVersion < Texts.MenuVersion || ModMenu.IsOpen) return;
            bool want = s.AdjustGameSettings;
            if (want == s.AutofireSet) return;
            if (_inputSeenAt < 0f)
            {
                if (UnityEngine.Object.FindObjectOfType(typeof(GameInput)) == null) return;
                _inputSeenAt = now;
                return;
            }
            if (now - _inputSeenAt < 2f) return;   // GameInput.Start liest die gespeicherten Werte
            try
            {
                if (want)
                {
                    s.OrigAutofirePad = GameInput.P1AutofirePad ? 1 : 0;
                    s.OrigAutofire = GameInput.P1Autofire ? 1 : 0;
                    GameInput.P1AutofirePad = true;
                    GameInput.P1Autofire = true;
                    s.AutofireSet = true;
                    Log.Write("Spieleinstellung gesetzt: Dauerfeuer an (vorher Controller " + s.OrigAutofirePad + ", Tastatur " + s.OrigAutofire + ").");
                }
                else
                {
                    if (s.OrigAutofirePad >= 0) GameInput.P1AutofirePad = s.OrigAutofirePad == 1;
                    if (s.OrigAutofire >= 0) GameInput.P1Autofire = s.OrigAutofire == 1;
                    s.AutofireSet = false;
                    Log.Write("Spieleinstellung zurückgestellt: Dauerfeuer Controller " + s.OrigAutofirePad + ", Tastatur " + s.OrigAutofire + ".");
                }
                Settings.Save();
            }
            catch (Exception ex)
            {
                Log.Error("GameOptions", ex);
                s.AdjustGameSettings = s.AutofireSet;   // nicht jede Sekunde erneut versuchen
            }
        }
    }
}
