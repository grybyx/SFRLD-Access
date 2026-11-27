using System;
using System.Collections.Generic;

namespace SkyForceAccess
{
    /// <summary>
    /// Alle Toene an einer Stelle. Regeln: Stereo = Seite, hoeher = oberhalb, schneller = naeher,
    /// steigend = gut/geschafft, fallend = weg/vorbei/Gefahr. Rechteck und Rauschen nur fuer Warnungen.
    /// </summary>
    internal static class Tones
    {
        public const int Sine = 0;
        public const int Triangle = 1;
        public const int Square = 2;
        public const int Noise = 3;
        public const int Bell = 4;

        /// <summary>Mittelton der Peiltoene: Ziel auf gleicher Hoehe wie das Schiff.</summary>
        public const float Center = 660f;

        public static float Semi(float baseFreq, float semitones)
        {
            return baseFreq * (float)Math.Pow(2.0, semitones / 12.0);
        }

        public static void MenuClick()
        {
            Speech.Tone(1000f, 12f, 0f, 0.35f, Sine);
        }

        public static void MenuEdge()
        {
            Speech.Tone(300f, 40f, 0f, 0.4f, Triangle);
        }

        public static void Damage(float pan)
        {
            Speech.Tone(180f, 150f, pan, 0.8f, Square, 120f, 0f);
        }

        public static void Heal()
        {
            Speech.Tone(500f, 180f, 0f, 0.6f, Sine, 900f, 0f);
        }

        /// <summary>Tiefer Doppelpuls: Energie kritisch.</summary>
        public static void Critical()
        {
            Speech.Tone(110f, 140f, 0f, 1.0f, Sine);
            Speech.Tone(110f, 140f, 0f, 1.0f, Sine, 110f, 230f);
        }

        /// <summary>Powerup eingesammelt: steigender Zweiklang.</summary>
        public static void Collected(float pan)
        {
            Speech.Tone(784f, 70f, pan, 0.7f, Sine);
            Speech.Tone(1175f, 110f, pan, 0.7f, Sine, 1175f, 70f);
        }

        public static void PowerupAppears(float pan, float semitones)
        {
            float f = Semi(Center, semitones);
            Speech.Tone(f, 60f, pan, 0.6f, Triangle, f * 1.5f, 0f);
        }

        public static void GlowingAppears(float pan, float semitones)
        {
            float f = Semi(Center * 2f, semitones);
            Speech.Tone(f, 300f, pan, 0.8f, Bell);
            Speech.Tone(f * 1.25f, 300f, pan, 0.6f, Bell, f * 1.25f, 120f);
        }

        /// <summary>
        /// Navigator-Fuehrungston. Stereo = Seite. vertical: -1..1, Gleitton nach oben heisst
        /// "hoeher fliegen", nach unten "tiefer fliegen", 0 = Hoehe stimmt (gerader Ton).
        /// onTarget: genau drauf, heller Doppelton.
        /// </summary>
        public static void NavGuide(int kind, float pan, float vertical, bool onTarget)
        {
            float f = Center;
            int wave = kind == 1 ? Sine : (kind == 4 ? Sine : Triangle);
            if (kind == 4) f = Center * 1.5f;
            if (onTarget)
            {
                Speech.Tone(f * 2f, 70f, pan, 0.6f, Sine);
                Speech.Tone(f * 3f, 70f, pan, 0.45f, Sine, f * 3f, 80f);
                return;
            }
            float end = f * (float)Math.Pow(2.0, vertical);
            Speech.Tone(f, 120f, pan, 0.8f, wave, end, 0f);
        }

        /// <summary>Navigator: kurzer weicher Doppelton, Ziel noch nicht im Bild (kommt von oben).</summary>
        public static void NavigatorAhead(float pan)
        {
            Speech.Tone(Semi(Center, 14f), 70f, pan, 0.5f, Sine, Semi(Center, 9f), 0f);
        }

        public static void HumanAppears(float pan, float semitones)
        {
            float f = Semi(Center, semitones);
            Speech.Tone(f, 50f, pan, 0.6f, Sine);
            Speech.Tone(f, 50f, pan, 0.6f, Sine, f, 90f);
            Speech.Tone(f, 50f, pan, 0.6f, Sine, f, 180f);
        }

