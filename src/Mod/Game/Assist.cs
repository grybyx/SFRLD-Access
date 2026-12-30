using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Erleichterungen (Schutz vor Schaden, Spielgeschwindigkeit) und kleine Flughilfen
    /// (Rand-Rauschen, Abschuss-Ton). Alle Erleichterungen sind standardmaessig aus.
    /// </summary>
    internal static class Assist
    {
        private static bool _patched;
        private static bool _patchFailed;
        private static float _lastHitTone;
        private static int _prevented;
        private static float _speedSet;      // zuletzt vom Mod gesetzter Zeitfaktor, 0 = keiner
        private static float _nextHook;
        private static float _lastKillTone;
        private static string _lastLogged = string.Empty;

        private static Settings S { get { return Settings.Current; } }
        private static float Now { get { return Time.realtimeSinceStartup; } }

        // ------------------------------------------------------------------ Schutz vor Schaden

        /// <summary>Haengt sich vor Player.TakeDamage, die zentrale Stelle fuer jeden Schaden am Schiff.</summary>
        public static void Init()
        {
            if (_patched || _patchFailed) return;
            try
            {
                MethodInfo target = typeof(Player).GetMethod("TakeDamage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                MethodInfo prefix = typeof(Assist).GetMethod("DamagePrefix", BindingFlags.Static | BindingFlags.NonPublic);
                if (target == null || prefix == null)
                {
                    _patchFailed = true;
                    Log.Write("Schutz vor Schaden nicht möglich: Player.TakeDamage nicht gefunden.");
                    return;
                }
                Harmony h = new Harmony("de.skyforceaccess.mod");
                h.Patch(target, new HarmonyMethod(prefix), null, null, null, null);
                _patched = true;
                Log.Write("Schutz vor Schaden bereit (Player.TakeDamage).");
                try
                {
                    MethodInfo fly = typeof(Player).GetMethod("UpdateFlying", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    MethodInfo flyPre = typeof(Assist).GetMethod("FlyPrefix", BindingFlags.Static | BindingFlags.NonPublic);
                    _fJoyInput = R.Field(typeof(Player), "m_vLastJoystickInput");
                    _fByJoystick = R.Field(typeof(Player), "m_bMovedByJoystick");
                    if (fly != null && flyPre != null && _fJoyInput != null && _fByJoystick != null)
                    {
                        h.Patch(fly, new HarmonyMethod(flyPre), null, null, null, null);
                        Log.Write("Autopilot bereit (Player.UpdateFlying).");
                    }
                    else Log.Write("Autopilot nicht möglich: Player.UpdateFlying oder Felder fehlen.");
                }
                catch (Exception ex2) { Log.Error("Autopilot (Harmony)", ex2); }
            }
            catch (Exception ex)
            {
                _patchFailed = true;
                Log.Error("Assist.Init (Harmony)", ex);
            }
        }

        /// <summary>
        /// Harmony-Prefix vor Player.TakeDamage(dmg, Position, fEnergyShieldPenetration, ...). Jede Erleichterung
        /// wirkt fuer sich: unverwundbar = kein Schaden; halber Schaden = dmg halbiert; nicht sterben = die Energie
        /// faellt nie unter 1 Prozent. Das Spiel zieht dmg (bei aktivem Energieschild dmg mal Durchdringung) vom
        /// Schild ab und zerstoert das Schiff bei 0 oder weniger.
        /// </summary>
        private static void DamagePrefix(Player __instance, ref float dmg, float fEnergyShieldPenetration)
        {
            try
            {
                Settings s = S;
                if (s == null || dmg <= 0f) return;
                if (!s.Invulnerable && !s.HalfDamage && !s.NeverDie) return;
                bool own = __instance != null && __instance == Player.singleton;
                float before = dmg;
                if (s.Invulnerable)
                {
                    dmg = 0f;
                    if (own)
                    {
                        // Treffer trotzdem hoerbar machen, sonst merkt man nicht, dass man getroffen wurde
                        _prevented++;
                        if (s.DamageTone && Now - _lastHitTone > 0.25f)
                        {
                            _lastHitTone = Now;
                            Tones.BlockedHit();
                        }
                        if (_prevented <= 3 || _prevented % 50 == 0) Log.Write("Schaden abgefangen (" + _prevented + "): " + before.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
                        if (s.ProtectionCountsHits) ReportHitToGame(__instance);
                    }
                    return;
                }
                if (s.HalfDamage) dmg *= 0.5f;
                if (s.NeverDie && __instance != null)
                {
                    float shield = __instance.Shield;
                    float max = __instance.CurrentMaxShield;
                    float floor = Mathf.Max(0.01f * max, 0.001f);
                    float factor = 1f;
                    if (R.Get<bool>(__instance, "m_bEnergyShieldEnabled", false) && fEnergyShieldPenetration > 0f) factor = fEnergyShieldPenetration;
                    if (shield - dmg * factor <= floor)
                    {
                        float allowed = Mathf.Max(0f, shield - floor) / factor;
                        if (allowed < dmg)
                        {
                            dmg = allowed;
                            if (own)
                            {
                                _saved++;
                                if (_saved <= 3 || _saved % 25 == 0) Log.Write("Nicht sterben: Treffer abgefangen (" + _saved + "), Energie bleibt bei 1 Prozent.");
                                if (s.DamageTone && Now - _lastHitTone > 0.25f)
                                {
                                    _lastHitTone = Now;
                                    Tones.BlockedHit();
                                }
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private static int _saved;

        // ------------------------------------------------------------------ Autopilot

        private static FieldInfo _fJoyInput;
        private static FieldInfo _fByJoystick;
        private static bool _apApplied;
        private static float _apLog;
        // Achsen-Selbstpruefung: bewegt sich das Schiff entgegen der Lenkrichtung, wird die Achse umgedreht
        private static float _flipX = 1f, _flipY = 1f;
        private static Vector3 _chkVp;
        private static Vector2 _chkV;
        private static float _chkTime = -10f;
        private static int _wrongX, _wrongY;

        private static void CheckAxes(Player p, Vector2 v)
        {
            Vector3 vp;
            if (!GameState.Viewport(p.Position, out vp)) return;
            if (_chkTime < 0f || Now - _chkTime > 1f) { _chkVp = vp; _chkV = v; _chkTime = Now; return; }
            if (Now - _chkTime < 0.35f) return;
            float mx = vp.x - _chkVp.x, my = vp.y - _chkVp.y;
            if (Mathf.Abs(_chkV.x) > 0.6f && Mathf.Abs(v.x) > 0.6f && Mathf.Sign(v.x) == Mathf.Sign(_chkV.x) && Mathf.Abs(mx) > 0.01f)
            {
                if (Mathf.Sign(mx) != Mathf.Sign(_chkV.x)) _wrongX++; else _wrongX = 0;
                if (_wrongX >= 2) { _flipX = -_flipX; _wrongX = 0; Log.Write("Autopilot: waagerechte Achse umgedreht."); }
            }
            if (Mathf.Abs(_chkV.y) > 0.6f && Mathf.Abs(v.y) > 0.6f && Mathf.Sign(v.y) == Mathf.Sign(_chkV.y) && Mathf.Abs(my) > 0.01f)
            {
                if (Mathf.Sign(my) != Mathf.Sign(_chkV.y)) _wrongY++; else _wrongY = 0;
                if (_wrongY >= 2) { _flipY = -_flipY; _wrongY = 0; Log.Write("Autopilot: senkrechte Achse umgedreht."); }
            }
            _chkVp = vp; _chkV = v; _chkTime = Now;
        }

        private static int _apSerial = -1;
        private static bool _apArmed;        // Stick war nach dem Bestaetigen einmal neutral
        private static bool _apCancelled;    // eigene Stick-Bewegung hat den Autopiloten fuer diese Fuehrung beendet

        /// <summary>Spieler steuert selbst (Stick ueber 0,45, Steuerkreuz, Pfeiltasten).</summary>
        private static bool UserSteering()
        {
            if (Mathf.Abs(Pad.LX) > 0.45f || Mathf.Abs(Pad.LY) > 0.45f) return true;
            if (Pad.Held(Pad.Up) || Pad.Held(Pad.Down) || Pad.Held(Pad.Left) || Pad.Held(Pad.Right)) return true;
            return Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow);
        }

        /// <summary>Stick und Richtungstasten in Ruhe (fuer den Start des Autopiloten).</summary>
        private static bool StickNeutral()
        {
            return Mathf.Abs(Pad.LX) < 0.25f && Mathf.Abs(Pad.LY) < 0.25f && !UserSteering();
        }

        /// <summary>
        /// Harmony-Prefix vor Player.UpdateFlying: Waehrend der Navigator fuehrt, setzt der Autopilot die
        /// Stick-Eingabe des Schiffs (m_vLastJoystickInput), so wie das Spiel sie vom Controller bekaeme.
        /// Er startet erst, wenn der Stick nach dem Bestaetigen einmal neutral war, und endet fuer diese Fuehrung
        /// bei jeder eigenen Stick-Bewegung (die Toene fuehren weiter). Danach wird die Eingabe auf null gesetzt,
        /// sonst triebe das Schiff weiter.
        /// </summary>
        private static void FlyPrefix(Player __instance)
        {
            try
            {
                if (__instance == null || __instance != Player.singleton) return;
                Settings s = S;
                Vector2 v = Vector2.zero;
                bool want = s != null && s.Autopilot && !ModPause.IsOn && Beacon.AutopilotWanted(out v);
                if (want && Beacon.NavSerial != _apSerial)
                {
                    _apSerial = Beacon.NavSerial;
                    _apArmed = false;
                    _apCancelled = false;
                }
                if (want && !_apArmed)
                {
                    if (StickNeutral()) _apArmed = true;
                    else want = false;
                }
                if (want && !_apCancelled && UserSteering())
                {
                    _apCancelled = true;
                    _apApplied = false;   // die Eingabe des Spielers laeuft ueber das Spiel; nicht ueberschreiben
                    Log.Write("Autopilot beendet: Spieler steuert selbst.");
                    Speech.Say(L.T("Autopilot aus, du steuerst. Die Töne führen weiter.", "Autopilot off, you are steering. The tones keep guiding you."), true);
                    return;
                }
                if (_apCancelled) want = false;
                if (want)
                {
                    _fByJoystick.SetValue(__instance, true);
                    CheckAxes(__instance, v);
                    _fJoyInput.SetValue(__instance, new Vector3(v.x * _flipX, v.y * _flipY, 0f));
                    if (!_apApplied || Now - _apLog > 2f)
                    {
                        _apLog = Now;
                        Log.Verbose("Autopilot lenkt " + v.x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ", " + v.y.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
                    }
                    if (!_apApplied) Log.Write("Autopilot übernimmt.");
                    _apApplied = true;
                }
                else if (_apApplied)
                {
                    _fJoyInput.SetValue(__instance, Vector3.zero);
                    _apApplied = false;
                    Log.Write("Autopilot gibt die Steuerung zurück.");
                }
            }
            catch { }
        }

        private static FieldInfo _tookDamageField;

        /// <summary>
        /// Abgefangenen Treffer trotzdem ans Spiel melden (Player.EventShipTookDamage), so wie es TakeDamage
        /// bei echtem Schaden tut. Dann zaehlen Mission "Ueberlebe unverletzt" und Bonus "Keine Beschaedigung"
        /// ehrlich wie ohne Schutz. Gleiche Bedingungen wie im Spiel: kein Respawn-Schutz, kein Energieschild,
        /// Schiff fliegt.
        /// </summary>
        private static void ReportHitToGame(Player p)
        {
            if (R.Get<bool>(p, "god_mode", false) || R.Get<bool>(p, "invincibility", false)) return;
            if (R.Get<bool>(p, "m_bEnergyShieldEnabled", false)) return;
            string fs = p.FlyingState.ToString();
            if (fs != "FLYING" && fs != "FURY") return;
            if (_tookDamageField == null) _tookDamageField = R.Field(typeof(Player), "EventShipTookDamage");
            if (_tookDamageField == null) return;
            Action<Player, bool> ev = _tookDamageField.GetValue(null) as Action<Player, bool>;
            if (ev != null) ev(p, false);
            if (_prevented <= 3) Log.Write("Abgefangener Treffer ans Spiel gemeldet (zählt für Missionen).");
        }

        /// <summary>Kurzer Text fuer F5 und den Levelstart; leer, wenn keine Erleichterung an ist.</summary>
        public static string ActiveText()
        {
            Settings s = S;
            if (s == null) return string.Empty;
            System.Collections.Generic.List<string> l = new System.Collections.Generic.List<string>();
            if (s.Invulnerable) l.Add(L.T("unverwundbar", "invulnerable"));
            if (s.HalfDamage) l.Add(L.T("halber Schaden", "half damage"));
            if (s.NeverDie) l.Add(L.T("nicht sterben", "never die"));
            if (s.GameSpeed < 100) l.Add(L.T("Spieltempo ", "game speed ") + Texts.Num(s.GameSpeed) + L.T(" Prozent", " percent"));
            return string.Join(", ", l.ToArray());
        }

        // ------------------------------------------------------------------ jeden Frame

        public static void Update()
        {
            UpdateSpeed();
            HookEvents();
            UpdateEdge();
            string active = ActiveText();
            if (active != _lastLogged)
            {
                _lastLogged = active;
                Log.Write("Erleichterungen: " + (active.Length > 0 ? active : "keine"));
            }
        }

        /// <summary>
        /// Spielgeschwindigkeit ueber den Zeitfaktor. Nur im Level; setzt das Spiel selbst einen anderen
        /// Wert (Pause 0, Zeitlupe), bleibt der unangetastet.
        /// </summary>
        private static void UpdateSpeed()
        {
            float ts = Time.timeScale;
            bool ours = _speedSet > 0f && Mathf.Abs(ts - _speedSet) < 0.0001f;
            float want = S.GameSpeed >= 100 ? 1f : Mathf.Clamp(S.GameSpeed, 50, 100) / 100f;
            bool active = GameState.InStage && !ModMenu.IsOpen && !ModPause.IsOn && !Controls.Active;
            if (active && want < 0.999f)
            {
                if (Mathf.Abs(ts - 1f) < 0.0001f || (ours && Mathf.Abs(want - _speedSet) > 0.0001f))
                {
                    Time.timeScale = want;
                    _speedSet = want;
                }
            }
            else if (ours && !ModMenu.IsOpen && !ModPause.IsOn && !Controls.Active)
            {
                Time.timeScale = 1f;
                _speedSet = 0f;
            }
        }

        /// <summary>Beim Beenden: eigenen Zeitfaktor zuruecknehmen.</summary>
        public static void Release()
        {
            if (_speedSet > 0f && Mathf.Abs(Time.timeScale - _speedSet) < 0.0001f) Time.timeScale = 1f;
            _speedSet = 0f;
        }

        // ------------------------------------------------------------------ Abschuss-Ton

        private static readonly Action<Enemy> HKilled = OnEnemyKilled;

        private static void HookEvents()
        {
            if (Now < _nextHook) return;
            _nextHook = Now + 3f;
            R.HookStatic(typeof(Enemy), "onKilledEvent", HKilled);
        }

        private static void OnEnemyKilled(Enemy e)
        {
            try
            {
                if (!S.KillTone || e == null || !GameState.Flying) return;
                if (Now - _lastKillTone < 0.08f) return;
                _lastKillTone = Now;
                float dx, dy, pan = 0f;
                if (GameState.Relative(e.transform.position, out dx, out dy)) pan = Mathf.Clamp(dx * 2f, -1f, 1f);
                Tones.Kill(pan);
            }
            catch { }
        }

        // ------------------------------------------------------------------ Rand-Rauschen

        private static float _nextSample;
        private static Vector3 _lastVp;
        private static bool _haveVp;
        private static readonly int[] Blocked = new int[4];   // links, rechts, oben, unten: Zahl der Proben ohne Bewegung
        private static readonly float[] NextNoise = new float[4];

        private static bool Pushing(int side)
        {
            switch (side)
            {
                case 0: return Pad.Held(Pad.StickLeft) || Pad.Held(Pad.Left) || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
                case 1: return Pad.Held(Pad.StickRight) || Pad.Held(Pad.Right) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
                case 2: return Pad.Held(Pad.StickUp) || Pad.Held(Pad.Up) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
                default: return Pad.Held(Pad.StickDown) || Pad.Held(Pad.Down) || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);
            }
        }

        /// <summary>
        /// Drueckt der Spieler in eine Richtung, das Schiff bewegt sich aber nicht mehr dorthin,
        /// steht es am Rand: kurzes Rauschen von dieser Seite (oben hell, unten dumpf).
        /// Reagiert nur auf eigene Eingaben.
        /// </summary>
        private static void UpdateEdge()
        {
            if (!S.EdgeNoise || !GameState.Flying || ModPause.IsOn)
            {
                _haveVp = false;
                for (int i = 0; i < 4; i++) Blocked[i] = 0;
                return;
            }
            if (Now < _nextSample) return;
            _nextSample = Now + 0.12f;
            Player p = GameState.Ship;
            if (p == null) return;
            Vector3 vp;
            if (!GameState.Viewport(p.Position, out vp)) { _haveVp = false; return; }
            if (!_haveVp)
            {
                _lastVp = vp;
                _haveVp = true;
                return;
            }
            float mx = vp.x - _lastVp.x;
            float my = vp.y - _lastVp.y;
            _lastVp = vp;
            const float still = 0.003f;
            for (int side = 0; side < 4; side++)
            {
                bool push = Pushing(side);
                bool moved;
                if (side == 0) moved = mx < -still;
                else if (side == 1) moved = mx > still;
                else if (side == 2) moved = my > still;
                else moved = my < -still;
                // Gegenrichtung gleichzeitig gedrueckt: nichts sagen
                if (!push || Pushing(side ^ 1)) { Blocked[side] = 0; continue; }
                if (moved) { Blocked[side] = 0; continue; }
                Blocked[side]++;
                // erst nach zwei Proben ohne Bewegung (Anfahren des Schiffs), dann hoechstens alle 0,35 s
                if (Blocked[side] >= 2 && Now >= NextNoise[side])
                {
                    NextNoise[side] = Now + 0.35f;
                    Tones.Edge(side);
                    if (Blocked[side] == 2) Log.Verbose("Rand: " + side);
                }
            }
        }
    }
}
