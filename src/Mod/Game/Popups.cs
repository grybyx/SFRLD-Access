using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Einblendungen ausserhalb der Menueauswahl: Meldungsfenster, Lade-Tipps, Tutorial-Hinweise,
    /// Text-Popups und die Funksprueche (Sprechblasen) von Funkerin und Endgegnern.
    /// Alles per Abfrage, ohne Eingriff in den Spielcode.
    /// </summary>
    internal static class Popups
    {
        private sealed class Watch
        {
            public string Last = string.Empty;
            public string Pending = string.Empty;
            public float PendingSince;
        }

        private static readonly Dictionary<int, Watch> Watches = new Dictionary<int, Watch>();
        private static float _nextScan;
        private static object _radioAvatar;
        private static object _radioChars;
        private static string _lastSpoken = string.Empty;
        private static float _lastSpokenTime;

        private static float Now { get { return Time.realtimeSinceStartup; } }

        public static void Update()
        {
            if (Settings.Current.ReadRadio) UpdateRadio();
            if (!Settings.Current.ReadPopups) return;
            if (Now < _nextScan) return;
            _nextScan = Now + 0.25f;
            try
            {
                foreach (DlgMessagePopup p in UnityEngine.Object.FindObjectsOfType<DlgMessagePopup>())
                {
                    string text = PopupText(p);
                    Consider(p, text, p is DlgMessagePopupTypist ? 0f : 0.3f, string.Empty);
                }
                foreach (TextPopUp p in UnityEngine.Object.FindObjectsOfType<TextPopUp>())
                {
                    Consider(p, MenuReader.TextOf(p._Text), 0.3f, string.Empty);
                }
                foreach (LevelLoadingHintsManager h in UnityEngine.Object.FindObjectsOfType<LevelLoadingHintsManager>())
                {
                    string text = string.Empty;
                    bool visible = false;
                    try { visible = h.Visible; } catch { }
                    if (visible) text = MenuReader.TextOf(h._HintTexts);
                    Consider(h, text, 0.3f, L.T("Tipp: ", "Tip: "));
                }
                foreach (GamePanelTutorialGamepad t in UnityEngine.Object.FindObjectsOfType<GamePanelTutorialGamepad>())
                {
                    Consider(t, MenuReader.Join(MenuReader.CollectTexts(t.transform)), 0.4f, L.T("Hinweis: ", "Hint: "));
                }
                foreach (GamePanelTutorialPowerup t in UnityEngine.Object.FindObjectsOfType<GamePanelTutorialPowerup>())
                {
                    Consider(t, MenuReader.Join(MenuReader.CollectTexts(t.transform)), 0.4f, L.T("Hinweis: ", "Hint: "));
                }
            }
            catch (Exception ex)
            {
                Log.Error("Popups.Update", ex);
                _nextScan = Now + 5f;
            }
        }

        private static string PopupText(DlgMessagePopup p)
        {
            bool visible = false;
            try { visible = p.Visible; } catch { }
            if (!visible) return string.Empty;
            DlgMessagePopupTypist typist = p as DlgMessagePopupTypist;
            if (typist != null)
            {
                string[] msg = R.Get(typist, "m_tMessageToShow") as string[];
                if (msg != null && msg.Length > 0)
                {
                    List<string> parts = new List<string>();
                    foreach (string m in msg)
                    {
                        string c = Speech.Normalize(Speech.Clean(m));
                        if (c.Length > 0) parts.Add(c);
                    }
                    return MenuReader.Join(parts);
                }
            }
            List<string> texts = new List<string>();
            if (p._TextMeshes != null)
            {
                foreach (TextMesh tm in p._TextMeshes)
                {
                    string t = MenuReader.TextOf(tm);
                    if (t.Length > 0 && !texts.Contains(t)) texts.Add(t);
                }
            }
            return MenuReader.Join(texts);
        }

        /// <summary>Text eines Objekts ansagen, sobald er neu ist und kurz stabil bleibt.</summary>
        private static void Consider(Component c, string text, float stableFor, string prefix)
        {
            if (c == null) return;
            int id = c.GetInstanceID();
            Watch w;
            if (!Watches.TryGetValue(id, out w))
            {
                w = new Watch();
                Watches[id] = w;
            }
            if (text == null) text = string.Empty;
            if (text.Length == 0)
            {
                w.Last = string.Empty;
                w.Pending = string.Empty;
                return;
            }
            if (text == w.Last) return;
            if (text != w.Pending)
            {
                w.Pending = text;
                w.PendingSince = Now;
                if (stableFor > 0f) return;
            }
            if (Now - w.PendingSince < stableFor) return;
            w.Last = text;
            Announce(prefix + text, false);
        }

        private static void Announce(string text, bool interrupt)
        {
            if (text == _lastSpoken && Now - _lastSpokenTime < 3f) return;
            _lastSpoken = text;
            _lastSpokenTime = Now;
            Speech.Say(text, interrupt);
        }

        private static void UpdateRadio()
        {
            RadioAvatarManager ram = RadioAvatarManager.singleton;
            if (ram == null) return;
            object avatar = R.Get(ram, "m_CurrentAvatar");
            object chars = R.Get(ram, "m_TextChars");
            if (avatar == null || chars == null) return;
            if (avatar == _radioAvatar && chars == _radioChars) return;
            _radioAvatar = avatar;
            _radioChars = chars;
            char[] arr = chars as char[];
            if (arr == null || arr.Length == 0) return;
            string text = Speech.Normalize(Speech.Clean(new string(arr)));
            if (text.Length == 0 || text.StartsWith("<MISSING")) return;
            string who = L.T("Funk", "Radio");
            RadioAvatarData data = avatar as RadioAvatarData;
            if (data != null && data._Person.ToString() == "BOSS") who = L.T("Endgegner", "Boss");
            Announce(who + ": " + text, false);
        }

        public static void Reset()
        {
            Watches.Clear();
        }
    }
}
