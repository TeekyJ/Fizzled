# Fizzled — agent rules

## Scene
- `Assets/Scenes/SampleScene.unity` is the **only** scene. Do not create or reference any other scene (e.g. no `Village.unity`).
- Everything spawns at runtime via `Assets/Scripts/Bootstrap/GameBootstrap.cs`. Open SampleScene, press Play, and the village, player, camera rig, sun, sky, fog, and HUD are all created by code.

## Gameplay / camera defaults
- Keep default gameplay and camera settings on their respective component scripts (e.g. `ThirdPersonCamera`, `ThirdPersonPlayer`, `Pistol`) as serialized fields.
- **Never** override component defaults (camera pitch, distance, FOV, etc.) with hardcoded values in `GameBootstrap.cs` or anywhere else. `GameBootstrap` wires component references only — it does not tune camera FOV, pitch, or distance.
- Let each script's own serialized defaults control its behavior.

## Git workflow
- Always run `git add`, `git commit`, and `git push` to the current branch when finished.
- Do not switch branches or push to any other branch.
