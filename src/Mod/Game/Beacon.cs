using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Peiltoene zu Powerups, Astronauten, leuchtenden Flugzeugen und (wenn sonst nichts da ist) zum Endgegner.
    /// Stereo = links/rechts vom Schiff, Tonhoehe = ober- oder unterhalb (Mittelton = gleiche Hoehe),
    /// Tempo = Entfernung. Liegt das Ziel mittig, kommt ein heller Zusatzton.
    /// Bei Gegnern (leuchtendes Flugzeug, Endgegner) bedeutet der Zusatzton: genau darunter, Schussbahn frei.
    /// Dazu der Navigator auf Abruf: Zielart waehlen, bestaetigen, er fuehrt zu genau diesem einen Ziel und endet dann.
    /// </summary>
    internal static class Beacon
    {
        private sealed class Target
        {
            public Component Obj;
            public int Kind;          // 0 Powerup, 1 Astronaut, 2 Endgegner, 3 Stern, 4 leuchtendes Flugzeug
            public string Name;
            public float Dx;
            public float Dy;
            public float Tol;
            public bool Visible = true;
            public float Dist { get { return Mathf.Sqrt(Dx * Dx + Dy * Dy); } }

            /// <summary>Gegner trifft man von unten: dann zaehlt nur die Seite.</summary>
            public bool Aligned
            {
                get
                {
                    if (Kind == 2 || Kind == 4) return Mathf.Abs(Dx) <= Tol && Dy > 0f;
                    return Mathf.Abs(Dx) <= Tol && Mathf.Abs(Dy) <= Tol;
                }
            }
        }

        private static Component _current;
        private static float _nextTick;
        private static int _ticks;
        private static readonly HashSet<int> Announced = new HashSet<int>();
        private static float _lastAppearSpeech;
        private static readonly Dictionary<int, string> HumanStates = new Dictionary<int, string>();
        private static float _nextProgressTone;
        private static float _lastOutOfRange;
        private static float _lastRescueSpeech;

        // Navigator auf Abruf: Zielart waehlen (rechter Stick kippen), bestaetigen (rechter Stick druecken)
        private static int _selKind = 1;
        private static bool _hintGiven;
        private static bool _navOn;
        private static int _navKind;
        private static Component _navTarget;
        private static string _navName = string.Empty;
        private static float _navNextTick;
        private static float _navSince;
        private static float _navOffscreenSince = -1f;
        // Bewegung des Ziels auf dem Bildschirm (Astronauten wandern nach unten, Powerups fallen):
        // der Fuehrungston zielt dorthin, wo das Ziel gleich sein wird.
        private const float NavLead = 0.35f;
        private static Vector2 _navPrevVp;
        private static Vector2 _navVel;
        private static bool _navHaveVp;
        private static float _navLastSample;

        // Vorspiel (Tontest)
        private static float _demoStart = -1f;
        private static int _demoStep;

        private static float Now { get { return Time.realtimeSinceStartup; } }

        public static bool NavigatorOn { get { return _navOn; } }

        public static void Reset()
        {
            _current = null;
            _navTarget = null;
            _navOn = false;
            Announced.Clear();
            HumanStates.Clear();
        }

        private static float ShipTolerance(Player p)
        {
            float tol = GameState.WorldToViewportSize(Mathf.Max(0.3f, p.ColliderRadius) * 1.4f);
            return Mathf.Clamp(tol, 0.015f, 0.08f);
        }

        private static float HumanTolerance(Human h)
        {
            // Das Spiel prueft Abstand <= Radius*Radius (Weltmass), siehe Human.CollectHuman
            float r = R.Get<float>(h, "m_collectRadius", h.collectRadius);
            if (r <= 0f) r = h.collectRadius;
            float range = r * r;
            if (range <= 0f) range = 1f;
            return Mathf.Clamp(GameState.WorldToViewportSize(range) * 0.8f, 0.02f, 0.15f);
        }

        private static Vector3 HumanPosition(Human h)
        {
            return h._Human != null ? h._Human.position : h.transform.position;
        }

        private static List<Target> Candidates(bool forOverview)
        {
            List<Target> list = new List<Target>();
            Stage st = Stage.singleton;
            Player p = GameState.Ship;
            if (st == null || p == null) return list;
            Settings s = Settings.Current;
            float shipTol = ShipTolerance(p);

            IList bonuses = R.Get(st, "_bonus_list") as IList;
            if (bonuses != null)
            {
                foreach (object o in bonuses)
                {
                    Bonus b = o as Bonus;
                    if (b == null) continue;
                    string type = b.Type.ToString();
                    bool minor = Texts.IsMinorBonus(type);
                    if (minor && (forOverview || !s.BeaconStars)) continue;
                    if (!b.gameObject.activeInHierarchy) continue;
                    if (R.Get<bool>(b, "m_bIsCollected", false)) continue;
                    bool visible = false;
                    try { visible = b.IsVisible; } catch { }
                    if (!visible) continue;
                    Vector3 pos = b.Position;
                    if (!GameState.OnScreen(pos)) continue;
                    Target t = new Target();
                    t.Obj = b;
                    t.Kind = minor ? 3 : 0;
                    t.Name = Texts.BonusName(type);
                    if (!GameState.Relative(pos, out t.Dx, out t.Dy)) continue;
                    t.Tol = shipTol;
                    list.Add(t);
                }
            }

            IList humans = R.Get(st, "m_vHumansVisible") as IList;
            if (humans != null)
            {
                foreach (object o in humans)
                {
                    Human h = o as Human;
                    if (h == null || !h.gameObject.activeInHierarchy) continue;
                    if (R.Get<bool>(h, "collected", false)) continue;
                    object status = R.Get(h, "m_eHumanStatus");
                    if (status != null && status.ToString() != "Shown") continue;
                    Vector3 pos = HumanPosition(h);
                    if (!GameState.OnScreen(pos)) continue;
                    Target t = new Target();
                    t.Obj = h;
                    t.Kind = 1;
                    t.Name = L.T("Astronaut", "astronaut");
                    if (!GameState.Relative(pos, out t.Dx, out t.Dy)) continue;
                    t.Tol = HumanTolerance(h);
                    list.Add(t);
                }
            }

            // Leuchtende Flugzeuge: Gegner, denen das Spiel einen Bonus mitgegeben hat (Leuchtmarke)
            if (s.BeaconGlowing || forOverview)
            {
                IList enemies = R.Get(st, "_hostile_list") as IList;
                if (enemies != null)
                {
                    foreach (object o in enemies)
                    {
                        Enemy e = o as Enemy;
                        if (e == null || !e.gameObject.activeInHierarchy) continue;
                        if (!R.Get<bool>(e, "m_bBonusForced", false)) continue;
                        bool dead = false;
                        try { dead = e.IsDestroyed; } catch { }
                        if (dead) continue;
                        Vector3 pos = e.Position;
                        if (!GameState.OnScreen(pos)) continue;
                        Target t = new Target();
                        t.Obj = e;
                        t.Kind = 4;
                        string bonus = Texts.IsMinorBonus(e.bonusType.ToString()) ? string.Empty : ", " + Texts.BonusName(e.bonusType.ToString());
                        t.Name = L.T("leuchtendes Flugzeug", "glowing plane") + bonus;
                        if (!GameState.Relative(pos, out t.Dx, out t.Dy)) continue;
                        t.Tol = Mathf.Max(shipTol, 0.04f);
                        list.Add(t);
                    }
                }
            }

            Boss boss = Status.CurrentBoss;
            if (boss != null && GameState.OnScreen(boss.Position))
            {
                Target t = new Target();
                t.Obj = boss;
                t.Kind = 2;
                t.Name = L.T("Endgegner", "boss");
                if (GameState.Relative(boss.Position, out t.Dx, out t.Dy))
                {
                    t.Tol = 0.06f;
                    list.Add(t);
                }
            }
            return list;
        }

        private static bool Allowed(Target t, int mode)
        {
            Settings s = Settings.Current;
            switch (mode)
            {
                case 1: return t.Kind == 0 || (t.Kind == 3 && s.BeaconStars);
                case 2: return t.Kind == 1;
                case 3: return t.Kind == 2;
                case 4: return t.Kind == 4;
                default:
                    if (t.Kind == 0) return s.BeaconPowerups;
                    if (t.Kind == 3) return s.BeaconStars;
                    if (t.Kind == 1) return s.BeaconHumans;
                    if (t.Kind == 4) return s.BeaconGlowing;
                    return false;
            }
        }

        public static void Update()
        {
            if (_demoStart >= 0f) return;
            if (!GameState.Flying)
            {
                _current = null;
                return;
            }
            Settings s = Settings.Current;
            List<Target> list;
            try { list = Candidates(false); }
            catch (Exception ex)
            {
                Log.WriteOnce("FEHLER in Beacon.Candidates: " + ex);
                return;
            }

            AnnounceAppearances(list);
            UpdateRescue(list);

            if (_navOn)
            {
                UpdateNavigator();
                return;
            }
            if (!s.BeaconEnabled) return;

            int mode = s.BeaconMode;
            Target best = null;
            Target keep = null;
            // Sterne nur, wenn kein Powerup, Astronaut oder leuchtendes Flugzeug zu peilen ist
            bool important = false;
            foreach (Target t in list)
            {
                if (t.Kind != 3 && t.Kind != 2 && Allowed(t, mode)) { important = true; break; }
            }
            foreach (Target t in list)
            {
                if (!Allowed(t, mode)) continue;
                if (important && t.Kind == 3) continue;
                // Sterne direkt am Schiff zieht der Magnet ohnehin heran: nicht hin- und herspringen
                if (t.Kind == 3 && t.Dist < 0.08f) continue;
                if (best == null || t.Dist < best.Dist) best = t;
                if (t.Obj == _current) keep = t;
            }
            // Hysterese: beim alten Ziel bleiben, solange das neue nicht deutlich naeher ist
            if (keep != null && best != null && best != keep && best.Dist > keep.Dist * 0.7f) best = keep;

            // Endgegner nur, wenn sonst nichts zu peilen ist
            if (best == null && mode == 0 && s.BossGuide)
            {
                foreach (Target t in list)
                {
                    if (t.Kind == 2) { best = t; break; }
                }
            }
            if (best == null)
            {
                _current = null;
                return;
            }
            if (best.Obj != _current)
            {
                _current = best.Obj;
                Log.Write("Peilziel: " + best.Name + " dx=" + best.Dx.ToString("0.00") + " dy=" + best.Dy.ToString("0.00") + " Toleranz=" + best.Tol.ToString("0.000"));
                _nextTick = Mathf.Min(_nextTick, Now + 0.05f);
            }
            if (Now < _nextTick) return;

            float dist = best.Dist;
            float interval;
            if (best.Kind == 2) interval = 0.9f + 0.6f * Mathf.Clamp01(dist / 0.8f);
            else if (best.Kind == 4) interval = 0.3f + 0.6f * Mathf.Clamp01(dist / 0.8f);
            else interval = 0.13f + 0.55f * Mathf.Clamp01(dist / 0.8f);
            _nextTick = Now + interval;
            _ticks++;

            float pan = Mathf.Clamp(best.Dx * 2.2f, -1f, 1f);
            float semis = Mathf.Clamp(best.Dy * 36f, -18f, 18f);
            bool reference = s.BeaconReference && (_ticks % 3 == 0);
            Tones.Beacon(best.Kind, pan, semis, best.Aligned, reference);
        }

        private static string DescribeNavTarget(bool visible, float dx, float dy)
        {
            if (visible) return L.T("Astronaut ", "Astronaut ") + Texts.Direction(dx, dy);
            return L.T("Nächster Astronaut kommt von oben, ", "Next astronaut is coming from above, ") + SideWord(dx);
        }

        private static string SideWord(float dx)
        {
            if (Mathf.Abs(dx) < 0.05f) return L.T("mittig", "centre");
            return dx < 0f ? L.T("links", "left") : L.T("rechts", "right");
        }

        // ------------------------------------------------------------------ Autopilot

        /// <summary>Zaehlt jede gestartete Navigation; der Autopilot erkennt daran eine neue Fuehrung.</summary>
        public static int NavSerial;

        /// <summary>Eine Fuehrung des Navigators laeuft.</summary>
        public static bool Navigating { get { return _navOn; } }

        private static Vector2 _apVec;
        private static float _apTime = -10f;

        /// <summary>
        /// Lenkrichtung fuer den Autopiloten wie ein Stick: x rechts, y oben, Laenge hoechstens 1.
        /// Nur waehrend einer Navigation und solange der Navigator frische Werte liefert.
        /// </summary>
        public static bool AutopilotWanted(out Vector2 v)
        {
            v = _apVec;
            return _navOn && _navTarget != null && Now - _apTime < 0.3f;
        }

        /// <summary>
        /// x, y: Abstand Ziel minus Schiff in Bildschirmanteilen (mit Vorhalt). Proportional: weit weg volle
        /// Geschwindigkeit, nah am Ziel langsam, damit das Schiff nicht ueber das Ziel hinausschiesst.
        /// Leuchtende Flugzeuge: nur seitlich ausrichten und darunter bleiben (man schiesst nach oben).
        /// Astronaut noch nicht im Bild: nur seitlich vorausfahren.
        /// </summary>
        private static void SetAutopilot(int kind, float x, float y, bool visible, float tol)
        {
            Vector2 d;
            if (!visible) d = new Vector2(x, 0f);
            else if (kind == 4) d = new Vector2(x, y < 0.15f ? y - 0.25f : 0f);
            else d = new Vector2(x, y);
            if (Mathf.Abs(d.x) < tol * 0.2f) d.x = 0f;
            if (Mathf.Abs(d.y) < tol * 0.2f) d.y = 0f;
            Vector2 v = d / 0.10f;
            if (v.magnitude > 1f) v = v.normalized;
            _apVec = v;
            _apTime = Now;
        }

        /// <summary>
        /// Naechster zu rettender Astronaut: zuerst sichtbare (naechste zuerst), sonst der naechste,
        /// der von oben ins Bild kommt.
        /// </summary>
        private static bool NextHuman(out Human best, out bool bestVisible, out float bestDx, out float bestDy)
        {
            best = null;
            bestVisible = false;
            bestDx = 0f;
            bestDy = 0f;
            Stage st = Stage.singleton;
            if (st == null) return false;
            Human[] all = R.Get(st, "m_tHumans") as Human[];
            if (all == null) return false;
            float bestScore = float.MaxValue;
            foreach (Human h in all)
            {
                if (h == null) continue;
                if (R.Get<bool>(h, "collected", false)) continue;
                object statusObj = R.Get(h, "m_eHumanStatus");
                string status = statusObj == null ? string.Empty : statusObj.ToString();
                if (status == "Collected" || status == "LostInAction") continue;
                float dx, dy;
                if (!GameState.Relative(HumanPosition(h), out dx, out dy)) continue;
                bool visible = status == "Shown" && h.gameObject.activeInHierarchy;
                if (!visible && dy < 0f) continue; // schon unten vorbei
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float score = visible ? dist : 10f + dy;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = h;
                    bestVisible = visible;
                    bestDx = dx;
                    bestDy = dy;
                }
            }
            return best != null;
        }

        // ------------------------------------------------------------------ Navigator (auf Abruf)

        // Reihenfolge der Auswahl: Astronaut, leuchtendes Flugzeug, Powerup
        private static readonly int[] NavKinds = { 1, 4, 0 };

        private static string KindName(int kind)
        {
            switch (kind)
            {
                case 1: return L.T("Astronaut", "Astronaut");
                case 4: return L.T("Leuchtendes Flugzeug", "Glowing plane");
                default: return L.T("Powerup", "Power-up");
            }
        }

        private static Target NearestOfKind(List<Target> list, int kind)
        {
            Target best = null;
            foreach (Target t in list)
            {
                if (t.Kind != kind) continue;
                if (best == null || t.Dist < best.Dist) best = t;
            }
            return best;
        }

        private static int CountOfKind(List<Target> list, int kind)
        {
            int n = 0;
            foreach (Target t in list) if (t.Kind == kind) n++;
            return n;
        }

        private static bool KindAvailable(List<Target> list, int kind)
        {
            if (kind == 1)
            {
                Human h; bool v; float dx, dy;
                return NextHuman(out h, out v, out dx, out dy);
            }
            return NearestOfKind(list, kind) != null;
        }

        /// <summary>Beschreibung einer Auswahl, z. B. "Powerup, 2 in Sicht, das nächste: Laser rechts oben, nah".</summary>
        private static string DescribeChoice(List<Target> list, int kind)
        {
            if (kind == 1)
            {
                Human h; bool visible; float dx, dy;
                if (!NextHuman(out h, out visible, out dx, out dy)) return L.T("Astronaut: keiner mehr in diesem Level", "Astronaut: none left in this stage");
                return DescribeNavTarget(visible, dx, dy);
            }
            Target t = NearestOfKind(list, kind);
            if (t == null)
            {
                return KindName(kind) + L.T(": keins in Sicht", ": none in sight");
            }
            int n = CountOfKind(list, kind);
            string count = n > 1 ? L.F(", {0} in Sicht, das nächste: ", ", {0} in sight, the nearest: ", n) : ": ";
            // Name enthaelt die Zielart schon ("leuchtendes Flugzeug, Feuerkraft"): nicht doppelt sagen
            if (n <= 1 && t.Name.StartsWith(KindName(kind), StringComparison.OrdinalIgnoreCase))
                return t.Name + " " + Texts.Direction(t.Dx, t.Dy);
            return KindName(kind) + count + t.Name + " " + Texts.Direction(t.Dx, t.Dy);
        }

        /// <summary>Rechten Stick kippen oder F8: naechste Zielart waehlen (nur vorhandene).</summary>
        public static void SelectNext(int dir)
        {
            if (!GameState.InStage)
            {
                Speech.Say(L.T("Der Navigator geht nur während eines Levels.", "The navigator only works during a stage."), true);
                return;
            }
            List<Target> list = Candidates(true);
            int start = Array.IndexOf(NavKinds, _selKind);
            if (start < 0) start = 0;
            for (int step = 1; step <= NavKinds.Length; step++)
            {
                int i = ((start + dir * step) % NavKinds.Length + NavKinds.Length) % NavKinds.Length;
                if (KindAvailable(list, NavKinds[i]))
                {
                    _selKind = NavKinds[i];
                    Tones.MenuClick();
                    string hint = _hintGiven ? string.Empty : L.T(". Zum Hinführen bestätigen: linken Stick drücken oder Umschalt F8.", ". To be guided there, confirm: press the left stick or Shift F8.");
                    _hintGiven = true;
                    Speech.Say(DescribeChoice(list, _selKind) + hint, true);
                    return;
                }
            }
            Tones.MenuEdge();
            Speech.Say(L.T("Keine Astronauten, leuchtenden Flugzeuge oder Powerups in Sicht.", "No astronauts, glowing planes or power-ups in sight."), true);
        }

        /// <summary>Rechten Stick druecken oder Umschalt+F8: zum gewaehlten Ziel fuehren, waehrend der Fuehrung abbrechen.</summary>
        public static void CancelNavigation()
        {
            if (!_navOn)
            {
                Speech.Say(L.T("Keine Führung aktiv.", "No guidance active."), true);
                return;
            }
            Tones.MenuEdge();
            EndNavigation(L.T("Navigation abgebrochen.", "Navigation cancelled."));
        }

        /// <summary>Tastatur Umschalt+F8: bestaetigen, waehrend der Fuehrung abbrechen.</summary>
        public static void ConfirmOrCancel()
        {
            if (_navOn && _navKind == _selKind)
            {
                CancelNavigation();
                return;
            }
            Confirm();
        }

        /// <summary>
        /// Stick-Knopf kurz: zum gewaehlten Ziel fuehren. Laeuft die Fuehrung schon zur selben Zielart,
        /// wird nur die aktuelle Richtung angesagt (versehentliches Druecken bricht nichts ab).
        /// </summary>
        public static void Confirm()
        {
            if (_navOn && _navKind == _selKind && _navTarget != null)
            {
                float dx, dy;
                Vector3 pos;
                if (NavTargetPosition(out pos) && GameState.Relative(pos, out dx, out dy))
                {
                    Speech.Say(_navName + " " + Texts.Direction(dx, dy), true);
                }
                return;
            }
            _navOn = false;
            if (!GameState.InStage)
            {
                Speech.Say(L.T("Der Navigator geht nur während eines Levels.", "The navigator only works during a stage."), true);
                return;
            }
            List<Target> list = Candidates(true);
            int kind = _selKind;
            if (!KindAvailable(list, kind))
            {
                kind = -1;
                foreach (int k in NavKinds)
                {
                    if (KindAvailable(list, k)) { kind = k; break; }
                }
                if (kind < 0)
                {
                    Tones.MenuEdge();
                    Speech.Say(L.T("Nichts in Sicht, wohin ich dich führen kann.", "Nothing in sight to guide you to."), true);
                    return;
                }
                _selKind = kind;
            }
            if (kind == 1)
            {
                Human h; bool visible; float dx, dy;
                NextHuman(out h, out visible, out dx, out dy);
                _navTarget = h;
                _navName = L.T("Astronaut", "astronaut");
                string auto = Settings.Current.Autopilot ? L.T(" Autopilot fliegt hin.", " Autopilot is flying there.") : string.Empty;
                if (visible) Speech.Say(L.T("Führe zum ", "Guiding to the ") + DescribeNavTarget(visible, dx, dy) + auto, true);
                else Speech.Say(L.T("Führe zum nächsten Astronauten. Er kommt von oben, ", "Guiding to the next astronaut. It is coming from above, ") + SideWord(dx) + "." + auto, true);
            }
            else
            {
                Target t = NearestOfKind(list, kind);
                _navTarget = t.Obj;
                _navName = t.Name;
                Speech.Say(L.T("Führe zu: ", "Guiding to: ") + t.Name + " " + Texts.Direction(t.Dx, t.Dy) +
                    (Settings.Current.Autopilot ? L.T(". Autopilot fliegt hin.", ". Autopilot is flying there.") : string.Empty), true);
            }
            _navKind = kind;
            _navOn = true;
            NavSerial++;
            _navNextTick = Now + 0.6f;
            _navHaveVp = false;
            _navVel = Vector2.zero;
            _navSince = Now;
            _navOffscreenSince = -1f;
            _apTime = -10f;
            Log.Write("Navigation zu " + _navName + (Settings.Current.Autopilot ? " (Autopilot)" : ""));
        }

        private static bool NavTargetPosition(out Vector3 pos)
        {
            pos = Vector3.zero;
            Component c = _navTarget;
            if (c == null) return false;
            Human h = c as Human;
            if (h != null) { pos = HumanPosition(h); return true; }
            Bonus b = c as Bonus;
            if (b != null) { pos = b.Position; return true; }
            Enemy e = c as Enemy;
            if (e != null) { pos = e.Position; return true; }
            return false;
        }

        private static void EndNavigation(string say)
        {
            _navOn = false;
            _navTarget = null;
            Log.Write("Navigation beendet: " + (string.IsNullOrEmpty(say) ? "Ziel erreicht" : say));
            if (!string.IsNullOrEmpty(say)) Speech.Say(say, false);
        }

        /// <summary>Empfindliche Abbildung nahe der Mitte: kleine Abstaende sind deutlich hoerbar.</summary>
        private static float SensitivePan(float dx)
        {
            return Mathf.Sign(dx) * Mathf.Min(1f, Mathf.Sqrt(Mathf.Abs(dx) / 0.5f));
        }

        private static float SensitiveSemis(float dy)
        {
            return Mathf.Sign(dy) * Mathf.Min(18f, 18f * Mathf.Sqrt(Mathf.Abs(dy) / 0.6f));
        }

        private static void UpdateNavigator()
        {
            Component obj = _navTarget;
            if (obj == null)
            {
                // Unity meldet zerstoerte Objekte als null: eingesammelt, gerettet oder abgeschossen.
                // Die Ansage dazu kommt von der Statusanzeige (eingesammelt, gerettet); hier nur der Abschluss.
                if (_navKind == 4)
                {
                    EndNavigation(L.T("Abgeschossen. Der Bonus fällt jetzt.", "Shot down. The bonus is dropping now."));
                    Tones.HumanSaved();
                }
                else
                {
                    EndNavigation(string.Empty); // "eingesammelt" bzw. "gerettet" sagt schon die Statusanzeige
                }
                return;
            }

            float dx, dy, tol;
            bool visible = true;
            int toneKind = _navKind;
            Vector3 pos;
            if (_navKind == 1)
            {
                Human h = obj as Human;
                object statusObj = R.Get(h, "m_eHumanStatus");
                string status = statusObj == null ? string.Empty : statusObj.ToString();
                if (status == "Collected" || R.Get<bool>(h, "collected", false)) { EndNavigation(string.Empty); return; }
                if (status == "LostInAction") { EndNavigation(L.T("Navigation beendet.", "Navigation ended.")); return; }
                pos = HumanPosition(h);
                if (!GameState.Relative(pos, out dx, out dy)) return;
                visible = status == "Shown" && h.gameObject.activeInHierarchy;
                tol = HumanTolerance(h);
                object stObj = R.Get(h, "m_State");
                string state = stObj == null ? string.Empty : stObj.ToString();
                // Rettung laeuft und Schiff gut mittig: nur die Fortschrittstoene. Driftet es Richtung Rand,
                // fuehrt der Navigator schon vorher wieder, damit die Rettung nicht abreisst.
                if (state == "Collecting" && Mathf.Abs(dx) <= tol * 0.5f && Mathf.Abs(dy) <= tol * 0.5f)
                {
                    SetAutopilot(1, dx, dy, true, tol);
                    return;
                }
            }
            else if (_navKind == 0)
            {
                Bonus b = obj as Bonus;
                if (!b.gameObject.activeInHierarchy || R.Get<bool>(b, "m_bIsCollected", false))
                {
                    EndNavigation(string.Empty);
                    return;
                }
                pos = b.Position;
                if (!GameState.Relative(pos, out dx, out dy)) return;
                Player p = GameState.Ship;
                tol = p == null ? 0.04f : ShipTolerance(p);
            }
            else
            {
                Enemy e = obj as Enemy;
                bool dead = false;
                try { dead = e.IsDestroyed; } catch { }
                if (dead || !e.gameObject.activeInHierarchy)
                {
                    EndNavigation(L.T("Abgeschossen. Der Bonus fällt jetzt.", "Shot down. The bonus is dropping now."));
                    Tones.HumanSaved();
                    return;
                }
                pos = e.Position;
                if (!GameState.Relative(pos, out dx, out dy)) return;
                tol = 0.04f;
            }

            // Ziel aus dem Bild verschwunden (nach unten weggescrollt oder seitlich raus)?
            // Oberhalb des Bildes zaehlt nicht: dort kommen Astronauten gerade erst herein.
            Vector3 vpLost;
            bool gone = GameState.Viewport(pos, out vpLost) && (vpLost.y < -0.05f || vpLost.x < -0.1f || vpLost.x > 1.1f);
            if (visible && gone)
            {
                if (_navOffscreenSince < 0f) _navOffscreenSince = Now;
                else if (Now - _navOffscreenSince > 1.2f)
                {
                    EndNavigation(L.T("Ziel verloren, Navigation beendet.", "Target lost, navigation ended."));
                    return;
                }
            }
            else
            {
                _navOffscreenSince = -1f;
            }

            // Geschwindigkeit des Ziels auf dem Bildschirm messen (jeden Frame, geglaettet)
            Vector3 vp;
            if (GameState.Viewport(pos, out vp))
            {
                Vector2 cur = new Vector2(vp.x, vp.y);
                if (_navHaveVp)
                {
                    float dt = Now - _navLastSample;
                    if (dt > 0.001f && dt < 0.5f)
                    {
                        Vector2 raw = (cur - _navPrevVp) / dt;
                        _navVel = Vector2.Lerp(_navVel, raw, 0.25f);
                    }
                }
                _navPrevVp = cur;
                _navHaveVp = true;
                _navLastSample = Now;
            }
            float lx = dx + _navVel.x * NavLead;
            float ly = dy + _navVel.y * NavLead;
            SetAutopilot(toneKind, lx, ly, visible, tol);

            if (Now < _navNextTick) return;
            if (!visible)
            {
                // Astronaut noch nicht im Bild: langsamer Ton von seiner Seite, schon mal seitlich ausrichten
                _navNextTick = Now + 0.8f;
                Tones.NavigatorAhead(SensitivePan(dx));
                return;
            }
            // Senkrecht: Gleitton nach oben = hochfliegen, nach unten = runterfliegen, gerade = Hoehe stimmt.
            // Bei Gegnern genuegt "irgendwo darueber" (man schiesst nach oben).
            // Richtung aus der vorausberechneten Position, "genau drauf" nur, wenn es jetzt UND gleich passt
            bool alignedX = Mathf.Abs(lx) <= tol;
            bool alignedY = toneKind == 4 ? ly > 0f : Mathf.Abs(ly) <= tol;
            bool onNow = toneKind == 4 ? (Mathf.Abs(dx) <= tol && dy > 0f) : (Mathf.Abs(dx) <= tol && Mathf.Abs(dy) <= tol);
            float vertical = alignedY ? 0f : Mathf.Clamp(ly / 0.4f, -1f, 1f);
            if (!alignedY && Mathf.Abs(vertical) < 0.25f) vertical = Mathf.Sign(vertical) * 0.25f;
            float dist = Mathf.Sqrt(lx * lx + ly * ly);
            _navNextTick = Now + 0.1f + 0.3f * Mathf.Clamp01(dist / 0.6f);
            Tones.NavGuide(toneKind, alignedX ? 0f : SensitivePan(lx), vertical, alignedX && alignedY && onNow);
        }

        private static void AnnounceAppearances(List<Target> list)
        {
            Settings s = Settings.Current;
            foreach (Target t in list)
            {
                if (t.Kind == 3 || t.Kind == 2) continue;
                int id = t.Obj.GetInstanceID();
                if (Announced.Contains(id)) continue;
                Announced.Add(id);
                if (!s.AnnounceAppear) continue;
                float pan = Mathf.Clamp(t.Dx * 2.2f, -1f, 1f);
                float semis = Mathf.Clamp(t.Dy * 36f, -18f, 18f);
                if (t.Kind == 1) Tones.HumanAppears(pan, semis);
                else if (t.Kind == 4) Tones.GlowingAppears(pan, semis);
                else Tones.PowerupAppears(pan, semis);
                // Im Navigator nur Astronauten ansagen, sonst alles
                if (_navOn) continue; // waehrend der Fuehrung keine anderen Ansagen
                if (Now - _lastAppearSpeech > 1.5f)
                {
                    _lastAppearSpeech = Now;
                    Speech.Say(t.Name + " " + Texts.Direction(t.Dx, t.Dy), false);
                }
            }
            if (Announced.Count > 500) Announced.Clear();
        }

        /// <summary>Astronauten-Rettung begleiten: Fortschrittston, Warnung bei zu grossem Abstand.</summary>
        private static void UpdateRescue(List<Target> list)
        {
            if (!Settings.Current.AnnounceHumans && !_navOn) return;
            foreach (Target t in list)
            {
                if (t.Kind != 1) continue;
                Human h = t.Obj as Human;
                if (h == null) continue;
                object st = R.Get(h, "m_State");
                string state = st == null ? string.Empty : st.ToString();
                int id = h.GetInstanceID();
                string prev;
                HumanStates.TryGetValue(id, out prev);
                HumanStates[id] = state;
                if (state == "Collecting")
                {
                    if (prev != "Collecting" && Now - _lastRescueSpeech > 3f)
                    {
                        _lastRescueSpeech = Now;
                        Speech.Say(L.T("Rettung läuft, bleib dran, mit nach unten fliegen", "Rescue in progress, stay on it, drift down with it"), true);
                        _nextProgressTone = Now + 0.3f;
                    }
                    if (Now >= _nextProgressTone)
                    {
                        _nextProgressTone = Now + 0.3f;
                        float timer = R.Get<float>(h, "collectTimer", 0f);
                        float total = R.Get<float>(h, "m_collectTime", h.collectTime);
                        float progress = total > 0f ? 1f - Mathf.Clamp01(timer / total) : 0.5f;
                        Tones.RescueProgress(progress);
                    }
                }
                else if (state == "OutOfRange" && prev == "Collecting")
                {
                    if (Now - _lastOutOfRange > 1.5f)
                    {
                        _lastOutOfRange = Now;
                        Tones.RescueOutOfRange(Mathf.Clamp(t.Dx * 2.2f, -1f, 1f));
                        Speech.Say(L.T("Zu weit weg, Astronaut ", "Too far away, astronaut ") + Texts.Direction(t.Dx, t.Dy), true);
                    }
                }
            }
            if (HumanStates.Count > 200) HumanStates.Clear();
        }

        /// <summary>Umschalt+F5: alles Wichtige auf dem Bildschirm mit Richtung.</summary>
        public static void Overview()
        {
            if (!GameState.InStage)
            {
                Speech.Say(L.T("Kein Level aktiv.", "No stage running."), true);
                return;
            }
            List<Target> list = Candidates(true);
            list.Sort(delegate(Target a, Target b) { return a.Dist.CompareTo(b.Dist); });
            if (list.Count == 0)
            {
                Speech.Say(L.T("Keine Powerups, Astronauten oder Endgegner in Sicht.", "No power-ups, astronauts or boss in sight."), true);
                return;
            }
            StringBuilder sb = new StringBuilder();
            int n = 0;
            foreach (Target t in list)
            {
                if (n >= 6) break;
                if (sb.Length > 0) sb.Append(". ");
                sb.Append(t.Name).Append(' ').Append(Texts.Direction(t.Dx, t.Dy));
                n++;
            }
            Speech.Say(sb.ToString(), true);
        }

        // ------------------------------------------------------------------ Tontest

        public static void StartDemo()
        {
            _demoStart = Now;
            _demoStep = -1;
        }

        private static readonly string[] DemoLabelsEn =
        {
            "Middle tone with a bright extra tone: target dead centre, collect now.",
            "Target to the left.",
            "Target to the right.",
            "Target above, the tone is higher.",
            "Target below, the tone is lower.",
            "Target far away, slow tone.",
            "Target very close, fast tone.",
            "Astronaut, soft double tone.",
            "Boss, low square tone.",
            "Glowing plane, bright bell. With the extra tone: right below it, shoot now.",
            "Power-up collected.",
            "Astronaut rescued.",
            "Energy critical.",
            "Ship hit.",
            "Navigator: a tone gliding up means fly higher, gliding down means fly lower.",
            "Navigator: a straight tone means the height is right, a bright double tone means right on target.",
            "End of the tone test."
        };

        private static string[] DemoLabels { get { return L.En ? DemoLabelsEn : DemoLabelsDe; } }

        private static readonly string[] DemoLabelsDe =
        {
            "Mittelton mit hellem Zusatzton: Ziel genau mittig, jetzt einsammeln.",
            "Ziel links.",
            "Ziel rechts.",
            "Ziel oberhalb, der Ton ist höher.",
            "Ziel unterhalb, der Ton ist tiefer.",
            "Ziel weit weg, langsamer Ton.",
            "Ziel ganz nah, schneller Ton.",
            "Astronaut, doppelter weicher Ton.",
            "Endgegner, tiefer Rechteckton.",
            "Leuchtendes Flugzeug, heller Glockenton. Mit Zusatzton: genau darunter, jetzt schießen.",
            "Powerup eingesammelt.",
            "Astronaut gerettet.",
            "Energie kritisch.",
            "Treffer am Schiff.",
            "Navigator: Gleitton nach oben heißt höher fliegen, nach unten heißt tiefer fliegen.",
            "Navigator: gerader Ton heißt Höhe stimmt, heller Doppelton heißt genau drauf.",
            "Ende des Tontests."
        };

        public static bool DemoRunning { get { return _demoStart >= 0f; } }

        /// <summary>Auch bei offenem Mod-Menue aufrufen.</summary>
        public static void UpdateDemo()
        {
            if (_demoStart < 0f) return;
            float t = Now - _demoStart;
            int step = (int)(t / 3.8f);
            if (step >= DemoLabels.Length)
            {
                _demoStart = -1f;
                return;
            }
            if (step != _demoStep)
            {
                _demoStep = step;
                Speech.Say(DemoLabels[step], true);
                PlayDemoTones(step);
            }
        }

        private static void PlayDemoTones(int step)
        {
            // Die Toene des Schritts kommen mit Verzoegerung nach der Ansage (Verzoegerung im Sprachserver).
            float start = 1900f;
            switch (step)
            {
                case 0: Repeat(0, 0f, 0f, true, start, 3, 350f); break;
                case 1: Repeat(0, -1f, 0f, false, start, 3, 350f); break;
                case 2: Repeat(0, 1f, 0f, false, start, 3, 350f); break;
                case 3: Repeat(0, 0f, 10f, false, start, 3, 350f); break;
                case 4: Repeat(0, 0f, -10f, false, start, 3, 350f); break;
                case 5: Repeat(0, 0.6f, 6f, false, start, 2, 650f); break;
                case 6: Repeat(0, 0.1f, 1f, false, start, 6, 150f); break;
                case 7: Repeat(1, 0f, 0f, false, start, 3, 350f); break;
                case 8: Repeat(2, 0f, 0f, false, start, 2, 700f); break;
                case 9: Repeat(4, 0.3f, 4f, false, start, 2, 600f); Repeat(4, 0f, 4f, true, start + 1300f, 2, 600f); break;
                case 10: Speech.Tone(784f, 70f, 0f, 0.7f, Tones.Sine, 784f, start); Speech.Tone(1175f, 110f, 0f, 0.7f, Tones.Sine, 1175f, start + 70f); break;
                case 11: Speech.Tone(523f, 160f, 0f, 0.7f, Tones.Sine, 1046f, start); Speech.Tone(1568f, 160f, 0f, 0.6f, Tones.Sine, 1568f, start + 150f); break;
                case 12: Speech.Tone(110f, 140f, 0f, 1f, Tones.Sine, 110f, start); Speech.Tone(110f, 140f, 0f, 1f, Tones.Sine, 110f, start + 230f); break;
                case 13: Speech.Tone(180f, 150f, 0f, 0.8f, Tones.Square, 120f, start); break;
                case 14:
                    Speech.Tone(Tones.Center, 120f, -0.5f, 0.8f, Tones.Sine, Tones.Center * 1.6f, start);
                    Speech.Tone(Tones.Center, 120f, -0.5f, 0.8f, Tones.Sine, Tones.Center * 1.6f, start + 400f);
                    Speech.Tone(Tones.Center, 120f, 0.5f, 0.8f, Tones.Sine, Tones.Center / 1.6f, start + 1000f);
                    Speech.Tone(Tones.Center, 120f, 0.5f, 0.8f, Tones.Sine, Tones.Center / 1.6f, start + 1400f);
                    break;
                case 15:
                    Speech.Tone(Tones.Center, 120f, 0f, 0.8f, Tones.Sine, Tones.Center, start);
                    Speech.Tone(Tones.Center, 120f, 0f, 0.8f, Tones.Sine, Tones.Center, start + 400f);
                    Speech.Tone(Tones.Center * 2f, 70f, 0f, 0.6f, Tones.Sine, Tones.Center * 2f, start + 1000f);
                    Speech.Tone(Tones.Center * 3f, 70f, 0f, 0.45f, Tones.Sine, Tones.Center * 3f, start + 1080f);
                    break;
            }
        }

        private static void Repeat(int kind, float pan, float semis, bool aligned, float startMs, int count, float gapMs)
        {
            float f = Tones.Semi(Tones.Center, semis);
            for (int i = 0; i < count; i++)
            {
                float d = startMs + i * gapMs;
                switch (kind)
                {
                    case 1:
                        Speech.Tone(f, 45f, pan, 0.75f, Tones.Sine, f, d);
                        Speech.Tone(f, 45f, pan, 0.75f, Tones.Sine, f, d + 75f);
                        break;
                    case 2:
                        Speech.Tone(f * 0.5f, 90f, pan, 0.45f, Tones.Square, f * 0.5f, d);
                        break;
                    case 4:
                        Speech.Tone(f * 2f, 260f, pan, 0.8f, Tones.Bell, f * 2f, d);
                        break;
                    default:
                        Speech.Tone(f, 60f, pan, 0.75f, Tones.Triangle, f, d);
                        break;
                }
                if (aligned) Speech.Tone(f * 2f, 40f, pan, 0.45f, Tones.Sine, f * 2f, d + 20f);
            }
        }
    }
}
