# Milestones 29–30 — Performance, balance and regression

## Status

Automated Milestones 29–30 verification is complete. One reproducible construction defect is fixed, production balance is unchanged, and final regression/configuration checks have zero remaining failures. The release candidate still needs target Windows performance, a longer standalone memory soak, and human pacing/audio/visual acceptance. These limitations are not certified by the Editor results below.

Measured on 10 December 2026. Data: [benchmark summary](M29-30/benchmark-summary.csv), [tower balance](M29-30/tower-balance.csv), [regression results](M29-30/regression-results.json), [measurement scope](M29-30/measurement-scope.json), and raw per-frame CSV/scenario JSON under [M29-30](M29-30/).

## Hardware and methodology

Measured on Mac16,8, Apple M4 Pro (12 cores), 24 GB RAM, Apple M4 Pro, Metal, Mac OS X 27.2.1, Unity 6000.3.29f1. PC quality / PC_RPAsset, render scale 1, original shadows/SSAO/artwork retained. The graphics-memory value in hardware JSON is Unity’s reported shared-memory estimate, not dedicated VRAM.

These are **macOS rendered Editor Play Mode measurements**, with an open fixed 1920×1080 Game View and a fixed orthographic review camera. The recorded frame times are frame-loop intervals; they are not standalone or Windows FPS certification. Deep Profile was off. VSync 0, targetFrameRate −1. Each scene used a five-second warm-up and fifteen-second sampling window. Nine valid scenarios produced 23,149 baseline samples and 32,145 post-fix samples. Baseline and post-fix used identical seed 12345/Emerald Forest, populations, placements, upgrade policy, view and sampling code. Each trial reloaded a disposable scene copy; no benchmark references were saved in production scenes.

Scenarios: idle; early 6 towers/8 enemies; mid 18/24; late 30/40; synthetic stress 30 towers with 30/60/90/120 target enemies; late 30/40 at actual GameManager 2×. Synthetic fixtures top up real pooled enemies as they die or escape, retain production enemy/tower stats and let bosses summon. Only synthetic castle survivability and funds are overridden. They are distinct from the legal expedition runs below. Actual peak populations, pool sizes, capacity-growth frames and sample counts are recorded in JSON/CSV.

An initial sizing trial was discarded before the valid runs because it rendered below the requested resolution; its results are excluded. The valid scenario JSON files all record 1920×1080.

ProfilerRecorder captured available CPU/GPU timing, per-frame allocated bytes, total/managed used/reserved memory, draw calls/batches/SetPass, physics and explicit ED.Targeting/ED.BannerQuery/ED.Storm/ED.StatusRefresh/ED.ProjectileLaunch markers. Memory/allocation counters include Editor and fixture overhead; they must not be read as standalone game-only allocations. Capacity-growth counts are frames with increased retained capacity, not exact individual instantiation counts. A local macOS development player was not built. Windows performance remains unverified.

## Before and after

Only the construction correctness fix affects production behavior; no speculative hot-path or rendering rewrite was justified. The post-fix run is called “optimized” in the reusable command/file protocol. **No percentage FPS improvement is claimed**: even the unchanged idle scene varied substantially between the single trials. Both raw trials are provided.

| Scenario | Baseline mean / P95 / P99 ms | Post-fix mean / P95 / P99 ms | Towers / target enemies |
|---|---:|---:|---:|
| Idle | 5.11 / 14.58 / 16.72 | 3.46 / 7.42 / 9.32 | 0 / 0 |
| Early | 5.38 / 14.34 / 16.97 | 3.82 / 7.59 / 10.43 | 6 / 8 |
| Mid | 5.77 / 14.53 / 16.96 | 4.07 / 7.30 / 12.47 | 18 / 24 |
| Late | 5.99 / 14.96 / 17.13 | 4.25 / 6.83 / 8.63 | 30 / 40 |
| Stress 30 | 5.84 / 14.24 / 17.05 | 4.23 / 7.08 / 8.84 | 30 / 30 |
| Stress 60 | 6.06 / 14.95 / 17.37 | 4.47 / 7.00 / 8.65 | 30 / 60 |
| Stress 90 | 6.21 / 15.10 / 17.00 | 4.62 / 6.63 / 8.86 | 30 / 90 |
| Stress 120 | 6.21 / 14.32 / 16.98 | 4.91 / 6.84 / 10.11 | 30 / 120 |
| Late 2x | 6.14 / 14.81 / 17.08 | 4.34 / 6.91 / 9.03 | 30 / 40 |

