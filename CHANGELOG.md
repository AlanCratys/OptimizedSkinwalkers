# Changelog

## 2.1.4
- Removed `Assembly.Load("Assembly-CSharp")` reflection scan in `SkinwalkerConfig`; all 32 vanilla V81 `EnemyAI` types are now referenced directly via `typeof(...)`.
- Removed unused `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` from `.csproj`.
- Fixed native `AudioClip` memory leaks when discarding short clips, trimming cache, or clearing cache on return to menu.
- Fixed potential duplicate WAV loading by tracking in-flight file paths during async `UnityWebRequest` reads.
- Hardened enemy scanning (`HandleSkinwalkerBehaviour`) so newly spawned enemies are not missed when an enemy despawns in the same tick.
- Added fallback between recorded and custom audio lists in `TryGetSample` when one pool is temporarily empty.
- Hardened `SkinwalkerNetworkManager` (`ServerClientId` validation, `enemyCount` bounds check, `try/catch` on client request), `SkinwalkerBehaviour` (`spectateCamera` null check scoped to dead players), `DebugSettings.Instance` null checks, and `SkinwalkerLogger` null-safe calls.

## 2.1.3
- Rebranded assembly, BepInEx GUID, namespace, and Netcode message channels to `ALAN_TEAM.SkinwalkersCompat` (`ALAN_TEAM.SkinwalkersCompat.dll`).
- Added `[BepInIncompatibility]` attributes against `lynxdev.OptimizedSkinwalkers` and `RugbugRedfern.SkinwalkerMod` to prevent duplicate loading.
- Restored classic Skinwalkers icon.

## 2.1.1
- Fixed non-ASCII punctuation in `manifest.json` description for clean Thunderstore rendering.
- Packaged cleanly for Thunderstore submission with full category metadata (`Mods`, `Audio`, `BepInEx`, `Client-side`, `Monsters`).

## 2.1.0 (Initial SkinwalkersCompat Release)
- Rebuilt and recompiled from `OptimizedSkinwalkers` (`58da055`) for **Lethal Company V81** (`Unity 2022.3.62f2`, `BepInEx 5.4.23+`).
- Fixed config settings and host-to-client synchronization by replacing the unspawned `NetworkObject` with Netcode `CustomMessagingManager` named messages (vanilla-client safe).
- Fixed `DontDestroyOnLoad` object leak when repeatedly entering and leaving lobbies.
- Added `Modded Enemies Whitelist` and `Modded Enemies Blacklist` config options (with host sync and one-time `LogOutput.log` modded enemy name logging).
- Added readable config names for V60-V81 vanilla enemies (`Maneater`, `Giant Sapsucker`, `Cadaver Bloom`, `Cadaver Growth`, `Puma`, `Stingray`, `Lasso Man`).
- Fixed `UnityWebRequest` disposal leaks, `file:///` URI handling, Windows WAV deletion lock exceptions, divide-by-zero guard on `VoiceLineFrequency`, and round-reset enemy counter.
- Updated mod icon to Lethal Company Masked (Comedy Mask) style and removed unused dead code / outdated prebuilt binaries.
