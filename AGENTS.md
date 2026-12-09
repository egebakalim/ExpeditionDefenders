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

- Milestones 1–12 are completed and manually accepted. Milestone 13 is implemented and regression-verified: 97 management assertions and all 128 earlier combat/VFX assertions passed in Unity 6000.3.29f1 with zero failures. Developer manual acceptance remains the final review step.
- Every purchased tower has a `TowerInstance`. `TowerData` stores read-only base stats and two configurable upgrade definitions, while each instance owns its level and actual gold investment. Never mutate shared data for a runtime upgrade.
- Construction initializes paid ownership through `TowerPlacement`. Uninitialized/demo instances cannot operate or generate refunds. Keep the preplaced example tower inactive in GameScene.
- `TowerAttack` reads effective instance damage, range and attack cooldown. Preserve LateUpdate, targeting's Physics.SyncTransforms, the attack-behavior interface, projectile launch damage snapshots and pooled enemy LifeVersion checks. An upgrade must not reset the remaining attack cooldown.
- Use GoldManager for every successful purchase and refund. Guard transactions against synchronous event reentry. Selling refunds integer floor(investment * 7 / 10) once, disables combat/colliders immediately and leaves in-flight projectiles and independently pooled VFX intact.
- Selection runs after placement in LateUpdate. Preserve construction's consumed-input-frame guard and the shared UI raycast guard so UI, placement and selection do not handle the same pointer click.
- Preserve original placement colliders and footprints. Additional upper selection triggers stay inside the same X/Z footprint on the Tower layer; they do not physically obstruct enemies. Previews have no colliders or combat components.
- The temporary HUD observes gold, selection, statistics and game-state events. It only monitors Time.timeScale's running/paused flag because GameManager currently has no pause event. Range indicators share materials, reuse point arrays and update radius only on change.
- Editor configuration and opt-in regression commands are under Tools > ExpeditionDefenders > Milestone 13. Run tests from saved GameScene in Edit Mode; controlled funds and temporary objects belong in Play Mode only. Preserve EnemySpawnTester.
