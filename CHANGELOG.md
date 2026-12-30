# Changelog

All versions were developed together with a blind player, version by version, based on his test logs.
German details for every version are in the release ZIP (`LIESMICH.txt`).

## 1.1.0 – 2026-12-30

- New, optional: On Demand Scene Description. An AI on the player's PC (llama.cpp with LFM3 or Qwen) describes the picture; the game pauses meanwhile. Shift+F11 or both sticks plus LB and RB. Off by default, model choice, license prompt, resumable download with SHA-256 check, folder shared by all mods, updates through the catalog at grybyx/SceneAI.
- Ready to use: the release contains the compiled mod and speech server, built with Mono against the game's own assemblies. `mod_install.bat` only cleans up files of older versions and checks the installation.
- Fix: 1.0.0 did not compile (unassigned variable in the autopilot code).
- Assists are separate switches that can be combined: Invulnerable, Half damage, new Never die (energy never drops below 1 percent). The old choice is converted once.
- Autopilot starts only when the stick is at rest after confirming and ends for that target at any own steering; the tones keep guiding.
- Own volume (0–200 %) for each tone group: guide tones, navigator, events, warnings, edge noise, kill tone, menu clicks.
- Controls announcement on the first flight (game paused, continue with any key, R3/F9 repeats), main-level entry "Announce controls", F1 includes it. Setting: off / only the first time / at every game start.
- Hold R3 for about a second to open the mod menu (configurable); holding it in the menu saves and closes.
- "Adjust game settings for the mod" (on): turns on the game's autofire for controller and keyboard, restores the original values when switched off.
- Menu: F1/Y on a submenu lists its entries; going back says "Main menu".
- First log line contains version, date and game version.
- README is one bilingual file, English first.

## 1.0.0 – 2026-11-27

- First public release on GitHub.
- The mod language now follows the Windows display language from the very first announcement, until the game's language is known. Outside German-speaking countries the setup menu is English.
- `mod_install.bat`, `mod_uninstall.bat` and the new `mod_collect_data.bat` speak and write in the Windows display language (German or English). Uninstall asks with J/N on German Windows and Y/N otherwise.
- Release layout: copy the contents of `GameFolder` into the game folder; source code in `BepInEx\plugins\SkyForceAccess\src`, build log in `build_log.txt`. Files of older versions are cleaned up by `mod_install.bat`.
- Boss health announcements: when several quarters are lost at once (mega bomb), only the latest state is announced.
- Stage selection: no more number-only announcement ("02. 01") right after opening.
- Navigator selection no longer says "Glowing plane: glowing plane, …".
- Licence: GNU AGPL v3.0.

## 0.9.2

- New autopilot for the navigator (Assists, on): the ship flies to the chosen target, stays over astronauts until rescued, lines up below glowing planes. Own steering always has priority.
- Stars pulled in by the magnet are no longer used as guide targets.
- Correct wording when the next astronaut is still coming from above.

## 0.9.1

- `mod_install.bat` and `mod_uninstall.bat` in the game folder.
- "Blocked hits count for missions": with invulnerable, blocked hits are reported to the game so missions stay honest.
- Stage buttons always name the stage, with record. Stars no longer distract the continuous guide tones. "1/10" and "x2" are spoken as words.

## 0.9.0

- Mod menu with submenus, Donation and Grybyx links, tones played in the menu, "Play all tones".
- Assists: damage protection (half, invulnerable) and game speed 50–100 %.
- Edge noise, optional kill tone, ducking during tones, stick button to stop speech, Control polled directly so it works with JAWS.
- Language: languages other than German get English mod texts.

## 0.8.x

- Navigator precision: target motion lead, faster tones, gliding tones for higher/lower. RB only for selection (LB is Fury).
- Fixes for false "target lost", mission announcement floods after the stage, duplicate summary.

## 0.5 – 0.7

- Automatic switching between German and English with a voice per language.
- Astronaut navigator, bell tone for glowing planes, on-demand navigator with RB and L3, conflict detection with game buttons.

## 0.1 – 0.4

- Speaking menus, hangar shop, hints, radio messages, guide tones, status, first-start setup menu, mod pause F4.
