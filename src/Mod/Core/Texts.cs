using System;
using System.Collections.Generic;
using System.Globalization;

namespace SkyForceAccess
{
    /// <summary>Feste Texte des Mods, jeweils Deutsch und Englisch.</summary>
    internal static class Texts
    {
        public const string Version = "1.1.0";

        /// <summary>Stand des Mod-Menues. Steigt bei neuen Eintraegen; dann erscheint das Menue einmal beim Start.</summary>
        public const int MenuVersion = 5;

        private static readonly string[] BeaconModesDe = { "Automatisch", "Nur Powerups", "Nur Astronauten", "Nur Endgegner", "Nur leuchtende Flugzeuge" };
        private static readonly string[] BeaconModesEn = { "Automatic", "Power-ups only", "Astronauts only", "Boss only", "Glowing planes only" };
        private static readonly string[] PadButtonsDe = { "Aus", "Linken Stick drücken, L3", "Rechten Stick drücken, R3" };
        private static readonly string[] PadButtonsEn = { "Off", "Press left stick, L3", "Press right stick, R3" };

        public static string[] BeaconModes { get { return L.En ? BeaconModesEn : BeaconModesDe; } }
        public static string[] PadButtons { get { return L.En ? PadButtonsEn : PadButtonsDe; } }

        private static readonly string[] PadSelectDe = { "Aus", "LB und RB, bei PlayStation L1 und R1", "LT und RT, bei PlayStation L2 und R2", "Rechten Stick kippen", "View-Taste, die Taste mit den zwei Fenstern, bei PlayStation Share, schaltet reihum weiter", "Nur RB, bei PlayStation R1, schaltet reihum weiter" };
        private static readonly string[] PadSelectEn = { "Off", "LB and RB, L1 and R1 on PlayStation", "LT and RT, L2 and R2 on PlayStation", "Tilt the right stick", "View button, the one with two windows, Share on PlayStation, cycles through", "RB only, R1 on PlayStation, cycles through" };
        public static string[] PadSelectButtons { get { return L.En ? PadSelectEn : PadSelectDe; } }

        private static readonly string[] PadHoldDe = { "Aus", "Linken Stick halten, L3", "Rechten Stick halten, R3" };
        private static readonly string[] PadHoldEn = { "Off", "Hold left stick, L3", "Hold right stick, R3" };

        /// <summary>Stick-Knopf, der lange gehalten wird (Mod-Menue).</summary>
        public static string[] PadHoldButtons { get { return L.En ? PadHoldEn : PadHoldDe; } }

        private static readonly string[] ControlsModesDe = { "Aus", "Nur beim ersten Mal", "Bei jedem Spielstart" };
        private static readonly string[] ControlsModesEn = { "Off", "Only the first time", "At every game start" };

        public static string[] ControlsAnnounceModes { get { return L.En ? ControlsModesEn : ControlsModesDe; } }

        private static string MenuKeys
        {
            get
            {
                return L.T(
                    "Pfeil hoch und runter wählt einen Eintrag, Pfeil links und rechts ändert ihn, Eingabe öffnet ein Untermenü oder schaltet um, F1 erklärt den Eintrag, " +
                    "Rücktaste geht eine Ebene zurück, F11 speichert und schließt. Am Controller: Steuerkreuz, A, Y für Hilfe, B zurück, Start oder rechten Stick halten speichert. Strg stoppt die Sprache.",
                    "Up and down arrows choose an entry, left and right arrows change it, Enter opens a submenu or toggles, F1 explains the entry, " +
                    "Backspace goes back one level, F11 saves and closes. On the controller: D-pad, A, Y for help, B back, Start or holding the right stick saves. Control stops speech.");
            }
        }

        public static string FirstStartIntro
        {
            get
            {
                return L.T(
                    "Willkommen beim Zugänglichkeits-Mod für Sky Force Reloaded, Version " + Version + ". " +
                    "Dies ist das Einrichtungsmenü mit Untermenüs. Das Spiel wartet, bis du speicherst. ",
                    "Welcome to the accessibility mod for Sky Force Reloaded, version " + Version + ". " +
                    "This is the setup menu with submenus. The game waits until you save. ") +
                    MenuKeys + L.T(" Auf der Hauptebene wählst du, ob der Mod das Dauerfeuer des Spiels einschaltet; voreingestellt ist ja. Später öffnest du dieses Menü jederzeit mit F11 oder indem du den rechten Stick eine Sekunde hältst.",
                                   " On the main level you choose whether the mod turns on the game's autofire; the default is yes. Later you can open this menu at any time with F11 or by holding the right stick for a second.");
            }
        }

