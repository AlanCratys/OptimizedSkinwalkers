# SkinwalkersRebuild_V81

A rebuilt and fixed fork of **OptimizedSkinwalkers** for **Lethal Company V81** (Unity `2022.3.62f2`), allowing enemies to mimic recorded player voices (and optional custom WAV sounds) while keeping performance lightweight.

> **Do not install alongside** the original `Skinwalkers` or `OptimizedSkinwalkers` mods.

## Key Fixes & Improvements over v2.0.0

- **Fixed Config & Host-to-Client Sync**: Replaced the broken runtime `NetworkObject` setup (where `OnNetworkSpawn` / `SetupConfig` never ran) with Unity Netcode `CustomMessagingManager` named messages.
  - Local config (`Voice Line Frequency`, per-enemy toggles, etc.) now takes effect immediately in solo and multiplayer.
  - Host config is automatically synced to clients running this mod without breaking or disconnecting vanilla clients.
- **Lethal Company V81 Support**: Recompiled against V81 assemblies and added readable config names for V60–V81 vanilla enemies (`Maneater`, `Giant Sapsucker`, `Cadaver Bloom`, `Cadaver Growth`, `Puma`, `Stingray`, `Lasso Man`).
- **Manual Modded Enemy Whitelist / Blacklist**: Added optional comma-separated `Modded Enemies Whitelist` and `Modded Enemies Blacklist` under `[Monster Voices]` (synced from host to clients).
- **Audio Caching & Lifecycle Stability**: Fixed `UnityWebRequest` disposal, `file:///` URI handling, Windows file-lock exceptions when deleting WAV recordings, `DontDestroyOnLoad` object leaks on repeated lobby joins, and round-reset enemy tracking.

## Configuration (`BepInEx/config/lynxdev.OptimizedSkinwalkers.cfg`)

### `[Voice Settings]`
- `Voice Line Frequency` (default `1`): Multiplier for how often enemies play voice clips (base interval `15–40s`). Set to `0` to disable the mod.

### `[Monster Voices]`
- Individual `true`/`false` toggles for all vanilla enemies.
- Category toggles for modded enemies (`Inside`, `Outside`, `Day Time`, `Night Time`, `Unspecified`).
- **`Modded Enemies Whitelist`**: Optional comma-separated list of modded enemies to **always enable** (overrides category toggles).
- **`Modded Enemies Blacklist`**: Optional comma-separated list of enemies to **always disable** (takes priority over both Whitelist and category toggles).
  - Matches `EnemyType.enemyName`, `EnemyAI` class name, or full type name (case-insensitive), e.g.: `Rolling Giant, RollingGiantAI, Shy Guy`.
  - When an unrecognized modded enemy spawns, its exact `enemyName` and `type` are logged once in `BepInEx/LogOutput.log` for easy copy-pasting.

### `[Extra Settings]`
- `Keep Files Between Sessions` (default `false`): Preserve `Dissonance_Diagnostics` recordings across game launches.
- `Time For File Caching` (default `8`): Interval in seconds for scanning and caching recordings (minimum `8`).
- `Add custom sounds` (default `false`): Enables loading `.wav` files from `<GameDir>/Custom_Sounds`.
- `Custom sounds frequency` (default `50`, range `0–100`): Probability of playing custom sounds vs. recorded player voices.

## Credits & License

- Original **Skinwalkers** mod by **RugbugRedfern**
- **OptimizedSkinwalkers** fork by **LynxDev** ([lynxcool/OptimizedSkinwalkers](https://github.com/lynxcool/OptimizedSkinwalkers))
- V81 Rebuild & Fixes by **AlanCratys** ([AlanCratys/OptimizedSkinwalkers](https://github.com/AlanCratys/OptimizedSkinwalkers))
- Licensed under **GNU Affero General Public License v3.0 (AGPL-3.0)** — see `LICENSE`.
