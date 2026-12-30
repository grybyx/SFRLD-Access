# Third-party components

SFRLD-Access itself is licensed under the GNU Affero General Public License v3.0 (see `LICENSE`).
The release ZIP includes the following components unchanged in the `GameFolder`:

| Component | Files | Licence | Project |
|---|---|---|---|
| BepInEx 5.4.23.2 (win_x86) | `BepInEx\core\BepInEx*.dll`, `BepInEx.Preloader.dll` | LGPL-2.1 | https://github.com/BepInEx/BepInEx |
| Unity Doorstop (part of BepInEx) | `winhttp.dll`, `doorstop_config.ini` | LGPL-2.1 | https://github.com/NeighTools/UnityDoorstop |
| HarmonyX | `0Harmony.dll`, `0Harmony20.dll`, `HarmonyXInterop.dll`, `BepInEx.Harmony.dll` | MIT | https://github.com/BepInEx/HarmonyX |
| MonoMod | `MonoMod.Utils.dll`, `MonoMod.RuntimeDetour.dll` | MIT | https://github.com/MonoMod/MonoMod |
| Mono.Cecil | `Mono.Cecil*.dll` | MIT | https://github.com/jbevain/cecil |

Not included, but downloaded from the original source if the player turns on On Demand Scene Description and accepts the model's licence:

| Component | Licence | Source |
|---|---|---|
| llama.cpp (AI program) | MIT | https://github.com/ggml-org/llama.cpp |
| LFM3-VL-2B (AI model by Liquid AI) | LFM Open License v1.0 | https://huggingface.co/LiquidAI/LFM3-VL-2B-GGUF |
| Qwen 3.5 4B (AI model by Alibaba Cloud, GGUF by Unsloth) | Apache License 2.0 | https://huggingface.co/unsloth/Qwen3.5-4B-GGUF |

The model catalog `catalog.json` comes from https://github.com/grybyx/SceneAI (MIT).

The full licence texts are available at the project pages listed above.
Sky Force Reloaded is a game by Infinite Dreams; no game files are included.
