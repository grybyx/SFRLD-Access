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

        private void Awake()
        {
            try
            {
                _folder = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
                Log.Init(_folder);
                Log.Write("SkyForceAccess " + Texts.Version + " startet. Unity " + Application.unityVersion + ", Ordner " + _folder);
                Settings.Load(_folder);
                // Sprache schon vor der ersten Ansage festlegen: ausserhalb Deutschlands kein deutsches Menue
                Language.InitFromSystem();
                Speech.Start(_folder);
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
            Run("Keys", UKeys);
            Run("MenuReader", UMenuReader);
            Run("Popups", UPopups);
            Run("Status", UStatus);
            Run("Beacon", UBeacon);
            Run("Assist", UAssist);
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

            if (Keys.Plain(KeyCode.F1)) Speech.Say(Texts.KeyHelp, true);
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
            // Navigator-Knopf: kurz druecken = hinfuehren (oder Richtung ansagen), lange halten = abbrechen
            int navMask = s.PadNavigatorButton == 1 ? Pad.LStick : (s.PadNavigatorButton == 2 ? Pad.RStick : 0);
            if (navMask != 0)
            {
                float t = Time.realtimeSinceStartup;
                if (Pad.Pressed(navMask))
                {
                    _navDown = t;
                    _navLongDone = false;
                }
                else if (Pad.Held(navMask) && _navDown > 0f && !_navLongDone && t - _navDown > 0.8f)
                {
                    _navLongDone = true;
                    Beacon.CancelNavigation();
                }
                else if (Pad.Released(navMask) && _navDown > 0f)
                {
                    if (!_navLongDone)
                    {
                        Beacon.Confirm();
                        GameButtons.CheckConflict(s.PadNavigatorButton == 1 ? L.T("Linken Stick drücken", "Left stick press") : L.T("Rechten Stick drücken", "Right stick press"));
                    }
                    _navDown = 0f;
                }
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
            bool inStage = GameState.InStage;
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

        internal static bool PadButton(int setting)
        {
            if (setting == 1) return Pad.Pressed(Pad.LStick);
            if (setting == 2) return Pad.Pressed(Pad.RStick);
            return false;
        }

        private static string ButtonName(int mask, string fallback)
        {
            if (mask == Pad.LB) return "LB";
            if (mask == Pad.RB) return "RB";
            if (mask == Pad.LT) return "LT";
            if (mask == Pad.RT) return "RT";
            return fallback;
        }

        private static float _navDown;
        private static bool _navLongDone;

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
