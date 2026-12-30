using System;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Steuerungsansage beim ersten Spielbeginn (Leitfaden, Pflicht in jedem Mod): Beim ersten Flug haelt der Mod
    /// das Spiel an, sagt Flugrichtung, Hauptsteuerrichtung und die Tasten an und wartet auf einen beliebigen
    /// Tastendruck. R3 oder F9 wiederholt, Strg stoppt nur die Sprache. In der ersten halben Sekunde zaehlt kein
    /// Druck, und das Spiel laeuft erst weiter, wenn alles losgelassen ist.
    /// </summary>
    internal static class Controls
    {
        /// <summary>Fassung des Ansagetextes. Steigt sie, kommt die Ansage bei "nur beim ersten Mal" noch einmal.</summary>
        public const int TextVersion = 1;

        private static bool _active;
        private static bool _shownThisSession;
        private static bool _releasing;
        private static float _since;
        private static float _oldTimeScale = 1f;
        private static bool _pausedTime;
        private static bool _blockedInput;
        private static float _flyingSince = -1f;

        public static bool Active { get { return _active; } }

        private static Settings S { get { return Settings.Current; } }
        private static float Now { get { return Time.realtimeSinceStartup; } }

        /// <summary>Der ganze Ansagetext. withKeys: auch die Tasten des Mods.</summary>
        public static string Text(bool withKeys)
        {
            Settings s = S;
            string nav = s.PadNavSelect == 5 ? L.T("RB, bei PlayStation R1", "RB, R1 on PlayStation") : Texts.PadSelectButtons[Mathf.Clamp(s.PadNavSelect, 0, Texts.PadSelectButtons.Length - 1)];
            string confirm = Texts.PadButtons[Mathf.Clamp(s.PadNavigatorButton, 0, Texts.PadButtons.Length - 1)];
            string menu = Texts.PadHoldButtons[Mathf.Clamp(s.PadMenuButton, 0, Texts.PadHoldButtons.Length - 1)];
            string t = L.T(
                "Steuerung. Flugrichtung: von unten nach oben. Das Level läuft von selbst nach oben, du schießt immer nach oben, und die meisten Gegner kommen von oben. " +
                "So steuerst du: vor allem nach links und rechts, um unter die Gegner und die leuchtenden Flugzeuge zu kommen und auszuweichen. " +
                "Hoch und runter geht auch; das brauchst du vor allem, um Astronauten und Powerups zu erreichen. " +
                "Bewegen: linker Stick oder Steuerkreuz. " +
                "Tasten des Spiels, Standardbelegung am Controller: " + (GameOptions.AutofireOn ? "Schießen: automatisch, das Dauerfeuer ist an. " : "Schießen: A gedrückt halten. ") + "Laser: Y. Energieschild: X. Megabombe: B. Fury: LB, oder LT zusammen mit A. Pause: Start. " +
                "Laser, Energieschild und Megabombe kaufst du vor dem Level in der Startvorbereitung. ",
                "Controls. Flight direction: from bottom to top. The stage scrolls upwards by itself, you always shoot upwards, and most enemies come from above. " +
                "How to steer: mainly left and right, to get below the enemies and the glowing planes and to dodge. " +
                "Up and down works too; you need it mostly to reach astronauts and power-ups. " +
                "Move: left stick or D-pad. " +
                "Game buttons, default controller layout: " + (GameOptions.AutofireOn ? "Fire: automatic, autofire is on. " : "Fire: hold A. ") + "Laser: Y. Energy shield: X. Mega bomb: B. Fury: LB, or LT together with A. Pause: Start. " +
                "You buy laser, energy shield and mega bomb before the stage in the launch preparation. ");
            if (!Pad.Connected)
                t += L.T("Ein Controller ist gerade nicht verbunden. Die Tastaturbelegung des Spiels liest der Mod nicht aus; sie steht im Optionsmenü des Spiels unter Steuerung. ",
                         "No controller is connected right now. The mod does not read the game's keyboard layout; you find it in the game's options under controls. ");
            if (withKeys)
            {
                t += L.F("Tasten des Mods: Navigator-Ziel wählen: {0}. Hinführen: {1}, lange halten bricht ab. Mod-Menü: {2}, oder F11. Strg stoppt die Sprache, F1 sagt alle Tasten des Mods, F4 pausiert überall. ",
                         "Mod keys: choose navigator target: {0}. Guide me there: {1}, hold to cancel. Mod menu: {2}, or F11. Control stops speech, F1 tells all mod keys, F4 pauses anywhere. ",
                         nav, confirm, menu);
                if (s.SceneEnabled) t += Scene.KeyText();
            }
            return t;
        }

        private static bool Due()
        {
            Settings s = S;
            if (s == null || s.ControlsAnnounce == 0 || _shownThisSession) return false;
            if (s.ControlsAnnounce == 2) return true;
            return s.ControlsShown < TextVersion;
        }

        /// <summary>Jeden Frame; startet die Ansage, sobald zum ersten Mal wirklich geflogen wird.</summary>
        public static void Update()
        {
            if (_active) { UpdateActive(); return; }
            if (!Due() || ModMenu.IsOpen || ModPause.IsOn || !GameState.Flying || MenuReader.PauseMenuOpen)
            {
                _flyingSince = -1f;
                return;
            }
            // erst wenn das Schiff eine Sekunde frei fliegt (Einflug vorbei)
            if (_flyingSince < 0f) { _flyingSince = Now; return; }
            if (Now - _flyingSince < 1f) return;
            Begin();
        }

        private static void Begin()
        {
            _active = true;
            _shownThisSession = true;
            _releasing = false;
            _since = Now;
            if (Time.timeScale > 0f)
            {
                _oldTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                _pausedTime = true;
            }
            else _pausedTime = false;
            _blockedInput = GameInput.IsActive;
            if (GameInput.IsActive) GameInput.IsActive = false;
            Log.Write("Steuerungsansage beim Spielbeginn (Fassung " + TextVersion + ").");
            Speech.Say(Text(true) + L.T("Weiter mit einer beliebigen Taste. R3 oder F9 wiederholt.", "Continue with any key. R3 or F9 repeats."), true);
        }

        private static void UpdateActive()
        {
            if (_pausedTime && Time.timeScale != 0f) Time.timeScale = 0f;
            if (GameInput.IsActive) GameInput.IsActive = false;
            if (S.CtrlStopsSpeech && Keys.CtrlPressedAlone()) Speech.Stop();
            if (_releasing)
            {
                // erst weiter, wenn alles losgelassen ist, damit der Bestaetigungsknopf im Spiel nichts ausloest
                if (Pad.Buttons == 0 && !Input.anyKey) End();
                return;
            }
            if (Now - _since < 0.5f) return;
            if (Pad.Pressed(Pad.RStick) || Keys.Plain(KeyCode.F9))
            {
                Speech.Say(Text(true) + L.T("Weiter mit einer beliebigen Taste.", "Continue with any key."), true);
                return;
            }
            bool ctrlOnly = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            bool altF4 = Keys.Alt;
            if (altF4) return;   // Alt+F4 gehoert Windows und dem Spiel
            if ((Input.anyKeyDown && !ctrlOnly) || (Pad.AnyNewPress && !Pad.Pressed(Pad.RStick)))
            {
                _releasing = true;
            }
        }

        private static void End()
        {
            _active = false;
            if (_pausedTime && Time.timeScale == 0f) Time.timeScale = _oldTimeScale;
            if (_blockedInput) GameInput.IsActive = true;
            Settings s = S;
            if (s.ControlsShown < TextVersion)
            {
                s.ControlsShown = TextVersion;
                Settings.Save();
            }
            Log.Write("Steuerungsansage beendet, Spiel läuft weiter.");
            Speech.Say(L.T("Los geht's.", "Here we go."), true);
        }
    }
}
