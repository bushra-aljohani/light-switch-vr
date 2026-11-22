# Development Log

Dated progress log. One entry per phase: what was built, files changed, problems and fixes.

---

## 2026-11-22 — Phase 0: Project inspection and plan

**Goal:** Read the brief, inspect the project, propose a plan. No project changes.

**What was done**
- Read `CLAUDE.md` (project brief).
- Inspected the Unity project: version, packages, scenes, template folders.
- Proposed a phased plan (Phases 1–7) and asked two questions.

**Findings**
- Unity 6000.6.4f1, URP 17.6.0, XR Interaction Toolkit 3.6.1, OpenXR 1.18, Meta OpenXR 2.6.1.
- TextMeshPro essentials already imported.
- Only template scenes exist: `SampleScene` (VR template lab room, in Build Settings) and `BasicScene` (almost empty).
- `Assets/_Project/` did not exist. The project was not a git repository.
- The XR Device Simulator is not imported. It ships as a sample inside the XRI package.
- Blender MCP was not available at this point.

**Files changed:** none.

**Problems and solutions**
- A first file search ran over `Library/` and returned about 50,000 files. Fixed by searching `Assets/` only.

**Decisions made with Bushra** (details in `DECISIONS.md`)
- Reference the template's XR Origin prefab instead of building a rig.
- Keep `SampleScene` untouched; remove it from Build Settings once the hub exists.

**Follow-up requirements added after Phase 0**
- Documentation section added to `CLAUDE.md`; these `docs/` files are updated every phase.
- Use the Unity plugin skills for all Unity work.
- Blender MCP is now connected: use it for Phase 2 instead of the procedural fallback. Poly Haven and Poly Pizza are allowed (log each in `ASSET_CREDITS.md`). AI model generation services are not allowed.

---

## 2026-11-22 — Phase 1: Foundation

**Goal:** Folders, palette, post-processing, dark environment, XR rig with teleport, info panel, audio manager, haptics helper.

**What was built**
- `Assets/_Project/` folders: Scenes, Scripts, Art/Models, Art/Materials, Audio, Data, Prefabs.
- `Palette` ScriptableObject plus `Palette.asset` (navy void, cyan/blue hero light, orange-red ions, UI colours).
- Scene `Foundation`: dark void, exponential fog, 300 floating dust particles (GPU-instanced, view-aligned quads), a global Volume (light bloom, neutral tonemapping), a dark floor disc with a glowing cyan rim (teleport area), soft blue directional light.
- XR rig: the VR template's `Complete XR Origin Set Up Variant` prefab (linked instance). Set to teleport + snap turn only.
- `InfoPanel`: world-space panel (1.2 m x 0.7 m, 1.75 m away, TextMeshPro 40-64 pt, footer "Simplified educational model"), saved as a prefab.
- `AudioManager`: pool of 8 spatial AudioSources. `HapticsHelper`: vibrate one or all controllers.
- XR Interaction Simulator imported and enabled for Editor Play mode.

**Files changed**
- New: `Assets/_Project/Scripts/Core/{Palette,AudioManager,HapticsHelper}.cs`, `Assets/_Project/Scripts/UI/InfoPanel.cs`, `Assets/_Project/Scenes/Foundation.unity`, `Assets/_Project/Prefabs/InfoPanel.prefab`, `Assets/_Project/Data/{Palette,FoundationVolume}.asset`, `Assets/_Project/Art/Materials/{Dust,FloorDark,GlowCyan}.mat`, `DustSoft.png`, `Assets/Samples/.../3.6.1/XR Interaction Simulator/` (package sample).
- Changed: `Packages/manifest.json` (removed `com.unity.ai.assistant`), Build Settings (Foundation added first), interaction layer 31 named `Teleport`, XRI simulator settings.
- Docs: `CLAUDE.md` (documentation section), all files in `docs/`, `.gitignore`.

**Problems and solutions**
- *Compile error blocked all scripts.* The unused `com.unity.ai.assistant` package (pre-release) failed an analyzer rule in its own code, so no project script could load. Bushra approved removing it; compile is clean now.
- *Editor was open but the CLI saw no instance.* The Pipeline package loads when the Editor window gets focus. Clicking the Editor fixed it.
- *Deprecated API warning* in `HapticsHelper` (`FindObjectsSortMode`). Switched to the overload without it.
- *HDR is off* in the project's URP asset, so emissive colours above 1.0 will not bloom much yet. Bloom threshold set to 0.8 as a workaround. To be fixed by the Quest graphics setup (next step).
- *Template rig has no XR Interaction Manager or EventSystem.* Added both to the scene.

**Screenshots to take (Bushra)** — see end of phase report.

**Left open on purpose:** Quest graphics/OpenXR setup. It needs Unity Android Build Support (about 2.5 GB download, 8.5 GB on disk, switches platform to Android). Bushra chose to skip it for now (2026-11-22). Do it before the first headset build; until then HDR is off and bloom is weak.

---

## 2026-11-22 — Before Phase 2: screenshot tool, tooltips, rig variant, fixes

**Requests from Bushra:** (1) menu item to capture 1920x1080 screenshots into `docs/screenshots/`; (2) hide the template's controller tooltips.

**What was built**
- `Tools > Light Switch > Capture Screenshot` (`Assets/_Project/Scripts/Editor/ScreenshotTool.cs`). A save dialog asks for the name; the PNG always goes to `docs/screenshots/`. Renders the main camera at 1920x1080 through URP's render-request API, so it works in Edit and Play mode.
- `Assets/_Project/Prefabs/LightSwitchRig.prefab`: a prefab variant of the template rig with our settings (tooltips off, teleport + snap turn, dark camera background, post-processing on, facing forward). `Foundation` now uses it.
- `docs/screenshots/phase1_info_panel.png`: first real capture (made with the new tool by Claude Code).

**Problems and solutions**
- *First tooltip attempt caused 7 errors per Play session.* Deactivating the "Affordance Callouts" objects made other template scripts start coroutines on inactive objects. Fixed by leaving the objects active and switching off the 4 `CalloutGazeController` components instead (they trigger the tooltips after a 1 s gaze). Verified: 0 visible tooltips, 0 new errors.
- *Info panel was behind the viewer.* Seen in the first capture. The template rig prefab itself is rotated 130 degrees, which the variant inherited. Fixed in the variant and the scene instance. Verified after reload: rig and camera yaw 0.
- *Info panel was at floor level.* Its height was lost when it was moved as a prefab instance. Now set directly and recorded: y = 1.4 m, z = 1.75 m. Verified after reload.
- *Info panel looked teal, not dark navy.* The cyan border image sat under the 85% opaque background and tinted it. Border is now four thin strips. Verified in a new capture.
- *Overrides survive a reload.* After each change the scene was reopened from disk and read back, because changes made by script are not always recorded as prefab overrides.

**Known visual issue (not fixed):** the floor reads as a light blue-grey, not near-black, and its glowing rim is not visible from the start position. To be tuned in the polish phase.