        /// <summary>Ansage, wenn das Menue nach einem Update einmal von selbst erscheint.</summary>
        public static string MenuNews
        {
            get
            {
                if (Settings.Current != null && Settings.Current.MenuVersion >= 2)
                {
                    return L.T(
                        "Mod-Menü. Neu in Version " + Version + ": Die Erleichterungen sind jetzt einzelne Schalter: Unverwundbar, Halber Schaden und neu Nicht sterben; " +
                        "deine bisherige Wahl ist übernommen. Neu sind der Autopilot beim Navigator, eine eigene Lautstärke für jede Tongruppe, " +
                        "die Steuerungsansage beim ersten Flug und auf der Hauptebene, und das Mod-Menü öffnet jetzt auch, wenn du den rechten Stick eine Sekunde hältst. " +
                        "Neu ist auch die Szenenbeschreibung auf Abruf: Eine KI auf deinem PC beschreibt auf Tastendruck das Bild. Sie ist aus, du schaltest sie auf der Hauptebene ein. " +
                        "Auf der Hauptebene schaltet Spieleinstellungen für den Mod anpassen das Dauerfeuer des Spiels ein; es ist an, du kannst es vor dem Speichern ausschalten. ",
                        "Mod menu. New in version " + Version + ": the assists are now separate switches: Invulnerable, Half damage and the new Never die; " +
                        "your previous choice has been kept. New are the navigator autopilot, a separate volume for each tone group, " +
                        "the controls announcement on the first flight and on the main level, and the mod menu now also opens when you hold the right stick for a second. " +
                        "Also new is On Demand Scene Description: an AI on your PC describes the picture at the press of a key. It is off, you turn it on at the main level. " +
                        "On the main level, Adjust game settings for the mod turns on the game's autofire; it is on, you can turn it off before saving. ") + MenuKeys;
                }
                return L.T(
                    "Mod-Menü. Neu in Version " + Version + ": Das Menü hat jetzt Untermenüs. Neu sind die Erleichterungen Schutz vor Schaden und Spielgeschwindigkeit, " +
                    "das Rand-Rauschen, ein Ton bei Abschuss, Töne lernen direkt im Menü, ein Tontest mit allen Tönen und eine Controller-Taste zum Stoppen der Sprache. " +
                    "Alles Neue außer dem Rand-Rauschen ist aus, bis du es einschaltest. ",
                    "Mod menu. New in version " + Version + ": the menu now has submenus. New are the assists damage protection and game speed, " +
                    "edge noise, a tone for each kill, learning the tones right in the menu, a tone test with all tones and a controller button to stop speech. " +
                    "Everything new except edge noise is off until you turn it on. ") + MenuKeys;
            }
        }

