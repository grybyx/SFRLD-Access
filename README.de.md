# SFRLD-Access – Zugänglichkeits-Mod für Sky Force Reloaded

[English version](README.md)

**SFRLD-Access** (intern „SkyForceAccess“) macht **Sky Force Reloaded** für blinde und sehbehinderte Spielerinnen und Spieler spielbar. Alle Menüs samt Hangar-Shop werden gesprochen, Hinweise und Funksprüche vorgelesen, und Stereotöne führen dich zu Powerups, Astronauten, leuchtenden Flugzeugen und Endgegnern. Wenn du willst, fliegt ein Autopilot das Schiff zum gewählten Ziel.

Version 1.0.0 · Windows · Sprache: Deutsch und Englisch, automatisch passend zum Spiel bzw. zu Windows

**[SFRLD-Access 1.0.0 herunterladen (ZIP)](https://github.com/grybyx/SFRLD-Access/raw/main/download/SFRLD-Access-1.0.0.zip)** · [Installation](#installation)

## Das Spiel

[**Sky Force Reloaded** auf Steam](https://store.steampowered.com/app/667600/Sky_Force_Reloaded/) – von Infinite Dreams, erschienen 2017.

Ein klassischer Arcade-Shooter mit senkrechtem Bildlauf: Du fliegst ein Kampfflugzeug von unten nach oben über 15 Level, schießt Gegnerwellen und große Endgegner ab, sammelst Sterne und rettest Astronauten. Mit den Sternen baust du im Hangar Waffen, Schild, Laser, Megabombe und Magnet aus. Dazu kommen 9 Flugzeuge, 30 Bonuskarten, Techniker, Missionen je Level, Schwierigkeitsgrade von Normal bis Nightmare und ein Koop-Modus für zwei Personen an einem Rechner.

## Was der Mod kann

- **Sprechende Menüs:** Hauptmenü, Optionen, Pausenmenü, Levelauswahl mit Rekord und Medaillen, Schwierigkeitsgrad mit allen Missionen, Hangar mit Stufe, Preis und Sternenstand, Startvorbereitung (Laser, Energieschild, Megabombe) und die Auswertung nach dem Level.
- **Vorlesen:** Meldungen, Lade-Tipps, Tutorial-Hinweise und Funksprüche („Funk: …“, „Endgegner: …“).
- **Peiltöne:** Ein wiederholter Ton führt dich zum nächsten Ziel. Die Seite hörst du in Stereo, die Tonhöhe sagt oben oder unten, das Tempo die Entfernung. Ist das Ziel genau mittig, kommt ein heller Zusatzton: jetzt einsammeln.
- **Navigator auf Abruf:** Du wählst Astronaut, leuchtendes Flugzeug oder Powerup, bestätigst, und der Mod führt dich genau zu diesem einen Ziel. Danach endet die Führung von selbst.
- **Autopilot (abschaltbar):** Der Navigator fliegt das Schiff selbst hin und bleibt über einem Astronauten, bis er gerettet ist. Sobald du lenkst, steuerst du wieder selbst.
- **Ansagen im Flug:** neue Powerups und Astronauten mit Richtung, Eingesammeltes, Fortschritt der Rettung, kritische Energie, Treffer, Endgegner mit drei Viertel, Hälfte und einem Viertel Energie, erfüllte und verfehlte Missionen.
- **Erleichterungen**, standardmäßig aus: Schutz vor Schaden (halber Schaden oder unverwundbar) und Spielgeschwindigkeit 50 bis 100 Prozent.
- **Weitere Töne:** Rand-Rauschen, wenn das Schiff am Bildschirmrand anstößt; auf Wunsch ein Ton bei jedem Abschuss.
- **Mod-Pause F4:** hält das Spiel überall an, auch im Intro-Flug, in dem das Spiel selbst keine Pause kennt.
- **Eigene Sprachausgabe:** 32-Bit-SAPI mit eigener Stimme je Sprache. Ein Screenreader ist nicht nötig, darf aber laufen.

## Sprache

Der Mod spricht die Sprache des Spiels: Deutsch, wenn Sky Force auf Deutsch gestellt ist, Englisch bei Englisch und allen anderen Sprachen. Bis das Spiel seine Sprache geladen hat, gilt die Sprache von Windows. Wer außerhalb Deutschlands spielt, bekommt also schon beim ersten Start ein englisches Mod-Menü.

Für jede Sprache nimmt der Mod eine passende installierte Stimme. Im Mod-Menü kannst du die Sprache auch fest einstellen und die Stimme wählen.

Die Skripte `mod_install.bat`, `mod_uninstall.bat` und `mod_collect_data.bat` sprechen und schreiben in der Anzeigesprache von Windows.

## Voraussetzungen

- Sky Force Reloaded für Windows (Steam). Getestet mit der 32-Bit-Fassung auf Unity 5.5.
- Windows 10 oder 11 mit .NET Framework 4. Das ist bei Windows dabei.
- Eine SAPI-Stimme, zum Beispiel Microsoft Hedda (Deutsch) oder David/Zira (Englisch). Auch die sind bei Windows dabei.
- Empfohlen: ein Xbox-kompatibler Controller.

## Installation

1. Lade **[SFRLD-Access-1.0.0.zip](https://github.com/grybyx/SFRLD-Access/raw/main/download/SFRLD-Access-1.0.0.zip)** herunter (liegt im Ordner [`download`](download) dieses Repositorys) und entpacke sie.
2. Öffne den Spielordner: in Steam in der Bibliothek Rechtsklick auf Sky Force Reloaded, dann „Verwalten“ und „Lokale Dateien durchsuchen“. Meist ist das `C:\Program Files (x86)\Steam\steamapps\common\Sky Force Reloaded`.
3. Kopiere **alles aus dem Ordner `GameFolder`** der ZIP in den Spielordner. Bei Nachfragen „Ersetzen“ wählen.
4. Doppelklicke im Spielordner auf **`mod_install.bat`**. Das baut den Mod mit dem C#-Compiler von Windows und dauert ein paar Sekunden. Am Ende sagt Windows „erfolgreich installiert“.
5. Starte Sky Force Reloaded. Nach ein paar Sekunden meldet sich der Mod, beim ersten Mal öffnet sich das Einrichtungsmenü. Das Spiel wartet so lange.

**Nach jedem Update** die neuen Dateien wieder drüberkopieren und `mod_install.bat` noch einmal starten. Deine Einstellungen bleiben erhalten.

Warum ein Bauschritt? Der Mod wird auf deinem Rechner gegen genau deine Spielversion übersetzt. So laufen keine fremden, vorgefertigten Programmdateien, und der Quellcode liegt offen bei.

## Deinstallation

Beende Sky Force und doppelklicke im Spielordner auf **`mod_uninstall.bat`**. Bestätige mit J, bei englischem Windows mit Y; N bricht ab.

Entfernt werden der Mod mit Einstellungen und Protokollen, BepInEx (`winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `changelog.txt`, Ordner `BepInEx`), die Datensammel-Dateien, `mod_install.bat` und zum Schluss die Datei selbst. Liegen weitere BepInEx-Mods im Ordner `BepInEx\plugins`, bleibt BepInEx erhalten. Das Spiel und deine Spielstände bleiben unberührt.

Schnell abschalten ohne Deinstallation: `winhttp.dll` im Spielordner umbenennen oder löschen.

## Das Mod-Menü (F11)

Beim ersten Start öffnet es sich von selbst, später mit F11. Solange es offen ist, steht das Spiel still.

| Taste | Controller | Wirkung |
|---|---|---|
| Pfeil hoch, runter | Steuerkreuz, linker Stick | Eintrag wählen |
| Pfeil links, rechts | Steuerkreuz | Wert ändern |
| Eingabe, Leertaste | A | Untermenü öffnen, umschalten |
| F1 | Y | Eintrag erklären |
| Rücktaste, Escape | B | eine Ebene zurück, auf der Hauptebene verwerfen |
| F11 | Start | speichern und schließen |
| Strg | | Sprache stoppen |

Gehört zu einem Eintrag ein Ton, spielt ihn das Menü nach der Ansage vor.

Untermenüs:
- **Sprache und Stimme**
- **Vorlesen**
- **Peiltöne und Navigator**
- **Ansagen und Töne im Flug**
- **Töne und Lautstärke** – mit „Alle Töne vorspielen“
- **Controller**
- **Erleichterungen**
- **Erweitert**

Danach folgen „Donation“, „Accessibility Mods by Grybyx“, „Speichern und zum Spiel“ sowie „Verwerfen und schließen“.

## Tasten im Spiel

| Taste | Wirkung |
|---|---|
| F1 | Tastenhilfe |
| F2 | ganzen Bildschirm vorlesen |
| F3 | gewählten Menüeintrag wiederholen |
| F4 | Mod-Pause: anhalten und fortsetzen |
| F5 | Status: Energie, Sterne, Astronauten, Punkte, Endgegner, aktive Erleichterungen |
| Umschalt+F5 | was zu sehen ist, mit Richtung |
| F6 / Umschalt+F6 | Peiltöne an/aus / Peiltöne vorspielen |
| F7 / Umschalt+F7 | schneller / langsamer sprechen |
| F8 | Navigator: Ziel wählen (Astronaut, leuchtendes Flugzeug, Powerup) |
| Umschalt+F8 | Navigator: hinführen; noch einmal drücken bricht ab |
| Strg+F8 | Ziel der Dauer-Peiltöne wechseln |
| F9 | letzte Ansage wiederholen |
| F10 oder Strg | Sprache stoppen |
| F11 | Mod-Menü |
| Strg+F12 | Bildschirm ins Protokoll schreiben, für Fehlerberichte |

**Controller:**
- **RB** (PlayStation R1) wählt das Navigator-Ziel reihum.
- **Linken Stick kurz drücken** (L3) startet die Führung. Läuft sie schon, sagt L3 die Richtung an. Etwa eine Sekunde halten bricht ab.
- Für Peiltöne an/aus, Status und Sprache stoppen kannst du im Mod-Menü L3 oder R3 zuweisen.

Das Spiel selbst belegt: A Feuer, Y Laser, X Energieschild, B Megabombe, LT und LB Fury.

## Die Töne

- **Seite:** Der Ton kommt von der Seite des Ziels.
- **Tonhöhe:** Mittelton heißt auf deiner Höhe, höher heißt das Ziel liegt oberhalb, tiefer unterhalb.
- **Tempo:** schneller heißt näher.
- **Heller Zusatzton:** genau mittig, jetzt einsammeln.
- **Zielarten:** Powerup klingt wie ein Dreieckston, ein Astronaut wie ein weicher Doppelton, ein leuchtendes Flugzeug wie ein heller Glockenton, ein Endgegner wie ein tiefer Rechteckton, ein Stern kurz und hell.
- **Navigator:** Gleitet der Ton nach oben, flieg höher, gleitet er nach unten, flieg tiefer. Ein gerader Ton heißt, die Höhe stimmt. Ein heller Doppelton heißt, du bist auf dem Ziel.
- **Alle Töne lernen:** Im Mod-Menü unter „Töne und Lautstärke“ den Eintrag „Alle Töne vorspielen“ wählen. Er erklärt jeden Ton in einem Satz.

## Fehler melden

Nach dem Spielen im Spielordner `mod_collect_data.bat` doppelklicken. Auf dem Desktop liegt dann `SkyForceAccess_Daten_<Datum>_<Uhrzeit>.zip`. Drin sind nur Protokolle und Einstellungen des Mods und von BepInEx sowie gegebenenfalls Absturzberichte des Spiels.

Bitte als [Issue](https://github.com/grybyx/SFRLD-Access/issues) mit einem Satz anhängen, was passiert ist.

## Technik

- **Mod-Lader:** [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.23.2 x86. Das Spiel läuft mit Unity 5.5.6, 32 Bit, Mono.
- **Sprachserver:** `SkyForceAccessSpeech.exe`, 32 Bit, mit SAPI und eigenem Ton-Mixer. Er läuft als eigener Prozess, ein Fehler dort bringt das Spiel nicht zum Absturz.
- **Erleichterungen und Autopilot:** Harmony-Prefixe vor `Player.TakeDamage` und `Player.UpdateFlying`.
- **Quellcode:** Mod in `src/Mod`, Sprachserver in `src/Speech`. Im Release liegt er unter `BepInEx\plugins\SkyForceAccess\src`.
- **Release-ZIP:** `python tools/build_release.py <entpackter Ordner von BepInEx 5.4.23.2 win_x86>` schreibt `dist/SFRLD-Access-<Version>.zip`. Entwicklerstand: [docs/DEVELOPMENT.de.md](docs/DEVELOPMENT.de.md).

## Unterstützen

- [Donation (Buy me a coffee)](https://buymeacoffee.com/blindretrogamer/)
- [Weitere Accessibility Mods by Grybyx](https://github.com/grybyx/)

## Lizenz

Der Mod steht unter der [GNU Affero General Public License v3.0](LICENSE). Mitgelieferte Fremdkomponenten (BepInEx, HarmonyX, MonoMod, Mono.Cecil) behalten ihre eigenen Lizenzen, siehe [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

Sky Force Reloaded ist ein Spiel von Infinite Dreams. Dieser Mod ist ein inoffizielles Fanprojekt und nicht mit Infinite Dreams verbunden. Er enthält keine Dateien des Spiels.

Versionsgeschichte: [CHANGELOG.md](CHANGELOG.md)
