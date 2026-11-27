using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Liest Menues vor: verfolgt den Dialog mit Fokus (DialogManager) und dessen gewaehlten Eintrag,
    /// beschreibt Hangar-Verbesserungen, Powerup-Kauf, Levels und allgemeine Knoepfe.
    /// </summary>
    internal static class MenuReader
    {
        public static bool PauseMenuOpen;

        private static TDialog _lastDialog;
        private static Component _lastFocus;
        private static string _lastDesc;
        private static List<string> _lastTexts = new List<string>();
        private static float _dialogSince;
        private static bool _dialogNamePending;
        private static bool _dialogAutoRead;
        private static float _lastInput;
        private static float _changeSince = -1f;
        private static string _changeDesc;
        private static Component _eventFocus;
        private static float _eventFocusTime;
        private static float _lastAnnounceTime;
        private static Component _lastAnnounced;
        private static float _focusTime;
        private static float _nextPoll;

        private static float Now { get { return Time.realtimeSinceStartup; } }

        public static void NoteUserInput()
        {
            _lastInput = Now;
        }

        public static DialogManager Manager
        {
            get
            {
                try
                {
                    if (!TSingleton<DialogManager>.IsSingletonCreated) return null;
                    DialogManager dm = TSingleton<DialogManager>.singleton;
                    return dm == null ? null : dm;
                }
                catch { return null; }
            }
        }

        private static TDialog _scanDialog;
        private static float _nextScan;

        public static TDialog FocusDialog()
        {
            DialogManager dm = Manager;
            TDialog d = dm == null ? null : R.Get(dm, "m_coFocusDialog") as TDialog;
            if (d != null && d.gameObject.activeInHierarchy) return d;
            // Ersatz: sichtbaren Dialog mit gewaehltem Eintrag selbst suchen
            if (Now >= _nextScan)
            {
                _nextScan = Now + 0.4f;
                _scanDialog = ScanDialogs();
            }
            if (_scanDialog != null && _scanDialog.gameObject.activeInHierarchy) return _scanDialog;
            return null;
        }

        private static TDialog ScanDialogs()
        {
            foreach (TDialog t in UnityEngine.Object.FindObjectsOfType<TDialog>())
            {
                if (t == null || Texts.IsSilentDialog(t.GetType().Name)) continue;
                bool visible = false;
                try { visible = t.Visible; } catch { }
                if (!visible) continue;
                string pos;
                if (FocusComponent(t, out pos) != null) return t;
            }
            return null;
        }

        /// <summary>Gewaehlter Eintrag eines Dialogs; Knopfleisten (TButtonsMover) werden aufgeloest.</summary>
        public static Component FocusComponent(TDialog d, out string position)
        {
            position = null;
            if (d == null) return null;
            TDialogComponent c = R.Get(d, "m_COSelectedDialogComponent") as TDialogComponent;
            if (c == null || !c.gameObject.activeInHierarchy)
            {
                c = null;
                TDialogComponent[] comps = d._Components;
                if (comps != null)
                {
                    foreach (TDialogComponent dc in comps)
                    {
                        if (dc != null && dc.gameObject.activeInHierarchy && dc.IsSelected)
                        {
                            c = dc;
                            break;
                        }
                    }
                }
            }
            if (c == null) return null;
            TButtonsMover mover = c as TButtonsMover;
            if (mover != null) return FromMover(mover, out position);
            return c;
        }

        private static Component FromMover(TButtonsMover mover, out string position)
        {
            position = null;
            TButtonsMover.ButtonData bd = null;
            try { bd = mover.SelectedButton; } catch { }
            if (bd == null) return mover;
            try
            {
                IList list = R.Get(mover, "m_vButtons") as IList;
                int idx = R.Get<int>(mover, "m_nSelectedButtonIndex", -1);
                if (list != null && idx >= 0 && list.Count > 1)
                {
                    position = Texts.Of(idx + 1, list.Count);
                }
            }
            catch { }
            if (bd._Component != null) return bd._Component;
            if (bd._Root != null) return bd._Root;
            return mover;
        }

        // ------------------------------------------------------------------ Texte sammeln

        public static bool IsVisible(Component c)
        {
            if (c == null || !c.gameObject.activeInHierarchy) return false;
            Renderer r = c.GetComponent<Renderer>();
            if (r != null)
            {
                if (!r.enabled) return false;
                Material m = r.sharedMaterial;
                if (m != null && m.HasProperty("_Color") && m.color.a < 0.05f) return false;
            }
            TextMesh tm = c as TextMesh;
            if (tm != null && tm.color.a < 0.05f) return false;
            return true;
        }

        public static string TextOf(TextMesh tm)
        {
            if (tm == null || !IsVisible(tm)) return string.Empty;
            return Speech.Normalize(Speech.Clean(tm.text));
        }

        /// <summary>Alle sichtbaren Texte unter einem Objekt, in Reihenfolge der Hierarchie, ohne Doppelte.</summary>
        public static List<string> CollectTexts(Transform root)
        {
            List<string> result = new List<string>();
            if (root == null) return result;
            foreach (TextMesh tm in root.GetComponentsInChildren<TextMesh>(false))
            {
                string t = TextOf(tm);
                if (t.Length > 0 && !result.Contains(t)) result.Add(t);
            }
            foreach (CustomTextMesh ctm in root.GetComponentsInChildren<CustomTextMesh>(false))
            {
                if (!IsVisible(ctm)) continue;
                string t = Speech.Normalize(Speech.Clean(ctm.text));
                if (t.Length > 0 && !result.Contains(t)) result.Add(t);
            }
            return result;
        }

        private sealed class Placed
        {
            public float X;
            public float Y;
            public string Text;
        }

        /// <summary>Alle Texte eines Dialogs, von oben nach unten und links nach rechts.</summary>
        public static List<string> CollectTextsSorted(Transform root)
        {
            List<Placed> placed = new List<Placed>();
            if (root == null) return new List<string>();
            Camera cam = null;
            DialogManager dm = Manager;
            if (dm != null) cam = dm._Camera;
            foreach (TextMesh tm in root.GetComponentsInChildren<TextMesh>(false))
            {
                string t = TextOf(tm);
                if (t.Length == 0) continue;
                Placed p = new Placed();
                p.Text = t;
                if (cam != null)
                {
                    Vector3 v = cam.WorldToViewportPoint(tm.transform.position);
                    p.X = v.x;
                    p.Y = v.y;
                }
                placed.Add(p);
            }
            placed.Sort(delegate(Placed a, Placed b)
            {
                float rowA = Mathf.Round(a.Y * 30f);
                float rowB = Mathf.Round(b.Y * 30f);
                if (rowA != rowB) return rowB.CompareTo(rowA);
                return a.X.CompareTo(b.X);
            });
            List<string> result = new List<string>();
            foreach (Placed p in placed)
            {
                if (!result.Contains(p.Text)) result.Add(p.Text);
            }
            return result;
        }

        public static string Join(List<string> parts)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string s in parts)
            {
                if (s == null || s.Length == 0) continue;
                string p = s;
                // "A" + "- SCHIESSEN" wird zu "A: Schiessen"
                bool dashed = p.StartsWith("- ") || p.StartsWith("\u2013 ") || p.StartsWith("\u2014 ");
                if (dashed) p = p.Substring(2).Trim();
                if (p.Length == 0) continue;
                if (sb.Length > 0) sb.Append(dashed ? ": " : ". ");
                sb.Append(p);
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ Beschreibungen

        public static string Describe(Component c)
        {
            if (c == null) return string.Empty;
            try
            {
                BtnBuyUpgrade up = c as BtnBuyUpgrade;
                if (up != null) return DescribeUpgrade(up);
                ButtonConsoleBuyPowerup pw = c as ButtonConsoleBuyPowerup;
                if (pw != null) return DescribePowerup(pw);
                BtnSelectStageNormal st = c as BtnSelectStageNormal;
                if (st != null) return DescribeStage(st);
                BtnSelectDifficulty df = c as BtnSelectDifficulty;
                if (df != null) return DescribeDifficulty(df);
            }
            catch (Exception ex)
            {
                Log.WriteOnce("FEHLER in Describe " + c.GetType().Name + ": " + ex.Message);
            }
            List<string> texts = CollectTexts(c.transform);
            string desc = Join(texts);
            if (desc.Length == 0)
            {
                desc = NameFromObject(c.gameObject.name);
                Log.WriteOnce("Kein Text für " + c.GetType().Name + " '" + c.gameObject.name + "'");
            }
            TDialogComponent dc = c as TDialogComponent;
            if (dc != null)
            {
                bool enabled = true;
                try { enabled = dc.Enabled; } catch { }
                if (!enabled) desc += L.T(", nicht verfügbar", ", not available");
            }
            return desc;
        }

        private static string NameFromObject(string n)
        {
            if (string.IsNullOrEmpty(n)) return L.T("unbenannt", "unnamed");
            n = n.Replace("(Clone)", "");
            string[] prefixes = { "ButtonConsole", "BtnSelectOption", "BtnSelect", "Btn", "Button" };
            foreach (string p in prefixes)
            {
                if (n.StartsWith(p) && n.Length > p.Length) { n = n.Substring(p.Length); break; }
            }
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < n.Length; i++)
            {
                char ch = n[i];
                if (ch == '_') { sb.Append(' '); continue; }
                if (i > 0 && char.IsUpper(ch) && !char.IsUpper(n[i - 1])) sb.Append(' ');
                sb.Append(ch);
            }
            return sb.ToString().Trim();
        }

        public static string StarsText(int n)
        {
            return n == 1 ? L.T("1 Stern", "1 star") : Texts.Num(n) + L.T(" Sterne", " stars");
        }

        private static string DescribeUpgrade(BtnBuyUpgrade b)
        {
            string name = TextOf(b._Name);
            if (name.Length == 0) name = b._UpgradeType.ToString();
            int lvl = b.UpgradeLevel;
            int max = b.MaxUpgradeLevel;
            string state = b.State.ToString();
            StringBuilder sb = new StringBuilder(name);
            switch (state)
            {
                case "EQUIP_CAN":
                    sb.Append(L.T(", noch nicht gekauft. Kaufen für ", ", not bought yet. Buy for ")).Append(StarsText(b.UpgradePrice));
                    break;
                case "EQUIP_CAN_NOT":
                    sb.Append(L.T(", noch nicht gekauft. Kostet ", ", not bought yet. Costs ")).Append(StarsText(b.UpgradePrice)).Append(L.T(", zu wenig Sterne", ", not enough stars"));
                    break;
                case "UPGRADE_CAN":
                    sb.Append(L.F(", Stufe {0} von {1}. Verbessern für ", ", level {0} of {1}. Upgrade for ", lvl, max)).Append(StarsText(b.UpgradePrice));
                    break;
                case "UPGRADE_CAN_NOT":
                    sb.Append(L.F(", Stufe {0} von {1}. Verbessern kostet ", ", level {0} of {1}. Upgrade costs ", lvl, max)).Append(StarsText(b.UpgradePrice)).Append(L.T(", zu wenig Sterne", ", not enough stars"));
                    break;
                case "SPEEDUP_CAN":
                    sb.Append(L.T(", wird verbessert", ", upgrading")).Append(TimeLeft(b)).Append(L.T(". Sofort fertigstellen für ", ". Finish now for ")).Append(StarsText(b.SpeedUpPrice));
                    break;
                case "SPEEDUP_CAN_NOT":
                    sb.Append(L.T(", wird verbessert", ", upgrading")).Append(TimeLeft(b)).Append(L.T(". Sofort fertigstellen kostet ", ". Finishing now costs ")).Append(StarsText(b.SpeedUpPrice)).Append(L.T(", zu wenig Sterne", ", not enough stars"));
                    break;
                case "MAX":
                    sb.Append(L.F(", voll ausgebaut, Stufe {0} von {1}", ", fully upgraded, level {0} of {1}", lvl, max));
                    break;
                case "TUTORIAL_FIRST_UPGRADE":
                    sb.Append(L.T(", erste Verbesserung, Preis ", ", first upgrade, price ")).Append(StarsText(b.UpgradePrice));
                    break;
                default:
                    sb.Append(L.F(", Stufe {0} von {1}", ", level {0} of {1}", lvl, max));
                    break;
            }
            return sb.ToString();
        }

        private static string TimeLeft(BtnBuyUpgrade b)
        {
            try
            {
                if (!TSingleton<UpgradeManager>.IsSingletonCreated) return string.Empty;
                string t = TSingleton<UpgradeManager>.singleton.GetTextProductionTimeLeft(b._UpgradeType);
                string words = TimeWords(t);
                return words.Length > 0 ? L.T(", noch ", ", ") + words + L.T(string.Empty, " left") : string.Empty;
            }
            catch { return string.Empty; }
        }

        /// <summary>"01:23:45" wird zu "1 Stunde 23 Minuten 45 Sekunden".</summary>
        public static string TimeWords(string t)
        {
            if (string.IsNullOrEmpty(t)) return string.Empty;
            t = Speech.Clean(t);
            string[] p = t.Split(':');
            int h = 0, m = 0, s = 0;
            bool ok;
            if (p.Length == 3)
                ok = int.TryParse(p[0], out h) & int.TryParse(p[1], out m) & int.TryParse(p[2], out s);
            else if (p.Length == 2)
                ok = int.TryParse(p[0], out m) & int.TryParse(p[1], out s);
            else
                return t;
            if (!ok) return t;
            StringBuilder sb = new StringBuilder();
            if (h > 0) sb.Append(h).Append(h == 1 ? L.T(" Stunde ", " hour ") : L.T(" Stunden ", " hours "));
            if (m > 0) sb.Append(m).Append(m == 1 ? L.T(" Minute ", " minute ") : L.T(" Minuten ", " minutes "));
            if (s > 0 && h == 0 && m == 0) sb.Append(s).Append(s == 1 ? L.T(" Sekunde", " second") : L.T(" Sekunden", " seconds"));
            if (sb.Length == 0) return L.T("weniger als 1 Minute", "less than 1 minute");
            return sb.ToString().Trim();
        }

        private static string DescribePowerup(ButtonConsoleBuyPowerup b)
        {
            string name = TextOf(b._Name);
            if (name.Length == 0) name = NameFromObject(b.gameObject.name);
            StringBuilder sb = new StringBuilder(name);
            string state = b.State.ToString();
            int cur = b.CurrentNumPowerUps;
            int max = b.MaxNumPowerUps;
            switch (state)
            {
                case "EQUIP_CANT":
                    sb.Append(L.T(", nicht verfügbar. Zuerst im Hangar kaufen", ", not available. Buy it in the hangar first"));
                    break;
                case "ACTIVE_CAN":
                    sb.Append(L.F(", {0} von {1} an Bord. Eins mehr für ", ", {0} of {1} on board. One more for ", cur, max)).Append(StarsText(b.PowerupBuyPrice));
                    break;
                case "ACTIVE_CANT":
                    sb.Append(L.F(", {0} von {1} an Bord. Eins mehr kostet ", ", {0} of {1} on board. One more costs ", cur, max)).Append(StarsText(b.PowerupBuyPrice)).Append(L.T(", zu wenig Sterne", ", not enough stars"));
                    break;
                case "MAX":
                    sb.Append(L.F(", voll, {0} von {1} an Bord", ", full, {0} of {1} on board", cur, max));
                    break;
                default:
                    sb.Append(", ").Append(Texts.Of(cur, max));
                    break;
            }
            return sb.ToString();
        }

        private static int DifficultyIndex(string objectName)
        {
            string n = objectName.ToLowerInvariant();
            if (n.Contains("nightmare")) return 3;
            if (n.Contains("insane")) return 2;
            if (n.Contains("hard")) return 1;
            if (n.Contains("normal")) return 0;
            return -1;
        }

        /// <summary>Schwierigkeitsgrad mit den vier Missionen des Levels und ihrem Stand.</summary>
        private static string DescribeDifficulty(BtnSelectDifficulty b)
        {
            string name = TextOf(b._Name);
            if (name.Length == 0) name = NameFromObject(b.gameObject.name);
            StringBuilder sb = new StringBuilder(name);
            int idx = DifficultyIndex(b.gameObject.name);
            DialogConsoleSelectDifficulty dlg = FocusDialog() as DialogConsoleSelectDifficulty;
            if (dlg == null || idx < 0) return sb.ToString();
            try
            {
                DialogDifficultyPanel panel = dlg._DifficultyPanel;
                if (panel != null && panel._Missions != null && idx < panel._Missions.Length && panel._Missions[idx] != null)
                {
                    DialogDifficultyPanel.MissionSettings[] ms = panel._Missions[idx]._Missions;
                    DialogConsoleSelectDifficulty.MissionsData state = (dlg.m_tMissions != null && idx < dlg.m_tMissions.Length) ? dlg.m_tMissions[idx] : null;
                    if (ms != null && ms.Length > 0)
                    {
                        int done = state != null ? state.NumCompleted : 0;
                        sb.Append(L.F(". Missionen: {0} von {1} erfüllt", ". Missions: {0} of {1} accomplished", done, ms.Length));
                        for (int i = 0; i < ms.Length; i++)
                        {
                            if (ms[i] == null || ms[i]._MissionDescription == null) continue;
                            string text = Speech.Normalize(Speech.Clean(ms[i]._MissionDescription.text));
                            if (text.Length == 0) continue;
                            bool ok = false;
                            try { ok = state != null && state.IsCompleted(i); } catch { }
                            sb.Append(". ").Append(i + 1).Append(": ").Append(text).Append(ok ? L.T(", erfüllt", ", done") : L.T(", offen", ", open"));
                        }
                    }
                }
                int buttons = 0;
                foreach (BtnSelectDifficulty other in dlg.GetComponentsInChildren<BtnSelectDifficulty>(false)) buttons++;
                if (buttons <= 1 && idx == 0)
                {
                    sb.Append(L.T(". Schwerere Stufen werden für dieses Level frei, wenn alle Missionen auf Normal erfüllt sind",
                                  ". Harder levels unlock for this stage once all missions on Normal are accomplished"));
                }
            }
            catch (Exception ex)
            {
                Log.WriteOnce("Schwierigkeit lesen: " + ex.Message);
            }
            return sb.ToString();
        }

        private static readonly System.Text.RegularExpressions.Regex LeadingZeros =
            new System.Text.RegularExpressions.Regex(@"\b0+(\d)");

        /// <summary>
        /// Level-Knopf: "Stufe 1, Rekord 35450, geschafft, 1 Medaille". Beim Oeffnen der Levelauswahl sind die
        /// Texte des Knopfs manchmal noch leer; dann kommt die Nummer aus dem Objektnamen (BtnStage1).
        /// </summary>
        private static string DescribeStage(BtnSelectStageNormal b)
        {
            string name = string.Empty, score = string.Empty;
            try { if (b._Name != null) name = Speech.Clean(TextOf(b._Name)); } catch { }
            try { if (b._HiScore != null) score = Speech.Clean(TextOf(b._HiScore)).Replace(" ", string.Empty); } catch { }
            name = LeadingZeros.Replace(name, "$1");
            if (name.Length == 0)
            {
                string digits = System.Text.RegularExpressions.Regex.Match(b.gameObject.name, @"\d+").Value;
                int nr;
                if (!int.TryParse(digits, out nr)) { try { nr = b.StageNr + 1; } catch { nr = 0; } }
                name = L.T("Stufe ", "Stage ") + nr;
            }
            StringBuilder sb = new StringBuilder(name);
            long points;
            if (long.TryParse(score.TrimStart('0'), out points) && points > 0) sb.Append(L.T(", Rekord ", ", record ")).Append(points);
            object data = R.Get(b, "m_pStageData");
            StageData sd = data as StageData;
            if (sd != null)
            {
                bool unlocked = true;
                try { unlocked = sd.Unlocked; } catch { }
                if (!unlocked)
                {
                    sb.Append(L.T(", gesperrt", ", locked"));
                    string req = R.Call(b, "GetRequirementsText") as string;
                    req = Speech.Clean(req);
                    if (req.Length > 0) sb.Append(". ").Append(req);
                }
                else
                {
                    bool done = false;
                    try { done = sd.Completed; } catch { }
                    if (done) sb.Append(L.T(", geschafft", ", completed"));
                }
            }
            try
            {
                int medals = MissionsManager.GetStageMedals(b.StageNr, GameSettings.EStageType.NORMAL);
                if (medals > 0) sb.Append(", ").Append(medals).Append(medals == 1 ? L.T(" Medaille", " medal") : L.T(" Medaillen", " medals"));
            }
            catch { }
            if (sb.Length == 0) sb.Append(L.T("Level ", "Stage ")).Append(b.StageNr + 1);
            return sb.ToString();
        }

        // ------------------------------------------------------------------ Ablauf

        /// <summary>Von Spiel-Ereignissen (Knopf gewaehlt) aufgerufen.</summary>
        public static void OnSelected(Component c)
        {
            if (c == null) return;
            _eventFocus = c;
            _eventFocusTime = Now;
        }

        private static readonly System.Text.RegularExpressions.Regex OnlyNumbers =
            new System.Text.RegularExpressions.Regex(@"^[\d\s.,:/-]+$");

        private static string DialogDisplayName(TDialog d)
        {
            if (d == null) return null;
            string typeName = d.GetType().Name;
            string n = Texts.DialogName(typeName);
            if (n == null) Log.WriteOnce("Dialog ohne deutschen Namen: " + typeName + " (" + d.gameObject.name + ")");
            if (typeName == "DialogConsoleUpgradeShop")
            {
                DialogConsoleUpgradeShop shop = d as DialogConsoleUpgradeShop;
                string stars = shop == null ? string.Empty : TextOf(shop._TextCurrentStars);
                if (stars.Length > 0) n = (n ?? "Hangar") + L.F(". Du hast {0} Sterne", ". You have {0} stars", stars);
            }
            return n;
        }

        public static void Update()
        {
            TDialog d = FocusDialog();
            string typeName = d == null ? string.Empty : d.GetType().Name;
            PauseMenuOpen = typeName == "DialogConsolePauseMenu";

            if (d != _lastDialog)
            {
                _lastDialog = d;
                _dialogSince = Now;
                _dialogNamePending = d != null && !Texts.IsSilentDialog(typeName);
                _dialogAutoRead = false;
                _lastFocus = null;
                _lastDesc = null;
                _lastTexts = new List<string>();
                if (d != null) Log.Write("Dialog im Fokus: " + typeName);
            }

            if (!Settings.Current.ReadMenus) return;
            if (d == null || Texts.IsSilentDialog(typeName)) return;
            // kurz warten, bis der Dialog seine Texte gesetzt hat
            if (Now - _dialogSince < 0.15f) return;
            if (Now < _nextPoll) return;
            _nextPoll = Now + 0.05f;

            string position;
            Component focus = FocusComponent(d, out position);
            if (_eventFocus != null && Now - _eventFocusTime < 0.5f && _eventFocus.gameObject.activeInHierarchy)
            {
                if (focus == null || focus is TButtonsMover || focus is TStagesMover || focus == _eventFocus.transform) focus = _eventFocus;
            }
            if (focus is Transform)
            {
                TDialogComponent inner = ((Transform)focus).GetComponent<TDialogComponent>();
                if (inner != null) focus = inner;
            }

            if (focus != null)
            {
                string desc = Describe(focus);
                // Direkt nach dem Oeffnen liefert die Levelauswahl kurz nur Zahlen ("02. 01"): warten, bis ein echter Eintrag gewaehlt ist
                if (focus != _lastFocus && OnlyNumbers.IsMatch(desc) && Now - _dialogSince < 2f) return;
                if (focus != _lastFocus)
                {
                    StringBuilder sb = new StringBuilder();
                    if (_dialogNamePending)
                    {
                        string dn = DialogDisplayName(d);
                        if (!string.IsNullOrEmpty(dn)) sb.Append(dn).Append(". ");
                        _dialogNamePending = false;
                    }
                    sb.Append(desc);
                    if (Settings.Current.ReadPositions && position != null) sb.Append(". ").Append(position);
                    _lastFocus = focus;
                    _lastDesc = desc;
                    _lastTexts = CollectTexts(focus.transform);
                    _changeSince = -1f;
                    _changeDesc = null;
                    _focusTime = Now;
                    if (desc.Length > 0 && !(focus == _lastAnnounced && Now - _lastAnnounceTime < 0.3f))
                    {
                        Speech.Say(sb.ToString(), true);
                        _lastAnnounced = focus;
                        _lastAnnounceTime = Now;
                    }
                    Log.Verbose("Fokus: " + focus.GetType().Name + " '" + focus.gameObject.name + "'");
                }
                else if (desc != _lastDesc)
                {
                    // Wert hat sich geaendert (z. B. Lautstaerke, Kauf). Erst ansagen, wenn er kurz stabil ist,
                    // und nur, wenn der Spieler gerade etwas gedrueckt hat (sonst laufen Zaehler und Timer endlos).
                    if (_changeDesc != desc)
                    {
                        _changeDesc = desc;
                        _changeSince = Now;
                    }
                    else if (_changeSince > 0f && Now - _changeSince > 0.2f)
                    {
                        if (Now - _lastInput < 1.5f && _lastInput > _focusTime)
                        {
                            List<string> texts = CollectTexts(focus.transform);
                            List<string> changed = new List<string>();
                            foreach (string t in texts)
                            {
                                if (!_lastTexts.Contains(t)) changed.Add(t);
                            }
                            bool special = focus is BtnBuyUpgrade || focus is ButtonConsoleBuyPowerup;
                            string say = (special || changed.Count == 0) ? desc : Join(changed);
                            Speech.Say(say, false);
                            _lastTexts = texts;
                        }
                        _lastDesc = desc;
                        _changeSince = -1f;
                        _changeDesc = null;
                    }
                }
            }
            else if (!_dialogAutoRead && Now - _dialogSince > 0.6f && typeName != "DialogConsoleStageSummary")
            {
                // Die Levelauswertung wird erst vorgelesen, wenn ihre Zaehl-Animation fertig ist (Status.OnSummaryDone).
                // Dialog ohne waehlbaren Eintrag (Meldung, Auswertung): einmal komplett vorlesen
                _dialogAutoRead = true;
                string all = Join(CollectTextsSorted(d.transform));
                StringBuilder sb = new StringBuilder();
                if (_dialogNamePending)
                {
                    string dn = DialogDisplayName(d);
                    if (!string.IsNullOrEmpty(dn)) sb.Append(dn).Append(". ");
                    _dialogNamePending = false;
                }
                sb.Append(Limit(all, 700));
                if (sb.Length > 0) Speech.Say(sb.ToString(), true);
            }
        }

        private static string Limit(string s, int max)
        {
            if (s.Length <= max) return s;
            return s.Substring(0, max) + L.T(" ... mehr mit F2", " ... more with F2");
        }

        /// <summary>F3: gewaehlten Eintrag wiederholen.</summary>
        public static void Repeat()
        {
            TDialog d = FocusDialog();
            if (d == null)
            {
                Speech.Say(L.T("Kein Menü offen.", "No menu open."), true);
                return;
            }
            string position;
            Component focus = FocusComponent(d, out position);
            if (focus is Transform)
            {
                TDialogComponent inner = ((Transform)focus).GetComponent<TDialogComponent>();
                if (inner != null) focus = inner;
            }
            string name = DialogDisplayName(d);
            StringBuilder sb = new StringBuilder();
            if (!string.IsNullOrEmpty(name)) sb.Append(name).Append(". ");
            if (focus != null)
            {
                sb.Append(Describe(focus));
                if (position != null) sb.Append(". ").Append(position);
            }
            else
            {
                sb.Append(L.T("Kein Eintrag gewählt.", "Nothing selected."));
            }
            Speech.Say(sb.ToString(), true);
        }

        /// <summary>F2: alle Texte des Dialogs im Fokus vorlesen.</summary>
        public static void ReadScreen()
        {
            TDialog d = FocusDialog();
            if (d == null || Texts.IsSilentDialog(d.GetType().Name))
            {
                if (GameState.InStage)
                {
                    Status.Speak();
                    return;
                }
                Speech.Say(L.T("Kein Menü offen.", "No menu open."), true);
                return;
            }
            string name = DialogDisplayName(d);
            string all = Join(CollectTextsSorted(d.transform));
            Speech.Say((string.IsNullOrEmpty(name) ? string.Empty : name + ". ") + (all.Length > 0 ? all : L.T("Keine Texte gefunden.", "No text found.")), true);
        }

        /// <summary>Strg+F12: Dialog, Fokus und alle Texte mit Pfad ins Protokoll schreiben.</summary>
        public static void Dump()
        {
            Log.Write("=== Bildschirm-Protokoll ===");
            DialogManager dm = Manager;
            if (dm != null)
            {
                IList opened = R.Get(dm, "m_vOpenedDialogs") as IList;
                if (opened != null)
                {
                    foreach (object o in opened)
                    {
                        TDialog od = o as TDialog;
                        if (od != null) Log.Write("Offener Dialog: " + od.GetType().Name + " '" + od.gameObject.name + "' aktiv=" + od.gameObject.activeInHierarchy);
                    }
                }
            }
            TDialog d = FocusDialog();
            Log.Write("Fokus-Dialog: " + (d == null ? "keiner" : d.GetType().Name));
            if (d != null)
            {
                string position;
                Component f = FocusComponent(d, out position);
                Log.Write("Fokus-Eintrag: " + (f == null ? "keiner" : f.GetType().Name + " " + Path(f.transform)) + " Position " + position);
                foreach (TextMesh tm in d.GetComponentsInChildren<TextMesh>(true))
                {
                    Log.Write("  Text [" + (IsVisible(tm) ? "sichtbar" : "versteckt") + "] " + Path(tm.transform) + " = " + Speech.Clean(tm.text));
                }
                foreach (TDialogComponent c in d.GetComponentsInChildren<TDialogComponent>(true))
                {
                    bool sel = false;
                    try { sel = c.IsSelected; } catch { }
                    Log.Write("  Komponente " + c.GetType().Name + " " + Path(c.transform) + " aktiv=" + c.gameObject.activeInHierarchy + " gewählt=" + sel);
                }
            }
            Status.Dump();
            Speech.Say(L.T("Bildschirm ins Protokoll geschrieben.", "Screen written to the log."), true);
        }

        public static string Path(Transform t)
        {
            if (t == null) return string.Empty;
            StringBuilder sb = new StringBuilder(t.name);
            Transform p = t.parent;
            int guard = 0;
            while (p != null && guard < 12)
            {
                sb.Insert(0, p.name + "/");
                p = p.parent;
                guard++;
            }
            return sb.ToString();
        }
    }
}