The 16.67 ms budget was met by all sampled means and P95 values in these Editor trials. Some baseline P99 values exceeded it, and maximum-frame outliers remain in the data. This is not a guarantee of stable 60 FPS on a target Windows desktop. Raw summary columns include median/maximum, CPU/GPU, Editor allocation bytes, used/reserved memory, draws/batches/SetPass and physics.

## Findings and changes

- Targeting, transform synchronization, strongest-banner queries, Storm chaining and status processing were small measured costs. At 120-enemy stress, baseline targeting averaged about 6.6 µs/frame, banner queries 99.8 µs and status refresh 72.7 µs. Existing reusable buffers, per-enemy LifeVersion validation and explicit Physics.SyncTransforms are preserved. No frame cache was introduced that could miss later same-frame movement or reinforcements.
- Rendering stayed intact: no shadow, material, mesh, particle, audio or quality downgrade. Baseline GPU timing was roughly 2.8–3.2 ms; draw calls rose from about 313 idle to 760 at 120-enemy stress. Frame and GPU variance between trials does not establish an optimization benefit.
- Enemy/projectile pools warmed and reused instances. Baseline stress 120 peaked at 120 active enemies, 157 retained enemies across prefab pools and 22 projectiles; retained capacity is per prefab, not a global 128-enemy active cap. Positive capacity-change frames are logged. Damage is never skipped because a cosmetic pool is full.
- The 64-instance VFX cap remained intact. Its family reservations limited practical active concurrency to roughly 30–33 in these samples, with 255–1,626 skipped cosmetic requests per fifteen seconds in baseline mid/late/stress cases. This is acceptable bounded degradation under the brief, but visible density needs human acceptance. No effect family or gameplay event was removed.
- Audio retained one persistent service with 18 sources (16 pooled SFX plus music/UI), with rate limits and priority handling unchanged. Music remains streaming; scene/pause/terminal lifecycle is covered by audio regressions.
- UI review found event-driven collection, wallet, construction and result refreshes, paired listener cleanup, whole-second countdown updates and a selected-tower support check at 0.2-second intervals that rebuilds text only when the bonus changes. Summon reveals and modal fades update only while active. No UI rewrite was justified by these measurements; dedicated Canvas timeline profiling remains available for the standalone pass.

### Construction transaction defect

Reproduction: subscribe to GoldManager.OnGoldChanged and request construction at the same legal point from the synchronous spend notification. Before the first tower had installed its collider, the nested call passed validation. The reproduction created two overlapping purchased towers and charged twice.

Root cause: TowerPlacement lacked a construction transaction guard around synchronous gold/construction events. Fix: constructionInProgress with a try/finally across validation, spend, instantiation, ownership initialization and notification. The same reproduction now creates exactly one tower and spends exactly one price. Existing public APIs, asset GUIDs and serialized fields are preserved. The guard resets on every early return or exception.

### Test maintenance and measurement limits

The comprehensive run exposed stale prewarm expectations in the older combat/enemy suites and a whole-prefab mesh comparison that included support feedback absent from previews. The assertions are updated to respect configured per-prefab MinimumPrewarm and compare the authored Visuals subtree exactly, retaining separate no-script/no-collider preview checks. The first comprehensive collection recorded 1,467 passes and five failures (four combat, one enemy). Targeted reruns after these test corrections passed all 186 combat/VFX and 124 enemy assertions. The original reports and corrected reruns are both retained. Production pool settings and artwork were not changed to make the tests pass.

