# SFRLD-Access (SkyForceAccess) – Entwicklerstand

Stand: 27.11.2026, Version 1.0.0 (erste Veröffentlichung auf GitHub, github.com/grybyx/SFRLD-Access). Zuletzt im Spiel getestet: 0.9.1 am 26.11.2026. Autopilot (0.9.2) und die Änderungen in 1.0.0 sind noch ungetestet.

## Kopf

- Spiel: Sky Force Reloaded (Steam), Unity 5.5.6f1, 32 Bit, Mono (.NET-3.5-Profil). Spielsprache des Spielers: Deutsch.
- Weg ins Spiel: BepInEx 5.4.23.2 win_x86 (winhttp.dll, Doorstop). Plugin in `BepInEx\plugins\SkyForceAccess\`.
- Build auf dem PC des Spielers: `mod_install.bat` im Spielordner (ab 1.0 aus `BepInEx\plugins\SkyForceAccess\src`, Protokoll `build_log.txt`; räumt `Quellcode`, `Mod_bauen.bat`, `Bauprotokoll.txt` und `SkyForceAccess_Daten_sammeln.*` weg), Entfernen mit `mod_uninstall.bat` (Rückfrage J/N, BepInEx bleibt bei weiteren Plugins) mit csc.exe aus .NET Framework 4 (nur C# 5: kein `$""`, `?.`, `nameof`, `=>`-Member, `out var`). In der Sitzung gibt es keinen C#-Compiler; Paketquellen (apt, pip) sind gesperrt. Prüfung nur über eigenen IL-Leser (`tools/ilread.py`, `memcheck.py`) und Klammerprüfung.
- Sprachserver: `SkyForceAccessSpeech.exe` (x86, SAPI.SpVoice spät gebunden, waveOut-Mixer mit Sinus, Dreieck, Rechteck, Rauschen, Glocke).
- Einstellungen: `SkyForceAccess.cfg` (Name=Wert), interne Nummern `ControlsVersion` (3) und `MenuVersion` (2).
- Wünsche des Spielers: keine Ortung für jeden Gegner; Ortung für Powerups, Astronauten, leuchtende Flugzeuge, Boss; Navigator nur auf Abruf und nur bis zum gewählten Ziel; rechter Stick unpraktisch; RB wählt reihum, L3 kurz = hinführen bzw. Richtung, L3 halten = abbrechen.

## Verlauf

- 0.1–0.4: Menüs, Shop, Hinweise, Funk, Peiltöne, Status, Mod-Pause F4, Fallback-Dialogsuche.
- 0.5: Sprachumschaltung mit Spiel (Deutsch/Englisch), Stimme je Sprache.
- 0.6–0.7: Navigator auf Abruf (RB/LB, L3), Gleitton-Führung, Konflikterkennung mit Spieltasten.
- 0.8.0: Bewegungsvorhalt 0,35 s, schnellere Töne, nur RB (LB = Fury). 0.8.1: Fehlalarme „verloren“, Missionsflut nach Levelende, Auswertung doppelt.
- 0.9.0 (neuer Leitfaden): Mod-Menü mit Untermenüs und „Zurück“, Donation und Grybyx-Link, MenuVersion, Töne im Menü vorspielen, Tontest „Alle Töne vorspielen“ (Tones.All), Erleichterungen (Schutz vor Schaden aus/halb/unverwundbar über Harmony-Prefix auf `Player.TakeDamage(float dmg, …)`, Spielgeschwindigkeit 50–100 % über `Time.timeScale` nur im Level), Rand-Rauschen, Abschuss-Ton (aus), Ducking bei Tönen (aus), Stick-Knopf „Sprache stoppen“ (aus), Strg auch per GetAsyncKeyState und im Menü, Sprachen außer Deutsch → Englisch, Windows-Sprache vor Spielsprache, 1,2 s Stabilität, Hinweis bei fehlender Stimme, PlayStation-Namen, Warnung bei doppelt belegtem Knopf, Daten-ZIP mit Datum und Absturzberichten, README englisch, LICENSE, THIRD_PARTY_NOTICES.

- 0.9.1 (Test 0.9.0 ausgewertet): mod_install.bat/mod_uninstall.bat im Spielordner; Einstellung `ProtectionCountsHits` (an): bei unverwundbar wird `Player.EventShipTookDamage(p,false)` selbst ausgelöst (gleiche Bedingungen wie im Spiel), weil sonst „Überlebe unverletzt“ und „Keine Beschädigung +5000“ trotz Treffern gewertet wurden; Levelknopf über `_Name`/`_HiScore` mit Ersatz aus Objektname (beim Öffnen waren die Texte leer); Sterne im Automatik-Peilton nur ohne wichtigere Ziele; „Astronaut: Astronaut …“ doppelt behoben; RB außerhalb eines Levels stumm; „1/10“ → „1 von 10“, „x2“ → „2 mal“; MenuVersion 3, Menü nach Update hängt sich an die Startansage an.
- 0.9.2: Spieler erwartete, dass der Navigator das Schiff lenkt (tat er nie). Neu: Autopilot (Einstellung `Autopilot`, an): Harmony-Prefix vor `Player.UpdateFlying` setzt `m_bMovedByJoystick = true` und `m_vLastJoystickInput = (x, y, 0)` (Stickrichtung, x rechts, y oben; das Spiel rechnet MoveTarget = Position + (x, 0, y) · Speed · dt). Richtung aus `Beacon.SetAutopilot` (Abstand mit Vorhalt / 0,10, Länge ≤ 1; leuchtende Flugzeuge: nur x, darunter bleiben; Astronaut noch oben: nur x). Eigene Eingabe (Stick > 0,3, Steuerkreuz, Pfeile) hat Vorrang. Am Ende Eingabe auf null, sonst treibt das Schiff. Achsen-Selbstprüfung dreht eine Achse um, wenn das Schiff zweimal entgegen läuft (Logzeile). Magnet-Sterne (< 0,08) werden nicht gepeilt.

- 1.0.0: `Language.InitFromSystem()` setzt die Mod-Sprache in `Awake` aus der Einstellung oder `Application.systemLanguage`, bevor etwas gesprochen wird. Skripte zweisprachig über `(Get-UICulture).TwoLetterISOLanguageName`. Endgegner-Viertel erst nach 0,6 s Stabilität. Levelauswahl: reine Zahlen-Fokusse in den ersten 2 s werden übergangen. Lizenz AGPL-3.0 (vom Repository vorgegeben). Release mit `tools/build_release.py <BepInEx-Ordner>`.

## Zugriff (Klassen und Felder)

- Menüs: `DialogManager.m_coFocusDialog`, `TDialog.m_COSelectedDialogComponent`, `TButtonsMover` (SelectedButton, m_vButtons). Texte: TextMesh/CustomTextMesh.
- Shop: `BtnBuyUpgrade`, `ButtonConsoleBuyPowerup`; Levelwahl `BtnSelectStageNormal`, Schwierigkeit `DialogConsoleSelectDifficulty`.
- Level: `Stage.singleton` (stage_state, _bonus_list, m_vHumansVisible, m_tHumans, _Stats_*), `Player.singleton` (Shield01, FlyingState FLYING/FURY, Position, ColliderRadius).
- Schaden: alles läuft über `Player.TakeDamage(float dmg, Vector3 vDamagePos, float fEnergyShieldPenetration, bool energyShieldBreaking, bool isBulletDamage)`; `dmg <= 0` kehrt sofort zurück. Aufrufer: Kugeln, Rammen, Laser, Minen, Katapult, Türme.
- Ereignisse (statisch): Bonus.EventCollected, Human.EventCollected/EventLostInAction, Boss.EventBossEnteredStage/Killed, TMission.EventMissionCompleted/Failed, Stage.EventStartGame/GameOver/StageCompleted, Enemy.onKilledEvent (privat, aus `_onDestroyed`), GameInput.EventVirtualButtonPressed.
- Sprache: `LocalizationManager.SelectedLanguage` (ELanguageID: ENGLISH, GERMAN, FRENCH …).
- Leuchtende Flugzeuge: `Enemy.m_bBonusForced`.

## Spielwissen

- Belegung laut Protokoll: A Feuer, Y Laser, X Energieschild, B Megabombe (im Menü zurück), LT und LB Fury. L3/R3 bisher frei. View öffnet im Flug wohl das Pausenmenü (virtuelle Taste Back).
- Erster Start: Intro-Flug vor dem Hauptmenü, dort keine Pause → Mod-Pause F4.
- Schwierigkeit: Hard wird je Level frei, wenn alle vier Normal-Missionen erfüllt sind.
- Astronaut retten: eine Weile im Radius bleiben (`m_collectRadius`, `m_collectTime`).

## Bewusst nicht übernommen

- Allgemeine Gegnerortung (Wunsch des Spielers, zu viele Gegner).
- Rettungs-Teleport, Wegfinder, Hinführen mit Steuerübernahme (passt nicht zum Shoot'em up).
- OneCore/Prism und Screenreader-Ausgabe (bisher nicht gewünscht; SAPI 32 Bit gewünscht).
- Eigenes Vordergrundfenster beim Erststart (BepInEx läuft im Spielprozess, Spielfenster existiert).
- Geschosswarnung (zu teuer, im Leitfaden offen).

## Dateien

- Repository: `src/Mod`, `src/Speech`, Skripte in `GameFolder/`, deutsche Versionsgeschichte in `docs/Versionsgeschichte.txt`.
- Analyse ohne Compiler: eigener IL-Leser `ilread.py` (types, dis, calls, strings) gegen `Assembly-CSharp.dll`.

## Offene Punkte (im nächsten Log prüfen)

- 0.9.2 Autopilot: Logzeilen „Autopilot bereit“, „Autopilot übernimmt“, „gibt die Steuerung zurück“; „Achse umgedreht“ darf höchstens einmal kommen. Rettungsquote der Astronauten. Bei Mausbedienung im Spiel ungeprüft.
- Levelauswahl: Dialogansage „Levelauswahl. 02. 01“ (Zahlen aus unbekannter Quelle) noch offen.

- 0.9.0 baute nach Korrektur (Application.isFocused fehlt in Unity 5.5, alte Harmony-Patch-Überladung gesperrt). Lehre: Unity-5.5-API und [Obsolete]-Attribute vorab mit ilread prüfen.
- 0.9.1: Logzeile „Abgefangener Treffer ans Spiel gemeldet“; Mission „Überlebe unverletzt“ bei Treffern verfehlt?
- Levelauswahl: „Stufe 1, Rekord …“ direkt beim Öffnen?
- Astronauten: im Test 0.9.0 nur 1 von 10 (Spieler testete vor allem das Menü), oft „Rettung läuft“ und 0,5 s später „Zu weit weg“. Beim nächsten Log beobachten.
- Erleichterungen: „Schaden abgefangen“ im Log; wirkt halber Schaden; wertet das Spiel Missionen wie „ohne Treffer“ anders?
- Spielgeschwindigkeit: bleibt der Zeitfaktor nach Pause, Mod-Pause, Zeitlupe und Levelende richtig?
- Rand-Rauschen: Fehlalarme beim Anfahren? Oberer Rand erreichbar oder begrenzt das Spiel die Höhe?
- Abschuss-Ton: feuert `onKilledEvent` auch bei Megabombe und Laser, und nicht bei entkommenen Gegnern?
- Menü: Töne nach der Ansage, Tontest, Rückkehr mit B, Sprachwechsel im Untermenü.
- Strg mit JAWS über GetAsyncKeyState.
