# Fizzled Village — third-person character, pistol & little map

A playable 3D village built entirely in code (no external models/textures):

- **Character** — stylised low-poly character (teal jacket, red cap) built from
  primitives with articulated arms/legs, procedurally animated: walk/run cycle,
  idle breathing, sprint lean, crouch, jump pose, two-handed pistol aim and a
  reload motion.
- **Pistol** — held in the right hand: 12-round magazine, semi/full-auto fire
  while held, reload (R), recoil (camera kick + slide snap-back), muzzle flash
  and light, tracers, impact bursts, and fully synthesised gunshot/reload audio.
- **Third-person camera** — mouse orbit, wheel zoom, over-the-shoulder aim
  (right mouse), and wall/ground collision so it never clips.
- **Map** — six varied houses (pitched roofs, chimneys, porches, lit windows,
  flower boxes, firewood), a plaza with a fountain, benches and lamps, dirt
  roads, trees/rocks/bushes/flowers, fences and hedge boundary with gates,
  a well with a flower garden, a cart, crates/barrels/hay bales, drifting
  clouds and hills — plus a **shooting range in the south-east corner** with
  balloons, bottles and a paper target (8 targets, press **T** to reset).

## How to play

1. Open `Assets/Scenes/SampleScene.unity` and press **Play**.
2. **Click** the game view to capture the mouse.
3. WASD move · Mouse look · **Right mouse** aim · **Left mouse** shoot ·
   **Shift** sprint · **Space** jump · **Ctrl/C** crouch · **R** reload ·
   **Wheel** zoom · **T** reset targets · **Esc** release mouse.

Gamepad works too (left stick move, right stick look, LT aim, RT shoot,
A jump, B crouch, LB sprint).

## Scenes

- **`SampleScene`** — has a `GameBootstrap` object. On Play it builds the
  village, player, camera rig and HUD at runtime if they aren't there yet,
  so it works immediately with no setup.
- **`Village`** (created on demand) — use the editor menu
  **Fizzled ▸ Build Village Scene** to bake everything into a real scene at
  `Assets/Scenes/Village.unity` (materials saved under
  `Assets/Materials/Fizzled/`), ready to open and hand-edit. The menu also
  has **Fizzled ▸ Build Village In Current Scene**.

## Code map (`Assets/Scripts`)

| File | What it does |
| --- | --- |
| `Bootstrap/GameBootstrap.cs` | One-shot setup: village → player → camera → HUD, sun/sky/fog, T-key reset |
| `Player/ThirdPersonPlayer.cs` | CharacterController movement, facing, jump/crouch/sprint, bounds |
| `Player/ThirdPersonCamera.cs` | Orbit/aim camera, shoulder offset, sphere-cast collision, recoil kick |
| `Character/ProceduralCharacter.cs` | Builds the character mesh hierarchy + all procedural animation |
| `Weapons/Pistol.cs` | Pistol model, hitscan fire from crosshair, tracers/flash/impacts, synthesised audio |
| `World/VillageBuilder.cs` | Builds the entire map (houses, plaza, range, scatter…) |
| `World/ShootableTarget.cs` | Balloon/bottle/paper targets, score & reset |
| `World/BalloonPopDriver.cs`, `World/CloudDrift.cs` | Small effects/animation helpers |
| `UI/GameHud.cs` | Code-built HUD: crosshair, ammo, score, help panel, start overlay |
| `Materials/MaterialLibrary.cs` | Runtime (or editor-asset) coloured material factory/cache |

Uses the **new Input System** devices directly (`Keyboard.current`,
`Mouse.current`, `Gamepad.current`) — the project is set to Input System only,
so legacy `Input.*` calls are intentionally not used.

## Tweaking

Everything is exposed on the components in the Inspector when you select the
`Player` / `Main Camera` in the baked Village scene, e.g. walk/sprint/aim
speeds, jump height, camera distances and sensitivity, pistol damage-free
stats (magazine size, fire rate, spread, reload time), and the character's
outfit colours. For the `SampleScene` runtime build, edit the defaults in
the scripts above — `VillageBuilder` is also a convenient place to add your
own houses/props (see `BuildHouse`, `BuildCrate`, `BuildTree`…).
