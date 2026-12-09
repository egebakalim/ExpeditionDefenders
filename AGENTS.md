# ExpeditionDefenders

## Project

ExpeditionDefenders is a five-day 3D fantasy tower defense project for desktop PC, developed on macOS. It uses Unity 6.3 LTS, the Universal Render Pipeline (URP), C#, the New Input System, and a cartoon low-poly art style. The local project uses Git.

Randomized expeditions are planned to span 20 enemy waves, with a boss every fifth wave. Players will place and upgrade damage, support, and utility towers. Gold is temporary for each expedition. Crystals persist between expeditions and fuel a gacha-based tower unlock system without real-money purchases.

## Responsibilities

- Implement requested gameplay milestones, scripts, Editor configuration, prefabs, tests, and debugging. The developer reviews the architecture, learns the programming concepts, and performs manual acceptance testing.
- Assist with repetitive Unity Editor work, visual assets, materials, environment design, animations, particles, UI presentation, GitHub operations, and build preparation. Debug when requested.
- Limit changes to the requested scope. Preserve unrelated scripts and working systems.
- Prefer simple, maintainable solutions over unnecessary abstractions.
- Keep custom assets inside `Assets/_Project/`. Preserve existing Unity GUIDs, asset metadata, and serialized references.
- Obtain permission before introducing paid assets or packages. Verify redistribution licenses before committing third-party assets.
- Report a test as passing only after performing it.

## Tower placement design

- Use free-form tower placement on valid terrain, without grid snapping or predefined build spots or stone platforms.
- Keep generous open, flat grass construction areas at Y = 0.
- Preserve the Ground, EnemyPath, BuildObstacle, and Tower layers. EnemyPath must cover the full visible road continuously, including curves and shoulders. Physical scenery uses BuildObstacle colliders, while small cosmetic vegetation remains collider-free.
- Future tower placement must reject overlap with the road, physical obstacles, and other towers. Implement placement gameplay only when explicitly requested.

## Existing Day 1 systems

- Preserve EnemySpawnTester for Day 2 testing.
- Make in-scope gameplay fixes autonomously. Keep changes understandable for a junior Unity developer and preserve existing public APIs and serialized references where possible.
- The map generator rebuilds map instances and can remove scene-added gameplay components. Inspect component overrides and scene references before regenerating an integrated map.

## Day 2 tower management (Milestone 13)

- Milestones 1–18 and Parts 19.1–19.2 are implemented. Earlier Milestone 13 verification covered 97 management assertions and 128 combat/VFX assertions in Unity 6000.3.29f1.
- Every purchased tower has a `TowerInstance`. `TowerData` stores read-only base stats and two configurable upgrade definitions, while each instance owns its level and actual gold investment. Never mutate shared data for a runtime upgrade.
- Construction initializes paid ownership through `TowerPlacement`. Uninitialized/demo instances cannot operate or generate refunds. Keep the preplaced example tower inactive in GameScene.
- `TowerAttack` reads effective instance damage, range and attack cooldown. Preserve LateUpdate, targeting's Physics.SyncTransforms, the attack-behavior interface, projectile launch damage snapshots and pooled enemy LifeVersion checks. An upgrade must not reset the remaining attack cooldown.
- Use GoldManager for every successful purchase and refund. Guard transactions against synchronous event reentry. Selling refunds integer floor(investment * 7 / 10) once, disables combat/colliders immediately and leaves in-flight projectiles and independently pooled VFX intact.
- Selection runs after placement in LateUpdate. Preserve construction's consumed-input-frame guard and the shared UI raycast guard so UI, placement and selection do not handle the same pointer click.
- Preserve original placement colliders and footprints. Additional upper selection triggers stay inside the same X/Z footprint on the Tower layer; they do not physically obstruct enemies. Previews have no colliders or combat components.
- The tower-management HUD observes gold, selection, statistics and game-state events, and monitors Time.timeScale's running/paused flag for its mutation buttons. Range indicators share materials, reuse point arrays and update radius only on change.
- Editor configuration and opt-in regression commands are under Tools > ExpeditionDefenders > Milestone 13. Run tests from saved GameScene in Edit Mode; controlled funds and temporary objects belong in Play Mode only. Preserve EnemySpawnTester.

## Milestone 16 enemy roster and visual presentation

