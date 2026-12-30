using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace SkyForceAccess
{
    /// <summary>
    /// Alle Schalter und Werte des Mods. Gespeichert als einfache Textdatei
    /// SkyForceAccess.cfg (Name=Wert) im Mod-Ordner.
    /// </summary>
    internal sealed class Settings
    {
        public static Settings Current;
        private static string _path;

        // Allgemein
        public bool FirstStartDone = false;
        public bool ShowMenuEveryStart = false;
        public bool VerboseLog = false;
        public int MenuVersion = 0;         // zuletzt gesehener Stand des Mod-Menues (neue Eintraege -> Menue einmal zeigen)

        // Sprache
        public int Rate = 2;
        public int Volume = 100;
        public int VoiceIndex = -1;         // deutsche Stimme, -1 automatisch
        public int VoiceEnglish = -1;       // englische Stimme, -1 automatisch
        public int ModLanguage = 0;         // 0 wie das Spiel, 1 Deutsch, 2 Englisch
        public bool DuckOnSpeech = true;
        public int DuckLevel = 60;
        public bool DuckOnTones = false;
        public bool CtrlStopsSpeech = true;

        // Menues und Texte
        public bool ReadMenus = true;
        public bool ReadPositions = true;
        public bool ReadPopups = true;
        public bool ReadRadio = true;

        // Peiltoene
        public bool BeaconEnabled = true;
        public int BeaconMode = 0;          // 0 automatisch, 1 nur Powerups, 2 nur Astronauten, 3 nur Endgegner
        public bool BeaconPowerups = true;
        public bool BeaconHumans = true;
        public bool BeaconStars = false;
        public bool BeaconGlowing = true;
        public bool BossGuide = true;
        public bool BeaconReference = false;
        public int ToneVolume = 70;
        public bool MenuSamples = true;     // Toene im Mod-Menue nach der Ansage vorspielen
        public bool EdgeNoise = true;       // Rauschen, wenn das Schiff am Bildschirmrand anstoesst

        // Lautstaerke je Tongruppe in Prozent (0 bis 200), zusaetzlich zur Gesamtlautstaerke ToneVolume
        public int VolBeacon = 100;         // Dauer-Peiltoene
        public int VolNavigator = 100;      // Fuehrungstoene des Navigators
        public int VolEvents = 100;         // Ereignistoene: erscheint, eingesammelt, Rettung, Endgegner, Missionen
        public int VolWarnings = 100;       // Schaden, kritische Energie, abgefangene Treffer, Schiff zerstoert
        public int VolEdge = 100;           // Rand-Rauschen
        public int VolKill = 100;           // Abschuss-Ton
        public int VolMenu = 100;           // Klicks im Mod-Menue

        // Ansagen im Spiel
        public bool AnnounceAppear = true;
        public bool AnnounceCollected = true;
        public bool AnnounceHumans = true;
        public bool EnergyWarning = true;
        public int EnergyThreshold = 30;
        public bool DamageTone = true;
        public bool BossAnnounce = true;
        public bool MissionAnnounce = true;
        public bool KillTone = false;       // kurzer fallender Dreiton bei jedem Abschuss

        // Erleichterungen (standardmaessig aus, jede fuer sich schaltbar)
        public bool Invulnerable = false;   // Treffer kosten keine Energie
        public bool HalfDamage = false;     // Treffer kosten halb so viel Energie
        public bool NeverDie = false;       // Energie faellt nie unter 1 Prozent
        public bool ProtectionCountsHits = true; // abgefangene Treffer zaehlen fuer Missionen wie ohne Schutz
        public int AssistsVersion = 0;      // 1 = alte Auswahl DamageProtection in Einzelschalter uebernommen
        public int DamageProtection = 0;    // nur noch zum Uebernehmen alter Einstellungen (0 aus, 1 halb, 2 unverwundbar)
        public bool Autopilot = true;       // Navigator steuert das Schiff zum Ziel; eigene Stick-Bewegung beendet ihn
        public int GameSpeed = 100;         // Spielgeschwindigkeit in Prozent, 50 bis 100

        // Controller (0 aus, 1 linken Stick druecken, 2 rechten Stick druecken)
        public int PadBeaconButton = 0;
        public int PadStatusButton = 0;
        public int PadNavigatorButton = 1;  // Bestaetigen: 0 aus, 1 linken Stick druecken, 2 rechten Stick druecken
        public int PadNavSelect = 5;        // Ziel waehlen: 0 aus, 1 LB/RB, 2 LT/RT, 3 rechten Stick kippen, 4 View, 5 nur RB
        public int PadStopSpeech = 0;       // Sprache stoppen: 0 aus, 1 linken Stick druecken, 2 rechten Stick druecken
        public int ControlsVersion = 0;
        public int PadMenuButton = 2;       // Mod-Menue: 0 aus, 1 linken Stick halten, 2 rechten Stick halten

        // Steuerungsansage beim ersten Spielbeginn: 0 aus, 1 nur beim ersten Mal, 2 bei jedem Spielstart
        public int ControlsAnnounce = 1;
        public int ControlsShown = 0;       // Fassung der zuletzt gezeigten Steuerungsansage

        // Spieleinstellungen, die dem Spieler helfen (Dauerfeuer)
        public bool AdjustGameSettings = true;
        public bool AutofireSet = false;    // der Mod hat das Dauerfeuer eingeschaltet
        public int OrigAutofirePad = -1;    // Originalwerte vor dem Einschalten, -1 unbekannt
        public int OrigAutofire = -1;

        // Szenenbeschreibung auf Abruf (KI auf dem PC); Modell und Lizenz stehen im gemeinsamen Ordner aller Mods
        public bool SceneEnabled = false;
        public bool SceneAutoUpdate = true;
        public int ScenePad = 1;            // 0 aus, 1 beide Sticks + LB + RB, 2 beide Sticks + LT + RT
        public int SceneKey = 0;            // 0 Umschalt+F11, 1 Strg+Umschalt+F5, 2 aus
        public bool SceneNoteShown = false; // Hinweis "KI kann falsch sein" schon gesagt
        public int SceneCount = 0;          // wie oft "Weiter mit beliebiger Taste" gesagt wurde (nach dreimal nur ein Ton)

        public Settings Clone()
        {
            return (Settings)MemberwiseClone();
        }

        public static void Load(string folder)
        {
            _path = Path.Combine(folder, "SkyForceAccess.cfg");
            Settings s = new Settings();
            try
            {
                if (File.Exists(_path))
                {
                    string[] lines = File.ReadAllLines(_path, Encoding.UTF8);
                    foreach (string raw in lines)
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = line.Substring(0, eq).Trim();
                        string value = line.Substring(eq + 1).Trim();
                        FieldInfo f = typeof(Settings).GetField(key, BindingFlags.Public | BindingFlags.Instance);
                        if (f == null) continue;
                        try
                        {
                            if (f.FieldType == typeof(bool))
                            {
                                f.SetValue(s, value == "1" || value.ToLowerInvariant() == "true" || value.ToLowerInvariant() == "an");
                            }
                            else if (f.FieldType == typeof(int))
                            {
                                int n;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) f.SetValue(s, n);
                            }
                            else if (f.FieldType == typeof(string))
                            {
                                f.SetValue(s, value);
                            }
                        }
                        catch { }
                    }
                    Log.Write("Einstellungen geladen: " + _path);
                }
                else
                {
                    Log.Write("Keine Einstellungen gefunden, erster Start.");
                }
            }
            catch (Exception ex)
            {
                Log.Error("Settings.Load", ex);
            }
            int versionBefore = s.ControlsVersion;
            // Einmalige Umstellung der Controller-Belegung (ab 0.5.0: rechter Stick gehoert dem Navigator)
            if (s.ControlsVersion < 1)
            {
                if (s.PadBeaconButton == 2) s.PadBeaconButton = 0;
                if (s.PadStatusButton == 2) s.PadStatusButton = 0;
                s.PadNavigatorButton = 2;
                s.ControlsVersion = 1;
                Log.Write("Controller-Belegung umgestellt: rechter Stick = Navigator.");
            }
            if (s.ControlsVersion < 3 && s.ControlsVersion >= 2 && s.PadNavSelect == 1)
            {
                // ab 0.8.0: LB loest im Spiel auch Fury aus, deshalb nur noch RB reihum
                s.PadNavSelect = 5;
                s.ControlsVersion = 3;
                Log.Write("Controller-Belegung umgestellt: nur RB wählt das Navigator-Ziel.");
            }
            if (s.ControlsVersion < 2)
            {
                // ab 0.6.0: LB/RB waehlen das Navigator-Ziel, linken Stick druecken bestaetigt
                s.PadNavigatorButton = 1;
                s.PadNavSelect = 5;
                if (s.PadBeaconButton == 1) s.PadBeaconButton = 0;
                if (s.PadStatusButton == 1) s.PadStatusButton = 0;
                s.ControlsVersion = 3;
                Log.Write("Controller-Belegung umgestellt: RB wählt reihum, linken Stick drücken bestätigt.");
            }
            if (s.GameSpeed < 50 || s.GameSpeed > 100) s.GameSpeed = 100;
            bool assistsMigrated = false;
            if (s.AssistsVersion < 1)
            {
                // ab 1.1.0: Erleichterungen als Einzelschalter statt Auswahl aus / halb / unverwundbar
                if (s.DamageProtection == 1) s.HalfDamage = true;
                if (s.DamageProtection == 2) s.Invulnerable = true;
                if (s.DamageProtection != 0) Log.Write("Erleichterung übernommen: " + (s.DamageProtection == 1 ? "halber Schaden" : "unverwundbar") + " ist jetzt ein eigener Schalter.");
                s.DamageProtection = 0;
                s.AssistsVersion = 1;
                assistsMigrated = true;
            }
            bool migrated = s.ControlsVersion != versionBefore || assistsMigrated;
            Current = s;
            if (migrated) Save();
        }

        public static void Save()
        {
            if (Current == null || _path == null) return;
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("# Einstellungen des Sky-Force-Zugänglichkeits-Mods. Am besten im Spiel mit F11 ändern.\r\n");
                foreach (FieldInfo f in typeof(Settings).GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    object v = f.GetValue(Current);
                    string text;
                    if (v is bool) text = ((bool)v) ? "1" : "0";
                    else if (v is int) text = ((int)v).ToString(CultureInfo.InvariantCulture);
                    else text = Convert.ToString(v, CultureInfo.InvariantCulture);
                    sb.Append(f.Name).Append('=').Append(text).Append("\r\n");
                }
                File.WriteAllText(_path, sb.ToString(), new UTF8Encoding(false));
                Log.Write("Einstellungen gespeichert.");
            }
            catch (Exception ex)
            {
                Log.Error("Settings.Save", ex);
            }
        }
    }
}