        public static string KeyHelp
        {
            get
            {
                return L.T(
                    "Tasten des Mods. " +
                    "F1: diese Tastenhilfe. " +
                    "F2: ganzen Bildschirm vorlesen. " +
                    "F3: Auswahl wiederholen. " +
                    "F4: Spiel anhalten und fortsetzen, auch dort, wo das Spiel selbst keine Pause erlaubt. " +
                    "F5: Status mit Energie, Sternen, Astronauten und Punkten. " +
                    "Umschalt F5: was gerade auf dem Bildschirm ist, mit Richtung. " +
                    "F6: Peiltöne an oder aus. Umschalt F6: Peiltöne vorspielen. " +
                    "F7: schneller sprechen, Umschalt F7: langsamer. " +
                    "F8: Navigator-Ziel wählen, Astronaut, leuchtendes Flugzeug oder Powerup. Umschalt F8: dorthin führen lassen, nochmal drücken bricht ab. " +
                    "Am Controller: RB wählt reihum, linken Stick kurz drücken führt hin oder sagt die Richtung, lange halten bricht ab. " +
                    "Strg F8: Peilziel der Dauer-Peiltöne wechseln. " +
                    "F9: letzte Ansage wiederholen. " +
                    "F10 oder Strg: Sprache stoppen. " +
                    "F11 oder rechten Stick halten: Mod-Menü. " +
                    "Strg F12: Bildschirm ins Protokoll schreiben, für Fehlerberichte. " +
                    "Im Mod-Menü kannst du außerdem einen Stick-Knopf zum Stoppen der Sprache wählen.",
                    "Mod keys. " +
                    "F1: this key help. " +
                    "F2: read the whole screen. " +
                    "F3: repeat the selection. " +
                    "F4: pause and resume the game, even where the game itself does not allow pausing. " +
                    "F5: status with energy, stars, astronauts and points. " +
                    "Shift F5: what is on screen right now, with directions. " +
                    "F6: guide tones on or off. Shift F6: play the guide tones. " +
                    "F7: speak faster, Shift F7: slower. " +
                    "F8: choose a navigator target, astronaut, glowing plane or power-up. Shift F8: get guided there, press again to cancel. " +
                    "On the controller: RB cycles, a short press on the left stick guides you or tells the direction, holding it cancels. " +
                    "Control F8: change the target of the continuous guide tones. " +
                    "F9: repeat the last announcement. " +
                    "F10 or Control: stop speech. " +
                    "F11 or hold the right stick: mod menu. " +
                    "Control F12: write the screen to the log, for bug reports. " +
                    "In the mod menu you can also choose a stick button to stop speech.");
            }
        }

        /// <summary>Ganze Zahl ohne Tausenderpunkt (der Sprachausgabe zuliebe).</summary>
        public static string Num(int n)
        {
            return n.ToString(CultureInfo.InvariantCulture);
        }

        public static string Percent(float value01)
        {
            int p = (int)Math.Round(value01 * 100f);
            if (p < 0) p = 0;
            return Num(p) + L.T(" Prozent", " percent");
        }

        /// <summary>"3 von 7" bzw. "3 of 7".</summary>
        public static string Of(int a, int b)
        {
            return L.F("{0} von {1}", "{0} of {1}", a, b);
        }

        private static readonly Dictionary<string, string[]> BonusNames = new Dictionary<string, string[]>
        {
            { "Star", new[] { "Stern", "star" } },
            { "Star2x", new[] { "großer Stern", "big star" } },
            { "Coin", new[] { "Münze", "coin" } },
            { "Shield", new[] { "Reparatur", "repair" } },
            { "ShieldForced", new[] { "Reparatur", "repair" } },
            { "WeaponSingleShoot", new[] { "Feuerkraft", "firepower" } },
            { "WeaponDoubleShoot", new[] { "Doppelschuss", "double shot" } },
            { "WeaponTripleShoot", new[] { "Dreifachschuss", "triple shot" } },
            { "WeaponMissile", new[] { "Raketen", "missiles" } },
            { "WeaponLaser", new[] { "Laser", "laser" } },
            { "WeaponLaserForced", new[] { "Laser", "laser" } },
            { "WeaponWave", new[] { "Wellenwaffe", "wave weapon" } },
            { "WeaponFlamethrower", new[] { "Flammenwerfer", "flamethrower" } },
            { "Human", new[] { "Astronaut", "astronaut" } },
            { "EnergyShield", new[] { "Energieschild", "energy shield" } },
            { "Magnet", new[] { "Magnet", "magnet" } },
            { "MegaBomb", new[] { "Megabombe", "mega bomb" } },
            { "Points", new[] { "Punkte", "points" } },
            { "Card", new[] { "Karte", "card" } },
            { "CardTimed", new[] { "Zeitkarte", "timed card" } },
            { "Skin", new[] { "neues Schiff", "new ship" } },
            { "FriendlyShip", new[] { "Begleitschiff", "wingman ship" } },
        };

        public static string BonusName(string type)
        {
            string[] n;
            if (type != null && BonusNames.TryGetValue(type, out n)) return L.En ? n[1] : n[0];
            return type ?? "Bonus";
        }

        /// <summary>Sterne, Muenzen und Punkte zaehlen nicht als Powerup.</summary>
        public static bool IsMinorBonus(string type)
        {
            return type == "Star" || type == "Star2x" || type == "Coin" || type == "Points" || type == "none";
        }

