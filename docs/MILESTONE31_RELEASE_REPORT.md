# Milestone 31 — release candidate report

Release preparation: 10 December 2026. Unity 6000.3.29f1, macOS development machine. Candidate source: [`v1.0.0-rc.1`](https://github.com/egebakalim/ExpeditionDefenders/tree/v1.0.0-rc.1). Repository: [egebakalim/ExpeditionDefenders](https://github.com/egebakalim/ExpeditionDefenders). [Release candidate and downloads](https://github.com/egebakalim/ExpeditionDefenders/releases/tag/v1.0.0-rc.1).

This is a **prerelease**, not a fully validated stable v1.0.0. Windows execution/performance, Intel execution and human visual/listening acceptance remain outstanding. The existing `v0.7-pre-polish` checkpoint is preserved. The release tag identifies the exact source commit; the publication handoff supplies the resolved commit hash without embedding a circular self-hash in this document.

## Production audit and scope

Current saved configuration audits passed **58 production + 33 audio checks (91, zero failures)**. [Production evidence](release-data/final-production-audit.txt), [audio evidence](release-data/final-audio-audit.txt), [Player Settings](release-data/final-configuration.json).

- MainMenu build scene 0; GameScene scene 1. No fixture scenes in the production build list.
- WD_StandardExpedition / ER_Standard / BR_Standard; 20 waves, bosses 5/10/15/20; 350 gold, 20 castle HP, 20-second build phases.
- Procedural generation enabled, fixed seed disabled, no forced theme, all three themes assigned.
- Six configured three-level towers, combat/data/FirePoint references and artwork-only previews. Enemy/boss health/movement/capsule/layer references checked. All custom prefabs and both scenes checked for missing scripts.
- Ground/EnemyPath/BuildObstacle/Tower/Enemy layers retained. Existing pooling, footprints, progression and balance preserved.
- Audio catalog, 36 clips, mixer assignments and production logging configuration checked. EnemySpawnTester retained; verification entry points remain opt-in.

No gameplay source, production scene, gameplay ScriptableObject or existing `.meta` file changed from the Milestone 31 starting snapshot. Earlier uncommitted Milestones 24–30 integration and tested fixes are included in the source publication. M31 adds build/test tooling, an application icon, documentation, screenshots and notices. Player Settings now specify 1.0.0, 1600×900 Windowed/resizable and the original emblem as the icon. Company and identifier remain unchanged.

Unity populated URP runtime-setting references, shader-prefilter serialization and the Bloom filter field during build preparation. Actual PC quality/render settings were not deliberately reduced. Incidental Cloud enablement, empty GraphicsSettings serialization and dynamic fallback-font cache changes were restored to their starting state. Build fixtures were deleted. Core GUIDs and serialized gameplay references were retained.

Four original Editor audio preferences briefly became absent during earlier build preparation. Their exact existence/values were restored from the pre-task backup through PlayerPrefs and compared with that backup. Build helpers now snapshot/restore audio around temporary identity changes. Existing progression files retained their original SHA-256 values. Verification data uses a separate application identity; the shipping native smoke generated no progression file. Newly created shipping audio keys were removed afterward to restore their prior absence. No private saves or preference snapshots are published.

## Build and archive results

| Target | Actual result |
|---|---|
| macOS release | **Succeeded**, Universal x86_64 + arm64, Mono, BuildOptions.None, no verification define, 0 errors / 2 warnings |
| macOS isolated capture | Succeeded, non-Development + compile-gated verification driver, separate identity; not distributed |
| macOS profiling | Succeeded, Development + verification driver, separate identity; not distributed |
| Windows x86-64 | **Unavailable**: Windows Standalone Build Support is not installed; support API returned false. No EXE/ZIP or Windows execution claim |

Final release build: **131,982,931 reported bytes**, 10.95 seconds in the warmed isolated project copy. [Build report](release-data/mac-release-build.json). C# compilation succeeded in Unity; no C# compile errors remain. Final build warnings are Unity's `Hidden/Core/DebugOccluder` Metal vector truncation and an empty Unity Cloud access token preventing native-symbol upload. Neither prevented the local build. No credentials were requested or extracted to address symbol upload.

The open working Editor was left intact. A filesystem clone with the same Assets/Packages/ProjectSettings was built using the installed Editor in batch mode. This avoided closing the Editor or interrupting unsaved work. Initial helper/configuration mistakes were corrected before the successful builds; those unsuccessful setup attempts are not counted as passing builds.

Distribution:

- App: `Builds/macOS/ExpeditionDefenders.app`.
- ZIP: `Builds/ExpeditionDefenders-v1.0.0-macOS.zip`, **50,747,178 bytes** (50.75 MB decimal).
- SHA-256: `4e02860c4fb211ff4cad2269826959f813e986276fae9d33f814944eb06282d0`.
- Checksums: `Builds/SHA256SUMS.txt`; [archive manifest](release-data/archive.json).
- Archive holds the complete bundle plus installation instructions and licenses, 611 entries. ZIP CRC checks passed. Info.plist's actual executable, UnityPlayer, Mono runtime and managed/data payload are present. Executable mode is 0755. `ditto` packaging preserves the bundle; extracted bundle signature verification passed.
- `lipo` confirmed x86_64 and arm64. Only Apple Silicon execution was tested. The production Assembly-CSharp contains no standalone verification-driver type.
- `codesign --verify --deep --strict` passed for source and extracted bundles. Signature is **ad-hoc**, with no Developer ID or notarization. Download quarantine/Gatekeeper behavior was not certified; see [Apple's guidance](https://support.apple.com/en-us/102445). No system-wide security bypass is recommended.

For Windows, install **Unity Hub → Installs → 6000.3.29f1 → Manage/menu → Add modules → Windows Build Support (Mono)**. Then build and archive the full Windows distribution. [Exact build and actual-Windows acceptance checklist](WINDOWS_ACCEPTANCE.md).

## Executed standalone functionality

The isolated non-Development capture player passed **35 flow checks + 6 cold-process checks** with zero failures. The Development player repeated these checks; repeated passes are not summed. [Flows](release-data/capture-flows-checks.txt), [cold process](release-data/capture-cold-checks.txt), [full expedition result](release-data/capture-standalone-expedition.json).

These checks invoke actual UI UnityEvent handlers and the actual placement entry point. They are not physical mouse/keyboard tests. Coverage includes startup/services, collection/ownership, road/outside/overlap rejection, paid construction/upgrade/sale, double-sale rejection, pause/2×/restart/abandonment, three nonduplicate paid summons, reward settlement, real defeat and persistence after a new OS process. Fixture crystals are isolated; production starting gold/HP/combat remain unchanged.

A legitimate mixed twenty-wave strategy completed all four bosses: **357 kills, 0 escapes, 20 HP, 175 crystals**, 27 purchases, 22 upgrades, 5,858 earned gold, 5,940 spent, 268 remaining. Eight-times functional acceleration shortened wall time; no forced kills, extra expedition gold, modified enemy stats or boss-ability bypass were used. A fresh undefended expedition reached genuine defeat and rewarded zero crystals. This supplements the earlier three victories; it is not a normal-speed human balance evaluation.

The actual **shipping app** was also launched and controlled through native mouse/keyboard automation: menu, Start Expedition, battlefield rendering, camera movement/rotation/zoom, Archer construction, selection, upgrade, sale, pause/resume, F2, restart confirmation/new random map, abandonment confirmation/menu return, collection, unaffordable summon state, statistics, audio settings, Quit and cold relaunch. Existing audio values were observed unchanged after relaunch. Paid summon and full victory/defeat were tested in the separate isolated player, not repeated through native shipping input. [Native smoke record](release-data/native-input-smoke.txt).

Foregrounding was needed before automated input reached the app; no game-code change was needed. At Quit, accessibility calls sometimes reported process-not-found/timeout; an independent process check confirmed exit. Shipping log inspection found no runtime exceptions. Mono thread-finalization messages and Unity shutdown allocation diagnostics were present; these are disclosed rather than interpreted as proof of a gameplay leak without a native timeline. Subjective listening was not assessed.

## Standalone performance and memory soak

Rendered **Development standalone**, Universal Mono, Apple M4 Pro (Mac16,8), 24 GB RAM, Metal, reported OS Mac OS X 27.2.1, PC quality, **actual 1920×1080**. Ten-second warm-up, thirty-second sample per case; seed-controlled synthetic population. Test funds/castle survival keep populations available while original tower/enemy stats and boss abilities remain authoritative. 2× uses GameManager. Screenshot callbacks were disabled during profiling. These are frame-loop intervals and ProfilerRecorder counters from this separate development fixture, not a shipping/Windows FPS guarantee.

| Case | Towers / target enemies (peak) | Frames | Mean / P95 / P99 / max ms | Mean Unity used MiB | GC B/frame | Collections |
|---|---:|---:|---:|---:|---:|---:|
| Idle | 0 / 0 (0) | 24,373 | 1.231 / 1.683 / 1.883 / 18.599 | 349.89 | 48.45 | 1 |
| Late | 30 / 40 (43) | 16,739 | 1.792 / 2.321 / 2.620 / 5.755 | 373.95 | 170.85 | 3 |
| Stress | 30 / 120 (120) | 12,958 | 2.315 / 3.210 / 4.377 / 6.535 | 386.53 | 385.72 | 4 |
| Late 2× | 30 / 40 (43) | 17,106 | 1.754 / 2.257 / 2.577 / 3.725 | 378.56 | 269.00 | 4 |

71,176 sampled frames. Mean GPU counter values were 1.90/1.68/1.94/1.73 ms respectively; counter availability and complete raw frame data are included under [release-data](release-data/). Managed allocation/collections were nonzero. The 18.60 ms idle maximum exceeded a 16.67 ms budget; no timeline was captured to assign its cause. Avoid claims of zero GC, no hitches or percentage improvement versus Editor: the environments and sampling windows differ.

Four benchmark cases were followed by **ten menu → dense combat (120 enemies, twenty seconds) → restart cycles**, creating twenty further maps in an approximately six-minute process. Profiling/lifecycle checks: **79 passed, zero failures**. [Checks](release-data/profile-checks.txt), [soak snapshots](release-data/standalone-soak.csv).

Every menu snapshot had zero generated map meshes, one AudioManager, eighteen AudioSources and one EventSystem. Combat snapshots remained 238 meshes / 141 materials, restart snapshots 223 / 141. Menu Unity allocated memory was 107,425,846–109,345,076 bytes; first 109,068,725, final 109,336,764. Combat ranged 147,787,000–148,194,926 bytes. First/final menu managed memory was 6,340,608 / 6,692,864 bytes. These bounded observations support scene cleanup during this trial, not a universal leak-free guarantee. Unity allocator counters are not OS resident/native-only memory. Longer Windows/macOS soaks and timeline investigation of shutdown diagnostics remain manual.

## Historical suites and reproducibility

Milestones 29–30: **1,554 regression assertions + 91 configuration checks**, zero remaining failures; three legal victories including starter-only strategies and intentional defeat. [Original report and corrected/initial evidence](../Assets/_Project/Reports/MILESTONES29-30.md). This historical full suite was not unnecessarily repeated. M31 separately reports **120 standalone assertions** (35 + 6 + 79), **91 current configuration checks**, and observational shipping native-input smoke; do not add repeated capture/development runs or historical milestone counts.

Saved Edit Mode menu commands under Tools → ExpeditionDefenders → Milestone 31 configure/build separate release, verification and capture players. The driver is entirely compile-gated by `EXPEDITION_STANDALONE_VERIFY` and requires explicit `-ed-verify flows|cold|profile -ed-output <absolute-output-directory>` plus the verification product identity. Run `flows` before `cold` in that identity. Only these test players may write controlled fixture saves; never add the define to a distributed production build. Player Settings and preference restoration happen in finally blocks.

## Documentation, screenshots, licensing and hygiene

Updated README includes downloads, controls, implemented architecture, separate Editor/standalone performance and transparent AI-assisted workflow. [Technical overview](TECHNICAL_OVERVIEW.md) explains the actual synchronous construction reentry defect/fix and transaction/pooling trade-offs. AGENTS records release policy and preservation requirements.

Thirteen actual 1600×900 player screenshots are under `docs/screenshots/`: menu, collection, reveal, combat, boss, beam, chain/all-six/support, three themes, victory, defeat and statistics. They came from a separate non-Development capture player with no verification UI overlay. Menu/reveal use a controlled 300-crystal fixture; themes/seeds are fixed for capture and the victory run is 8× accelerated. No Editor/debug chrome is included. Lossless PNG recompression preserved headers and filtered pixel data while reducing total size from 4,964,904 to 3,954,382 bytes. [Manifest](release-data/screenshots.json). Optional video/GIF was skipped to prioritize the release.

[Redistribution audit](THIRD_PARTY_NOTICES.md): original generated artwork/audio, Liberation Sans OFL and Unity-dependent TMP/package content retain separate terms. Applicable font/audio/TMP and resolved package notices accompany the archive. No restricted paid packs or external recordings were found. No new source-wide license was chosen.

Git review excluded Unity caches, local saves, IDE/OS output and build ZIPs. Required asset metadata is retained. No duplicate Asset GUIDs, missing custom file metas, recognizable credential patterns or source files over 25 MiB were found. This is a focused scan, not a guarantee against arbitrary unknown secrets. Private logs/preferences/saves are excluded; public test evidence has host roots removed. No Git LFS was needed. Existing Git authentication was reused without changing it or extracting Keychain credentials.

## Remaining acceptance

- Install Windows module, build/archive, execute on Windows and measure representative 1080p frame times/60 FPS target.
- Run Intel macOS if Intel support is to be claimed beyond architecture inclusion.
- Developer visual review, subjective speaker/headphone/music-loop balance, normal-speed long-session experience and extended memory soak.
- Gatekeeper/download installation acceptance; Developer ID signing/notarization if desired later.
- Promote to stable `v1.0.0` only after the outstanding acceptance is recorded. No stable tag or fully validated stable release is created by this milestone handoff.
