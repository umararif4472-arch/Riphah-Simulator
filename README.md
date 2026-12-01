# Riphah Go Kart (Unity)

A 3D arena kart-battle game for Unity 6: pick up weapons, drive, aim and blast
the other karts. It is a C# / Unity port of the TypeScript browser game
[`riphah-go-karts`](https://github.com/riphahsahiwal/riphah-go-karts)
(itself based on
[`gpt-6-astra-smash-karts`](https://github.com/amsminn/gpt-6-astra-smash-karts)).
The expanded campus, karts, mystery boxes, pickups and projectiles use the
authored models in `Assets/_Project/Resources/Riphah`. Sunset Circuit and
most effects still use generated scenery.

| | |
|---|---|
| Unity | **6000.6.2f1** (pinned in `ProjectSettings/ProjectVersion.txt`) |
| Language | C# |
| Packages | Input System, URP, uGUI, Newtonsoft Json, Test Framework |
| Modes | Riphah Campus vs. 7 bots, Sunset Circuit practice vs. 4 bots, online via the original Node server |

## Getting started

1. Install Unity **6000.6.2f1** with Unity Hub (the pinned version wins over
   any other version mentioned in documentation).
2. Clone the repository and add the folder in Unity Hub (**Add > Add project
   from disk**). The first import takes a few minutes.
3. Open `Assets/_Project/Scenes/Main.unity` and press **Play**.
4. Choose **Play Riphah Campus** for the expanded map, or **Classic Practice** for Sunset Circuit.

A `Bootstrap` component creates the game on start, so `Main.unity` only needs
a camera.

### Optional: switch rendering to URP

The URP package is installed but no pipeline asset is assigned, so the game
currently renders with the Built-in pipeline (the code picks the matching
shader automatically). To use URP: **Assets > Create > Rendering > URP Asset
(with Universal Renderer)**, then assign that asset under **Project Settings >
Graphics** and each level in **Project Settings > Quality**. Re-check the look
afterwards; light intensities were tuned for the current setup.

## Riphah campus arena (offline)

The expanded campus includes Flight Deck, Skyline, both road crossings, the
roadside recovery ramps and the university grounds. See [docs/CAMPUS.md](docs/CAMPUS.md)
for the map and collision imports.

## Controls

| Action | Keys |
|---|---|
| Accelerate / brake-reverse | W / Up, S / Down |
| Steer | A / D, Left / Right |
| Fire (hold to charge the cannon) | Space |
| Scoreboard | Tab (hold). Your kills and deaths also appear on the HUD. |
| Menu (Leave Match, Quit) | Esc (the match keeps running) |

Touch controls are not implemented yet.

## Project layout

```
Assets/_Project/
  Scenes/Main.unity            bootstrap scene (camera only)
  Scripts/Core/                pure C# simulation, no UnityEngine dependency
  Scripts/Runtime/             MonoBehaviours: arena, karts, camera, UI, audio, online client
  Scripts/Tests/EditMode/      simulation unit tests
  Scripts/Tests/PlayMode/      runtime integration tests
docs/QA_CHECKLIST.md           manual test checklist
CHANGELOG.md                   what changed and what is still unverified
```

`Simulation.cs` is a port of the TypeScript `simulation.ts`. Game logic uses
`double` for parity with the source and converts to `float` at the Unity
boundary (`Coord.cs`). Do not retune balance constants without updating the
simulation tests.

## Online play

The Unity client speaks the original Node server's WebSocket JSON protocol
(`/ws`). It does **not** replace the server: run the original server
(default `ws://localhost:3001/ws`) and set the address under **Settings** in
the lobby. If the connection fails, the lobby shows the error and **Practice
Alone** still works.

## Tests

- In the Editor: **Window > General > Test Runner** > EditMode / PlayMode >
  Run All.
- CI (`.github/workflows/unity-ci.yml`) runs both suites with GameCI and needs
  the `UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD` repository secrets.
  An optional Windows build job is enabled by setting the repository variable
  `ENABLE_UNITY_BUILD` to `true`.

## Building

**File > Build Profiles** (or Build Settings), choose Windows / macOS / Linux
or WebGL, and build. The scene list is stored in
`ProjectSettings/EditorBuildSettings.asset`. Before shipping, run through
`docs/QA_CHECKLIST.md` on the actual player build, not only in the Editor.

## Known limitations

- No touch controls, no gamepad support, English UI only.
- Expanded campus matches run offline. Online rooms use the server's original arena.
- Online mode needs the separate Node server.
- No license file is included yet. Add one before distributing the project.
