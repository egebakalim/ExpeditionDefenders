# Windows build and acceptance

The release-preparation machine has Unity 6000.3.29f1 Mac Standalone Mono support and **no Windows Standalone module**. `BuildPipeline.IsBuildTargetSupported(Standalone, StandaloneWindows64)` returned false. No Windows executable/archive was produced or executed, and Windows FPS is not certified.

## Install the missing module

On the development Mac: Unity Hub → Installs → **6000.3.29f1** → Manage/menu → Add modules → **Windows Build Support (Mono)** → Install. Select the module for this exact Editor version. [Unity Hub instructions](https://docs.unity.com/en-us/hub/add-modules). No Windows IL2CPP/toolchain switch is required for a Mono cross-build.

Alternatively, install Unity 6000.3.29f1 with Windows desktop support on the Windows machine, clone this repository, and restore its packages. If choosing IL2CPP there, install that module and its required C++ toolchain deliberately; this release preparation used Mono and did not validate Windows IL2CPP.

## Build

1. Open the saved project and **File → Build Profiles**.
2. Create/select a Windows desktop profile, x86-64, Mono backend.
3. Keep MainMenu first and GameScene included. Preserve standard wave/enemy/boss data, 350 gold, castle 20 HP, 20-second build phases and random generation without a forced theme.
4. Version 1.0.0; keep the existing company/application identity. Disable Development Build, Script Debugging and Deep Profiling.
5. Build to `Builds/Windows/ExpeditionDefenders/ExpeditionDefenders.exe`.
6. Archive the entire output directory as `ExpeditionDefenders-v1.0.0-Windows-x64.zip`, including its `_Data` folder, UnityPlayer DLL, Mono runtime and other generated libraries. Include the applicable notices. Do not distribute only the EXE and do not commit the ZIP to Git history.

## Acceptance on actual Windows hardware

Record CPU/GPU/RAM, OS, graphics API, driver, resolution and quality. Test the release candidate, not the separate verification player.

- Startup, menu, collection, summon/reveal, statistics and audio settings.
- Mouse/keyboard camera controls; tower shortcuts, valid and invalid placement, ownership, upgrades and selling.
- Waves, each tower's combat, bosses, pause, 1×/2×, restart/abandonment confirmations.
- Full victory and defeat, correct crystal settlement and no duplicate settlement.
- Return to menu, application Quit and a new process; verify progression and volume persistence.
- Fresh-save and existing-save behavior, preserving personal saves/backups.
- 1920×1080 representative dense combat: mean/P95/P99/maximum frame times and frame-time stability around the 16.67 ms target, plus supported allocation/memory/pool data.
- A longer memory/pool soak across expeditions and scene changes.
- Human visual, loop/music balance and listening/fatigue acceptance.

Inspect the archive/extracted distribution, publish the measured outcome, and attach the verified Windows archive to the same release candidate. Promote to stable v1.0.0 only after the outstanding acceptance checks are complete.
