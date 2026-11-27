# SFRLD-Access – Accessibility mod for Sky Force Reloaded

[Deutsche Version](README.de.md)

**SFRLD-Access** (internal name "SkyForceAccess") makes **Sky Force Reloaded** playable for blind and visually impaired players. Every menu, including the hangar shop, is spoken. Hints and radio messages are read aloud, and stereo tones guide you to power-ups, astronauts, glowing planes and bosses. If you like, an autopilot flies your ship to the chosen target.

Version 1.0.0 · Windows · Languages: English and German, picked automatically from the game or Windows

**[Download SFRLD-Access 1.0.0 (ZIP)](https://github.com/grybyx/SFRLD-Access/raw/main/download/SFRLD-Access-1.0.0.zip)** · [Installation](#installation)

## The game

[**Sky Force Reloaded** on Steam](https://store.steampowered.com/app/667600/Sky_Force_Reloaded/) – by Infinite Dreams, released 2017.

A classic vertically scrolling arcade shoot 'em up. You fly a fighter plane up the screen through 15 stages, shooting down enemy waves and huge bosses, collecting stars and rescuing astronauts. In the hangar you spend the stars on upgrades for your guns, shield, laser, mega bomb and magnet. There are also 9 planes, 30 bonus cards, technicians, missions in every stage, difficulty levels from Normal to Nightmare, and local co-op for two players.

## Features

- **Talking menus:** main menu, options, pause menu, stage selection with record and medals, difficulty with all missions, hangar with level, price and star balance, launch preparation (laser, energy shield, mega bomb), and the stage summary.
- **Reading:** messages, loading tips, tutorial hints and radio messages ("Radio: …", "Boss: …").
- **Guide tones:** a repeating tone leads you to the nearest target. You hear the side in stereo, pitch tells you above or below, and speed tells you the distance. When the target is right in the centre, a bright extra tone means: collect now.
- **On-demand navigator:** choose astronaut, glowing plane or power-up, confirm, and the mod guides you to exactly that one target. Guidance ends by itself when you get there.
- **Autopilot (can be turned off):** the navigator flies the ship there itself and stays over an astronaut until it is rescued. As soon as you steer, you are in control again.
- **In-flight announcements:** new power-ups and astronauts with direction, collected items, rescue progress, critical energy, hits, the boss at three quarters, half and one quarter health, and missions accomplished or failed.
- **Assists**, off by default: damage protection (half damage or invulnerable) and game speed from 50 to 100 percent.
- **More tones:** edge noise when the ship hits the edge of the screen, and an optional tone for every kill.
- **Mod pause on F4:** pauses the game anywhere, even in the intro flight, where the game itself has no pause.
- **Own speech output:** 32-bit SAPI with a voice per language. No screen reader is needed, but one may run.

## Language

The mod speaks the game's language: German if Sky Force is set to German, and English for English and every other language. Until the game has loaded its language, the Windows display language applies. So players outside German-speaking countries get an English mod menu on the very first start.

The mod picks an installed voice for each language. In the mod menu you can also fix the language and choose the voice.

The scripts `mod_install.bat`, `mod_uninstall.bat` and `mod_collect_data.bat` speak and write in the Windows display language.

## Requirements

- Sky Force Reloaded for Windows (Steam). Tested with the 32-bit build on Unity 5.5.
- Windows 10 or 11 with .NET Framework 4, which comes with Windows.
- A SAPI voice, for example Microsoft David or Zira (English) or Hedda (German). These also come with Windows.
- Recommended: an Xbox-compatible controller.

## Installation

1. Download **[SFRLD-Access-1.0.0.zip](https://github.com/grybyx/SFRLD-Access/raw/main/download/SFRLD-Access-1.0.0.zip)** (it is in the [`download`](download) folder of this repository) and unpack it.
2. Open the game folder: in your Steam library, right-click Sky Force Reloaded, then choose "Manage" and "Browse local files". It is usually `C:\Program Files (x86)\Steam\steamapps\common\Sky Force Reloaded`.
3. Copy **everything inside the `GameFolder` folder** of the ZIP into the game folder. Choose "Replace" if asked.
4. Double-click **`mod_install.bat`** in the game folder. It builds the mod with the C# compiler that ships with Windows and takes a few seconds. At the end, Windows says "installed successfully".
5. Start Sky Force Reloaded. After a few seconds the mod speaks. On the first start the setup menu opens, and the game waits until you save.

**After every update,** copy the new files over the old ones and run `mod_install.bat` again. Your settings are kept.

Why a build step? The mod is compiled on your computer against exactly your version of the game. No prebuilt program files from someone else run on your machine, and the source code is included.

## Uninstall

Close Sky Force and double-click **`mod_uninstall.bat`** in the game folder. Confirm with Y (J on German Windows); N cancels.

It removes the mod with its settings and logs, BepInEx (`winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `changelog.txt`, the `BepInEx` folder), the data collector files, `mod_install.bat`, and finally itself. If other BepInEx mods are in `BepInEx\plugins`, BepInEx is kept. The game and your save games stay untouched.

To switch the mod off quickly without uninstalling, rename or delete `winhttp.dll` in the game folder.

## The mod menu (F11)

It opens by itself on the first start, and later with F11. The game is paused while it is open.

| Key | Controller | Action |
|---|---|---|
| Up, Down | D-pad, left stick | choose an entry |
| Left, Right | D-pad | change the value |
| Enter, Space | A | open a submenu, toggle |
| F1 | Y | explain the entry |
| Backspace, Escape | B | back one level; on the main level, discard |
| F11 | Start | save and close |
| Control | | stop speech |

When an entry has a tone, the menu plays it after the announcement.

Submenus:
- **Language and voice**
- **Reading**
- **Guide tones and navigator**
- **In-flight announcements and tones**
- **Tones and volume**, with "Play all tones"
- **Controller**
- **Assists**
- **Advanced**

They are followed by "Donation", "Accessibility Mods by Grybyx", "Save and return to the game" and "Discard and close".

## Keys in the game

| Key | Action |
|---|---|
| F1 | key help |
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
| Ctrl+F12 | write the screen to the log, for bug reports |

**Controller:**
- **RB** (R1 on PlayStation) cycles through the navigator targets.
- **A short press on the left stick** (L3) starts the guidance. While it is running, L3 tells you the direction. Holding it for about a second cancels.
- In the mod menu you can assign L3 or R3 to guide tones on/off, status and stop speech.

The game itself uses: A fire, Y laser, X energy shield, B mega bomb, LT and LB fury.

## The tones

- **Side:** the tone comes from the side of the target.
- **Pitch:** the middle pitch means the target is level with you; higher means it is above, lower means below.
- **Speed:** faster means closer.
- **Bright extra tone:** right in the centre, collect now.
- **Target types:** a power-up sounds like a triangle tone, an astronaut like a soft double tone, a glowing plane like a bright bell, a boss like a low square tone, and a star is short and bright.
- **Navigator:** a tone gliding up means fly higher, gliding down means fly lower, and a straight tone means the height is right. A bright double tone means you are on the target.
- **Learn all tones:** in the mod menu, go to "Tones and volume" and choose "Play all tones". It explains every tone in one sentence.

## Reporting problems

After playing, double-click `mod_collect_data.bat` in the game folder. A file `SkyForceAccess_Data_<date>_<time>.zip` appears on your desktop. It contains only the logs and settings of the mod and BepInEx, plus crash reports of the game if there are any.

Please attach it to an [issue](https://github.com/grybyx/SFRLD-Access/issues) with one sentence about what happened. The mod's own log is written in German; that is fine.

## Technical notes

- **Mod loader:** [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.23.2 x86. The game runs on Unity 5.5.6, 32-bit, Mono.
- **Speech server:** `SkyForceAccessSpeech.exe`, 32-bit, with SAPI and its own tone mixer. It runs as a separate process, so a problem there cannot crash the game.
- **Assists and autopilot:** Harmony prefixes before `Player.TakeDamage` and `Player.UpdateFlying`.
- **Source code:** the mod is in `src/Mod` and the speech server in `src/Speech`. In the release it is in `BepInEx\plugins\SkyForceAccess\src`.
- **Release ZIP:** `python tools/build_release.py <unpacked BepInEx 5.4.23.2 win_x86 folder>` writes `dist/SFRLD-Access-<version>.zip`. Developer notes (German): [docs/DEVELOPMENT.de.md](docs/DEVELOPMENT.de.md).

## Support

- [Donation (Buy me a coffee)](https://buymeacoffee.com/blindretrogamer/)
- [More Accessibility Mods by Grybyx](https://github.com/grybyx/)

## Licence

The mod is licensed under the [GNU Affero General Public License v3.0](LICENSE). Bundled third-party components (BepInEx, HarmonyX, MonoMod, Mono.Cecil) keep their own licences, see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

Sky Force Reloaded is a game by Infinite Dreams. This mod is an unofficial fan project and is not affiliated with Infinite Dreams. It contains no game files.

Version history: [CHANGELOG.md](CHANGELOG.md)
