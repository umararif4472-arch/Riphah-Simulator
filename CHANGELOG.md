# Changelog

## Unreleased: Riphah campus arena

### Added
- **Campus arena (offline):** new `ArenaLayout`, `CampusBuilder`, lobby button
  and `CampusLayoutTests`. `GameRoom` now takes a layout (default unchanged).
  Not compiled or run yet; see docs/CAMPUS.md.

## Unreleased: stabilisation pass

All changes were made by reading the source and the Unity Editor log from the
last local session (no compile errors were logged). Nothing here has been run
in Unity yet; see "Verification" below.

### Fixed
- **Build produced nothing:** `EditorBuildSettings` had no scenes. `Main.unity`
  is now registered.
- **Materials broke in player builds:** `Shader.Find` returns null in a build
  unless the shader is included. `Standard` and `Universal Render Pipeline/Lit`
  are now in *Always Included Shaders*, and shader lookup has fallbacks and a
  clear error message.
- **Buttons did nothing:** the UI `EventSystem` was created without an input
  module, so no clicks were delivered. A `StandaloneInputModule` is now added
  (the project uses *Active Input Handling = Both*).
- **Practice Alone could stay blank after a failed online join:** the match
  loop remained in online mode. Failed connections now reset it, and starting
  practice always leaves online mode.
- **One ramp was invisible from above:** the two ramps wound their triangles in
  opposite directions. Ramps are now double-sided with correct lighting.
- **Shield and ice were solid:** the alpha value was ignored by opaque
  materials. They now use transparent materials.
- **Floating text:** arena signs, loot-box "?" and name labels now get a font
  and face the camera (`BillboardLabel`).
- **Empty scene crash:** `GameManager` created an untagged camera, so
  `Camera.main` stayed null.
- **Mute setting had no effect** and did not silence the engine sound.

### Improved
- Materials are cached and shared (previously a new `Material` per primitive,
  never freed): fewer draw calls and no material leak.
- Generated `AudioClip`s are cached (previously one leaked per shot / explosion).
- Particle spheres and rings no longer keep unused colliders.
- UI scales with screen size (reference 1920x1080); toggles and input fields
  are now visible and aligned.
- Esc menu gained **Leave Match** and **Quit Game**.
- `runInBackground` is on so online sessions survive losing window focus.
- Company / product name set (`Riphah` / `Riphah Go Kart`).
- Repository hygiene: fuller `.gitignore`, `.gitattributes`, `.editorconfig`,
  rewritten README, QA checklist, and an opt-in build job in CI.

### Verification
- Not compiled or run in Unity by the author of these changes.
- Open the project, confirm the console is free of errors, run the EditMode
  and PlayMode tests, then work through `docs/QA_CHECKLIST.md`.
