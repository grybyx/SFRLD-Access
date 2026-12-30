using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Einstieg des Mods (BepInEx 5). Startet Sprachserver, liest Einstellungen,
    /// verteilt Tasten und ruft die Module jeden Frame auf.
    /// </summary>
    [BepInPlugin("de.skyforceaccess.mod", "SkyForceAccess", Texts.Version)]
    public class Plugin : BaseUnityPlugin
    {
        /// <summary>Fuer Ablaeufe, die das Ende des Bildes abwarten (Bildaufnahme).</summary>
        public static Plugin Instance;

        private string _folder;
        private float _startTime;
        private bool _announced;
        private bool _menuChecked;
        private readonly Dictionary<string, float> _errorTimes = new Dictionary<string, float>();

        private static readonly Action UMenuReader = MenuReader.Update;
        private static readonly Action UPopups = Popups.Update;
        private static readonly Action UStatus = Status.Update;
        private static readonly Action UBeacon = Beacon.Update;
        private static readonly Action UDucking = Ducking.Update;
        private static readonly Action UKeys = HandleKeys;
        private static readonly Action UDiag = Diagnostics.Update;
        private static readonly Action UGameButtons = GameButtons.Update;
        private static readonly Action ULanguage = delegate { Language.Update(false); };
        private static readonly Action UAssist = Assist.Update;
        private static readonly Action UScene = Scene.Update;
        private static readonly Action UScenePump = Scene.Pump;

        private void Awake()
        {
            try
            {
                _folder = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
                Log.Init(_folder);
                Log.Write("SkyForceAccess " + Texts.Version + " startet " + DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) +
                    ". Spiel " + SafeGameVersion() + ", Unity " + Application.unityVersion + ", Ordner " + _folder);
                Settings.Load(_folder);
                // Sprache schon vor der ersten Ansage festlegen: ausserhalb Deutschlands kein deutsches Menue
                Language.InitFromSystem();
                Speech.Start(_folder);
                Scene.Init(_folder);
                Instance = this;
                Assist.Init();
                _startTime = Time.realtimeSinceStartup;
            }
            catch (Exception ex)
            {
                Log.Error("Awake", ex);
            }
        }

        private void Run(string name, Action a)
        {
            try
            {
                a();
            }
            catch (Exception ex)
            {
                float last;
                float now = Time.realtimeSinceStartup;
                if (!_errorTimes.TryGetValue(name, out last) || now - last > 10f)
                {
                    _errorTimes[name] = now;
                    Log.Error(name, ex);
                }
            }
        }

        private void Update()
        {
            if (Settings.Current == null) return;
            Run("Pad", Pad.Update);
            Run("Sticks", USticks);
            Run("Speech", Speech.Update);
            Run("Scheduler", Scheduler.Update);
            Run("Demo", Beacon.UpdateDemo);
            if (Speech.Ready) Run("Language", ULanguage);

            float now = Time.realtimeSinceStartup;
            if (!_announced && now - _startTime > 1.5f && Speech.Ready)
            {
                _announced = true;
                string msg = L.T("Sky Force Zugänglichkeit ", "Sky Force accessibility ") + Texts.Version + L.T(" geladen.", " loaded.");
                if (!Speech.SapiOk) msg = string.Empty;
                if (msg.Length > 0) Speech.Say(msg, false);
            }
            if (!_menuChecked && _announced && now - _startTime > 3f)
            {
                _menuChecked = true;
                Settings s = Settings.Current;
                if (!s.FirstStartDone || s.ShowMenuEveryStart) ModMenu.Open(!s.FirstStartDone);
                else if (s.MenuVersion < Texts.MenuVersion) ModMenu.OpenNews();
            }
            if (!_menuChecked && now - _startTime > 20f)
            {
                // Sprachserver kam nicht: trotzdem weitermachen, Menue mit F11 erreichbar
                _menuChecked = true;
                _announced = true;
                Log.Write("Sprachserver hat sich nicht gemeldet.");
            }

            Run("ScenePump", UScenePump);
            if (Scene.Active)
            {
                Run("Scene", UScene);
                Run("Ducking", UDucking);
                return;
            }

            if (Controls.Active)
            {
                Run("Controls", Controls.Update);
                Run("Ducking", UDucking);
                return;
            }

            if (ModMenu.IsOpen)
            {
                Run("ModMenu", ModMenu.Update);
                Run("Assist", UAssist);
                Run("Ducking", UDucking);
                return;
            }

            if (Input.anyKeyDown || Pad.AnyNewPress) MenuReader.NoteUserInput();

            Run("Diagnostics", UDiag);
            Run("GameButtons", UGameButtons);
            ModPause.Hold();
            Run("Scene", UScene);
            Run("Keys", UKeys);
            Run("MenuReader", UMenuReader);
            Run("Popups", UPopups);
            Run("Status", UStatus);
            Run("Beacon", UBeacon);
            Run("Assist", UAssist);
            Run("Controls", Controls.Update);
            Run("GameOptions", GameOptions.Update);
            Run("Ducking", UDucking);
        }

        private void LateUpdate()
        {
            try { ModMenu.BlockGame(); ModPause.Hold(); } catch { }
        }

        private void OnApplicationFocus(bool focus)
        {
            Keys.Focused = focus;
        }

        private void OnApplicationQuit()
        {
            try
            {
                Ducking.Release();
                Assist.Release();
                Log.Write("Spiel wird beendet.");
                Scene.Shutdown();
                Speech.Shutdown();
                Log.Close();
            }
            catch { }
        }

        private static void HandleKeys()
        {
            Settings s = Settings.Current;

            if (s.CtrlStopsSpeech && Keys.CtrlPressedAlone()) Speech.Stop();
            if (PadButton(s.PadStopSpeech)) Speech.Stop();

            if (Keys.Plain(KeyCode.F1)) Speech.Say(Controls.Text(false) + Texts.KeyHelp + (s.SceneEnabled ? " " + Scene.KeyText() : string.Empty), true);
            if (Keys.Plain(KeyCode.F2)) MenuReader.ReadScreen();
            if (Keys.Plain(KeyCode.F3)) MenuReader.Repeat();
            if (Keys.Plain(KeyCode.F4)) ModPause.Toggle();
            if (Keys.Plain(KeyCode.F5)) Status.Speak();
            if (Keys.WithShift(KeyCode.F5)) Beacon.Overview();
            if (Keys.Plain(KeyCode.F6)) ToggleBeacon();
            if (Keys.WithShift(KeyCode.F6)) Beacon.StartDemo();
            if (Keys.Plain(KeyCode.F7)) ChangeRate(1);
            if (Keys.WithShift(KeyCode.F7)) ChangeRate(-1);
            if (Keys.Plain(KeyCode.F8)) Beacon.SelectNext(1);
            if (Keys.WithShift(KeyCode.F8)) Beacon.ConfirmOrCancel();
            if (Keys.WithCtrl(KeyCode.F8)) CycleMode();
            if (Keys.Plain(KeyCode.F9)) Speech.Repeat();
            if (Keys.Plain(KeyCode.F10)) Speech.Stop();
            if (Keys.Plain(KeyCode.F11)) ModMenu.Open(false);
            if (Keys.WithCtrl(KeyCode.F12)) MenuReader.Dump();

            if (PadButton(s.PadBeaconButton)) ToggleBeacon();
            if (PadButton(s.PadStatusButton)) Status.Speak();
            // Navigator-Knopf: kurz druecken = hinfuehren (oder Richtung ansagen), lange halten = abbrechen.
            // Mod-Menue-Knopf lange halten = Mod-Menue. Liegen beide auf demselben Knopf, bricht lang zuerst die Fuehrung ab.
            if (PadLong(s.PadNavigatorButton) && (Beacon.Navigating || s.PadMenuButton != s.PadNavigatorButton)) Beacon.CancelNavigation();
            else if (PadLong(s.PadMenuButton)) { ModMenu.Open(false); return; }
            if (PadButton(s.PadNavigatorButton))
            {
                Beacon.Confirm();
                GameButtons.CheckConflict(s.PadNavigatorButton == 1 ? L.T("Linken Stick drücken", "Left stick press") : L.T("Rechten Stick drücken", "Right stick press"));
            }
            int next = 0, prev = 0;
            string pair = null;
            switch (s.PadNavSelect)
            {
                case 1: next = Pad.RB; prev = Pad.LB; pair = "LB / RB"; break;
                case 2: next = Pad.RT; prev = Pad.LT; pair = "LT / RT"; break;
                case 3: next = Pad.RStickRight | Pad.RStickDown; prev = Pad.RStickLeft | Pad.RStickUp; break;
                case 4: next = Pad.Back; prev = 0; pair = L.T("View-Taste", "View button"); break;
                case 5: next = Pad.RB; prev = 0; pair = "RB"; break;
            }
            bool inStage = GameState.InStage && !Scene.ChordBusy;
            if (inStage && next != 0 && Pad.Pressed(next))
            {
                Beacon.SelectNext(1);
                if (pair != null) GameButtons.CheckConflict(ButtonName(next, pair));
            }
            if (inStage && prev != 0 && Pad.Pressed(prev))
            {
                Beacon.SelectNext(-1);
                if (pair != null) GameButtons.CheckConflict(ButtonName(prev, pair));
            }
        }

        // ------------------------------------------------------------------ Stick-Knoepfe kurz und lang

        private static readonly float[] _stickDown = new float[3];
        private static readonly bool[] _stickLong = new bool[3];
        private static readonly bool[] _stickShort = new bool[3];
        private static readonly bool[] _stickLongNow = new bool[3];
        private static readonly Action USticks = UpdateSticks;

        /// <summary>
        /// L3 (1) und R3 (2): kurz gedrueckt zaehlt erst beim Loslassen, lang ab 0,8 s Halten.
        /// Lang: auf dem Menue-Knopf oeffnet es das Mod-Menue, auf dem Navigator-Knopf bricht es eine Fuehrung ab.
        /// </summary>
        private static void UpdateSticks()
        {
            float t = Time.realtimeSinceStartup;
            // beide Sticks zusammen gehoeren zum Akkord der Szenenbeschreibung: keine Einzelfunktion, auch nicht beim Loslassen
            bool both = Pad.Held(Pad.LStick) && Pad.Held(Pad.RStick);
            for (int i = 1; i <= 2; i++)
            {
                int mask = i == 1 ? Pad.LStick : Pad.RStick;
                _stickShort[i] = false;
                _stickLongNow[i] = false;
                if (Pad.Pressed(mask)) { _stickDown[i] = t; _stickLong[i] = both; }
                else if (both) _stickLong[i] = true;
                else if (Pad.Held(mask) && _stickDown[i] > 0f && !_stickLong[i] && t - _stickDown[i] > 0.8f)
                {
                    _stickLong[i] = true;
                    _stickLongNow[i] = true;
                }
                else if (Pad.Released(mask) && _stickDown[i] > 0f)
                {
                    if (!_stickLong[i]) _stickShort[i] = true;
                    _stickDown[i] = 0f;
                }
            }
        }

        /// <summary>Kurzer Druck (beim Loslassen) auf den Stick-Knopf dieser Einstellung (1 L3, 2 R3).</summary>
        internal static bool PadButton(int setting)
        {
            return (setting == 1 || setting == 2) && _stickShort[setting];
        }

        /// <summary>In diesem Takt wurde der Stick-Knopf dieser Einstellung 0,8 s lang gehalten.</summary>
        internal static bool PadLong(int setting)
        {
            return (setting == 1 || setting == 2) && _stickLongNow[setting];
        }

        private static string SafeGameVersion()
        {
            try { return Application.version; } catch { return "?"; }
        }

        private static string ButtonName(int mask, string fallback)
        {
            if (mask == Pad.LB) return "LB";
            if (mask == Pad.RB) return "RB";
            if (mask == Pad.LT) return "LT";
            if (mask == Pad.RT) return "RT";
            return fallback;
        }


        private static void ToggleBeacon()
        {
            Settings s = Settings.Current;
            s.BeaconEnabled = !s.BeaconEnabled;
            Settings.Save();
            Speech.Say(s.BeaconEnabled ? L.T("Peiltöne an", "Guide tones on") : L.T("Peiltöne aus", "Guide tones off"), true);
        }

        private static void CycleMode()
        {
            Settings s = Settings.Current;
            s.BeaconMode = (s.BeaconMode + 1) % Texts.BeaconModes.Length;
            if (!s.BeaconEnabled) s.BeaconEnabled = true;
            Settings.Save();
            Speech.Say(L.T("Peilziel: ", "Guide target: ") + Texts.BeaconModes[s.BeaconMode], true);
        }

        private static void ChangeRate(int dir)
        {
            Settings s = Settings.Current;
            s.Rate = Mathf.Clamp(s.Rate + dir, -10, 10);
            Speech.ApplySettings();
            Settings.Save();
            Speech.Say(L.T("Tempo ", "Rate ") + s.Rate, true);
        }
    }
}
