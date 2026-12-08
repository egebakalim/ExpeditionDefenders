# ExpeditionDefenders

## Project

ExpeditionDefenders is a five-day 3D fantasy tower defense project for desktop PC, developed on macOS. It uses Unity 6.3 LTS, the Universal Render Pipeline (URP), C#, the New Input System, and a cartoon low-poly art style. The local project uses Git.

Randomized expeditions are planned to span 20 enemy waves, with a boss every fifth wave. Players will place and upgrade damage, support, and utility towers. Gold is temporary for each expedition. Crystals persist between expeditions and fuel a gacha-based tower unlock system without real-money purchases.

## Responsibilities

- The developer implements core gameplay systems for learning and technical interview preparation. Implement gameplay only when the developer explicitly requests it.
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
- Review and report gameplay defects before modifying core logic. Obtain the developer's approval before refactoring or changing it.
- The map generator rebuilds map instances and can remove scene-added gameplay components. Inspect component overrides and scene references before regenerating an integrated map.
