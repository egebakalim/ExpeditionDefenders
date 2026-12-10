# Expedition Defenders

A 3D roguelite tower defense game built with **Unity 6.3 LTS, URP and C#**. Defend a fantasy expedition across twenty waves, build freely around a randomized road, and earn permanent tower unlocks through play. There are no real-money purchases.

![Arcane Tower attacking a boss](docs/screenshots/arcane-beam.png)

## Download and play

The portfolio build is published as **[v1.0.0-rc.1 — prerelease](https://github.com/egebakalim/ExpeditionDefenders/releases/tag/v1.0.0-rc.1)** while Windows and human audiovisual acceptance remain pending.

- **[Download macOS Universal ZIP](https://github.com/egebakalim/ExpeditionDefenders/releases/download/v1.0.0-rc.1/ExpeditionDefenders-v1.0.0-macOS.zip)** — Apple Silicon + Intel, Mono, non-Development; 50.73 MB. Tested on Apple Silicon; Intel execution is pending. [SHA-256 checksums](https://github.com/egebakalim/ExpeditionDefenders/releases/download/v1.0.0-rc.1/SHA256SUMS.txt).
- Extract the entire folder and launch `ExpeditionDefenders.app`. The bundle is ad-hoc signed, **not Developer ID signed or notarized**; downloaded copies may be blocked by Gatekeeper. See [Apple's guidance](https://support.apple.com/en-us/102445).
- **Windows download is unavailable:** the installed Editor lacks Windows Build Support. Follow the [Windows build and acceptance instructions](docs/WINDOWS_ACCEPTANCE.md). Windows execution and 1080p/60 FPS acceptance require actual Windows hardware.

## Gameplay

- Seeded procedural expedition routes with **Emerald Forest, Scorched Canyon and Frozen Highlands** presentation.
- Twenty waves with Goblin King, Alpha Wolf, Ancient Golem and Corrupted Titan encounters at waves 5, 10, 15 and 20.
- Free-form placement: no build spots or grid snapping. The entire tower footprint must fit valid ground and avoid roads, obstacles and other towers.
- Six tower types, three levels each, and selling for integer floor of 70% of actual invested gold.
- Temporary expedition gold, starting at 350; a 20-HP castle and optional twenty-second build phases.
- Three starter towers. Victory crystals unlock three more through 100-crystal, nonduplicate summons. Ownership persists between expeditions.
- Pause, 1×/2× speed, restart/abandonment confirmations, results, collection, lifetime statistics and persistent audio settings.

## Tower types

| Tower | Strategic role |
|---|---|
| Archer | Inexpensive sustained single-target damage with pooled arrows |
| Cannon | Area damage against grouped enemies |
| Frost | Damage and strongest-wins slowing to extend exposure to other defenses |
| Arcane | Direct energy attacks with a boss damage multiplier |
| War Banner | Non-stacking attack-speed support; the strongest nearby bonus wins |
| Storm | Nearest-neighbor chain lightning with damage falloff and pooled visual segments |

## Screenshots

These are frames from the actual Unity player, without Editor chrome or debug overlays. Controlled presentation fixtures and functional tests are identified in the release report.

| Collection | Boss encounter |
|---|---|
| ![Tower collection](docs/screenshots/collection.png) | ![Boss battle](docs/screenshots/boss-battle.png) |

| Scorched Canyon | Frozen Highlands |
|---|---|
| ![Scorched Canyon](docs/screenshots/scorched-canyon.png) | ![Frozen Highlands](docs/screenshots/frozen-highlands.png) |

![All six tower models, Storm chain lightning and War Banner support](docs/screenshots/storm-chain.png)

![Victory and expedition rewards](docs/screenshots/victory.png)

The victory frame comes from an 8× accelerated legal functional run; menu/reveal captures use an isolated 300-crystal fixture. These are real rendered game frames, not a claim of normal human play duration.

## Technical implementation

Gameplay uses focused C# components and ScriptableObject configuration rather than shared mutable runtime stats. Each purchased `TowerInstance` owns its level and paid investment. `TowerAttack` delegates to `ITowerAttackBehaviour` implementations, while targeting chooses the highest path progress inside effective range.

`EnemySpawner` owns pools per enemy prefab, initializes state before activation, and removes lifecycle subscriptions when returning enemies. Enemy `LifeVersion` checks protect projectiles from damaging a recycled life. Projectile launch damage is snapshotted; VFX remain independent when a tower is sold. Cosmetic pool exhaustion never drops gameplay damage.

A seeded route generator creates the path, continuous road collision and obstacle layout. Separate random streams keep theme artwork from changing route or enemy choices. Explicit physics synchronization keeps queries consistent with transform-driven movement.

Gameplay, HUD and presentation communicate through events. `GameManager` owns terminal state, pause and selected speed. Waves track reinforcements before victory. JSON progression uses detached transaction candidates, validated schema, temporary-file replacement and backup recovery. Gacha debits and ownership commit together; reward settlement prevents duplicate credit and exposes save retry/discard choices.

One persistent audio service owns the Unity Audio Mixer and bounded AudioSources. Enemy/projectile/VFX pools, generated mesh cleanup and scene-owned listener cleanup are covered by regression tests.

Read the [technical overview](docs/TECHNICAL_OVERVIEW.md) for class responsibilities, diagrams, lifecycle details and interview discussion points.

## Performance and optimization

The verified Milestones 29–30 measurements below are **rendered macOS Editor Play Mode**, not standalone or Windows FPS: Apple M4 Pro, 24 GB RAM, Metal, Unity 6000.3.29f1, PC quality, actual 1920×1080, VSync off, five-second warm-up and fifteen-second samples, seed 12345 / Emerald Forest.

| Post-fix scenario | Towers / target enemies | Mean / P95 / P99 frame time |
|---|---:|---:|
| Idle | 0 / 0 | 3.46 / 7.42 / 9.32 ms |
| Late expedition | 30 / 40 | 4.25 / 6.83 / 8.63 ms |
| Stress | 30 / 120 | 4.91 / 6.84 / 10.11 ms |
| Late at 2× | 30 / 40 | 4.34 / 6.91 / 9.03 ms |

These single trials do not establish a percentage optimization gain: the unchanged idle scene also varied between runs. Whole-Editor allocations were nonzero; a direct thread-allocation counter failed calibration and was excluded. No speculative targeting/rendering rewrite was justified. Windows 60 FPS remains unverified.

Separate **rendered macOS Development standalone** measurements: same M4 Pro/Metal/PC/1920×1080, ten-second warm-up and thirty-second samples. Synthetic populations use production combat stats; funds/castle survival are fixture-controlled. Native player-loop timing includes verification overhead.

| Standalone scenario | Towers / target enemies | Mean / P95 / P99 | Mean Unity used memory | GC allocated/frame |
|---|---:|---:|---:|---:|
| Idle | 0 / 0 | 1.23 / 1.68 / 1.88 ms | 349.89 MiB | 48.45 B |
| Late | 30 / 40 | 1.79 / 2.32 / 2.62 ms | 373.95 MiB | 170.85 B |
| Stress | 30 / 120 | 2.32 / 3.21 / 4.38 ms | 386.53 MiB | 385.72 B |
| Late at 2× | 30 / 40 | 1.75 / 2.26 / 2.58 ms | 378.56 MiB | 269.00 B |

71,176 sampled frames had nonzero managed allocations and collections. Idle included one 18.60 ms maximum; no zero-GC/no-hitch claim is made. A ten-cycle standalone soak released generated meshes in every menu and retained one audio service, eighteen sources and one EventSystem. These are short local trials, not Windows certification or a percentage speedup over the earlier Editor measurements.

The [performance report and raw data](Assets/_Project/Reports/MILESTONES29-30.md) include both baseline and post-fix trials, allocation scope, memory trends, pool pressure and limitations. Standalone release findings are recorded separately in the [Milestone 31 release report](docs/MILESTONE31_RELEASE_REPORT.md).

## Testing and reliability

Latest completed Milestones 29–30 coverage: **1,554 regression/lifecycle assertions and 91 configuration checks, zero remaining failures**. These are the final suite counts, not an accumulation of repeated historical runs.

Three legitimate twenty-wave victories included two starter-only strategies and an all-six mixed strategy; an undefended expedition verified defeat. Production gold, health, enemies and boss abilities were preserved. Functional acceleration was explicitly separated from normal-time human pacing. A starter-only run using natural build countdowns took 17.86 game minutes.

Tests cover placement and ownership, upgrades/selling, all six attacks, pooling/recycling safety, bosses, time control, scene transitions, gacha, failed writes/retry, corruption/backup recovery and reward settlement. A focused test reproduced synchronous construction reentry that bought overlapping towers and charged twice; a `try/finally` transaction guard now rejects the nested construction.

Milestone 31 separately passed **35 standalone flow checks, 6 cold-process persistence checks and 79 profiling/lifecycle checks** (120, zero failures), plus **91 current configuration checks**. Repeated Development/capture runs are not added to those counts. Shipping-bundle native mouse/keyboard smoke covered construction, upgrades, selling, camera controls, pause/speed, restart, menu return and Quit. See [release evidence and remaining acceptance](docs/MILESTONE31_RELEASE_REPORT.md).

## Controls

| Input | Action |
|---|---|
| W / A / S / D | Move camera |
| Q / E | Rotate camera |
| Mouse wheel | Smooth orthographic zoom |
| 1 / 2 / 3 | Archer / Cannon / Frost |
| 4 / 5 / 6 | Arcane / War Banner / Storm, when unlocked |
| B | Select Archer construction |
| Left click | Place a valid selected tower, or select a constructed tower |
| Escape / right click | Cancel construction or clear selection |
| U | Upgrade selected tower when affordable |
| Delete | Sell selected tower |
| Start Wave button | End the build countdown early |
| P | Pause/resume |
| F1 / F2 | Select 1× / 2× speed |
| R on terminal results | Request expedition restart; unsaved results remain guarded |

Menus and confirmations block world input. Management is unavailable while paused or after an expedition ends.

## Project structure

```text
Assets/_Project/
  Scripts/             Gameplay, progression, UI, audio and presentation components
  ScriptableObjects/   Tower, enemy, wave, boss and environment definitions
  Prefabs/             Towers/previews, enemies, scenery, UI, projectiles and VFX
  Art/ Materials/      Original low-poly geometry, palettes and procedural artwork
  Audio/               Original synthesized tracks/cues, source and credits
  Scenes/              MainMenu and GameScene
  Editor/              Repeatable authoring, audits, builds and opt-in regression tools
  Tests/Standalone/    Compile-gated isolated verification players
  Reports/             Reproducible performance/balance/regression evidence
docs/                  Technical overview, release report, licenses and screenshots
```

## Running from source

1. Install **Unity 6000.3.29f1** with Unity Hub and the desired desktop build module.
2. Clone `https://github.com/egebakalim/ExpeditionDefenders.git` and add the repository root to Hub.
3. Open it and allow the committed package manifest/lockfile to restore dependencies. Main packages include URP 17.3.0, Input System 1.20.1 and uGUI 2.0.0; see [manifest](Packages/manifest.json).
4. Open `Assets/_Project/Scenes/MainMenu.unity` and enter Play Mode. MainMenu is build scene 0; GameScene is scene 1.
5. Use **File → Build Profiles** for a local desktop build, or the opt-in **Tools → ExpeditionDefenders → Milestone 31** macOS build commands. Keep release Development Build, Script Debugging and Deep Profiling off.

Caches and local builds are ignored. Keep all required `.meta` files. Tests use isolated fixtures; do not save temporary funds, waves or forced themes into production scenes. The Editor uses `progression.editor.json`, while standalone uses `progression.json`.

## Development approach

This is an **AI-assisted Unity portfolio project** with a five-day development scope. Core gameplay and progression were developed through guided manual implementation. Codex assisted with UI integration, original artwork, animation, audio, debugging, automated testing and release preparation. The developer directed game design, architecture, implementation decisions and acceptance. The project is not presented as entirely manually authored.

## Credits and licensing

Original procedural artwork and audio are documented in their authoring utilities and [audio credits](Assets/_Project/Audio/CREDITS.md). Liberation Sans and imported Unity TextMeshPro resources retain their own licenses. Unity packages are restored through Package Manager and are not vendored from Library. See [third-party notices](docs/THIRD_PARTY_NOTICES.md).

No new repository-wide source-code license has been selected. The original audio has a separate permissive license; it does not relicense unrelated assets or dependencies.

## Author

[egebakalim](https://github.com/egebakalim) — game design, engineering direction, implementation decisions and acceptance.
