using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>
    /// Gesprochenes Mod-Menue (F11) mit Untermenues. Beim allerersten Start wird es vor das Spiel geschaltet,
    /// nach einem Update mit neuen Eintraegen erscheint es einmal (MenuVersion).
    /// Solange es offen ist, steht das Spiel still und bekommt keine Eingaben.
    /// </summary>
    internal static partial class ModMenu
    {
        // ------------------------------------------------------------------ Eintragsarten

        private abstract class Item
        {
            public string Name;
            public string Help;
            /// <summary>Ton, der zu diesem Eintrag gehoert; wird nach der Ansage vorgespielt.</summary>
            public Action Sample;
            public virtual string Value { get { return null; } }
            public virtual bool Change(int dir) { return false; }
            public virtual void Activate() { Change(1); }
            /// <summary>Zusatz nach einer Aenderung, z. B. Warnung vor doppelt belegten Knoepfen.</summary>
            public Func<string> Note;
        }

        private sealed class Toggle : Item
        {
            private readonly Func<bool> _get;
            private readonly Action<bool> _set;
            public Toggle(string name, string help, Func<bool> get, Action<bool> set)
            {
                Name = name; Help = help; _get = get; _set = set;
            }
            public override string Value { get { return _get() ? L.T("an", "on") : L.T("aus", "off"); } }
            public override bool Change(int dir) { _set(!_get()); return true; }
        }

        private sealed class Number : Item
        {
            private readonly int _min, _max, _step;
            private readonly Func<int> _get;
            private readonly Action<int> _set;
            private readonly string _unit;
            private readonly Action<int> _preview;
            public Number(string name, string help, int min, int max, int step, string unit, Func<int> get, Action<int> set, Action<int> preview)
            {
                Name = name; Help = help; _min = min; _max = max; _step = step; _unit = unit; _get = get; _set = set; _preview = preview;
            }
            public override string Value { get { return Texts.Num(_get()) + _unit; } }
            public override bool Change(int dir)
            {
                int v = _get() + dir * _step;
                if (v < _min || v > _max) return false;
                _set(v);
                if (_preview != null) _preview(v);
                return true;
            }
            public override void Activate() { }
        }

        private sealed class Choice : Item
        {
            private readonly Func<string[]> _options;
            private readonly Func<int> _get;
            private readonly Action<int> _set;
            public Choice(string name, string help, Func<string[]> options, Func<int> get, Action<int> set)
            {
                Name = name; Help = help; _options = options; _get = get; _set = set;
            }
            public override string Value
            {
                get
                {
                    string[] o = _options();
                    int i = _get();
                    if (o.Length == 0) return L.T("keine Auswahl", "no options");
                    if (i < 0 || i >= o.Length) i = 0;
                    return o[i];
                }
            }
            public override bool Change(int dir)
            {
                string[] o = _options();
                if (o.Length == 0) return false;
                int i = _get();
                if (i < 0 || i >= o.Length) i = 0;
                i += dir;
                if (i < 0 || i >= o.Length) return false;
                _set(i);
                return true;
            }
            /// <summary>Eingabe geht reihum weiter, am Ende wieder zum Anfang.</summary>
            public override void Activate()
            {
                string[] o = _options();
                if (o.Length == 0) return;
                int i = _get() + 1;
                if (i < 0 || i >= o.Length) i = 0;
                _set(i);
            }
        }

        private sealed class ActionItem : Item
        {
            private readonly Action _act;
            public ActionItem(string name, string help, Action act)
            {
                Name = name; Help = help; _act = act;
            }
            public override bool Change(int dir) { return false; }
            public override void Activate() { _act(); }
        }

        private sealed class SubMenu : Item
        {
            public readonly List<Item> Children = new List<Item>();
            public SubMenu(string name, string help)
            {
                Name = name; Help = help;
            }
            public override bool Change(int dir) { return false; }
            public override void Activate() { Enter(this); }
        }

        // ------------------------------------------------------------------ Zustand

        private static readonly List<Item> Root = new List<Item>();
        /// <summary>Geoeffnete Untermenues; leer = Hauptebene.</summary>
        private static readonly List<SubMenu> Path = new List<SubMenu>();
        private static readonly List<int> ParentIndex = new List<int>();
        private static int _index;
        private static Settings _snapshot;
        private static bool _open;
        private static bool _pausedTime;
        private static float _oldTimeScale = 1f;
        private static bool _blockedInput;
        private static bool _firstStartMode;
        private static float _openedAt;

        // Ton zum Eintrag, sobald die Sprache ruhig ist
        private static Action _pendingSample;
        private static float _sampleNotBefore;
        private static float _sampleDeadline;

        // Tontest
        private static List<Tones.Sample> _test;
        private static int _testIndex;
        private static int _testPhase;      // 0 Text sagen, 1 auf Ruhe warten, 2 Ton klingt
        private static float _testAt;

        public static bool IsOpen { get { return _open; } }

        private static Settings S { get { return Settings.Current; } }
        private static float Now { get { return Time.realtimeSinceStartup; } }

        private static List<Item> Items
        {
            get { return Path.Count == 0 ? Root : Path[Path.Count - 1].Children; }
        }

        private const string DonationUrl = "https://buymeacoffee.com/blindretrogamer/";
        private const string ModsUrl = "https://github.com/grybyx/";

        // ------------------------------------------------------------------ Aufbau

        private static string[] VoiceOptions()
        {
            List<string> list = new List<string>();
            list.Add(L.T("Automatisch, erste deutsche Stimme", "Automatic, first English voice"));
            foreach (string v in Speech.Voices) list.Add(v);
            return list.ToArray();
        }

        private static string Pct { get { return L.T(" Prozent", " percent"); } }

        private static Item Back()
        {
            return new ActionItem(L.T("Zurück", "Back"),
                L.T("Zurück zur Hauptebene. Gleiche Wirkung wie B oder die Rücktaste.", "Back to the main level. Same as B or Backspace."),
                delegate { Leave(); });
        }

        /// <summary>Lautstaerke einer Tongruppe, 0 bis 200 Prozent; jede Aenderung spielt den Ton der Gruppe.</summary>
        private static void V(SubMenu m, string name, string help, Func<int> get, Action<int> set, Action sample)
        {
            Number n = new Number(name, help, 0, 200, 10, Pct, get, set, delegate(int v) { if (sample != null) sample(); });
            n.Sample = sample;
            m.Children.Add(n);
        }

        private static Toggle T(SubMenu m, string name, string help, Func<bool> get, Action<bool> set, Action sample)
        {
            Toggle t = new Toggle(name, help, get, set);
            t.Sample = sample;
            m.Children.Add(t);
            return t;
        }

        private static void Build()
        {
            Root.Clear();

            // --- Sprache und Stimme
            SubMenu voice = new SubMenu(L.T("Sprache und Stimme", "Language and voice"),
                L.T("Sprache des Mods, Stimme, Tempo, Lautstärke und das Leiserstellen des Spiels.", "Mod language, voice, rate, volume and lowering the game volume."));
            voice.Children.Add(new Choice(L.T("Sprache des Mods", "Mod language"),
                L.T("Automatisch: Der Mod spricht die Sprache des Spiels, mit einer Stimme dieser Sprache. Ist das Spiel auf Deutsch gestellt, spricht er Deutsch, bei Englisch und allen anderen Sprachen Englisch. Solange das Spiel seine Sprache noch nicht kennt, gilt die Sprache von Windows. Die Umschaltung passiert sofort, auch mitten im Spiel.",
                    "Automatic: the mod speaks the game's language with a voice of that language. If the game is set to German it speaks German, for English and all other languages English. Until the game knows its language, the Windows language applies. It switches immediately, even during play."),
                delegate { return Language.ModeNames; }, delegate { return S.ModLanguage; },
                delegate(int i) { S.ModLanguage = i; LanguageChanged(); }));
            voice.Children.Add(new Choice(L.T("Stimme für Deutsch", "Voice for English"),
                L.T("Stimme für die Sprache, die der Mod gerade spricht. Automatisch nimmt die erste installierte deutsche Stimme. Die Wahl wird je Sprache gespeichert: Spricht der Mod Englisch, steht hier die englische Stimme.",
                    "Voice for the language the mod is speaking right now. Automatic uses the first installed English voice. The choice is saved per language: when the mod speaks German, the German voice is shown here."),
                VoiceOptions,
                delegate { return (L.En ? S.VoiceEnglish : S.VoiceIndex) + 1; },
                delegate(int i) { if (L.En) S.VoiceEnglish = i - 1; else S.VoiceIndex = i - 1; Speech.ApplySettings(); }));
            voice.Children.Add(new Number(L.T("Sprechtempo", "Speech rate"),
                L.T("Wie schnell die Stimme spricht, von minus 10 bis plus 10. Schnelltasten im Spiel: F7 schneller, Umschalt F7 langsamer.",
                    "How fast the voice speaks, from minus 10 to plus 10. In game: F7 faster, Shift F7 slower."),
                -10, 10, 1, "",
                delegate { return S.Rate; }, delegate(int v) { S.Rate = v; Speech.ApplySettings(); }, null));
            voice.Children.Add(new Number(L.T("Lautstärke der Sprache", "Speech volume"),
                L.T("Lautstärke der Mod-Stimme in Prozent.", "Volume of the mod voice in percent."),
                10, 100, 10, Pct,
                delegate { return S.Volume; }, delegate(int v) { S.Volume = v; Speech.ApplySettings(); }, null));
            T(voice, L.T("Spiel leiser bei Ansagen", "Lower the game during speech"),
                L.T("Senkt Musik und Effekte des Spiels, solange der Mod spricht, und blendet danach sanft wieder auf.", "Lowers the game's music and effects while the mod speaks, then fades them back in."),
                delegate { return S.DuckOnSpeech; }, delegate(bool b) { S.DuckOnSpeech = b; }, null);
            T(voice, L.T("Spiel leiser bei Tönen", "Lower the game during tones"),
                L.T("Senkt das Spiel auch, solange ein Ton des Mods klingt. Im Kampf kann das viel Pumpen bedeuten, deshalb standardmäßig aus.", "Also lowers the game while a mod tone plays. In combat this can pump a lot, so it is off by default."),
                delegate { return S.DuckOnTones; }, delegate(bool b) { S.DuckOnTones = b; }, null);
            voice.Children.Add(new Number(L.T("Spiel-Lautstärke beim Leiserstellen", "Game volume when lowered"),
                L.T("Wie laut das Spiel beim Leiserstellen noch ist, in Prozent.", "How loud the game stays when lowered, in percent."),
                10, 90, 10, Pct,
                delegate { return S.DuckLevel; }, delegate(int v) { S.DuckLevel = v; }, null));
            T(voice, L.T("Strg stoppt die Sprache", "Control stops speech"),
                L.T("Ein Druck auf Strg allein bricht die laufende Ansage ab, überall, auch in diesem Menü.", "Pressing Control on its own cancels the current announcement everywhere, also in this menu."),
                delegate { return S.CtrlStopsSpeech; }, delegate(bool b) { S.CtrlStopsSpeech = b; }, null);
            voice.Children.Add(Back());
            Root.Add(voice);

            // --- Vorlesen
            SubMenu read = new SubMenu(L.T("Vorlesen", "Reading"),
                L.T("Was der Mod aus Menüs, Hinweisen und Funksprüchen vorliest.", "What the mod reads from menus, hints and radio messages."));
            T(read, L.T("Menüs vorlesen", "Read menus"),
                L.T("Liest im Spielmenü, im Hangar und im Shop den gewählten Eintrag mit Wert und Preis vor.", "Reads the selected entry with value and price in menus, the hangar and the shop."),
                delegate { return S.ReadMenus; }, delegate(bool b) { S.ReadMenus = b; }, null);
            T(read, L.T("Position in Menüs ansagen", "Announce menu position"),
                L.T("Hängt an Menüeinträge die Position an, zum Beispiel 2 von 6.", "Adds the position to menu entries, for example 2 of 6."),
                delegate { return S.ReadPositions; }, delegate(bool b) { S.ReadPositions = b; }, null);
            T(read, L.T("Einblendungen und Hinweise vorlesen", "Read messages and hints"),
                L.T("Liest Meldungen, Tipps und Hinweisfenster des Spiels vor.", "Reads the game's messages, tips and hint windows."),
                delegate { return S.ReadPopups; }, delegate(bool b) { S.ReadPopups = b; }, null);
            T(read, L.T("Funksprüche vorlesen", "Read radio messages"),
                L.T("Liest die Sprechblasen der Funkerin und der Endgegner vor.", "Reads the speech bubbles of the radio operator and the bosses."),
                delegate { return S.ReadRadio; }, delegate(bool b) { S.ReadRadio = b; }, null);
            read.Children.Add(new Choice(L.T("Steuerung zu Beginn ansagen", "Announce the controls at the start"),
                L.T("Beim Beginn des ersten Flugs hält der Mod das Spiel an und sagt Flugrichtung, Steuerrichtung und die Tasten des Spiels an. Weiter mit einer beliebigen Taste. Nur beim ersten Mal ist voreingestellt; bei jedem Spielstart heißt: beim ersten Flug nach jedem Start des Spiels. Jederzeit abrufbar im Mod-Menü über Steuerung ansagen und mit F1.",
                    "When your first flight begins, the mod pauses the game and announces the flight direction, the main steering direction and the game's buttons. Continue with any key. Only the first time is the default; at every game start means: on the first flight after each start of the game. Available any time in the mod menu under Announce controls, and with F1."),
                delegate { return Texts.ControlsAnnounceModes; }, delegate { return S.ControlsAnnounce; }, delegate(int i) { S.ControlsAnnounce = i; }));
            read.Children.Add(Back());
            Root.Add(read);

            // --- Peiltoene und Navigator
            SubMenu guide = new SubMenu(L.T("Peiltöne und Navigator", "Guide tones and navigator"),
                L.T("Töne, die zu Powerups, Astronauten, leuchtenden Flugzeugen und Endgegnern führen, und das Rand-Rauschen.", "Tones that lead to power-ups, astronauts, glowing planes and bosses, and the edge noise."));
            T(guide, L.T("Peiltöne", "Guide tones"),
                L.T("Ein wiederholter Ton führt zum nächsten Ziel. Links und rechts hörst du in Stereo. Höher bedeutet: Ziel liegt oberhalb deines Schiffs, tiefer: unterhalb. Ist der Ton mittig und auf der Mitteltonhöhe, kommt ein heller Zusatzton: jetzt einsammeln. Je schneller der Ton, desto näher. Der Navigator auf F8 und am Controller funktioniert auch, wenn die Dauer-Peiltöne aus sind. Schnelltaste F6.",
                    "A repeating tone leads you to the nearest target. Left and right are in stereo. Higher means the target is above your ship, lower means below. When the tone is centred and at the middle pitch, a bright extra tone plays: collect now. The faster the tone, the closer. The navigator on F8 and the controller also works when the continuous guide tones are off. Shortcut F6."),
                delegate { return S.BeaconEnabled; }, delegate(bool b) { S.BeaconEnabled = b; }, delegate { Tones.Beacon(0, 0f, 0f, true, false); });
            V(guide, L.T("Lautstärke der Peiltöne", "Volume of the guide tones"),
                L.T("Lautstärke der Dauer-Peiltöne, 0 bis 200 Prozent, zusätzlich zur Lautstärke aller Töne.", "Volume of the continuous guide tones, 0 to 200 percent, on top of the volume of all tones."),
                delegate { return S.VolBeacon; }, delegate(int v) { S.VolBeacon = v; }, delegate { Tones.Beacon(0, 0f, 0f, true, false); });
            V(guide, L.T("Lautstärke des Navigators", "Volume of the navigator"),
                L.T("Lautstärke der Führungstöne des Navigators, 0 bis 200 Prozent.", "Volume of the navigator's guiding tones, 0 to 200 percent."),
                delegate { return S.VolNavigator; }, delegate(int v) { S.VolNavigator = v; }, delegate { Tones.NavGuide(1, 0f, 0.7f, false); });
            guide.Children.Add(new Choice(L.T("Peilziel", "Guide target"),
                L.T("Ziel der Dauer-Peiltöne. Automatisch wählt das nächste Powerup, den nächsten Astronauten oder das nächste leuchtende Flugzeug. Strg F8 wechselt im Spiel.", "Target of the continuous guide tones. Automatic picks the nearest power-up, astronaut or glowing plane. Control F8 changes it in game."),
                delegate { return Texts.BeaconModes; }, delegate { return S.BeaconMode; }, delegate(int i) { S.BeaconMode = i; }));
            T(guide, L.T("Peilton für Powerups", "Guide tone for power-ups"),
                L.T("Powerups wie Laser, Energieschild, Megabombe, Reparatur und Magnet bekommen einen Dreieckston.", "Power-ups such as laser, energy shield, mega bomb, repair and magnet get a triangle tone."),
                delegate { return S.BeaconPowerups; }, delegate(bool b) { S.BeaconPowerups = b; }, delegate { Tones.Beacon(0, 0f, 0f, false, false); });
            T(guide, L.T("Peilton für Astronauten", "Guide tone for astronauts"),
                L.T("Astronauten, die gerettet werden müssen, bekommen einen doppelten weichen Ton. Zum Retten eine Weile über dem Astronauten bleiben.", "Astronauts to rescue get a soft double tone. To rescue, stay over the astronaut for a while."),
                delegate { return S.BeaconHumans; }, delegate(bool b) { S.BeaconHumans = b; }, delegate { Tones.Beacon(1, 0f, 0f, false, false); });
            T(guide, L.T("Peilton für leuchtende Flugzeuge", "Guide tone for glowing planes"),
                L.T("Leuchtende Flugzeuge tragen einen Bonus, oft mehr Feuerkraft. Sie bekommen einen hellen Glockenton. Kommt der Zusatzton dazu, bist du genau darunter und triffst sie mit deinen Schüssen.",
                    "Glowing planes carry a bonus, often more firepower. They get a bright bell tone. When the extra tone plays, you are right below and your shots will hit."),
                delegate { return S.BeaconGlowing; }, delegate(bool b) { S.BeaconGlowing = b; }, delegate { Tones.Beacon(4, 0f, 0f, false, false); });
            T(guide, L.T("Sterne einbeziehen", "Include stars"),
                L.T("Auch einzelne Sterne bekommen einen kurzen hellen Peilton. Kann im Kampf viel werden.", "Single stars also get a short bright guide tone. Can get busy in combat."),
                delegate { return S.BeaconStars; }, delegate(bool b) { S.BeaconStars = b; }, delegate { Tones.Beacon(3, 0f, 0f, false, false); });
            T(guide, L.T("Orientierung bei Endgegnern", "Boss orientation"),
                L.T("Solange ein Endgegner da ist und kein anderes Ziel, zeigt ein tiefer Rechteckton langsam, wo er steht.", "While a boss is present and there is no other target, a slow low square tone shows where it is."),
                delegate { return S.BossGuide; }, delegate(bool b) { S.BossGuide = b; }, delegate { Tones.Beacon(2, 0f, 0f, false, false); });
            T(guide, L.T("Bezugston vor jedem dritten Peilton", "Reference tone"),
                L.T("Spielt vor jedem dritten Peilton kurz den Mittelton zum Vergleich. Hilft beim Lernen der Tonhöhen.", "Plays the middle tone before every third guide tone for comparison. Helps to learn the pitches."),
                delegate { return S.BeaconReference; }, delegate(bool b) { S.BeaconReference = b; }, delegate { Tones.Beacon(0, 0f, 7f, false, true); });
            T(guide, L.T("Rand-Rauschen", "Edge noise"),
                L.T("Drückst du in eine Richtung und dein Schiff kommt nicht weiter, weil es am Bildschirmrand steht, rauscht es kurz von dieser Seite. Oberer Rand hell, unterer Rand dumpf. Reagiert nur, wenn du selbst steuerst.",
                    "When you push in a direction and your ship cannot move further because it is at the edge of the screen, a short noise plays from that side. Top edge bright, bottom edge dull. Only reacts to your own steering."),
                delegate { return S.EdgeNoise; }, delegate(bool b) { S.EdgeNoise = b; }, delegate { Tones.Edge(0); });
            V(guide, L.T("Lautstärke Rand-Rauschen", "Volume of the edge noise"),
                L.T("Lautstärke des Rand-Rauschens, 0 bis 200 Prozent.", "Volume of the edge noise, 0 to 200 percent."),
                delegate { return S.VolEdge; }, delegate(int v) { S.VolEdge = v; }, delegate { Tones.Edge(0); });
            guide.Children.Add(new ActionItem(L.T("Peiltöne vorspielen", "Play the guide tones"),
                L.T("Spielt die Peiltöne mit Erklärung vor: mittig, links, rechts, oben, unten, eingesammelt und die Töne des Navigators.", "Plays the guide tones with explanations: centred, left, right, above, below, collected and the navigator tones."),
                delegate { Beacon.StartDemo(); }));
            guide.Children.Add(Back());
            Root.Add(guide);

            // --- Ansagen im Flug
            SubMenu flight = new SubMenu(L.T("Ansagen und Töne im Flug", "In-flight announcements and tones"),
                L.T("Was der Mod während eines Levels meldet: neue Ziele, Eingesammeltes, Astronauten, Energie, Endgegner und Missionen.", "What the mod reports during a stage: new targets, collected items, astronauts, energy, bosses and missions."));
            T(flight, L.T("Neue Powerups und Astronauten ansagen", "Announce new power-ups and astronauts"),
                L.T("Sagt kurz an, wenn ein Powerup, ein Astronaut oder ein leuchtendes Flugzeug auftaucht, mit Richtung.", "Briefly announces when a power-up, astronaut or glowing plane appears, with direction."),
                delegate { return S.AnnounceAppear; }, delegate(bool b) { S.AnnounceAppear = b; }, delegate { Tones.PowerupAppears(0f, 0f); });
            V(flight, L.T("Lautstärke der Ereignistöne", "Volume of the event tones"),
                L.T("Lautstärke der Töne für Erscheinen, Einsammeln, Rettung, Endgegner und Missionen, 0 bis 200 Prozent.", "Volume of the tones for appearing, collecting, rescue, bosses and missions, 0 to 200 percent."),
                delegate { return S.VolEvents; }, delegate(int v) { S.VolEvents = v; }, delegate { Tones.Collected(0f); });
            T(flight, L.T("Eingesammeltes ansagen", "Announce collected items"),
                L.T("Sagt an, welches Powerup oder welche Karte du eingesammelt hast.", "Announces which power-up or card you collected."),
                delegate { return S.AnnounceCollected; }, delegate(bool b) { S.AnnounceCollected = b; }, delegate { Tones.Collected(0f); });
            T(flight, L.T("Astronauten-Rettung ansagen", "Announce astronaut rescue"),
                L.T("Töne während der Rettung, Ansage bei gerettet oder verloren.", "Tones during the rescue, announcement when rescued or lost."),
                delegate { return S.AnnounceHumans; }, delegate(bool b) { S.AnnounceHumans = b; }, delegate { Tones.HumanSaved(); });
            T(flight, L.T("Warnung bei kritischer Energie", "Critical energy warning"),
                L.T("Tiefer Doppelpuls alle zweieinhalb Sekunden, wenn die Energie deines Schiffs niedrig ist.", "Low double pulse every two and a half seconds when your ship's energy is low."),
                delegate { return S.EnergyWarning; }, delegate(bool b) { S.EnergyWarning = b; }, delegate { Tones.Critical(); });
            V(flight, L.T("Lautstärke der Warntöne", "Volume of the warning tones"),
                L.T("Lautstärke von kritischer Energie, Schaden, abgefangenen Treffern und Schiff zerstört, 0 bis 200 Prozent.", "Volume of critical energy, damage, blocked hits and ship destroyed, 0 to 200 percent."),
                delegate { return S.VolWarnings; }, delegate(int v) { S.VolWarnings = v; }, delegate { Tones.Damage(0f); });
            flight.Children.Add(new Number(L.T("Schwelle für kritische Energie", "Critical energy threshold"),
                L.T("Ab wie viel Prozent Energie gewarnt wird.", "Below which energy percentage the warning starts."),
                10, 60, 5, Pct,
                delegate { return S.EnergyThreshold; }, delegate(int v) { S.EnergyThreshold = v; }, null));
            T(flight, L.T("Schadenston", "Damage tone"),
                L.T("Kurzer tiefer Ton, wenn dein Schiff getroffen wird. Mit der Erleichterung unverwundbar kommt ein etwas hellerer Ton für abgefangene Treffer.", "Short low tone when your ship is hit. With the invulnerable assist, a slightly brighter tone marks blocked hits."),
                delegate { return S.DamageTone; }, delegate(bool b) { S.DamageTone = b; }, delegate { Tones.Damage(0f); });
            T(flight, L.T("Ton bei Abschuss", "Tone for each kill"),
                L.T("Kurzer fallender Dreiton von der Seite des Gegners, wenn ein Gegner abgeschossen ist. Im dichten Kampf kann das viel werden, deshalb standardmäßig aus.", "Short falling three-note tone from the enemy's side when an enemy is shot down. Can get busy in heavy combat, so it is off by default."),
                delegate { return S.KillTone; }, delegate(bool b) { S.KillTone = b; }, delegate { Tones.Kill(0f); });
            V(flight, L.T("Lautstärke Abschuss-Ton", "Volume of the kill tone"),
                L.T("Lautstärke des Abschuss-Tons, 0 bis 200 Prozent.", "Volume of the kill tone, 0 to 200 percent."),
                delegate { return S.VolKill; }, delegate(int v) { S.VolKill = v; }, delegate { Tones.Kill(0f); });
            T(flight, L.T("Endgegner ansagen", "Announce bosses"),
                L.T("Ansage, wenn ein Endgegner erscheint, bei drei Viertel, halber und einem Viertel Lebensenergie, und wenn er besiegt ist.", "Announces when a boss appears, at three quarters, half and one quarter health, and when it is defeated."),
                delegate { return S.BossAnnounce; }, delegate(bool b) { S.BossAnnounce = b; }, delegate { Tones.BossAppears(); });
            T(flight, L.T("Missionen ansagen", "Announce missions"),
                L.T("Ansage, wenn eine Mission des Levels erfüllt oder verfehlt ist.", "Announces when a stage mission is accomplished or failed."),
                delegate { return S.MissionAnnounce; }, delegate(bool b) { S.MissionAnnounce = b; }, delegate { Tones.MissionDone(); });
            flight.Children.Add(Back());
            Root.Add(flight);

            // --- Toene und Lautstaerke
            SubMenu tones = new SubMenu(L.T("Töne und Lautstärke", "Tones and volume"),
                L.T("Lautstärke der Töne, Töne lernen und der Tontest.", "Tone volume, learning the tones and the tone test."));
            Number vol = new Number(L.T("Lautstärke aller Töne", "Volume of all tones"),
                L.T("Lautstärke aller Mod-Töne in Prozent. Jede Tongruppe hat zusätzlich ihre eigene Lautstärke bei ihrem Schalter. Jede Änderung spielt einen Beispielton.", "Volume of all mod tones in percent. Each tone group also has its own volume next to its switch. Each change plays a sample tone."),
                0, 200, 10, Pct,
                delegate { return S.ToneVolume; }, delegate(int v) { S.ToneVolume = v; }, delegate(int v) { Tones.Beacon(0, 0f, 0f, true, false); });
            tones.Children.Add(vol);
            V(tones, L.T("Lautstärke der Menü-Klicks", "Volume of the menu clicks"),
                L.T("Lautstärke der Klicks beim Blättern in diesem Menü, 0 bis 200 Prozent.", "Volume of the clicks when moving in this menu, 0 to 200 percent."),
                delegate { return S.VolMenu; }, delegate(int v) { S.VolMenu = v; }, delegate { Tones.MenuClick(); });
            T(tones, L.T("Töne im Menü vorspielen", "Play tones in this menu"),
                L.T("Gehört zu einem Eintrag ein Ton, spielt das Menü ihn nach der Ansage vor, sobald die Stimme fertig ist. So lernst du die Töne beim Einstellen.", "When an entry has a tone, the menu plays it after the announcement, once the voice has finished. That way you learn the tones while setting up."),
                delegate { return S.MenuSamples; }, delegate(bool b) { S.MenuSamples = b; }, null);
            tones.Children.Add(new ActionItem(L.T("Alle Töne vorspielen", "Play all tones"),
                L.T("Erklärt jeden Ton des Mods in einem Satz und spielt ihn danach vor. Jede Taste im Menü bricht ab.", "Explains every tone of the mod in one sentence and then plays it. Any menu key stops it."),
                delegate { StartToneTest(); }));
            tones.Children.Add(Back());
            Root.Add(tones);

            // --- Controller
            SubMenu pad = new SubMenu(L.T("Controller", "Controller"),
                L.T("Welche Controller-Tasten die Funktionen des Mods auslösen. Namen für Xbox und PlayStation.", "Which controller buttons trigger the mod's functions. Names for Xbox and PlayStation."));
            pad.Children.Add(new Choice(L.T("Navigator-Ziel wählen mit", "Choose navigator target with"),
                L.T("Mit diesen Tasten wählst du, wohin der Navigator dich bringt: Astronaut, leuchtendes Flugzeug oder Powerup. Bei zwei Tasten geht die rechte vor, die linke zurück; bei einer Taste geht es reihum. Das Spiel benutzt LB, bei PlayStation L1, für Fury, deshalb ist nur RB, bei PlayStation R1, voreingestellt. Merkt der Mod, dass das Spiel dieselbe Taste benutzt, sagt er es einmal an. Tastatur: F8.",
                    "These buttons choose where the navigator takes you: astronaut, glowing plane or power-up. With two buttons the right one goes forward and the left one back; with one button it cycles. The game uses LB, L1 on PlayStation, for Fury, so RB only, R1 on PlayStation, is the default. If the mod notices the game uses the same button, it says so once. Keyboard: F8."),
                delegate { return Texts.PadSelectButtons; }, delegate { return S.PadNavSelect; }, delegate(int i) { S.PadNavSelect = i; }));
            AddPadChoice(pad, L.T("Navigator bestätigen mit", "Confirm navigator with"),
                L.T("Kurz drücken führt dich zum gewählten Ziel oder sagt die Richtung, lange halten bricht ab. Nach dem Ziel endet die Führung von selbst. Das Spiel benutzt die Stick-Knöpfe nach den bisherigen Protokollen nicht. Tastatur: Umschalt F8.",
                    "A short press guides you to the chosen target or tells the direction, holding cancels. The guidance ends by itself once the target is reached. According to the logs so far, the game does not use the stick buttons. Keyboard: Shift F8."),
                delegate { return S.PadNavigatorButton; }, delegate(int i) { S.PadNavigatorButton = i; });
            AddPadChoice(pad, L.T("Peiltöne an und aus mit", "Guide tones on and off with"),
                L.T("Welcher Stick-Knopf die Dauer-Peiltöne ein- und ausschaltet, wie F6.", "Which stick button toggles the continuous guide tones, like F6."),
                delegate { return S.PadBeaconButton; }, delegate(int i) { S.PadBeaconButton = i; });
            AddPadChoice(pad, L.T("Status ansagen mit", "Announce status with"),
                L.T("Welcher Stick-Knopf Energie, Sterne und Astronauten ansagt, wie F5.", "Which stick button announces energy, stars and astronauts, like F5."),
                delegate { return S.PadStatusButton; }, delegate(int i) { S.PadStatusButton = i; });
            pad.Children.Add(new Choice(L.T("Mod-Menü öffnen mit", "Open the mod menu with"),
                L.T("Welcher Stick-Knopf, eine knappe Sekunde gehalten, dieses Menü öffnet, wie F11. Voreingestellt ist den rechten Stick halten, R3. Kurz gedrückt behält der Knopf seine übrigen Funktionen. Den linken Stick lange halten bricht auch eine Navigation ab. Im Menü speichert Start und schließt.",
                    "Which stick button, held for almost a second, opens this menu, like F11. The default is holding the right stick, R3. A short press keeps the button's other functions. Holding the left stick also cancels a navigation. In the menu, Start saves and closes."),
                delegate { return Texts.PadHoldButtons; }, delegate { return S.PadMenuButton; }, delegate(int i) { S.PadMenuButton = i; }));
            AddPadChoice(pad, L.T("Sprache stoppen mit", "Stop speech with"),
                L.T("Welcher Stick-Knopf die laufende Ansage abbricht, wie Strg. Wirkt auch in diesem Menü.", "Which stick button cancels the current announcement, like Control. Also works in this menu."),
                delegate { return S.PadStopSpeech; }, delegate(int i) { S.PadStopSpeech = i; });
            pad.Children.Add(Back());
            Root.Add(pad);

            // --- Erleichterungen
            SubMenu assist = new SubMenu(L.T("Erleichterungen", "Assists"),
                L.T("Bewusst wählbare Erleichterungen, jede für sich, standardmäßig aus: unverwundbar, halber Schaden, nicht sterben und langsameres Spieltempo. Sind sie an, sagt der Mod das beim Levelstart und in F5.", "Optional assists, each on its own, off by default: invulnerable, half damage, never die and a slower game speed. When they are on, the mod says so at the start of a stage and in F5."));
            T(assist, L.T("Unverwundbar", "Invulnerable"),
                L.T("Treffer kosten keine Energie. Ein kurzer, etwas hellerer Ton zeigt trotzdem, dass du getroffen wurdest. Gegner bleiben besiegbar. Lässt sich mit allen anderen Erleichterungen kombinieren.",
                    "Hits cost no energy. A short, slightly brighter tone still tells you that you were hit. Enemies can still be defeated. Can be combined with all other assists."),
                delegate { return S.Invulnerable; }, delegate(bool b) { S.Invulnerable = b; }, delegate { Tones.BlockedHit(); });
            T(assist, L.T("Halber Schaden", "Half damage"),
                L.T("Jeder Treffer kostet nur halb so viel Energie. Ist Unverwundbar auch an, wirkt Unverwundbar; dieser Schalter behält trotzdem seinen Wert.",
                    "Every hit costs only half as much energy. If Invulnerable is also on, Invulnerable applies; this switch still keeps its value."),
                delegate { return S.HalfDamage; }, delegate(bool b) { S.HalfDamage = b; }, null);
            T(assist, L.T("Nicht sterben", "Never die"),
                L.T("Die Energie deines Schiffs fällt nie unter 1 Prozent. Du wirst normal getroffen und hörst die Warnung bei kritischer Energie, aber das Schiff wird nicht zerstört.",
                    "Your ship's energy never drops below 1 percent. You take hits as usual and hear the critical energy warning, but the ship is not destroyed."),
                delegate { return S.NeverDie; }, delegate(bool b) { S.NeverDie = b; }, null);
            T(assist, L.T("Abgefangene Treffer zählen für Missionen", "Blocked hits count for missions"),
                L.T("Gilt für Unverwundbar. An: Der Mod meldet jeden abgefangenen Treffer trotzdem ans Spiel. Die Mission Überlebe unverletzt und der Bonus Keine Beschädigung werden dann ehrlich gewertet, wie ohne Schutz. Aus: Mit unverwundbar gelten diese Mission und der Bonus als erfüllt, auch wenn du getroffen wurdest.",
                    "Applies to Invulnerable. On: the mod still reports every blocked hit to the game. The mission Survive unharmed and the No damage bonus are then rated honestly, as without protection. Off: with invulnerable, this mission and the bonus count as achieved even if you were hit."),
                delegate { return S.ProtectionCountsHits; }, delegate(bool b) { S.ProtectionCountsHits = b; }, null);
            T(assist, L.T("Autopilot beim Navigator", "Autopilot with the navigator"),
                L.T("An: Wenn du den Navigator bestätigst, fliegt das Schiff selbst zum gewählten Ziel und bleibt bei einem Astronauten, bis er gerettet ist. Bei leuchtenden Flugzeugen richtet es sich darunter aus, schießen musst du selbst. Er startet, sobald der Stick nach dem Bestätigen in Ruhe ist. Bewegst du danach den linken Stick, das Steuerkreuz oder die Pfeiltasten, ist der Autopilot für dieses Ziel aus und die Töne führen weiter. Ist das Ziel erreicht oder die Navigation abgebrochen, gibt der Autopilot die Steuerung zurück. Aus: Der Navigator führt nur mit Tönen.",
                    "On: when you confirm the navigator, the ship flies to the chosen target by itself and stays over an astronaut until it is rescued. With glowing planes it lines up below them; you still have to shoot. It starts once the stick is at rest after confirming. If you then move the left stick, the D-pad or the arrow keys, the autopilot is off for this target and the tones keep guiding you. When the target is reached or navigation is cancelled, the autopilot hands control back. Off: the navigator only guides with tones."),
                delegate { return S.Autopilot; }, delegate(bool b) { S.Autopilot = b; }, null);
            assist.Children.Add(new Number(L.T("Spielgeschwindigkeit", "Game speed"),
                L.T("Wie schnell das Spiel im Level läuft, von 50 bis 100 Prozent. Weniger gibt dir mehr Zeit zum Ausweichen und Zielen. Menüs bleiben normal schnell.",
                    "How fast the game runs during a stage, from 50 to 100 percent. Less gives you more time to dodge and aim. Menus stay at normal speed."),
                50, 100, 10, Pct,
                delegate { return S.GameSpeed; }, delegate(int v) { S.GameSpeed = v; }, null));
            assist.Children.Add(Back());
            Root.Add(assist);

            // --- Erweitert
            SubMenu adv = new SubMenu(L.T("Erweitert", "Advanced"),
                L.T("Start des Menüs, Protokoll und Tastenübersicht.", "Menu at start, log and key overview."));
            T(adv, L.T("Mod-Menü bei jedem Start zeigen", "Show mod menu at every start"),
                L.T("Zeigt dieses Menü bei jedem Spielstart, nicht nur beim ersten.", "Shows this menu at every game start, not only the first."),
                delegate { return S.ShowMenuEveryStart; }, delegate(bool b) { S.ShowMenuEveryStart = b; }, null);
            T(adv, L.T("Ausführliches Protokoll", "Detailed log"),
                L.T("Schreibt mehr Daten in die Protokolldatei. Nur bei Problemen einschalten.", "Writes more data to the log file. Only turn on when there are problems."),
                delegate { return S.VerboseLog; }, delegate(bool b) { S.VerboseLog = b; }, null);
            adv.Children.Add(new ActionItem(L.T("Tastenübersicht anhören", "Hear the key overview"), L.T("Liest alle Tasten des Mods vor.", "Reads all mod keys."),
                delegate { Speech.Say(Texts.KeyHelp, true); }));
            adv.Children.Add(Back());
            Root.Add(adv);

            // --- Spieleinstellungen, Steuerung, Pflicht-Eintraege, Speichern, Verwerfen
            Root.Add(new Toggle(L.T("Spieleinstellungen für den Mod anpassen", "Adjust game settings for the mod"),
                L.T("An: Der Mod schaltet im Spiel das Dauerfeuer ein, für Controller und Tastatur. Dann schießt dein Schiff von selbst, du musst A nicht gedrückt halten. Die vorherigen Werte merkt sich der Mod. Aus: Er stellt sie wieder her. Änderst du das Dauerfeuer selbst in den Optionen des Spiels unter Steuerung, bleibt deine Wahl.",
                    "On: the mod turns on autofire in the game, for controller and keyboard. Your ship then shoots by itself, you do not have to hold A. The mod remembers the previous values. Off: it restores them. If you change autofire yourself in the game's options under controls, your choice stays."),
                delegate { return S.AdjustGameSettings; }, delegate(bool b) { S.AdjustGameSettings = b; }));
            BuildScene();
            Root.Add(new ActionItem(L.T("Steuerung ansagen", "Announce controls"),
                L.T("Sagt Flugrichtung, Steuerrichtung und die Tasten des Spiels an, dazu die wichtigsten Tasten des Mods.", "Announces the flight direction, the main steering direction and the game's buttons, plus the most important mod keys."),
                delegate { _pendingSample = null; Speech.Say(Controls.Text(true), true); }));
            Root.Add(new ActionItem("Donation",
                L.T("Öffnet die Spendenseite im Browser: buymeacoffee.com/blindretrogamer.", "Opens the donation page in the browser: buymeacoffee.com/blindretrogamer."),
                delegate { OpenUrl(DonationUrl, L.T("die Spendenseite", "the donation page")); }));
            Root.Add(new ActionItem("Accessibility Mods by Grybyx",
                L.T("Öffnet die Seite mit weiteren Zugänglichkeits-Mods im Browser: github.com/grybyx.", "Opens the page with more accessibility mods in the browser: github.com/grybyx."),
                delegate { OpenUrl(ModsUrl, L.T("die Seite mit weiteren Zugänglichkeits-Mods", "the page with more accessibility mods")); }));
            Root.Add(new ActionItem(L.T("Speichern und zum Spiel", "Save and return to the game"),
                L.T("Speichert alle Einstellungen und schließt das Mod-Menü. Gleiche Wirkung wie F11 oder Start am Controller, überall im Menü.",
                    "Saves all settings and closes the mod menu. Same as F11 or Start on the controller, anywhere in the menu."),
                delegate { Close(true); }));
            Root.Add(new ActionItem(L.T("Verwerfen und schließen", "Discard and close"),
                L.T("Stellt alle Werte auf den Stand beim Öffnen zurück und schließt das Menü. Auf der Hauptebene hat B oder die Rücktaste dieselbe Wirkung.",
                    "Restores all values to how they were when the menu opened and closes it. On the main level, B or Backspace does the same."),
                delegate { Close(false); }));
        }

        /// <summary>Auswahl eines Stick-Knopfs, mit Warnung, wenn derselbe Knopf schon eine andere Mod-Funktion hat.</summary>
        private static void AddPadChoice(SubMenu m, string name, string help, Func<int> get, Action<int> set)
        {
            Choice c = new Choice(name, help, delegate { return Texts.PadButtons; }, get, set);
            c.Note = delegate { return PadDuplicateNote(get()); };
            m.Children.Add(c);
        }

        private static string PadDuplicateNote(int value)
        {
            if (value != 1 && value != 2) return string.Empty;
            int count = 0;
            if (S.PadNavigatorButton == value) count++;
            if (S.PadBeaconButton == value) count++;
            if (S.PadStatusButton == value) count++;
            if (S.PadStopSpeech == value) count++;
            if (count < 2) return string.Empty;
            return L.T(" Achtung: Dieser Knopf hat jetzt mehrere Mod-Funktionen gleichzeitig.", " Note: this button now has several mod functions at once.");
        }

        private static void OpenUrl(string url, string what)
        {
            try
            {
                Application.OpenURL(url);
                Log.Write("Browser geöffnet: " + url);
            }
            catch (Exception ex)
            {
                Log.Error("OpenUrl", ex);
                try
                {
                    System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(url);
                    psi.UseShellExecute = true;
                    System.Diagnostics.Process.Start(psi);
                }
                catch (Exception ex2)
                {
                    Log.Error("OpenUrl Process.Start", ex2);
                    Speech.Say(L.T("Der Browser ließ sich nicht öffnen. Die Adresse steht in der Anleitung.", "The browser could not be opened. The address is in the readme."), true);
                    return;
                }
            }
            Speech.Say(L.F("Öffne {0} im Browser. Mit Alt und Tab kommst du zurück ins Spiel.", "Opening {0} in the browser. Alt and Tab brings you back to the game.", what), true);
        }

        /// <summary>Sprache im Menue umgestellt: sofort anwenden und das Menue in der neuen Sprache neu aufbauen.</summary>
        private static void LanguageChanged()
        {
            Language.Update(true);
            Rebuild();
        }

        /// <summary>Menue neu aufbauen und an dieselbe Stelle zurueckkehren.</summary>
        private static void Rebuild()
        {
            List<int> parents = new List<int>(ParentIndex);
            int index = _index;
            Path.Clear();
            ParentIndex.Clear();
            Build();
            List<Item> list = Root;
            foreach (int pi in parents)
            {
                if (pi < 0 || pi >= list.Count) break;
                SubMenu sm = list[pi] as SubMenu;
                if (sm == null) break;
                Path.Add(sm);
                ParentIndex.Add(pi);
                list = sm.Children;
            }
            _index = Mathf.Clamp(index, 0, Items.Count - 1);
        }

        // ------------------------------------------------------------------ Oeffnen und Schliessen

        public static void Open(bool firstStart)
        {
            // beim ersten Start an die Startansage anhaengen, mit F11 sofort sprechen
            OpenWith(firstStart, firstStart ? Texts.FirstStartIntro : L.T("Mod-Menü.", "Mod menu."), !firstStart);
        }

        /// <summary>Nach einem Update mit neuen Eintraegen: Menue einmal mit Hinweis auf das Neue.</summary>
        public static void OpenNews()
        {
            OpenWith(false, Texts.MenuNews, false);
        }

        private static void OpenWith(bool firstStart, string intro, bool interrupt)
        {
            if (_open) return;
            Path.Clear();
            ParentIndex.Clear();
            Build();
            _snapshot = S.Clone();
            _open = true;
            _openedAt = Now;
            _firstStartMode = firstStart;
            _index = 0;
            _pendingSample = null;
            _test = null;
            if (Time.timeScale > 0f)
            {
                _oldTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                _pausedTime = true;
            }
            else
            {
                _pausedTime = false;
            }
            _blockedInput = GameInput.IsActive;
            BlockGame();
            Log.Write("Mod-Menü geöffnet" + (firstStart ? " (erster Start)" : ""));
            Speech.Say(intro + " " + Describe(_index), interrupt);
            if (!firstStart && Scene.UpdateId != null) OfferSceneUpdate(false);
        }

        public static void Close(bool save)
        {
            if (!_open) return;
            _open = false;
            _test = null;
            _pendingSample = null;
            if (!save)
            {
                Settings.Current = _snapshot;
            }
            S.FirstStartDone = true;
            S.MenuVersion = Texts.MenuVersion;
            Settings.Save();
            Language.Update(true);
            Speech.ApplySettings();
            if (_pausedTime && Time.timeScale == 0f) Time.timeScale = _oldTimeScale;
            if (_blockedInput) GameInput.IsActive = true;
            Log.Write("Mod-Menü geschlossen, " + (save ? "gespeichert" : "verworfen"));
            Speech.Say(save ? L.T("Gespeichert. Zurück zum Spiel.", "Saved. Back to the game.") : L.T("Verworfen. Zurück zum Spiel.", "Discarded. Back to the game."), true);
        }

        /// <summary>Haelt das Spiel an, solange das Menue offen ist (jeden Frame aufrufen).</summary>
        public static void BlockGame()
        {
            if (!_open) return;
            if (GameInput.IsActive) GameInput.IsActive = false;
            if (_pausedTime && Time.timeScale != 0f) Time.timeScale = 0f;
        }

        // ------------------------------------------------------------------ Navigation

        private static void Enter(SubMenu m)
        {
            ParentIndex.Add(_index);
            Path.Add(m);
            _index = 0;
            Tones.MenuClick();
            Say(m.Name + ". " + Describe(_index));
        }

        private static void Leave()
        {
            if (Path.Count == 0) return;
            Path.RemoveAt(Path.Count - 1);
            _index = ParentIndex[ParentIndex.Count - 1];
            ParentIndex.RemoveAt(ParentIndex.Count - 1);
            Tones.MenuClick();
            Say((Path.Count == 0 ? L.T("Hauptmenü. ", "Main menu. ") : Path[Path.Count - 1].Name + ". ") + Describe(_index));
        }

        private static string Describe(int i)
        {
            List<Item> items = Items;
            if (i < 0 || i >= items.Count) return string.Empty;
            Item it = items[i];
            string v = it.Value;
            string text = it.Name;
            if (it is SubMenu) text += L.T(", Untermenü", ", submenu");
            if (v != null) text += ": " + v;
            return text + ". " + Texts.Of(i + 1, items.Count);
        }

        /// <summary>Ansage mit anschliessendem Ton des aktuellen Eintrags (Toene lernen).</summary>
        private static void Say(string text)
        {
            Speech.Say(text, true);
            List<Item> items = Items;
            Item it = _index >= 0 && _index < items.Count ? items[_index] : null;
            if (it != null && it.Sample != null && S.MenuSamples)
            {
                _pendingSample = it.Sample;
                _sampleNotBefore = Now + 0.35f;
                _sampleDeadline = Now + 6f;
            }
            else
            {
                _pendingSample = null;
            }
        }

        private static void UpdateSample()
        {
            if (_pendingSample == null) return;
            if (Now < _sampleNotBefore) return;
            if (Speech.IsSpeaking && Now < _sampleDeadline) return;
            Action a = _pendingSample;
            _pendingSample = null;
            try { a(); } catch (Exception ex) { Log.Error("Menü-Ton", ex); }
        }

        // ------------------------------------------------------------------ Tontest

        private static void StartToneTest()
        {
            _test = Tones.All();
            _testIndex = 0;
            _testPhase = 0;
            _testAt = Now;
            _pendingSample = null;
            Speech.Say(L.F("Tontest mit {0} Tönen. Jede Taste bricht ab.", "Tone test with {0} tones. Any key stops it.", _test.Count), true);
            _testAt = Now + 0.4f;
            _testPhase = 1;
            _testIndex = -1;
        }

        private static void UpdateToneTest()
        {
            if (_test == null) return;
            switch (_testPhase)
            {
                case 0:
                    // naechsten Text sagen
                    _testIndex++;
                    if (_testIndex >= _test.Count)
                    {
                        _test = null;
                        Speech.Say(L.T("Tontest fertig. ", "Tone test finished. ") + Describe(_index), true);
                        return;
                    }
                    Speech.Say(_test[_testIndex].Text, true);
                    _testAt = Now + 0.35f;
                    _testPhase = 1;
                    break;
                case 1:
                    // warten, bis die Stimme fertig ist (hoechstens 8 Sekunden)
                    if (Now < _testAt) return;
                    if (Speech.IsSpeaking && Now < _testAt + 8f) return;
                    if (_testIndex < 0) { _testPhase = 0; return; }
                    try { _test[_testIndex].Play(); } catch (Exception ex) { Log.Error("Tontest", ex); }
                    _testAt = Now + _test[_testIndex].Seconds + 0.7f;
                    _testPhase = 2;
                    break;
                default:
                    if (Now >= _testAt) _testPhase = 0;
                    break;
            }
        }

        // ------------------------------------------------------------------ jeden Frame

        public static void Update()
        {
            if (!_open) return;
            BlockGame();

            bool ctrl = S.CtrlStopsSpeech && Keys.CtrlPressedAlone();
            bool padStop = Plugin.PadButton(S.PadStopSpeech);
            if (ctrl || padStop)
            {
                Speech.Stop();
                if (_test != null) { _test = null; Log.Write("Tontest abgebrochen"); }
                _pendingSample = null;
            }

            bool up = Keys.Down(KeyCode.UpArrow) || Pad.Pressed(Pad.Up) || Pad.Pressed(Pad.StickUp);
            bool down = Keys.Down(KeyCode.DownArrow) || Pad.Pressed(Pad.Down) || Pad.Pressed(Pad.StickDown);
            bool left = Keys.Down(KeyCode.LeftArrow) || Pad.Pressed(Pad.Left) || Pad.Pressed(Pad.StickLeft);
            bool right = Keys.Down(KeyCode.RightArrow) || Pad.Pressed(Pad.Right) || Pad.Pressed(Pad.StickRight);
            bool activate = Keys.Down(KeyCode.Return) || Keys.Down(KeyCode.KeypadEnter) || Keys.Down(KeyCode.Space) || Pad.Pressed(Pad.A);
            bool help = Keys.Down(KeyCode.F1) || Pad.Pressed(Pad.Y);
            bool back = Keys.Down(KeyCode.Backspace) || Keys.Down(KeyCode.Escape) || Pad.Pressed(Pad.B);
            bool save = (Keys.Down(KeyCode.F11) && !Keys.Shift) || Pad.Pressed(Pad.Start) || (Plugin.PadLong(S.PadMenuButton) && Now - _openedAt > 0.5f);
            bool home = Keys.Down(KeyCode.Home);
            bool end = Keys.Down(KeyCode.End);

            if (_test != null)
            {
                if (up || down || left || right || activate || help || back || home || end)
                {
                    _test = null;
                    Speech.Say(L.T("Tontest abgebrochen. ", "Tone test stopped. ") + Describe(_index), true);
                    return;
                }
                if (save) { Close(true); return; }
                UpdateToneTest();
                return;
            }

            UpdateSample();

            if (save) { Close(true); return; }
            if (back)
            {
                if (Path.Count > 0) Leave();
                else Close(false);
                return;
            }

            List<Item> items = Items;
            if (up || down)
            {
                int n = _index + (down ? 1 : -1);
                if (n < 0) n = items.Count - 1;
                if (n >= items.Count) n = 0;
                _index = n;
                Tones.MenuClick();
                Say(Describe(_index));
                return;
            }
            if (home) { _index = 0; Say(Describe(_index)); return; }
            if (end) { _index = items.Count - 1; Say(Describe(_index)); return; }

            Item it = items[_index];
            if (left || right)
            {
                _handled = false;
                if (it.Change(right ? 1 : -1))
                {
                    if (_open && !_handled) AnnounceValue(it);
                }
                else
                {
                    Tones.MenuEdge();
                }
                return;
            }
            if (activate)
            {
                bool hasValue = it.Value != null;
                _pendingSample = null;
                _handled = false;
                it.Activate();
                if (_open && hasValue && !_handled)
                {
                    // nach einem Sprachwechsel ist das Menue neu aufgebaut: dann den Eintrag neu beschreiben
                    if (Items.Contains(it)) Speech.Say(it.Name + ": " + it.Value + (it.Note != null ? it.Note() : string.Empty), true);
                    else Say(Describe(_index));
                }
                return;
            }
            if (help)
            {
                _pendingSample = null;
                string h = it.Help ?? it.Name;
                SubMenu sm = it as SubMenu;
                if (sm != null)
                {
                    // Hilfe auf einem Untermenue zaehlt seine Eintraege auf
                    List<string> names = new List<string>();
                    foreach (Item c in sm.Children) names.Add(c.Name);
                    h += L.T(" Einträge: ", " Entries: ") + string.Join(", ", names.ToArray()) + ".";
                }
                Speech.Say(h, true);
            }
        }

        private static void AnnounceValue(Item it)
        {
            string text = it.Value ?? it.Name;
            if (it.Note != null) text += it.Note();
            Speech.Say(text, true);
        }
    }
}
