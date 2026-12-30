# SFRLD-Access – Accessibility mod for Sky Force Reloaded

English first · [Deutsch weiter unten](#deutsch)

**SFRLD-Access** (internal name "SkyForceAccess") makes **Sky Force Reloaded** playable for blind and visually impaired players. Every menu, including the hangar shop, is spoken. Hints and radio messages are read aloud, and stereo tones guide you to power-ups, astronauts, glowing planes and bosses. On request, an autopilot flies your ship to the chosen target.

Version 1.1.0 · Windows · English and German, picked automatically from the game or Windows

**[Download SFRLD-Access 1.1.0 (ZIP)](https://github.com/grybyx/SFRLD-Access/raw/main/download/SFRLD-Access-1.1.0.zip)** · [Releases](https://github.com/grybyx/SFRLD-Access/releases) · [Installation](#installation)

## New in version 1.1.0

- **On Demand Scene Description (new, optional):** at the press of a key the game pauses and an AI on your own PC describes the picture. Off by default; see [below](#on-demand-scene-description).
- The mod now comes ready to use. No build step any more: copy the files and play.
- Assists are separate switches that can be combined freely: Invulnerable, Half damage and the new Never die (energy never drops below 1 percent). Your previous choice is kept.
- Autopilot: it starts once the stick is at rest after confirming, and any movement of your own ends it for that target; the tones keep guiding you.
- Every tone group has its own volume (0 to 200 percent): guide tones, navigator, event tones, warnings, edge noise, kill tone, menu clicks.
- Controls announcement: on your first flight the mod pauses the game and tells you the flight direction, the main steering direction and the buttons. Available any time on the main level of the mod menu and with F1.
- Holding the right stick (R3) for about a second opens the mod menu; holding it again saves and closes it.
- "Adjust game settings for the mod" turns on the game's own autofire, so you do not have to hold A. The original values are restored when you turn it off.
- Fixes: version 1.0.0 did not build because of an error in the autopilot code; stage selection no longer starts with a number-only announcement; boss health announcements no longer pile up after a mega bomb.

## About the game

[**Sky Force Reloaded** on Steam](https://store.steampowered.com/app/667600/Sky_Force_Reloaded/) – by Infinite Dreams, released 2017.

A classic vertically scrolling arcade shoot 'em up. You fly a fighter plane up the screen through 15 stages, shooting down enemy waves and huge bosses, collecting stars and rescuing astronauts. In the hangar you spend the stars on upgrades for your guns, shield, laser, mega bomb and magnet. There are also 9 planes, 30 bonus cards, technicians, four missions in every stage, difficulty levels from Normal to Nightmare, and local co-op for two players.

## Features

- **Talking menus:** main menu, options, pause menu, stage selection with record and medals, difficulty with all missions, hangar with level, price and star balance, launch preparation (laser, energy shield, mega bomb), and the stage summary.
- **Reading:** messages, loading tips, tutorial hints and radio messages ("Radio: …", "Boss: …").
- **Guide tones:** a repeating tone leads you to the nearest target. You hear the side in stereo, pitch tells you above or below, and speed tells you the distance. When the target is right in the centre, a bright extra tone means: collect now.
- **On-demand navigator:** choose astronaut, glowing plane or power-up, confirm, and the mod guides you to exactly that one target. Guidance ends by itself when you get there.
- **Autopilot:** while the navigator guides you, the ship flies there by itself and stays over an astronaut until it is rescued. Your own steering ends it.
- **In-flight announcements:** new power-ups and astronauts with direction, collected items, rescue progress, critical energy, hits, the boss at three quarters, half and one quarter health, and missions accomplished or failed.
- **Assists**, each a separate switch and off by default: invulnerable, half damage, never die, game speed from 50 to 100 percent.
- **More tones:** edge noise when the ship hits the edge of the screen, and an optional tone for every kill.
- **Controls announcement** on the first flight and on request.
- **Mod pause on F4:** pauses the game anywhere, even in the intro flight, where the game itself has no pause.
- **Own speech output:** 32-bit SAPI with a voice per language. No screen reader is needed, but one may run.

## On Demand Scene Description

An AI on your own PC describes what is on screen. No picture is sent to the internet, no account or key is needed, and it costs nothing.

1. In the mod menu, on the main level, turn on "On Demand Scene Description".
2. Choose a model: **LFM3**, 1.25 GB, faster, recognition errors are quite possible; or **Qwen**, 3.3 GB, more accurate, but slower depending on your PC.
3. Confirm the download and accept the model's license. You can keep playing during the download. The mod reports every 25 percent, tests the AI and tells you when it is ready.
4. In the game: **Shift+F11**, or on the controller press both sticks and then add LB and RB. The game pauses, the description is spoken sentence by sentence, and any key continues. F9 or R3 repeats, Control only stops the speech.

- The AI can be wrong. The mod's own tones and announcements, which come from the game's data, are what counts.
- All mods by Grybyx share one copy in `%LOCALAPPDATA%\Grybyx\SceneAI` (or on another drive if space is short). Uninstalling this mod leaves it in place; "Delete the AI files" under "Set up scene description" removes it for all mods.
- Tested model versions come from the catalog at [github.com/grybyx/SceneAI](https://github.com/grybyx/SceneAI). The mod looks there at most once every 7 days, only while the feature is on, and never downloads a new version without asking. You can turn the check off.
- Needs 64-bit Windows and about 2.6 GB (LFM3) or 6 GB (Qwen) of free memory while describing.

## Language

The mod speaks the game's language: German if Sky Force is set to German, and English for English and every other language. Until the game has loaded its language, the Windows display language applies, so players outside German-speaking countries get an English mod menu on the very first start. The mod picks an installed voice for each language. In the mod menu you can also fix the language and choose the voice.

The scripts `mod_install.bat`, `mod_uninstall.bat` and `mod_collect_data.bat` speak and write in the Windows display language.

## Requirements

- Sky Force Reloaded for Windows (Steam), 32-bit build on Unity 5.5.
- Windows 10 or 11 with .NET Framework 4, which comes with Windows.
- A SAPI voice, for example Microsoft David or Zira (English) or Hedda (German). These also come with Windows.
- Recommended: an Xbox-compatible controller.

## Installation

1. Download `SFRLD-Access-1.1.0.zip` and unpack it.
2. Open the game folder: in your Steam library, right-click Sky Force Reloaded, then choose "Manage" and "Browse local files". It is usually `C:\Program Files (x86)\Steam\steamapps\common\Sky Force Reloaded`.
3. Copy **everything inside the `GameFolder` folder** of the ZIP into the game folder. Choose "Replace" if asked.
4. Optional, recommended after an update: double-click **`mod_install.bat`** in the game folder. It removes files of older versions and checks that everything is in place.
5. Start Sky Force Reloaded. After a few seconds the mod speaks. On the first start the setup menu opens, and the game waits until you save.

## Uninstall

Close Sky Force and double-click **`mod_uninstall.bat`** in the game folder. Confirm with Y (J on German Windows); N cancels. It removes the mod with its settings and logs, BepInEx (unless other BepInEx mods are installed), the data collector files, `mod_install.bat` and finally itself. The game and your save games stay untouched. Quick way: delete `winhttp.dll`, and the mod is off.

## The mod menu (F11 or hold R3)

| Key | Controller | Action |
|---|---|---|
| Up, Down | D-pad, left stick | choose an entry |
| Left, Right | D-pad | change the value |
| Enter, Space | A | open a submenu, toggle |
| F1 | Y | explain the entry; on a submenu, list its entries |
| Backspace, Escape | B | back one level; on the main level, discard |
| F11 | Start, or hold R3 | save and close |
| Control | | stop speech |

Main level: Language and voice, Reading, Guide tones and navigator, In-flight announcements and tones, Tones and volume, Controller, Assists, Advanced, Adjust game settings for the mod, On Demand Scene Description, Set up scene description, Announce controls, Donation, Accessibility Mods by Grybyx, Save, Discard. When an entry has a tone, the menu plays it after the announcement. "Play all tones" under Tones and volume explains every tone.

## Keys in the game

| Key | Action |
|---|---|
| F1 | controls and key help |
| F2 | read the whole screen |
| F3 | repeat the selected menu entry |
| F4 | mod pause: pause and resume |
| F5 | status: energy, stars, astronauts, points, boss, active assists |
| Shift+F5 | what is on screen, with directions |
| F6 / Shift+F6 | guide tones on/off / play the guide tones |
| F7 / Shift+F7 | speak faster / slower |
| F8 | navigator: choose target (astronaut, glowing plane, power-up) |
| Shift+F8 | navigator: guide me there; press again to cancel |
| Ctrl+F8 | change the target of the continuous guide tones |
| F9 | repeat the last announcement |
| F10 or Control | stop speech |
| F11 | mod menu |
| Shift+F11 | describe the scene, if turned on |
| Ctrl+F12 | write the screen to the log, for bug reports |

**Controller:** RB (R1) cycles the navigator targets. A short press on the left stick (L3) starts the guidance or, while it runs, tells the direction; holding it cancels. Holding the right stick (R3) opens the mod menu. Both sticks plus LB and RB describe the scene. Further stick buttons can be assigned in the mod menu. The game itself uses A fire, Y laser, X energy shield, B mega bomb, LT and LB fury, Start pause.

## The tones

- **Side:** the tone comes from the side of the target. **Pitch:** middle pitch means level with you, higher means above, lower means below. **Speed:** faster means closer. **Bright extra tone:** right in the centre, collect now.
- **Target types:** power-up triangle tone, astronaut soft double tone, glowing plane bright bell, boss low square tone, star short and bright.
- **Navigator:** gliding up means fly higher, gliding down fly lower, straight means the height is right, a bright double tone means you are on the target.

## Online play

Sky Force Reloaded has no online multiplayer; it has online leaderboards. The mod only reads the game and changes local input. Assists such as Invulnerable may affect your scores; use them at your own discretion.

## Reporting problems

After playing, double-click `mod_collect_data.bat` in the game folder. A file `SkyForceAccess_Data_<date>_<time>.zip` appears on your desktop with the logs and settings of the mod and BepInEx, plus crash reports of the game if there are any. Please attach it to an [issue](https://github.com/grybyx/SFRLD-Access/issues) with one sentence about what happened. The mod's own log is written in German; that is fine.

## Technical notes

- Mod loader: [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.23.2 x86 with HarmonyX. The game runs on Unity 5.5.6, 32-bit, Mono (.NET 3.5 profile).
- Speech server: `SkyForceAccessSpeech.exe`, 32-bit, SAPI and its own tone mixer, in a separate process.
- Scene description: `SkyForceAccessScene.exe` (source in `src/Scene`) manages catalog, download, checksums and license and runs [llama.cpp](https://github.com/ggml-org/llama.cpp) for each request, reachable only from this PC. `catalog.json` is an unchanged copy from [grybyx/SceneAI](https://github.com/grybyx/SceneAI).
- Assists and autopilot: Harmony prefixes before `Player.TakeDamage` and `Player.UpdateFlying`. Autofire: the game's own `GameInput.P1AutofirePad` / `P1Autofire`.
- Building: `tools/build.sh` (Mono `mcs`, paths via `MANAGED`, `CORE`, `OUT`), release and source ZIP with `tools/package.sh`.

## Support

- [Donation (Buy me a coffee)](https://buymeacoffee.com/blindretrogamer/)
- [More Accessibility Mods by Grybyx](https://github.com/grybyx/)

## Licence

GNU Affero General Public License v3.0, see [LICENSE](LICENSE). Bundled third-party components keep their own licences, see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Sky Force Reloaded is a game by Infinite Dreams; this unofficial fan project is not affiliated with Infinite Dreams and contains no game files. Version history: [CHANGELOG.md](CHANGELOG.md).

---

# Deutsch

**SFRLD-Access** (intern „SkyForceAccess“) macht **Sky Force Reloaded** für blinde und sehbehinderte Spielerinnen und Spieler spielbar. Alle Menüs samt Hangar-Shop werden gesprochen, Hinweise und Funksprüche vorgelesen, und Stereotöne führen dich zu Powerups, Astronauten, leuchtenden Flugzeugen und Endgegnern. Auf Wunsch fliegt ein Autopilot das Schiff zum gewählten Ziel.

Version 1.1.0 · Windows · Deutsch und Englisch, automatisch passend zum Spiel bzw. zu Windows

**[SFRLD-Access 1.1.0 herunterladen (ZIP)](https://github.com/grybyx/SFRLD-Access/raw/main/download/SFRLD-Access-1.1.0.zip)**

## Neu in Version 1.1.0

- **Szenenbeschreibung auf Abruf (neu, optional):** Auf Tastendruck hält das Spiel an, und eine KI auf deinem eigenen PC beschreibt das Bild. Standardmäßig aus; siehe [unten](#szenenbeschreibung-auf-abruf).
- Der Mod kommt fertig gebaut. Kein Bauschritt mehr: Dateien kopieren und spielen.
- Erleichterungen sind einzelne, frei kombinierbare Schalter: Unverwundbar, Halber Schaden und neu Nicht sterben (die Energie fällt nie unter 1 Prozent). Deine bisherige Wahl ist übernommen.
- Autopilot: Er startet, sobald der Stick nach dem Bestätigen in Ruhe ist; jede eigene Bewegung beendet ihn für dieses Ziel, die Töne führen weiter.
- Jede Tongruppe hat eine eigene Lautstärke (0 bis 200 Prozent): Peiltöne, Navigator, Ereignistöne, Warnungen, Rand-Rauschen, Abschuss-Ton, Menü-Klicks.
- Steuerungsansage: Beim ersten Flug hält der Mod das Spiel an und sagt Flugrichtung, Hauptsteuerrichtung und Tasten an. Jederzeit über die Hauptebene des Mod-Menüs und mit F1.
- Rechten Stick (R3) etwa eine Sekunde halten öffnet das Mod-Menü; erneut halten speichert und schließt.
- „Spieleinstellungen für den Mod anpassen“ schaltet das Dauerfeuer des Spiels ein, du musst A nicht mehr halten. Ausschalten stellt die vorherigen Werte wieder her.
- Fehler behoben: Version 1.0.0 ließ sich wegen eines Fehlers im Autopiloten nicht bauen; die Levelauswahl beginnt nicht mehr mit einer reinen Zahlenansage; Endgegner-Ansagen stapeln sich nach einer Megabombe nicht mehr.

## Das Spiel

[**Sky Force Reloaded** auf Steam](https://store.steampowered.com/app/667600/Sky_Force_Reloaded/) – von Infinite Dreams, erschienen 2017.

Ein klassischer Arcade-Shooter mit senkrechtem Bildlauf: Du fliegst ein Kampfflugzeug von unten nach oben über 15 Level, schießt Gegnerwellen und große Endgegner ab, sammelst Sterne und rettest Astronauten. Mit den Sternen baust du im Hangar Waffen, Schild, Laser, Megabombe und Magnet aus. Dazu kommen 9 Flugzeuge, 30 Bonuskarten, Techniker, vier Missionen je Level, Schwierigkeitsgrade von Normal bis Nightmare und ein Koop-Modus für zwei Personen an einem Rechner.

## Was der Mod kann

- **Sprechende Menüs:** Hauptmenü, Optionen, Pausenmenü, Levelauswahl mit Rekord und Medaillen, Schwierigkeitsgrad mit allen Missionen, Hangar mit Stufe, Preis und Sternenstand, Startvorbereitung (Laser, Energieschild, Megabombe) und die Auswertung nach dem Level.
- **Vorlesen:** Meldungen, Lade-Tipps, Tutorial-Hinweise und Funksprüche („Funk: …“, „Endgegner: …“).
- **Peiltöne:** Ein wiederholter Ton führt dich zum nächsten Ziel. Die Seite hörst du in Stereo, die Tonhöhe sagt oben oder unten, das Tempo die Entfernung. Ist das Ziel genau mittig, kommt ein heller Zusatzton: jetzt einsammeln.
- **Navigator auf Abruf:** Astronaut, leuchtendes Flugzeug oder Powerup wählen, bestätigen, und der Mod führt dich genau zu diesem Ziel. Danach endet die Führung von selbst.
- **Autopilot:** Während der Navigator führt, fliegt das Schiff selbst hin und bleibt über einem Astronauten, bis er gerettet ist. Eigenes Lenken beendet ihn.
- **Ansagen im Flug:** neue Powerups und Astronauten mit Richtung, Eingesammeltes, Fortschritt der Rettung, kritische Energie, Treffer, Endgegner bei drei Viertel, Hälfte und einem Viertel Energie, erfüllte und verfehlte Missionen.
- **Erleichterungen**, jede ein eigener Schalter, standardmäßig aus: unverwundbar, halber Schaden, nicht sterben, Spielgeschwindigkeit 50 bis 100 Prozent.
- **Weitere Töne:** Rand-Rauschen, wenn das Schiff am Bildschirmrand anstößt; auf Wunsch ein Ton bei jedem Abschuss.
- **Steuerungsansage** beim ersten Flug und auf Abruf.
- **Mod-Pause F4:** hält das Spiel überall an, auch im Intro-Flug, in dem das Spiel selbst keine Pause kennt.
- **Eigene Sprachausgabe:** 32-Bit-SAPI mit eigener Stimme je Sprache. Ein Screenreader ist nicht nötig, darf aber laufen.

## Szenenbeschreibung auf Abruf

Eine KI auf deinem eigenen PC beschreibt, was zu sehen ist. Es geht kein Bild ins Internet, es braucht kein Konto und keinen Schlüssel, und es kostet nichts.

1. Im Mod-Menü auf der Hauptebene „Szenenbeschreibung auf Abruf“ einschalten.
2. Ein Modell wählen: **LFM3**, 1,25 GB, schneller, Erkennungsfehler sind durchaus möglich; oder **Qwen**, 3,3 GB, genauer, je nach Rechnerleistung aber auch langsamer.
3. Den Download bestätigen und die Lizenz des Modells annehmen. Währenddessen kannst du spielen. Der Mod meldet sich alle 25 Prozent, testet die KI und sagt, wenn sie bereit ist.
4. Im Spiel: **Umschalt+F11**, oder am Controller beide Sticks drücken und dann LB und RB dazu. Das Spiel hält an, die Beschreibung kommt Satz für Satz, weiter geht es mit einer beliebigen Taste. F9 oder R3 wiederholt, Strg stoppt nur die Sprache.

- Die KI kann irren. Maßgeblich sind die Töne und Ansagen des Mods, die aus den Spieldaten kommen.
- Alle Mods by Grybyx teilen sich eine Kopie in `%LOCALAPPDATA%\Grybyx\SceneAI` (oder auf einem anderen Laufwerk, wenn der Platz knapp ist). Die Deinstallation dieses Mods lässt sie stehen; „KI-Dateien löschen“ unter „Szenenbeschreibung einrichten“ entfernt sie für alle Mods.
- Geprüfte Modellfassungen stehen im Katalog unter [github.com/grybyx/SceneAI](https://github.com/grybyx/SceneAI). Der Mod sieht dort höchstens einmal in 7 Tagen nach, nur bei eingeschalteter Funktion, und lädt nie ungefragt eine neue Fassung. Das Nachsehen lässt sich abschalten.
- Braucht ein 64-Bit-Windows und beim Beschreiben etwa 2,6 GB (LFM3) oder 6 GB (Qwen) freien Arbeitsspeicher.

## Sprache

Der Mod spricht die Sprache des Spiels: Deutsch, wenn Sky Force auf Deutsch gestellt ist, Englisch bei Englisch und allen anderen Sprachen. Bis das Spiel seine Sprache geladen hat, gilt die Sprache von Windows; außerhalb Deutschlands ist das Mod-Menü also schon beim ersten Start englisch. Für jede Sprache nimmt der Mod eine passende installierte Stimme. Im Mod-Menü kannst du die Sprache auch fest einstellen und die Stimme wählen. Die Skripte sprechen und schreiben in der Anzeigesprache von Windows.

## Installation

1. `SFRLD-Access-1.1.0.zip` herunterladen und entpacken.
2. Den Spielordner öffnen: in Steam Rechtsklick auf Sky Force Reloaded, „Verwalten“, „Lokale Dateien durchsuchen“. Meist ist das `C:\Program Files (x86)\Steam\steamapps\common\Sky Force Reloaded`.
3. **Alles aus dem Ordner `GameFolder`** der ZIP in den Spielordner kopieren, bei Nachfragen „Ersetzen“ wählen.
4. Optional, nach einem Update empfohlen: im Spielordner **`mod_install.bat`** doppelklicken. Das entfernt Dateien älterer Versionen und prüft, ob alles da ist.
5. Sky Force Reloaded starten. Nach ein paar Sekunden meldet sich der Mod, beim ersten Mal öffnet sich das Einrichtungsmenü. Das Spiel wartet so lange.

## Deinstallation

Sky Force beenden und im Spielordner **`mod_uninstall.bat`** doppelklicken. Mit J bestätigen, bei englischem Windows mit Y; N bricht ab. Entfernt werden der Mod mit Einstellungen und Protokollen, BepInEx (außer es sind weitere BepInEx-Mods installiert), die Datensammel-Dateien, `mod_install.bat` und zum Schluss die Datei selbst. Das Spiel und deine Spielstände bleiben unberührt. Schnell abschalten: `winhttp.dll` löschen.

## Das Mod-Menü (F11 oder R3 halten)

| Taste | Controller | Wirkung |
|---|---|---|
| Pfeil hoch, runter | Steuerkreuz, linker Stick | Eintrag wählen |
| Pfeil links, rechts | Steuerkreuz | Wert ändern |
| Eingabe, Leertaste | A | Untermenü öffnen, umschalten |
| F1 | Y | Eintrag erklären; auf einem Untermenü seine Einträge aufzählen |
| Rücktaste, Escape | B | eine Ebene zurück, auf der Hauptebene verwerfen |
| F11 | Start oder R3 halten | speichern und schließen |
| Strg | | Sprache stoppen |

Hauptebene: Sprache und Stimme, Vorlesen, Peiltöne und Navigator, Ansagen und Töne im Flug, Töne und Lautstärke, Controller, Erleichterungen, Erweitert, Spieleinstellungen für den Mod anpassen, Szenenbeschreibung auf Abruf, Szenenbeschreibung einrichten, Steuerung ansagen, Donation, Accessibility Mods by Grybyx, Speichern, Verwerfen. Gehört zu einem Eintrag ein Ton, spielt ihn das Menü nach der Ansage vor. „Alle Töne vorspielen“ unter Töne und Lautstärke erklärt jeden Ton.

## Tasten im Spiel

| Taste | Wirkung |
|---|---|
| F1 | Steuerung und Tastenhilfe |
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
| Umschalt+F11 | Szene beschreiben, wenn eingeschaltet |
| Strg+F12 | Bildschirm ins Protokoll schreiben, für Fehlerberichte |

**Controller:** RB (R1) wählt das Navigator-Ziel reihum. Linken Stick kurz drücken (L3) startet die Führung oder sagt, wenn sie läuft, die Richtung; halten bricht ab. Rechten Stick halten (R3) öffnet das Mod-Menü. Beide Sticks und dazu LB und RB beschreiben die Szene. Weitere Stick-Knöpfe sind im Mod-Menü belegbar. Das Spiel selbst belegt A Feuer, Y Laser, X Energieschild, B Megabombe, LT und LB Fury, Start Pause.

## Die Töne

- **Seite:** Der Ton kommt von der Seite des Ziels. **Tonhöhe:** Mittelton heißt auf deiner Höhe, höher oberhalb, tiefer unterhalb. **Tempo:** schneller heißt näher. **Heller Zusatzton:** genau mittig, jetzt einsammeln.
- **Zielarten:** Powerup Dreieckston, Astronaut weicher Doppelton, leuchtendes Flugzeug heller Glockenton, Endgegner tiefer Rechteckton, Stern kurz und hell.
- **Navigator:** Gleitet der Ton nach oben, flieg höher, nach unten tiefer; gerade heißt die Höhe stimmt; ein heller Doppelton heißt, du bist auf dem Ziel.

## Online-Spiel

Sky Force Reloaded hat keinen Online-Mehrspieler, aber Online-Bestenlisten. Der Mod liest nur das Spiel und ändert nur lokale Eingaben. Erleichterungen wie Unverwundbar können deine Punkte beeinflussen; ihr Einsatz liegt bei dir.

## Fehler melden

Nach dem Spielen im Spielordner `mod_collect_data.bat` doppelklicken. Auf dem Desktop liegt dann `SkyForceAccess_Daten_<Datum>_<Uhrzeit>.zip` mit den Protokollen und Einstellungen von Mod und BepInEx sowie gegebenenfalls Absturzberichten. Bitte als [Issue](https://github.com/grybyx/SFRLD-Access/issues) mit einem Satz anhängen, was passiert ist.

## Unterstützen

- [Donation (Buy me a coffee)](https://buymeacoffee.com/blindretrogamer/)
- [Weitere Accessibility Mods by Grybyx](https://github.com/grybyx/)

## Lizenz

GNU Affero General Public License v3.0, siehe [LICENSE](LICENSE). Mitgelieferte Fremdkomponenten behalten ihre eigenen Lizenzen, siehe [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Sky Force Reloaded ist ein Spiel von Infinite Dreams; dieses inoffizielle Fanprojekt ist nicht mit Infinite Dreams verbunden und enthält keine Dateien des Spiels.
