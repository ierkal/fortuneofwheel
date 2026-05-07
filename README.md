## Wheel of Fortune game for case study.

- Unity **2021.3.45f2** (LTS)
- TextMeshPro for all UI
- DOTween for animations
- Sprite Atlas for batched UI
- ScriptableObjects for all config (rewards, wheels, zone progression, audio)
- Tested at 20:9, 16:9, 4:3.

## Running

Open the project in Unity 2021.3.45f2, load `Assets/Scenes/Game.unity`, hit Play.

The release APK is attached to the GitHub Releases page.

## Tests

Tests can run from Window > General > Test Runner

Most numbers live in ScriptableObjects under `Assets/ScriptableObjects/Config/`:

- `GameConfig.asset` — frame rate, revive cost + multiplier, currencies, animation timings.
- `ZoneProgression.asset` — safe/super zone intervals, wheel-tier mapping.
- `RewardCatalog.asset` — all reward SOs the game can show.
- `AudioCatalog.asset` — sound effect bindings.
  
Changable from these assets for testing/tuning purposes.

Gameplay video: 

https://youtu.be/T86mMNd0nMU?si=OPhSMelAngy7pfB3