- Preserve EnemyData, the seeded weighted EnemyRoster, EnemyDifficulty scaling, individual kill rewards, multi-prefab EnemySpawner pools and the existing wave/build/defeat lifecycle. Base Goblin/Wolf/Golem/Shaman stats are respectively HP 100/60/300/150, speed 4/6/2/3, rewards 10/8/15/12, first waves 1/3/6/9, weights 60/30/20/15.
- Part 16.3 provides original low-poly models under each prefab's `Visual/Model`, a shared URP palette material, and reusable procedural locomotion. EnemyVisualAnimator advances by actual horizontal displacement, so difficulty, Frost slow and scaled game time remain synchronized. Gameplay roots stay at unit scale; EnemyMovement owns movement and facing.
- EnemyVisualFeedback uses MaterialPropertyBlock for a short hit flash and resets visual scale, material overrides and staff particles on pooling/reuse. It requests independent CombatEffectPool death effects from HealthChanged before OnDied returns the enemy; never delay rewards, pooling or wave completion for visuals.
- Each variant has a root-level VisualImpactPoint. Projectiles and tower visual aiming use it when available and retain the previous fixed-height fallback otherwise. Preserve launch damage snapshots, Enemy layer targeting, Cannon deduplication/radius and pooled LifeVersion validation.
- The only active enemy collider is a nonphysical Enemy-layer capsule; Wolf uses a horizontal capsule. Cosmetic meshes/particles remain on Ignore Raycast. Preserve the existing Frost indicator reference and its per-variant ground-level sizing.
- Tools > ExpeditionDefenders > Milestone 16.3 contains repeatable generation and visual regression commands. The generator replaces only its owned model subtree, preserves gameplay components/GUIDs, and appends death effects without removing existing effect families. Tower visual regeneration also preserves those prewarm entries.
- Earlier tower/combat test commands in this submenu enable the legacy tester and suspend waves in Play Mode only. Production enemy availability, gold, wave definitions and build duration must remain unchanged. Shaman healing remains outside scope. Boss presentation is described below.

- Part 16.3 verification: 124 visual/lifecycle assertions, 97 earlier management assertions and 136 expanded combat/VFX assertions passed with zero failures. Earlier suites use the Play Mode compatibility commands above. No production test settings were saved.


## Milestone 17 boss gameplay and presentation

- Preserve BR_Standard's final scheduled spawn slots at waves 5/10/15/20. Goblin King, Alpha Wolf, Ancient Golem and Corrupted Titan keep base HP 600/500/1000/1500, speed 2.6/4.4/1.4/1.8, rewards 75/100/150/200 and castle damage 5/8/10/20. EnemyDifficulty scaling and registered reinforcement pools remain authoritative.
- Preserve the King's two Goblins every 8 seconds, Alpha's 1.6x speed for 2 seconds every 6 seconds, Golem's 25% resistance and Titan's three Wolves at each alive-only 75/50/25% threshold. A multi-threshold hit coalesces its cosmetic pulse, not its reinforcement count.
- Boss models are generated under the existing Visual/Model using child scale, a shared boss palette and the displacement-driven EnemyVisualAnimator. BossVisualAnimator adds crown/cape/head/command secondary motion. Gameplay roots and components retain their identities and unit scale.
- BossAbilityController.AbilityActivated and Definition expose presentation information only. EnemySpawner publishes BossSpawned after initialization and BossReturned before pooling, with ActiveBoss/ActiveBossDefinition for HUD rebinding. WaveManager.ReinforcementSpawned is emitted only after a successful reinforcement spawn. Never spawn or time abilities from visual components.
- BossHUD uses TMP on the existing Canvas, event-driven health updates, LifeVersion guards, pool/defeat cleanup and nonblocking graphics. Titan markers are visual only. BossVisualFeedback follows authoritative burst state, disables/clears trails at burst end, resets on pooling and uses shared materials/property blocks. Existing independent enemy death feedback remains immediate and does not delay pooling/rewards/wave completion.
- Tools > ExpeditionDefenders > Milestone 17.3 provides repeatable presentation generation and runtime-only boss regression. Preserve existing effect families; the 64-instance cosmetic cap remains unchanged, with two prewarmed instances per family so all families have capacity.
- Production GameScene must use WD_StandardExpedition, ER_Standard, BR_Standard, build20 seconds, gold350, castle20 and disabled spawn-stat logging. Test assets and temporary runtime settings must never replace production references. Part17.3 did not add Shaman healing or unrelated gameplay; procedural expedition presentation is described below.
- Part17.3 verification: 153 boss presentation/lifecycle assertions, 124 regular enemy assertions, 97 tower-management assertions and 156 expanded combat/VFX assertions passed in Unity 6000.3.29f1 (530 total, zero failures). Test wave definitions, camera poses and accelerated time were Play Mode only. Hardware profiling was not performed.


## Milestone 18 procedural expeditions and themes