        private static readonly Dictionary<string, string[]> DialogNames = new Dictionary<string, string[]>
        {
            { "DialogStartMenu", new[] { "Startbildschirm", "Start screen" } },
            { "DialogConsoleMainMenu", new[] { "Hauptmenü", "Main menu" } },
            { "DialogConsoleOptions", new[] { "Optionen", "Options" } },
            { "DialogConsoleControls", new[] { "Steuerung", "Controls" } },
            { "DialogConsoleHelp", new[] { "Hilfe", "Help" } },
            { "DialogConsoleStatistics", new[] { "Statistik", "Statistics" } },
            { "DialogConsoleSelectStage", new[] { "Levelauswahl", "Stage selection" } },
            { "DialogConsoleSelectDifficulty", new[] { "Schwierigkeitsgrad", "Difficulty" } },
            { "DialogConsoleUpgradeShop", new[] { "Hangar, Verbesserungen", "Hangar, upgrades" } },
            { "DialogConsoleEquipShip", new[] { "Startvorbereitung", "Pre-flight" } },
            { "DialogConsolePauseMenu", new[] { "Pause", "Pause" } },
            { "DialogConsoleStageSummary", new[] { "Levelauswertung", "Stage summary" } },
            { "DialogGameOver", new[] { "Ergebnis", "Result" } },
            { "DialogConsoleSelectShip", new[] { "Schiffe", "Ships" } },
            { "DialogConsoleSelectTechnician", new[] { "Techniker", "Technicians" } },
            { "DialogConsoleUnlockTechnician", new[] { "Techniker freigeschaltet", "Technician unlocked" } },
            { "DialogConsoleBestiary", new[] { "Kartensammlung", "Card collection" } },
            { "DialogConsoleTrophies", new[] { "Trophäen", "Trophies" } },
            { "DialogConsoleBossTrophy", new[] { "Endgegner-Trophäe", "Boss trophy" } },
            { "DialogConsoleLeaderboards", new[] { "Bestenlisten", "Leaderboards" } },
            { "DialogConsolePrestigeAchievements", new[] { "Prestige-Aufträge", "Prestige missions" } },
            { "DialogConsoleStageFriendsToBeat", new[] { "Freunde zum Überbieten", "Friends to beat" } },
            { "DialogConsoleTournamentFriendsToBeat", new[] { "Turnier", "Tournament" } },
            { "DialogConsoleCompare", new[] { "Vergleich", "Comparison" } },
            { "DialogConsoleSFAward", new[] { "Auszeichnung", "Award" } },
            { "DialogConsoleTutorialUpgradeShopFirstEnter", new[] { "Hangar-Einführung", "Hangar introduction" } },
            { "DialogMainMenuCloudProgress", new[] { "Cloud-Spielstand", "Cloud save" } },
            { "DialogSlomoPowerups", new[] { "Powerup-Auswahl", "Power-up selection" } },
        };

        /// <summary>Dialoge, die nie angesagt werden (Spielanzeige waehrend des Fluges).</summary>
        public static bool IsSilentDialog(string typeName)
        {
            return typeName == "DialogConsoleGamePanel" || typeName == "GUICamera";
        }

        public static string DialogName(string typeName)
        {
            string[] n;
            if (DialogNames.TryGetValue(typeName, out n)) return L.En ? n[1] : n[0];
            return null;
        }

        /// <summary>Richtung in Worten, Seite zuerst, dann oben/unten, dann Naehe.</summary>
        public static string Direction(float dx, float dy)
        {
            bool centerX = Math.Abs(dx) < 0.04f;
            bool level = Math.Abs(dy) < 0.04f;
            string side = dx < 0 ? L.T("links", "left") : L.T("rechts", "right");
            string height = dy > 0 ? L.T("oben", "above") : L.T("unten", "below");
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            string near = dist < 0.12f ? L.T("nah", "close") : (dist < 0.35f ? L.T("mittel", "medium") : L.T("weit", "far"));
            if (centerX && level) return L.T("genau bei dir", "right on you");
            if (centerX) return L.T("genau ", "straight ") + height + ", " + near;
            if (level) return side + L.T(", gleiche Höhe, ", ", same height, ") + near;
            return side + " " + height + ", " + near;
        }
    }
}
