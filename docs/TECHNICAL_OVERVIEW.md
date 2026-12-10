# Technical overview

Expedition Defenders is a component-based Unity/C# tower defense project. This overview describes the implemented systems and their trade-offs; it does not claim ECS, networking, dependency injection frameworks or other technologies absent from the source.

## Architecture and expedition loop

```mermaid
flowchart TD
  Menu[MainMenuUI] -->|scene load| Map[ExpeditionMapGenerator]
  Map --> Route[ProceduralRouteGenerator / WaypointPath]
  Map --> Theme[EnvironmentTheme presentation]
  Route --> Waves[WaveManager]
  Waves --> Spawn[EnemySpawner / per-prefab pools]
  Spawn --> Enemy[EnemyMovement / EnemyHealth / BossAbilityController]
  Placement[TowerPlacement] -->|paid construction| Instance[TowerInstance]
  Instance --> Attack[TowerAttack / ITowerAttackBehaviour]
  Attack --> Target[TowerTargeting]
  Target --> Enemy
  Attack --> Projectile[ProjectilePool]
  Projectile --> Enemy
  Enemy -->|kill or escape| Spawn
  Enemy -->|escape damage| Castle[CastleHealth]
  Castle --> State[GameManager]
  Waves -->|all required enemies resolved| State
  State --> Results[ExpeditionMenuUI / ExpeditionStatistics]
  Results --> Rewards[ExpeditionRewardManager]
  Rewards --> Save[ProgressionSaveSystem]
  Menu --> Save
  Audio[AudioManager / SceneAudioController] -. observes events .-> State
```

MainMenu is the first build scene. Starting an expedition loads GameScene. `ExpeditionMapGenerator` runs early, validates dependencies and either generates a route/theme or retains the authored fallback. `WaveManager` owns build/spawn/clear phases and the twenty-wave schedule. It accounts for reinforcements before completion. `GameManager` owns Playing/Victory/Defeat, pause, selected speed and restart; UI observes this authority rather than writing time scale or manufacturing results.

The final escaped enemy is counted before synchronous defeat notification. Final-wave gold is awarded before victory. `ExpeditionStatistics` observes real events, with active wall-clock time excluding pauses and terminal freezes.

## Towers and placement

[`TowerData`](../Assets/_Project/Scripts/Data/TowerData.cs) contains read-only base configuration and two upgrade definitions. [`TowerInstance`](../Assets/_Project/Scripts/Towers/TowerInstance.cs) owns the purchased level and actual paid investment. An upgrade never mutates the shared ScriptableObject or resets the remaining attack cooldown. Selling refunds floor(investment × 7 / 10) once and immediately disables combat and colliders.

[`TowerPlacement`](../Assets/_Project/Scripts/Building/TowerPlacement.cs) validates the whole free-form footprint against ground and road/obstacle/tower overlap. There are no predefined build spots. Mouse placement and selection share UI blocking and a consumed-input-frame guard. Upper selection triggers remain inside the original footprint. Previews contain artwork only.

`TowerTargeting` uses a reusable overlap buffer, includes enemy triggers, flushes transform changes and chooses the highest `PathProgress` in effective range. A distance tie-break provides deterministic local preference. Buffer growth is retained rather than silently dropping crowded query results.

`TowerAttack` reads effective instance statistics and delegates to `ITowerAttackBehaviour`. Archer, Cannon and Frost launch pooled projectiles; Cannon deduplicates splash victims and Frost applies authoritative strongest slow. Arcane snapshots beam presentation endpoints before lethal damage can recycle a target. War Banner uses the strongest active support multiplier. Storm selects successive nearby targets, prevents repeated victims, applies falloff and validates recycled lives.

## Pooling and lifecycle

`EnemySpawner` has separate Unity ObjectPools for each registered prefab. It resets health, movement, status, boss and visual state before activating an enemy, tracks active membership and subscribes/unsubscribes lifecycle callbacks. Dead and escaped enemies return immediately. Kill rewards use the individual definition; escapes do not grant gold.

A pooled object can represent many enemy lives. Projectiles retain the target's `LifeVersion` and launch damage snapshot, preventing a late hit from damaging the next life after reuse. Selling a source tower does not destroy in-flight projectiles or independent effects.

`CombatEffectPool` bounds cosmetic instances across effect families; reservations provide complete individual Storm chains. Excess cosmetic requests may be skipped, while damage and state changes remain authoritative. `AudioManager` retains one persistent service with sixteen SFX voices plus music/UI, prioritization, cue limits and an aggregate gain budget. Presentation events never implement combat or ability timing.

## Procedural generation

