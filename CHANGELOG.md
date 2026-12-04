# Changelog

## 2.1.1
- Fixed non-ASCII punctuation in `manifest.json` description for clean Thunderstore rendering.
- Packaged cleanly for Thunderstore submission with full category metadata (`Mods`, `Audio`, `BepInEx`, `Client-side`, `Monsters`).

## 2.1.0 (Initial SkinwalkersRebuild_V81 Release)
- Rebuilt and recompiled from `OptimizedSkinwalkers` (`58da055`) for **Lethal Company V81** (`Unity 2022.3.62f2`, `BepInEx 5.4.23+`).
- Fixed config settings and host-to-client synchronization by replacing the unspawned `NetworkObject` with Netcode `CustomMessagingManager` named messages (vanilla-client safe).
- Fixed `DontDestroyOnLoad` object leak when repeatedly entering and leaving lobbies.
- Added `Modded Enemies Whitelist` and `Modded Enemies Blacklist` config options (with host sync and one-time `LogOutput.log` modded enemy name logging).
- Added readable config names for V60-V81 vanilla enemies (`Maneater`, `Giant Sapsucker`, `Cadaver Bloom`, `Cadaver Growth`, `Puma`, `Stingray`, `Lasso Man`).
- Fixed `UnityWebRequest` disposal leaks, `file:///` URI handling, Windows WAV deletion lock exceptions, divide-by-zero guard on `VoiceLineFrequency`, and round-reset enemy counter.
- Updated mod icon to Lethal Company Masked (Comedy Mask) style and removed unused dead code / outdated prebuilt binaries.