- Preserve ExpeditionMapGenerator's -500 execution order and early validation using each dependency's enabled flag and gameObject.activeInHierarchy separately. Never replace that check with isActiveAndEnabled during early Awake. Retain the authored Map_EmeraldForest Environment child as fallback; its Gameplay/path/castle/portal roots must remain live.
- ProceduralRouteGenerator and WaypointPath own the original 50x50 battlefield, ten waypoints and constrained route. The route algorithm, width3 road collision union, obstacle sampler and tower-placement rules are unchanged. The themed road only tessellates the visual union for an inner color edge; it never expands the collision/visible outline. Ground remains one non-trigger box with its top atY0, including under the Y.02 road.
- ET_EmeraldForest, ET_ScorchedCanyon and ET_FrozenHighlands configure shared materials, collider-free prop variations, decorative density/scale, framing, lighting, masonry tint, endpoint accents and optional weather. EnvironmentTheme contains presentation data only.
- The master seed keeps its original route stream, obstacle XOR0x13579BDF and enemy XOR0x4C957F2D streams. Theme selection uses a dedicated XOR0x28E31A57 stream; obstacle artwork, vegetation and framing use separate streams. Never use UnityEngine.Random global state for map choices. CurrentTheme, CurrentThemeName and CurrentSeed are read-only runtime observations. forcedTheme is testing-only; normal gameplay leaves it empty.
- Keep each generated obstacle's authoritative world collider bounds/position. Theme artwork is centered at the ground, rotated with its own stream and fitted completely inside that X/Z footprint. Do not add colliders to theme prefabs. Small vegetation and exterior framing are IgnoreRaycast meshes, batched once per expedition. The sloped rocky exterior is lower than the playable battlefield and has no Ground collider.
- EnvironmentLightingScope restores its cached ambient/sun/camera settings and masonry property blocks when destroyed. Shared materials are never changed at runtime. The map owns/destroys its generated terrain, road, boundary and batched art meshes; weather is a single bounded particle instance with an explicit seed. There is no per-frame environment generation or active-expedition regeneration feature.
- Tools > ExpeditionDefenders > Milestone 18.3 provides repeatable asset generation and focused Play Mode tests. Tests temporarily force themes/seeds before Awake, use only runtime funds/wave clones and reload the saved scene afterward. Earlier management/combat/enemy/boss compatibility commands temporarily disable procedural generation before Awake to exercise the original authored map; they must not save that testing configuration. Preserve EnemySpawnTester.
- Production GameScene: generateOnStart true, useFixedSeed false, forcedTheme empty, all three themes assigned, WD_StandardExpedition/ER_Standard/BR_Standard, build20 seconds, gold350, castle20 and spawn-stat logging disabled. Do not regenerate or replace the integrated authored map asset. The subsequent expedition-loop UI is described below; new towers, progression currencies/gacha and Shaman healing were outside Milestone18.
- Part18.3 verification: 251 focused theme/procedural assertions, 97 management assertions, 156 combat/VFX assertions, 124 enemy assertions and 153 boss assertions passed (781 total, zero failures) in Unity 6000.3.29f1. Coverage includes 2,048 route seeds and128 actual obstacle layouts, all three themes, optional art/fallback, lighting restoration and scene cleanup. A separate normal random-start/camera smoke check passed. Production settings were restored; developer visual acceptance and hardware profiling remain outstanding.

## Milestone 19 expedition loop and menus

- GameManager owns Playing/Victory/Defeat, resumable pause, selected1x/2x speed and scene restart. Observe OnStateChanged and OnTimeControlChanged; UI must never write Time.timeScale or fabricate terminal states. Keep P/F1/F2/R shortcuts and placement/selection's existing Escape behavior.
- Victory follows the final wave reward and requires every configured wave complete, zero active enemies/reinforcements and a living castle. Count the final escaped enemy/boss before synchronous defeat notifications. ExpeditionStatistics supplies results; ElapsedRealTime measures active wall-clock play and excludes pauses and terminal freezes.
- ExpeditionMenuUI shares one results card for victory/defeat and manages pause/active-restart-or-quit confirmations under the existing HUD Canvas. Preserve its full-screen raycast shield through unscaled fades, modal keyboard navigation, placement/selection cancellation, camera enabled-state restoration and exact event/listener cleanup. Existing TowerInstance mutation guards remain authoritative.
- ExpeditionEmblem is original procedural UI artwork and requires CanvasRenderer. Reuse the existing TMP SDF font and pixel-perfect CanvasScaler; do not rasterize or blur menu text. Menus update from events and animate only while transitioning.
- Tools > ExpeditionDefenders > Milestone19.3 provides repeatable UI generation, real victory/defeat checks, UI/restart integration and earlier compatibility suites. Run from saved GameScene in Edit Mode. The fixed-seed restart fixture is a disposable scene copy; tests must restore the build list, Game View resolutions and transient Input System settings, then remove the fixture. Never save test funds, wave clones or theme overrides to production GameScene.
- Core-loop preflight:72 assertions passed. UI/restart integration:109 assertions passed, including actual construction/input, paused combat/status/boss/spawn/build timers, real results, active/terminal restart, random/fixed seed regeneration, owned-mesh cleanup and Editor Quit. Developer visual acceptance and standalone Quit verification remain manual. Milestone20 and persistent progression remain outside scope.
