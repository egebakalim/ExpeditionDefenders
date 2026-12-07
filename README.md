# ExpeditionDefenders

ExpeditionDefenders is a 3D tower defense game in development for desktop PC. This five-day project pairs a low-poly cartoon fantasy setting with randomized expeditions and a persistent collection of towers.

## Development status

The repository contains the initial Unity project, render pipeline settings, input actions, and the GameScene scene. The gameplay systems below are planned.

| System | Planned design |
| --- | --- |
| Expeditions | Defend against 20 enemy waves per expedition, with bosses on waves 5, 10, 15, and 20. |
| Towers | Place and upgrade damage, support, and utility towers. |
| Progression | Spend temporary gold during expeditions and use permanent crystals for randomized tower unlocks. The design includes no real-money purchases. |

## Open the project

1. Install Unity Editor **6000.3.29f1** (Unity 6.3 LTS) through Unity Hub.
2. Clone the repository. In Unity Hub, add the cloned project folder and open it with that editor version.
3. Allow Unity to restore packages and import assets, then open `Assets/_Project/Scenes/GameScene.unity`.

Development uses macOS, C#, the Universal Render Pipeline, and the New Input System. Custom scenes, scripts, and art belong in `Assets/_Project/`. Package versions are recorded in `Packages/`, and shared editor and player settings are in `ProjectSettings/`.