An initial camera-W test missed the input window; holding input across rendered frames verified W movement, Q rotation and mouse-wheel zoom without changing camera code. A zero-byte projectile microprobe failed calibration: GC.GetAllocatedBytesForCurrentThread also reported 0 for a known 4096-byte allocation. That API result is marked **not measured**, and no projectile allocation optimization or zero-allocation claim was retained. A known GC.Collect control incremented GC.CollectionCount from 2,153 to 2,154, confirming that counter works in this Editor. All eighteen sampling windows reported zero completed collections. This does not establish zero incremental GC work, zero game allocations, or freedom from longer-session GC spikes; the whole-Editor ProfilerRecorder still measured roughly 12–29 KB allocated per frame.

The preliminary focused run recorded 81 passes and two failures: the real construction defect and the insufficiently held W-input fixture. Its preliminary zero-allocation assertion was invalidated by calibration and excluded from the final count. The first production-audit attempt also failed during its own cleanup because it read a closed Scene handle; storing the scene path before opening other scenes fixed the helper, and the corrected audit completed. These initial artifacts are retained under BeforeFix; no failed check was silently treated as a pass.

## Balance analysis

All production ScriptableObject values are preserved. Nominal DPS assumes continuous stationary targets and excludes travel, overkill, search latency, slow, resistance and support. Full L1/L2/L3 values, incremental costs, investments, ranges, efficiency and integer 70% refunds are in tower-balance.csv.

| Tower | L1 / L2 / L3 DPS | Costs L1 + L2 + L3 | Range L1→L3 | Role / conditional contribution |
|---|---:|---:|---:|---|
| Archer |25 /40.25 /65 |100 + 75 + 125 = 300 |7→8 | Sustained inexpensive single-target damage |
| Cannon |25 /38.5 /65 per target |150 + 110 + 175 = 435 |6→7 |2.5-unit area; each additional valid victim adds full damage |
| Frost |10 /16.5 /24 |120 + 90 + 150 = 360 |6→7 |40% slow for 2 scaled seconds; strongest slow wins |
| Arcane |28 /47.5 /77 |180 + 130 + 200 = 510 |6.5→7.5 |2× boss damage: 56 /95 /154 before resistance |
| War Banner |0 direct |160 + 120 + 180 = 460 |5→7 |20/30/40% strongest attack-speed bonus; evaluate beneficiary DPS |
| Storm |24 /45 /76.5 primary |220 + 160 + 240 = 620 |6→7 | Up to 4 targets, 0.7 retention: 60.79 /113.99 /193.77 total |

Archer has the best simple single-target value; Cannon and Storm gain value from groups, Arcane from bosses, Frost from increased exposure/control, and Banner from enough nearby offensive DPS. A L3 Banner supporting four L3 Archers adds nominal 104 DPS; its value depends on coverage and must not be judged by direct DPS. There is no demonstrated universally superior or mandatory premium tower.

| Enemy | Base HP | Speed | Kill gold | First wave | Weight | Role |
|---|---:|---:|---:|---:|---:|---|
| Goblin |100 |4 |10 |1 |60 | Baseline numerous attacker |
| Wolf |60 |6 |8 |3 |30 | Fast, fragile runner |
| Golem |300 |2 |15 |6 |20 | Slow high-health tank |
| Shaman |150 |3 |12 |9 |15 | Later intermediate durability/speed; no healing mechanic |

Health grows 8% per wave and speed 1.5%, capped at 1.3×. Wave 20 uses 2.52× HP and 1.285× speed.

Scheduled boss HP after scaling is 792/860/2,120/3,780 at waves 5/10/15/20. Their summon, burst, resistance and threshold mechanics and castle damage 5/8/10/20 are unchanged. Golem’s 25% resistance raises effective HP to about 2,827 before specialized tower interactions.

The expedition schedules 344 enemies including four bosses, 550 seconds of spawning, and 1,605 wave-completion gold. Full twenty-second build phases add 400 seconds before clearance time. Starting 350 gold allows three Archers or combinations such as two Cannons / Archer+Cannon / Archer+Frost+Archer. Selling retains floor(70% of actual paid investment). Victory crystals remain 100 + 2× remaining castle HP + floor(kills/10); defeat 0; gacha 100 with no duplicates. Ownership does not buff starter statistics.

## Legitimate production-like expedition runs

