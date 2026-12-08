# ExpeditionDefenders

ExpeditionDefenders is a Unity 3D roguelite tower defense portfolio project for desktop PC, developed on macOS over a five-day schedule. It uses a colorful low-poly fantasy setting and C# gameplay systems built for learning and technical interview preparation.

## Current status

Day 1 foundations are implemented. GameScene contains the Emerald Forest battlefield and a playable enemy lifecycle test. Towers, combat targeting, waves, currencies, and expedition progression are planned for later milestones.

### Implemented features

- Orthographic camera with WASD movement, Q/E rotation, smooth wheel zoom, and movement boundaries.
- A reusable 50 × 50 Emerald Forest map with shared procedural meshes and URP materials, warm lighting, castle, animated spawn portal, and forest scenery.
- A continuous 113.41-unit enemy road with 107 ordered waypoints and path progress calculation.
- Enemy health, damage, health-change events, and death events.
- Enemy spawning through Unity ObjectPool, four prewarmed instances, active-enemy tracking, and state resets on reuse.
- Castle health and damage from escaped enemies.
- Playing and Defeat game states, spawn blocking on defeat, and a paused enemy simulation.
- EnemySpawnTester retained for Day 2 testing.

### Placement design

Tower construction will use free-form placement on valid terrain without grid snapping or predefined build locations. Future placement must reject overlap with the enemy road, physical scenery, or other towers.

The grass surface is flat at Y = 0. The road and its matching MeshCollider are at Y = 0.025 to avoid z-fighting. Trees, rocks, the castle, and the portal have obstacle trigger colliders. Small cosmetic vegetation permits construction.

| Layer | Index | Purpose |
| --- | --- | --- |
| Enemy | 6 | Enemy prefab and visual |
| Ground | 9 | Terrain mouse-raycast surface |
| EnemyPath | 10 | Road collider covering dirt and shoulders |
| BuildObstacle | 11 | Physical scenery trigger colliders |
| Tower | 12 | Reserved for future towers |

## Open and run

1. Install Unity Editor **6000.3.29f1** through Unity Hub.
2. Clone this repository and add its root folder to Unity Hub.
3. Open the project and allow packages and assets to import.
4. Open `Assets/_Project/Scenes/GameScene.unity` and enter Play Mode.

The current tester automatically spawns two batches of six enemies, waiting for all active enemies to return before starting the next batch. Enemies follow the route and damage the castle when they escape. The saved castle starts with 20 health, so two complete batches leave 8 health.

| Control | Action |
| --- | --- |
| W / A / S / D | Pan the camera |
| Q / E | Rotate the camera rig |
| Mouse wheel | Change orthographic zoom |
| H | Kill one active enemy through EnemySpawnTester |

Keep the Game View focused while testing controls. The camera uses unscaled time and can move after defeat.

## Technical architecture

| Component | Responsibility |
| --- | --- |
| CameraController | Camera movement, rotation, zoom, and bounds |
| WaypointPath | Cache child waypoints in hierarchy order during Awake and calculate total route length |
| EnemyMovement | Initialize a pooled enemy at the route start, consume movement across segments, expose normalized progress, and raise OnReachedEnd |
| EnemyHealth | Reset health, apply positive damage, and raise health-change and death events |
| EnemySpawner | Own the pool, reset enemies before activation, manage active membership, and subscribe and unsubscribe lifecycle callbacks |
| CastleHealth | Apply escape damage and publish health-change and destruction events |
| GameManager | Subscribe to escape and castle events, enter Defeat, stop spawning, and pause time |
| EnemySpawnTester | Exercise two spawn batches and the H-key damage shortcut |

Scene objects finish Awake before EnemySpawnTester begins spawning in Start. WaypointPath must finish initialization before callers access its Count or route data. Enemy_Base receives its scene path through EnemyMovement.Initialize when the spawner retrieves it from the pool.

Death and escape both return enemies to the pool. ReturnEnemy removes the enemy from active tracking, unsubscribes the spawner callbacks, and deactivates the object before notifying external listeners. GameManager removes its event subscriptions in OnDisable and restores time on destruction after defeat.

Custom assets live under `Assets/_Project/`. Scripts are grouped into Camera, Core, Enemies, and Testing. Environment meshes and the volume profile are in Art/EmeraldForest, materials in Materials/EmeraldForest, and reusable map/scenery prefabs in Prefabs/EmeraldForest. Enemy_Base is in Prefabs/Enemies.

## Validation and review notes

The Day 1 review performed Unity compilation, saved scene and prefab reference checks, free-placement layer checks, and 4,770 road collider coverage samples. An Editor-driven Play Mode regression ran the existing two-batch tester at accelerated simulation speed and checked pool reuse, movement and health resets, damage, single death return, escape damage, defeat, blocked spawning, frozen enemy movement, and time restoration on exit.

- Wheel sensitivity is currently 0.02. With normalized scroll input, one unit changes orthographic size by only 0.02, so mouse-wheel zoom can feel unresponsive. Sensitivity tuning remains open.
- Generate Battlefield rebuilds the map instance. WaypointPath and CastleHealth are scene-added components, so regeneration would remove them and invalidate references from the scene systems. Preserve those components and reconnect references when deliberately regenerating the map.
- Disabling and re-enabling the same GameManager after defeat does not reset the expedition. The current lifecycle resets through scene reload.
- Full desktop builds, a full Editor restart, and automated physical mouse/trackpad input tests were not performed in this review.

Environment checks are available under **Tools → ExpeditionDefenders → Emerald Forest → Validate Saved Battlefield**. Regression execution left gameplay source code unchanged.

## Planned features

Randomized expeditions will span 20 waves, with bosses every fifth wave. Players will freely place and upgrade damage, support, and utility towers. Temporary gold will support expedition purchases, while permanent crystals will fund randomized tower unlocks without real-money purchases.

## Asset provenance

Emerald Forest assets are generated locally by the included Editor tool. The repository also retains Unity template tutorial content and its original notice in `UNITY-TEMPLATE-NOTICE.md`. That content is governed by the Unity Companion License for Unity-dependent projects. Unity packages are restored from the pinned package manifest and lockfile. [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license)