[`ProceduralRouteGenerator`](../Assets/_Project/Scripts/Expeditions/ProceduralRouteGenerator.cs) owns the constrained battlefield route. `WaypointPath` exposes ordered progress. Ground is a continuous surface at Y=0, including under the road. The visible road and collision union cover corners and shoulders consistently.

Independent seeded streams isolate route, obstacles, enemy selection and theme artwork. Changing decorative density does not consume the gameplay random stream. Themes fit artwork inside authoritative obstacle footprints; small vegetation and exterior framing remain nonblocking. Generated terrain/road/batched meshes are scene-owned and destroyed on cleanup. `EnvironmentLightingScope` restores the lighting/camera state it changed. Shared materials are not mutated at runtime.

## Progression transactions

[`ProgressionSaveSystem`](../Assets/_Project/Scripts/Progression/ProgressionSaveSystem.cs) is a main-thread service with detached snapshots and validated schema-1 data. A transaction prepares a copy, writes/flushed a temporary file, then replaces the primary while preserving a backup. The authoritative in-memory state and `Changed` event advance only after a successful write. Recovery from a valid backup does not overwrite it with the damaged primary.

Gacha commits a 100-crystal debit and one previously locked ID together. Reward settlement records a unique expedition ID with wallet/lifetime totals, making retries of the latest result idempotent. This is local single-player persistence, not encrypted or tamper-proof server authority. `ExpeditionRewardManager` exposes calculation/settlement state; results show Retry Save and guard restart/abandonment before discarding an unsaved result.

The Editor and standalone have separate progression filenames. Release identity stays unchanged to avoid moving player saves/preferences. Verification players use a separate product/application identity and compile-gated driver rather than writing the real player's data.

## Significant defect: construction reentry

The Milestones 29–30 report reproduces this precise sequence:

1. A valid construction calls `GoldManager.TrySpend`.
2. Its `OnGoldChanged` notification invokes listeners synchronously.
3. A listener requests another construction at the same position before the first tower has installed its collider/ownership.
4. Without a transaction guard, the nested call validates and spends again, creating two overlapping purchased towers.

The fix wraps validation, spending, instantiation, ownership initialization, transform synchronization and construction notification in `constructionInProgress` plus `try/finally`. The nested call returns before spending; the flag resets on every exit path. This is synchronous event reentrancy on Unity's main thread, not a multithreaded race requiring a lock. The flag reset is not a claim of general exception rollback.

The focused regression attaches the reentrant gold listener and asserts one construction and one price. It failed with two towers before the fix and passed afterward. Public APIs, serialized fields, footprints and asset references were preserved. See [the implementation report](../Assets/_Project/Reports/MILESTONES29-30.md).

## Performance and testing

The latest final regression set has 1,554 gameplay/lifecycle assertions and 91 configuration checks with zero remaining failures. Coverage includes all six attacks, bosses, layered placement, pooled life safety, purchases/refunds, UI shields, time control, persistence failures/recovery and scene cleanup. Three legitimate full expeditions, including starter-only strategies, and one intentionally losing strategy supplemented focused fixtures.

Older tests were corrected when they assumed a fixed prewarm count or compared runtime support feedback against artwork-only previews. Initial failures are retained beside corrected reruns. A direct allocation microprobe failed calibration and was explicitly excluded; this project does not claim zero allocation from an unsupported counter.

At 1920×1080 on an M4 Pro, rendered Editor post-fix means ranged 3.46–4.91 ms across nine scenarios. Targeting/banner/status markers were small costs. No speculative hot-path rewrite was justified. Unchanged idle variance prevented attributing before/after differences to an optimization. These figures do not establish Windows or standalone performance.

Five earlier lifecycle cycles kept one audio service/EventSystem and released generated meshes. Editor native allocation did not establish a plateau, so standalone profiling and soak results are recorded separately in [the release report](MILESTONE31_RELEASE_REPORT.md). Test builds, actual release input tests and configuration inspection must be reported separately.

## Trade-offs and limitations

- Simple readable main-thread components suit this game's scope and interview goals. No ECS/Jobs/Burst rewrite was added without evidence.
- Transform-driven movement requires explicit synchronization for physics queries.
- Shared data stays immutable; instance stats and transaction guards add small responsibilities where runtime ownership belongs.
- Cosmetic caps trade effect density for bounded presentation work without skipping combat.
- Local JSON backup/replacement protects transaction failures, not intentional save editing or arbitrary hardware failure.
- Automated strategies prove legal viability, not novice pacing or subjective audiovisual quality.
- Windows execution/performance, human review, signing/notarization and longer hardware-specific acceptance remain explicit release conditions where unverified.
