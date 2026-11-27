using System;
using System.Collections;
using System.Text;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Schreibt automatisch ins Protokoll, welche Szene und welche Dialoge gerade aktiv sind
    /// (nur bei Aenderung). Damit laesst sich jedes stumme Menue spaeter nachvollziehen.
    /// </summary>
    internal static class Diagnostics
    {
        private static float _next;
        private static string _last = string.Empty;

        public static void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (now < _next) return;
            _next = now + 1f;

            StringBuilder sb = new StringBuilder();
            string scene = string.Empty;
            try { scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; } catch { }
            sb.Append("Szene=").Append(scene);

            DialogManager dm = MenuReader.Manager;
            sb.Append(" | DialogManager=").Append(dm != null ? "ja" : "nein");
            if (dm != null)
            {
                TDialog f = R.Get(dm, "m_coFocusDialog") as TDialog;
                sb.Append(" | Fokus=").Append(f == null ? "-" : f.GetType().Name);
                IList opened = R.Get(dm, "m_vOpenedDialogs") as IList;
                if (opened != null)
                {
                    sb.Append(" | offen=");
                    foreach (object o in opened)
                    {
                        TDialog od = o as TDialog;
                        if (od != null) sb.Append(od.GetType().Name).Append(',');
                    }
                }
            }
            sb.Append(" | sichtbar=");
            try
            {
                foreach (TDialog t in UnityEngine.Object.FindObjectsOfType<TDialog>())
                {
                    bool visible = false;
                    try { visible = t.Visible; } catch { }
                    if (!visible) continue;
                    sb.Append(t.GetType().Name);
                    string pos;
                    Component c = MenuReader.FocusComponent(t, out pos);
                    if (c != null) sb.Append('[').Append(c.GetType().Name).Append(' ').Append(c.gameObject.name).Append(']');
                    sb.Append(',');
                }
            }
            catch (Exception ex)
            {
                sb.Append("Fehler ").Append(ex.Message);
            }
            sb.Append(" | Stage=").Append(GameState.InStage ? GameState.StageState : "-");
            sb.Append(" | Zeit=").Append(Time.timeScale.ToString("0.##"));

            string s = sb.ToString();
            if (s != _last)
            {
                _last = s;
                Log.Write("Zustand: " + s);
            }
        }
    }

    /// <summary>
    /// F4: eigene Pause des Mods. Haelt das Spiel an (auch im Intro-Flug, in dem das Spiel
    /// selbst keine Pause anbietet) und sperrt seine Eingaben.
    /// </summary>
    internal static class ModPause
    {
        private static bool _on;
        private static float _oldTimeScale = 1f;
        private static bool _inputWasActive;

        public static bool IsOn { get { return _on; } }

        public static void Toggle()
        {
            if (!_on)
            {
                _on = true;
                _oldTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                _inputWasActive = GameInput.IsActive;
                Time.timeScale = 0f;
                GameInput.IsActive = false;
                Log.Write("Mod-Pause an");
                Speech.Say(L.T("Pause. F4 setzt fort.", "Paused. F4 resumes."), true);
            }
            else
            {
                _on = false;
                Time.timeScale = _oldTimeScale;
                if (_inputWasActive) GameInput.IsActive = true;
                Log.Write("Mod-Pause aus");
                Speech.Say(L.T("Weiter.", "Resumed."), true);
            }
        }

        /// <summary>Jeden Frame: Spiel angehalten halten.</summary>
        public static void Hold()
        {
            if (!_on) return;
            if (Time.timeScale != 0f) Time.timeScale = 0f;
            if (GameInput.IsActive) GameInput.IsActive = false;
        }
    }
}

namespace SkyForceAccess
{
    /// <summary>
    /// Beobachtet, welche Spiel-Aktion (Feuer, Laser, Schild ...) gerade ausgeloest wurde, und welche
    /// Controller-Tasten dabei gedrueckt waren. So merkt der Mod, wenn eine Navigator-Taste auch vom
    /// Spiel benutzt wird, und das Protokoll zeigt die Tastenbelegung des Spiels.
    /// </summary>
    internal static class GameButtons
    {
        private static readonly System.Action<GameInput.EVirtualButton, int> Handler = OnPressed;
        private static float _nextHook;
        private static float _lastTime = -10f;
        private static string _lastName = string.Empty;
        private static readonly System.Collections.Generic.HashSet<string> Warned = new System.Collections.Generic.HashSet<string>();
        private static readonly System.Collections.Generic.Dictionary<string, int> Hits = new System.Collections.Generic.Dictionary<string, int>();

        private static float Now { get { return UnityEngine.Time.realtimeSinceStartup; } }

        public static void Update()
        {
            if (Now < _nextHook) return;
            _nextHook = Now + 3f;
            R.HookStatic(typeof(GameInput), "EventVirtualButtonPressed", Handler);
        }

        private static bool IsMovement(string name)
        {
            return name == "None" || name == "Left" || name == "Right" || name == "Up" || name == "Down" ||
                   name == "FlyLeft" || name == "FlyRight" || name == "FlyUp" || name == "FlyDown";
        }

        private static void OnPressed(GameInput.EVirtualButton button, int player)
        {
            try
            {
                string name = button.ToString();
                if (!IsMovement(name) && name != "ChangeSkin")
                {
                    // Tasten einen Augenblick spaeter lesen, damit der Druck, der die Aktion ausgeloest hat, mit drin ist
                    Scheduler.After(0.05f, delegate
                    {
                        Log.WriteOnce("Spiel-Aktion " + name + " bei Controller-Tasten " + Pad.Names(Pad.Buttons));
                    });
                }
                if (IsMovement(name)) return;
                _lastTime = Now;
                _lastName = name;
            }
            catch { }
        }

        /// <summary>Nach einem Tastendruck des Mods: hat das Spiel im selben Moment etwas ausgeloest?</summary>
        public static void CheckConflict(string ourButton)
        {
            if (!GameState.InStage) return;
            float pressedAt = Now;
            Scheduler.After(0.2f, delegate
            {
                if (System.Math.Abs(_lastTime - pressedAt) > 0.15f) return;
                string key = ourButton + "|" + _lastName;
                int hits;
                Hits.TryGetValue(key, out hits);
                hits++;
                Hits[key] = hits;
                Log.Write("Möglicher Tastenkonflikt " + hits + ": " + ourButton + " zusammen mit " + _lastName);
                // erst nach dreimaligem Zusammentreffen warnen, ein Zufall (gleichzeitig A gedrueckt) reicht nicht
                if (hits < 3) return;
                if (!Warned.Add(key)) return;
                Log.Write("Tastenkonflikt: " + ourButton + " löst im Spiel " + _lastName + " aus");
                Speech.Queue(L.F("Achtung: {0} benutzt auch das Spiel, für {1}. Im Mod-Menü kannst du andere Tasten für den Navigator wählen.",
                                 "Note: the game also uses {0}, for {1}. You can choose other navigator buttons in the mod menu.",
                                 ourButton, _lastName));
            });
        }
    }
}