        public static void HumanSaved()
        {
            Speech.Tone(523f, 160f, 0f, 0.7f, Sine, 1046f, 0f);
            Speech.Tone(1568f, 160f, 0f, 0.6f, Sine, 1568f, 150f);
        }

        public static void HumanLost()
        {
            Speech.Tone(500f, 350f, 0f, 0.6f, Triangle, 220f, 0f);
        }

        /// <summary>Rettung laeuft: Tonhoehe steigt mit dem Fortschritt.</summary>
        public static void RescueProgress(float progress01)
        {
            float f = 400f + 800f * Math.Max(0f, Math.Min(1f, progress01));
            Speech.Tone(f, 45f, 0f, 0.45f, Sine);
        }

        /// <summary>Rettung unterbrochen, Schiff zu weit weg.</summary>
        public static void RescueOutOfRange(float pan)
        {
            Speech.Tone(700f, 120f, pan, 0.55f, Triangle, 450f, 0f);
        }

        public static void BossAppears()
        {
            Speech.Tone(220f, 400f, 0f, 0.7f, Square, 110f, 0f);
        }

        public static void BossKilled()
        {
            Speech.Tone(392f, 120f, 0f, 0.7f, Sine);
            Speech.Tone(523f, 120f, 0f, 0.7f, Sine, 523f, 120f);
            Speech.Tone(784f, 260f, 0f, 0.7f, Sine, 784f, 240f);
        }

        public static void MissionDone()
        {
            Speech.Tone(660f, 90f, 0f, 0.6f, Sine);
            Speech.Tone(990f, 140f, 0f, 0.6f, Sine, 990f, 90f);
        }

        public static void MissionFailed()
        {
            Speech.Tone(440f, 120f, 0f, 0.6f, Triangle);
            Speech.Tone(330f, 200f, 0f, 0.6f, Triangle, 330f, 120f);
        }

        public static void ShipDestroyed()
        {
            Speech.Tone(400f, 600f, 0f, 0.8f, Noise, 80f, 0f);
        }

        /// <summary>
        /// Peilton. kind 0 Powerup (Dreieck), 1 Astronaut (Sinus, doppelt), 2 Endgegner (Rechteck, tief), 3 Stern (kurzer Sinus).
        /// aligned = Ziel liegt mittig, Einsammeln moeglich.
        /// </summary>
        public static void Beacon(int kind, float pan, float semitones, bool aligned, bool reference)
        {
            if (reference)
            {
                Speech.Tone(Center, 25f, 0f, 0.25f, Sine);
            }
            float delay = reference ? 70f : 0f;
            float f = Semi(Center, semitones);
            switch (kind)
            {
                case 1:
                    Speech.Tone(f, 45f, pan, 0.75f, Sine, f, delay);
                    Speech.Tone(f, 45f, pan, 0.75f, Sine, f, delay + 75f);
                    break;
                case 2:
                    Speech.Tone(f * 0.5f, 90f, pan, 0.45f, Square, f * 0.5f, delay);
                    break;
                case 3:
                    Speech.Tone(f * 1.5f, 25f, pan, 0.4f, Sine, f * 1.5f, delay);
                    break;
                case 4:
                    // leuchtendes Flugzeug: heller Glockenton eine Oktave ueber dem Mittelton
                    Speech.Tone(f * 2f, 260f, pan, 0.8f, Bell, f * 2f, delay);
                    break;
                default:
                    Speech.Tone(f, 60f, pan, 0.75f, Triangle, f, delay);
                    break;
            }
            if (aligned)
            {
                // heller Zusatzton eine Oktave darueber: "jetzt mittig"
                Speech.Tone(f * 2f, 40f, pan, 0.45f, Sine, f * 2f, delay + 20f);
            }
        }
            /// <summary>Schiff stoesst an den Bildschirmrand. side: 0 links, 1 rechts, 2 oben, 3 unten.</summary>
        public static void Edge(int side)
        {
            float pan = side == 0 ? -1f : (side == 1 ? 1f : 0f);
            float f = side == 2 ? 3200f : (side == 3 ? 500f : 1500f);
            Speech.Tone(f, 70f, pan, 0.5f, Noise);
        }