All runs used the real WD_StandardExpedition/ER_Standard/BR_Standard, 350 starting gold, 20 HP, legal placement/ownership/spending and TryUpgrade. No gold grants, direct debug kills, HP edits, boss bypass or artificial wave skips occurred. The account was an isolated all-owned fixture; the starter strategies strictly constructed Archer/Cannon/Frost only, with no ownership-based stat bonuses. Test-only 8× acceleration makes these functional runs, not normal-time human playtests. Per-wave/action CSVs and accounting invariants accompany the results.

| Strategy / environment / seed | Outcome / waves | Built / upgrades / sales | Earned / spent / left gold | Kills / escapes / bosses killed | HP / crystals | Game time / elapsed wall time |
|---|---|---|---|---|---|---|
| Starter only / Emerald Forest / 12345 | Victory / 20/20 | 32 / 26 / 0 | 5858 / 5900 / 308 | 357 / 0 / 4 | 20 / 175 | 13.10 min / 98.34 s |
| All six mixed / Emerald Forest / 12345 | Victory / 20/20 | 27 / 22 / 0 | 5858 / 5940 / 268 | 357 / 0 / 4 | 20 / 175 | 13.02 min / 97.58 s |
| Starter alternate seed/theme / Scorched Canyon / 54321 | Victory / 20/20 | 31 / 26 / 0 | 5697 / 5780 / 267 | 355 / 0 / 4 | 20 / 175 | 17.86 min / 133.93 s |
| Intentionally undefended / Frozen Highlands / 28329 | Defeat / 2/20 | 0 / 0 / 0 | 65 / 0 / 415 | 0 / 20 / 0 | 0 / 0 | 1.77 min / 13.22 s |

Forest strategies started waves immediately; the alternate Canyon starter strategy allowed natural 20-second build countdowns and completed in 17.86 game minutes, within the intended 15–25-minute range. Automatic timing and idealized placement are not a substitute for novice/human pacing acceptance. The undefended Frozen run lost during wave 3 after two completed waves and earned no crystals. Three complete starter/mixed victories provide no clear basis for arbitrary balance changes.

## Regression and stability results

| Suite | Final passes | Failures |
|---|---:|---:|
| Management | 97 | 0 |
| Combat/VFX (corrected expectations) | 186 | 0 |
| Enemies (corrected prewarm expectation) | 124 | 0 |
| Bosses | 153 | 0 |
| Themes/procedural | 251 | 0 |
| Victory/defeat loop | 72 | 0 |
| UI/restart | 109 | 0 |
| Progression | 242 | 0 |
| Advanced presentation | 102 | 0 |
| Audio runtime | 136 | 0 |
| Focused safety/lifecycle | 82 | 0 |
| Restored production audit | 58 | 0 |
| Saved audio configuration audit | 33 | 0 |

**Total: 1,554 regression/lifecycle assertions plus 91 saved-configuration checks; zero remaining failures.** Counts include overlapping coverage between suites, not 1,645 independent gameplay requirements. Actual Unity compilation succeeded; valid completed gameplay runs recorded no unexpected runtime exceptions.

The focused safety run passed 82 assertions, including the construction reproduction, actual 1–6/Escape/W/Q/wheel input, five menu→game→restart cycles, repeated pause/resume, services, missing scripts and generated-mesh cleanup. The unsupported allocation microprobe is excluded from the pass count.

Lifecycle snapshots kept exactly one AudioManager, 18 AudioSources and one EventSystem; every return to MainMenu had zero generated battlefield meshes. Managed used memory was approximately 975 MB and stayed nearly flat. Mesh/material/texture counts stayed within a narrow range after first-use caches; after unloading unused assets and collecting, they returned near the first menu snapshot. Unity total allocated memory nevertheless rose from roughly 3.80 GB to 4.30 GB during rapid transitions and fell to 4.15 GB after cleanup. **A native-memory plateau is not established**; the data does not prove a gameplay-object leak. A longer standalone memory soak remains a release acceptance check. Editor total memory must not be represented as standalone game memory.

## Production restoration and file scope

