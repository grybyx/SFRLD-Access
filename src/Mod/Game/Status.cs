using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Energie (Schadens- und Warntoene), eingesammelte Boni, Astronauten, Endgegner, Missionen,
    /// Hangar-Kaeufe und die Statusabfrage F5. Haengt sich an die statischen Ereignisse des Spiels.
    /// </summary>
    internal static class Status
    {
        private static float _lastShield = -1f;
        private static float _nextCritical;
        private static bool _criticalSpoken;
        private static float _lastDamageTone;
        private static bool _wasDestroyed;
        private static float _nextHookCheck;
        private static Boss _boss;
        private static int _bossQuarter;
        private static float _bossSayAt = -1f;   // Viertel-Ansage erst, wenn der Wert 0,6 s stabil ist
        private static int _rescued;
        private static int _lost;
        private static float _lastCollectSpeech;
        private static float _lastBought = -10f;
        private static float _gameOverTime = -10f;

        private static float Now { get { return Time.realtimeSinceStartup; } }

        public static Boss CurrentBoss
        {
            get
            {
                if (_boss == null) return null;
                try
                {
                    if (_boss.IsDestroyed || !_boss.gameObject.activeInHierarchy) return null;
                }
                catch { return null; }
                return _boss;
            }
        }

        // ------------------------------------------------------------------ Ereignisse anhaengen

        private static readonly Action<Bonus> HBonusCollected = OnBonusCollected;
        private static readonly Action<Human> HHumanCollected = OnHumanCollected;
        private static readonly Action<Human> HHumanLost = OnHumanLost;
        private static readonly Action<Boss> HBossEntered = OnBossEntered;
        private static readonly Action<Boss> HBossKilled = OnBossKilled;
        private static readonly Action<TMission> HMissionDone = OnMissionCompleted;
        private static readonly Action<TMission> HMissionFailed = OnMissionFailed;
        private static readonly Action HStartGame = OnStartGame;
        private static readonly Action HGameOver = OnGameOver;
        private static readonly Action HStageCompleted = OnStageCompleted;
        private static readonly Action<BtnBuyUpgrade> HUpBought = OnUpgradeBought;
        private static readonly Action<BtnBuyUpgrade> HUpNoStars = OnUpgradeNoStars;
        private static readonly Action<BtnBuyUpgrade> HUpMax = OnUpgradeMax;
        private static readonly Action<BtnBuyUpgrade> HUpCompleted = OnUpgradeCompleted;
        private static readonly Action<BtnBuyUpgrade> HUpSpeedUp = OnUpgradeSpeedUp;
        private static readonly Action<BtnBuyUpgrade> HUpSelected = OnUpgradeSelected;
        private static readonly Action<int, ButtonConsoleBuyPowerup> HPwBought = OnPowerupBought;
        private static readonly Action<ButtonConsoleBuyPowerup> HPwCant = OnPowerupCant;
        private static readonly Action<ButtonConsoleBuyPowerup> HPwSelected = OnPowerupSelected;
        private static readonly Action<BtnSelectStageNormal> HStageSelected = OnStageButtonSelected;
        private static readonly Action<BtnSelectHomeBase> HHomeSelected = OnHomeBaseSelected;
        private static readonly Action HSummaryDone = OnSummaryDone;

        public static void HookEvents()
        {
            if (Now < _nextHookCheck) return;
            _nextHookCheck = Now + 3f;
            R.HookStatic(typeof(Bonus), "EventCollected", HBonusCollected);
            R.HookStatic(typeof(Human), "EventCollected", HHumanCollected);
            R.HookStatic(typeof(Human), "EventLostInAction", HHumanLost);
            R.HookStatic(typeof(Boss), "EventBossEnteredStage", HBossEntered);
            R.HookStatic(typeof(Boss), "EventBossKilled", HBossKilled);
            R.HookStatic(typeof(TMission), "EventMissionCompleted", HMissionDone);
            R.HookStatic(typeof(TMission), "EventMissionFailed", HMissionFailed);
            R.HookStatic(typeof(Stage), "EventStartGame", HStartGame);
            R.HookStatic(typeof(Stage), "EventGameOver", HGameOver);
            R.HookStatic(typeof(Stage), "EventStageCompleted", HStageCompleted);
            R.HookStatic(typeof(BtnBuyUpgrade), "EventBoughtUpgrade", HUpBought);
            R.HookStatic(typeof(BtnBuyUpgrade), "EventTriedToBuyUpgradeButNoStars", HUpNoStars);
            R.HookStatic(typeof(BtnBuyUpgrade), "EventTriedToSpeedUpUpgradeButNoStars", HUpNoStars);
            R.HookStatic(typeof(BtnBuyUpgrade), "EventTriedToBuyUpgradeButMaxValue", HUpMax);
            R.HookStatic(typeof(BtnBuyUpgrade), "EventUpgradeCompleted", HUpCompleted);
            R.HookStatic(typeof(BtnBuyUpgrade), "EventSpeedUpUpgrade", HUpSpeedUp);
            R.HookStatic(typeof(BtnBuyUpgrade), "EventButtonSelected", HUpSelected);
            R.HookStatic(typeof(ButtonConsoleBuyPowerup), "EventBoughtPowerup", HPwBought);
            R.HookStatic(typeof(ButtonConsoleBuyPowerup), "EventTriedToBuyButCant", HPwCant);
            R.HookStatic(typeof(ButtonConsoleBuyPowerup), "EventButtonSelected", HPwSelected);
            R.HookStatic(typeof(BtnSelectStageNormal), "EventButtonSelected", HStageSelected);
            R.HookStatic(typeof(BtnSelectHomeBase), "EventButtonSelected", HHomeSelected);
            R.HookStatic(typeof(DialogConsoleStageSummary), "EventAnimationCompleted", HSummaryDone);
        }

        // ------------------------------------------------------------------ Handler (alle abgesichert)

        private static void Safe(string where, Action a)
        {
            try { a(); }
            catch (Exception ex) { Log.Error(where, ex); }
        }

        private static void OnBonusCollected(Bonus b)
        {
            Safe("BonusCollected", delegate
            {
                if (b == null) return;
                string type = b.Type.ToString();
                if (Texts.IsMinorBonus(type))
                {
                    Log.Verbose("Eingesammelt: " + type);
                    return;
                }
                Log.Write("Eingesammelt: " + type);
                if (!Settings.Current.AnnounceCollected) return;
                float dx, dy;
                float pan = 0f;
                if (GameState.Relative(b.Position, out dx, out dy)) pan = Mathf.Clamp(dx * 2f, -1f, 1f);
                Tones.Collected(pan);
                Speech.Say(Texts.BonusName(type), true);
                _lastCollectSpeech = Now;
            });
        }

        private static void OnHumanCollected(Human h)
        {
            Safe("HumanCollected", delegate
            {
                _rescued++;
                Log.Write("Astronaut gerettet");
                if (!Settings.Current.AnnounceHumans) return;
                Tones.HumanSaved();
                int total = HumansTotal();
                string text = L.T("Astronaut gerettet", "Astronaut rescued");
                if (total > 0) text += ", " + Texts.Of(_rescued, total);
                Speech.Say(text, true);
            });
        }

        private static void OnHumanLost(Human h)
        {
            Safe("HumanLost", delegate
            {
                _lost++;
                Log.Write("Astronaut verloren");
                if (!Settings.Current.AnnounceHumans) return;
                Tones.HumanLost();
                Speech.Say(L.T("Astronaut verloren", "Astronaut lost"), false);
            });
        }

        private static void OnBossEntered(Boss b)
        {
            Safe("BossEntered", delegate
            {
                _boss = b;
                _bossQuarter = 4;
                Log.Write("Endgegner: " + (b == null ? "?" : b.gameObject.name + " Haupt=" + b.IsMainBoss));
                if (!Settings.Current.BossAnnounce) return;
                Tones.BossAppears();
                Speech.Say(L.T("Endgegner erscheint", "Boss approaching"), true);
            });
        }

        private static void OnBossKilled(Boss b)
        {
            Safe("BossKilled", delegate
            {
                if (b == _boss) _boss = null;
                Log.Write("Endgegner besiegt");
                if (!Settings.Current.BossAnnounce) return;
                Tones.BossKilled();
                Speech.Say(L.T("Endgegner besiegt", "Boss defeated"), true);
            });
        }

        private static void OnMissionCompleted(TMission m)
        {
            Safe("MissionCompleted", delegate
            {
                string d = m == null ? string.Empty : Speech.Normalize(Speech.Clean(m.Description));
                Log.Write("Mission erfüllt: " + d);
                if (!Settings.Current.MissionAnnounce) return;
                Tones.MissionDone();
                Speech.Say(L.T("Mission erfüllt", "Mission accomplished") + (d.Length > 0 ? ": " + d : string.Empty), false);
            });
        }

        private static void OnMissionFailed(TMission m)
        {
            Safe("MissionFailed", delegate
            {
                string d = m == null ? string.Empty : Speech.Normalize(Speech.Clean(m.Description));
                Log.Write("Mission verfehlt: " + d);
                if (!Settings.Current.MissionAnnounce) return;
                if (Now - _gameOverTime < 3f) return; // nach "Spiel vorbei" nicht jede Mission einzeln
                Tones.MissionFailed();
                Speech.Say(L.T("Mission verfehlt", "Mission failed") + (d.Length > 0 ? ": " + d : string.Empty), false);
            });
        }

        private static void OnStartGame()
        {
            Safe("StartGame", delegate
            {
                _rescued = 0;
                _lost = 0;
                _boss = null;
                _lastShield = -1f;
                _criticalSpoken = false;
                _wasDestroyed = false;
                Beacon.Reset();
                Popups.Reset();
                int total = HumansTotal();
                Log.Write("Level gestartet, Astronauten: " + total);
                string text = L.T("Los geht es.", "Here we go.");
                if (total > 0) text += L.F(" Astronauten in diesem Level: {0}.", " Astronauts in this stage: {0}.", total);
                string assist = Assist.ActiveText();
                if (assist.Length > 0) text += L.T(" Erleichterung an, ", " Assist on, ") + assist + ".";
                Speech.Say(text, false);
            });
        }

        private static void OnGameOver()
        {
            Safe("GameOver", delegate
            {
                _gameOverTime = Now;
                Log.Write("Spiel vorbei");
                Speech.Say(L.T("Spiel vorbei.", "Game over."), false);
            });
        }

        private static void OnStageCompleted()
        {
            Safe("StageCompleted", delegate
            {
                _gameOverTime = Now;
                Log.Write("Level geschafft");
                Speech.Say(L.T("Level geschafft.", "Stage completed."), false);
            });
        }

        private static string ShopStars()
        {
            DialogManager dm = MenuReader.Manager;
            if (dm == null) return string.Empty;
            DialogConsoleUpgradeShop shop = dm.GetDialog("DialogConsoleUpgradeShop") as DialogConsoleUpgradeShop;
            if (shop == null) return string.Empty;
            return MenuReader.TextOf(shop._TextCurrentStars);
        }

        private static void OnUpgradeBought(BtnBuyUpgrade b)
        {
            Safe("UpgradeBought", delegate
            {
                _lastBought = Now;
                string name = b == null ? string.Empty : MenuReader.TextOf(b._Name);
                Tones.Collected(0f);
                Speech.Say(L.T("Gekauft", "Bought") + (name.Length > 0 ? ": " + name : string.Empty), true);
                Scheduler.After(1.2f, delegate
                {
                    string stars = ShopStars();
                    if (stars.Length > 0) Speech.Queue(L.F("Noch {0} Sterne.", "{0} stars left.", stars));
                });
            });
        }

        private static void OnUpgradeNoStars(BtnBuyUpgrade b)
        {
            Safe("UpgradeNoStars", delegate
            {
                Tones.MenuEdge();
                string stars = ShopStars();
                Speech.Say(L.T("Nicht genug Sterne", "Not enough stars") + (stars.Length > 0 ? L.F(", du hast {0}", ", you have {0}", stars) : string.Empty), true);
            });
        }

        private static void OnUpgradeMax(BtnBuyUpgrade b)
        {
            Safe("UpgradeMax", delegate { Speech.Say(L.T("Schon voll ausgebaut.", "Already fully upgraded."), true); });
        }

        private static void OnUpgradeCompleted(BtnBuyUpgrade b)
        {
            Safe("UpgradeCompleted", delegate
            {
                if (Now - _lastBought < 1.5f) return; // kleine Stufen sind sofort fertig, "Gekauft" reicht
                string name = b == null ? string.Empty : MenuReader.TextOf(b._Name);
                Speech.Queue(L.T("Verbesserung fertig", "Upgrade finished") + (name.Length > 0 ? ": " + name : string.Empty));
            });
        }

        private static void OnUpgradeSpeedUp(BtnBuyUpgrade b)
        {
            Safe("UpgradeSpeedUp", delegate
            {
                if (Now - _lastBought < 1.5f) return;
                string name = b == null ? string.Empty : MenuReader.TextOf(b._Name);
                Speech.Say(L.T("Sofort fertiggestellt", "Finished instantly") + (name.Length > 0 ? ": " + name : string.Empty), true);
            });
        }

        private static void OnUpgradeSelected(BtnBuyUpgrade b) { MenuReader.OnSelected(b); }
        private static void OnPowerupSelected(ButtonConsoleBuyPowerup b) { MenuReader.OnSelected(b); }
        private static void OnStageButtonSelected(BtnSelectStageNormal b) { MenuReader.OnSelected(b); }
        private static void OnHomeBaseSelected(BtnSelectHomeBase b) { MenuReader.OnSelected(b); }

        private static void OnPowerupBought(int n, ButtonConsoleBuyPowerup b)
        {
            Safe("PowerupBought", delegate
            {
                _lastBought = Now;
                string name = b == null ? string.Empty : MenuReader.TextOf(b._Name);
                Tones.Collected(0f);
                Speech.Say(L.T("Gekauft", "Bought") + (name.Length > 0 ? ": " + name : string.Empty) + (b != null ? L.F(", jetzt {0} an Bord", ", now {0} on board", b.CurrentNumPowerUps) : string.Empty), true);
            });
        }

        private static void OnPowerupCant(ButtonConsoleBuyPowerup b)
        {
            Safe("PowerupCant", delegate
            {
                Tones.MenuEdge();
                Speech.Say(L.T("Kauf nicht möglich, zu wenig Sterne oder schon voll.", "Cannot buy, not enough stars or already full."), true);
            });
        }

        private static void OnSummaryDone()
        {
            Safe("SummaryDone", delegate { MenuReader.ReadScreen(); });
        }

        // ------------------------------------------------------------------ Abfrage jeden Frame

        public static void Update()
        {
            HookEvents();
            if (!GameState.InStage)
            {
                _lastShield = -1f;
                return;
            }
            Player p = GameState.Ship;
            if (p == null) return;

            bool destroyed = false;
            try { destroyed = p.FlyingState.ToString() == "DESTROYED"; } catch { }
            if (destroyed && !_wasDestroyed)
            {
                Tones.ShipDestroyed();
                Speech.Say(L.T("Schiff zerstört.", "Ship destroyed."), true);
                Log.Write("Schiff zerstört");
            }
            _wasDestroyed = destroyed;

            if (!GameState.Flying)
            {
                return;
            }

            float s01;
            try { s01 = p.Shield01(); }
            catch { return; }
            if (float.IsNaN(s01)) return;

            if (_lastShield >= 0f)
            {
                if (s01 < _lastShield - 0.002f && Settings.Current.DamageTone && Now - _lastDamageTone > 0.15f)
                {
                    Tones.Damage(0f);
                    _lastDamageTone = Now;
                }
                else if (s01 > _lastShield + 0.04f)
                {
                    Tones.Heal();
                }
            }
            _lastShield = s01;

            float threshold = Settings.Current.EnergyThreshold / 100f;
            if (Settings.Current.EnergyWarning && s01 > 0f && s01 < threshold)
            {
                if (!_criticalSpoken)
                {
                    _criticalSpoken = true;
                    Speech.Say(L.T("Energie kritisch, ", "Energy critical, ") + Texts.Percent(s01), true);
                    _nextCritical = Now + 1.5f;
                }
                if (Now >= _nextCritical)
                {
                    Tones.Critical();
                    _nextCritical = Now + 2.5f;
                }
            }
            else if (s01 >= threshold + 0.05f)
            {
                _criticalSpoken = false;
            }

            UpdateBoss();
        }

        private static void UpdateBoss()
        {
            Boss b = CurrentBoss;
            if (b == null || !Settings.Current.BossAnnounce) { _bossSayAt = -1f; return; }
            float max = 0f, hp = 0f;
            try { max = b.MaxHealth; hp = b.Health; } catch { return; }
            if (max <= 0f) return;
            if (hp <= 0f) { _bossSayAt = -1f; return; }
            int quarter = Mathf.Clamp(Mathf.CeilToInt(hp / max * 4f), 0, 4);
            float now = Time.realtimeSinceStartup;
            if (quarter < _bossQuarter && quarter > 0)
            {
                // Faellt die Energie schnell ueber mehrere Viertel (Megabombe), nur den letzten Stand sagen
                _bossQuarter = quarter;
                _bossSayAt = now + 0.6f;
            }
            if (_bossSayAt > 0f && now >= _bossSayAt)
            {
                _bossSayAt = -1f;
                int q = _bossQuarter;
                string t = q == 3 ? L.T("drei Viertel", "three quarters") : (q == 2 ? L.T("die Hälfte", "half") : L.T("ein Viertel", "one quarter"));
                Speech.Say(L.T("Endgegner noch ", "Boss at ") + t, false);
            }
        }

        public static int HumansTotal()
        {
            Stage st = Stage.singleton;
            if (st == null) return 0;
            if (st._Stats_HumansTotal > 0) return st._Stats_HumansTotal;
            Human[] all = R.Get(st, "m_tHumans") as Human[];
            return all == null ? 0 : all.Length;
        }

        /// <summary>F5: Status ansagen.</summary>
        public static void Speak()
        {
            StringBuilder sb = new StringBuilder();
            Stage st = Stage.singleton;
            Player p = GameState.Ship;
            if (st == null || !GameState.InStage)
            {
                Speech.Say(L.T("Kein Level aktiv. Im Menü liest F2 den Bildschirm und F3 die Auswahl.", "No stage running. In menus, F2 reads the screen and F3 the selection."), true);
                return;
            }
            if (p != null)
            {
                try { sb.Append(L.T("Energie ", "Energy ")).Append(Texts.Percent(p.Shield01())).Append(". "); } catch { }
            }
            sb.Append(MenuReader.StarsText(st._Stats_StarsCollected)).Append(L.T(" gesammelt. ", " collected. "));
            int total = HumansTotal();
            if (total > 0) sb.Append(L.F("Astronauten {0} von {1} gerettet. ", "Astronauts rescued: {0} of {1}. ", _rescued, total));
            if (_lost > 0) sb.Append(L.F("{0} verloren. ", "{0} lost. ", _lost));
            try { sb.Append(L.T("Punkte ", "Points ")).Append(Texts.Num(st.Points)).Append(". "); } catch { }
            Boss b = CurrentBoss;
            if (b != null)
            {
                try
                {
                    float max = b.MaxHealth;
                    if (max > 0f) sb.Append(L.T("Endgegner ", "Boss ")).Append(Texts.Percent(b.Health / max)).Append(". ");
                }
                catch { }
            }
            string assist = Assist.ActiveText();
            if (assist.Length > 0) sb.Append(L.T("Erleichterung: ", "Assist: ")).Append(assist).Append(". ");
            Speech.Say(sb.ToString(), true);
        }

        public static void Dump()
        {
            Stage st = Stage.singleton;
            if (st == null) return;
            Log.Write("Stage-Zustand: " + GameState.StageState + ", fliegt: " + GameState.Flying);
            IList bonuses = R.Get(st, "_bonus_list") as IList;
            if (bonuses != null)
            {
                foreach (object o in bonuses)
                {
                    Bonus b = o as Bonus;
                    if (b == null) continue;
                    float dx, dy;
                    GameState.Relative(b.Position, out dx, out dy);
                    Log.Write("  Bonus " + b.Type + " sichtbar=" + b.IsVisible + " dx=" + dx.ToString("0.00") + " dy=" + dy.ToString("0.00"));
                }
            }
            IList humans = R.Get(st, "m_vHumansVisible") as IList;
            if (humans != null)
            {
                foreach (object o in humans)
                {
                    Human h = o as Human;
                    if (h == null) continue;
                    float dx, dy;
                    Vector3 pos = h._Human != null ? h._Human.position : h.transform.position;
                    GameState.Relative(pos, out dx, out dy);
                    Log.Write("  Astronaut Status=" + R.Get(h, "m_eHumanStatus") + " Zustand=" + R.Get(h, "m_State") +
                              " Timer=" + R.Get(h, "collectTimer") + "/" + R.Get(h, "m_collectTime") + " Radius=" + R.Get(h, "m_collectRadius") +
                              " dx=" + dx.ToString("0.00") + " dy=" + dy.ToString("0.00"));
                }
            }
        }
    }
}