        /// <summary>Gegner abgeschossen: kurzer fallender Dreiton von der Seite des Gegners.</summary>
        public static void Kill(float pan)
        {
            Speech.Tone(1568f, 30f, pan, 0.3f, Sine);
            Speech.Tone(1175f, 30f, pan, 0.3f, Sine, 1175f, 35f);
            Speech.Tone(784f, 45f, pan, 0.3f, Sine, 784f, 70f);
        }

        /// <summary>Ein Ton mit Erklaerung, fuer den Tontest im Mod-Menue.</summary>
        internal sealed class Sample
        {
            public string De;
            public string En;
            public Action Play;
            public float Seconds;
            public Sample(string de, string en, float seconds, Action play)
            {
                De = de; En = en; Seconds = seconds; Play = play;
            }
            public string Text { get { return L.En ? En : De; } }
        }

        /// <summary>Alle Toene des Mods mit ihrer Bedeutung, in der Reihenfolge des Tontests.</summary>
        public static List<Sample> All()
        {
            List<Sample> l = new List<Sample>();
            l.Add(new Sample("Mittelton. Ein Ziel auf genau dieser Tonhöhe ist auf deiner Höhe.", "Middle tone. A target at exactly this pitch is level with you.", 0.4f,
                delegate { Speech.Tone(Center, 200f, 0f, 0.7f, Sine); }));
            l.Add(new Sample("Peilton Powerup, ein Dreieckston.", "Guide tone for a power-up, a triangle tone.", 0.4f,
                delegate { Beacon(0, 0f, 0f, false, false); }));
            l.Add(new Sample("Peilton Astronaut, ein weicher Doppelton.", "Guide tone for an astronaut, a soft double tone.", 0.4f,
                delegate { Beacon(1, 0f, 0f, false, false); }));
            l.Add(new Sample("Peilton leuchtendes Flugzeug, ein heller Glockenton.", "Guide tone for a glowing plane, a bright bell.", 0.6f,
                delegate { Beacon(4, 0f, 0f, false, false); }));
            l.Add(new Sample("Peilton Stern, kurz und hell.", "Guide tone for a star, short and bright.", 0.3f,
                delegate { Beacon(3, 0f, 0f, false, false); }));
            l.Add(new Sample("Orientierung beim Endgegner, ein tiefer Rechteckton.", "Boss orientation, a low square tone.", 0.4f,
                delegate { Beacon(2, 0f, 0f, false, false); }));
            l.Add(new Sample("Ziel genau mittig: heller Zusatzton. Jetzt einsammeln.", "Target centred: bright extra tone. Collect now.", 0.4f,
                delegate { Beacon(0, 0f, 0f, true, false); }));
            l.Add(new Sample("Ziel links und höher.", "Target to the left and higher.", 0.4f,
                delegate { Beacon(0, -0.8f, 7f, false, false); }));
            l.Add(new Sample("Ziel rechts und tiefer.", "Target to the right and lower.", 0.4f,
                delegate { Beacon(0, 0.8f, -7f, false, false); }));
            l.Add(new Sample("Navigator: Ton gleitet nach oben, höher fliegen.", "Navigator: tone glides up, fly higher.", 0.4f,
                delegate { NavGuide(1, 0f, 0.7f, false); }));
            l.Add(new Sample("Navigator: Ton gleitet nach unten, tiefer fliegen.", "Navigator: tone glides down, fly lower.", 0.4f,
                delegate { NavGuide(1, 0f, -0.7f, false); }));
            l.Add(new Sample("Navigator: gerader Ton, die Höhe stimmt, nur noch zur Seite.", "Navigator: straight tone, height is right, only move sideways.", 0.4f,
                delegate { NavGuide(1, -0.6f, 0f, false); }));
            l.Add(new Sample("Navigator: heller Doppelton, du bist genau auf dem Ziel.", "Navigator: bright double tone, you are right on target.", 0.4f,
                delegate { NavGuide(1, 0f, 0f, true); }));
            l.Add(new Sample("Navigator: Ziel noch nicht im Bild, es kommt von oben.", "Navigator: target not on screen yet, it is coming from above.", 0.4f,
                delegate { NavigatorAhead(0f); }));
            l.Add(new Sample("Ein Powerup taucht auf.", "A power-up appears.", 0.3f,
                delegate { PowerupAppears(0f, 0f); }));
            l.Add(new Sample("Ein Astronaut taucht auf.", "An astronaut appears.", 0.4f,
                delegate { HumanAppears(0f, 0f); }));
            l.Add(new Sample("Ein leuchtendes Flugzeug taucht auf.", "A glowing plane appears.", 0.6f,
                delegate { GlowingAppears(0f, 0f); }));
            l.Add(new Sample("Eingesammelt.", "Collected.", 0.3f,
                delegate { Collected(0f); }));
            l.Add(new Sample("Rettung läuft, der Ton steigt mit dem Fortschritt.", "Rescue in progress, the tone rises with progress.", 0.9f,
                delegate
                {
                    for (int i = 0; i < 5; i++) Speech.Tone(400f + 200f * i, 45f, 0f, 0.45f, Sine, 400f + 200f * i, i * 150f);
                }));
            l.Add(new Sample("Rettung unterbrochen, du bist zu weit weg.", "Rescue interrupted, you are too far away.", 0.3f,
                delegate { RescueOutOfRange(0f); }));
            l.Add(new Sample("Astronaut gerettet.", "Astronaut rescued.", 0.5f,
                delegate { HumanSaved(); }));
            l.Add(new Sample("Astronaut verloren.", "Astronaut lost.", 0.5f,
                delegate { HumanLost(); }));
            l.Add(new Sample("Schaden, dein Schiff wurde getroffen.", "Damage, your ship was hit.", 0.3f,
                delegate { Damage(0f); }));
            l.Add(new Sample("Energie steigt, Reparatur.", "Energy rises, repair.", 0.3f,
                delegate { Heal(); }));
            l.Add(new Sample("Energie kritisch, kommt alle zweieinhalb Sekunden.", "Energy critical, repeats every two and a half seconds.", 0.5f,
                delegate { Critical(); }));
            l.Add(new Sample("Schiff zerstört.", "Ship destroyed.", 0.7f,
                delegate { ShipDestroyed(); }));
            l.Add(new Sample("Rand-Rauschen: Du stößt links an den Bildschirmrand.", "Edge noise: you hit the left edge of the screen.", 0.2f,
                delegate { Edge(0); }));
            l.Add(new Sample("Rand-Rauschen: rechter Rand.", "Edge noise: right edge.", 0.2f,
                delegate { Edge(1); }));
            l.Add(new Sample("Rand-Rauschen: oberer Rand, hell.", "Edge noise: top edge, bright.", 0.2f,
                delegate { Edge(2); }));
            l.Add(new Sample("Rand-Rauschen: unterer Rand, dumpf.", "Edge noise: bottom edge, dull.", 0.2f,
                delegate { Edge(3); }));
            l.Add(new Sample("Abschuss, falls eingeschaltet.", "Enemy shot down, if turned on.", 0.2f,
                delegate { Kill(0f); }));
            l.Add(new Sample("Endgegner erscheint.", "Boss appears.", 0.5f,
                delegate { BossAppears(); }));
            l.Add(new Sample("Endgegner besiegt.", "Boss defeated.", 0.7f,
                delegate { BossKilled(); }));
            l.Add(new Sample("Mission erfüllt.", "Mission accomplished.", 0.3f,
                delegate { MissionDone(); }));
            l.Add(new Sample("Mission verfehlt.", "Mission failed.", 0.4f,
                delegate { MissionFailed(); }));
            l.Add(new Sample("Menü: Blättern.", "Menu: moving.", 0.1f,
                delegate { MenuClick(); }));
            l.Add(new Sample("Menü: Ende der Liste oder Wert lässt sich nicht weiter ändern.", "Menu: end of list or value cannot change further.", 0.1f,
                delegate { MenuEdge(); }));
            return l;
        }
    }
}