The final production audit passed 58 checks; the existing saved-audio configuration audit passed 33. Production remains WD_StandardExpedition / ER_Standard / BR_Standard, 350 gold, castle 20 HP, build 20 seconds, random procedural generation enabled, fixed seed disabled, forced theme empty, three themes assigned, MainMenu first and GameScene enabled. PC quality/VSync, original audio preferences and cleared test-save routing were verified. All 118 custom prefabs and both scene hierarchies have no missing scripts. Six tower data/FirePoint references, all enemy capsules/layers, three levels, preview safety and reward rules remain valid.

Byte comparisons against the pre-task snapshot verify unchanged authored scenes, all 50 ScriptableObject files/metadata, packages, project settings and existing metadata/GUIDs. Real progression primary/backup hashes match the original values. Incidental Unity material-keyword serialization was restored exactly. Source-integrity and Git checks are recorded in source-integrity.json; Unity caches remain ignored and the Git index is unchanged. The whole-repository whitespace check reports pre-existing Unity YAML blank-field trailing spaces in earlier unstaged prefab/scene work. Those files match the pre-task snapshot exactly; this milestone’s source/doc whitespace check passes. Serialized artwork was preserved.

Production code changes: TowerPlacement’s transaction guard and lightweight profiler scopes in TowerTargeting, WarBannerAura, StormAttack, EnemyStatusEffects and ProjectilePool. No balance data, gameplay mechanics, camera logic, artwork or audio was redesigned. Editor code adds repeatable benchmark/strategy/command/regression/safety/audit utilities and updates obsolete combat/enemy test expectations. AGENTS.md and this report/data are updated. Existing earlier unstaged work is preserved.

Files changed for this milestone (relative to the pre-task snapshot):

| Files | Purpose |
|---|---|
| Scripts/Building/TowerPlacement.cs | Reject synchronous construction reentry; always release the guard with finally |
| Scripts/Towers/TowerTargeting.cs, WarBannerAura.cs, StormAttack.cs | Add named profiler scopes only |
| Scripts/Enemies/EnemyStatusEffects.cs, Scripts/Pooling/ProjectilePool.cs | Add named profiler scopes only |
| Editor/TowerPolishRegression.cs, Editor/EnemyVisualRegression.cs | Update obsolete preview/prewarm expectations without changing production configuration |
| Editor/ReleaseVerification/ReleaseVerification.cs | Isolated disposable scenes, resolution and preference restoration, opt-in run lifecycle |
| Editor/ReleaseVerification/ReleaseProbe.cs, ReleaseProbe.Strategy.cs | Rendered sampling, population fixtures and legal automated expedition actions |
| Editor/ReleaseVerification/ReleaseRegression.cs | Comprehensive suite collection and targeted reruns with save isolation |
| Editor/ReleaseVerification/ReleaseSafetyRegression.cs | Construction reentry, calibrated allocation probe, actual Input System events and repeated scene lifecycle |
| Editor/ReleaseVerification/ReleaseProductionAudit.cs | Restored settings, references, prefabs, rewards and counter calibration |
| Editor/ReleaseVerification/ReleaseVerificationCommands.cs | Optional named local requests; no repeated idle status writes |
| AGENTS.md, Reports/MILESTONES29-30.md, Reports/M29-30/ | Operating notes, report and raw/summary measurement evidence |

Asset paths in this table start at Assets/_Project, except AGENTS.md. New assets have Unity-generated metadata; existing metadata is preserved. No new package or third-party asset was introduced.

Useful tools are under Tools > ExpeditionDefenders > Milestones 29-30. Optional local requests are restricted to named test commands in ignored Library/M29-30/request.txt; no arbitrary code is executed, and these Editor utilities do not ship/run in a normal standalone game. Disposable scene copies/build entries, runtime funds and seed/theme overrides are removed/restored when verification exits.

## Release acceptance still required

- Target Windows standalone test at 1920×1080 on declared minimum/recommended hardware; sustained 60 FPS and maximum-frame/GC behavior are not certified by this Editor run.
- Longer standalone native-memory/pool soak and application restart/Quit verification.
- Human normal 1× pacing/difficulty and placement strategy acceptance, plus subjective audio/visual acceptance, including heavy VFX dropping.

No final distribution build, final README, staging, commit, push or publication was performed.
