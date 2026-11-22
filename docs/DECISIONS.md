# Design and Technical Decisions

Format: **Decision**, reason, alternatives considered.

---

## D-001 Work in phases with approval gates (Phase 0)
- **Decision:** Build in small phases; stop after each and wait for Bushra's approval.
- **Reason:** Limited usage budget, and a beginner owner who needs to understand each step.
- **Alternatives:** Build the whole demo in one pass (rejected: hard to review, costly to redo).

## D-002 Reuse the template's XR Origin prefab by reference (Phase 0)
- **Decision:** Reference the VR template's XR Origin prefab in our scenes instead of building a rig from scratch.
- **Reason:** It already has teleport, snap turn and controller setup tuned for Quest. Less work, fewer bugs. We do not edit the template files.
- **Alternatives:** Build a minimal rig from scratch (rejected: more work, easy to get input wiring wrong).

## D-003 Keep `SampleScene` untouched (Phase 0)
- **Decision:** Leave the template's `SampleScene` as is. Remove it from Build Settings once our hub scene exists.
- **Reason:** Brief says not to edit template sample content. Our scenes live in `Assets/_Project/Scenes`.
- **Alternatives:** Delete or edit it (rejected: breaks the "do not touch template" rule).

## D-004 Assemble scenes with code run through the Unity Editor connection (Phase 0)
- **Decision:** Build scenes and assets by running C# in the open Editor (Unity CLI `script eval`), not by hand-editing `.unity` or `.prefab` files.
- **Reason:** The Editor validates changes; hand-edited YAML can corrupt scenes. It also makes setup repeatable and saves Bushra's clicks.
- **Alternatives:** Hand-edit scene YAML (rejected: fragile); ask Bushra to click everything (rejected: slow for a beginner).

## D-005 Remove the unused `com.unity.ai.assistant` package (Phase 1)
- **Decision:** Remove it using the Editor's package command.
- **Reason:** It is a pre-release package we do not use. Its own code fails an analyzer rule (`UAC0020`), which blocks compilation of every project script. Approved by Bushra because it edits `Packages/manifest.json`.
- **Alternatives:** Try a newer version (rejected: pre-release, may stay broken, costs usage). Work around it (rejected: no project script could compile).

## D-006 Use the template's controller rig, not the hands rig (Phase 1)
- **Decision:** Place `Complete XR Origin Set Up Variant` (controllers). The template scene itself uses the Hands variant.
- **Reason:** The wand, dial and haptics need controllers. Quest 2 has no reliable hand tracking for this.
- **Alternatives:** Hands variant (rejected for now; can be added later).

## D-007 Teleport + snap turn only, by overrides (Phase 1)
- **Decision:** On both controllers set `m_SmoothMotionEnabled = false` and `m_SmoothTurnEnabled = false`. Do not delete the other locomotion providers.
- **Reason:** Comfort rule (no smooth motion). Overrides on the prefab instance can be reverted in the Inspector (Overrides > Revert).
- **Alternatives:** Remove move/climb/jump components (rejected: not revertible, breaks the prefab link).

## D-008 Use the XR Interaction Simulator, not the XR Device Simulator (Phase 1)
- **Decision:** Import XRI's "XR Interaction Simulator" sample, enabled for Editor Play mode only.
- **Reason:** CLAUDE.md says "XR Device Simulator", but XRI marks the Device Simulator as the older tool. The Interaction Simulator is the current one and does the same job (fake headset and controllers with keyboard and mouse).
- **Alternatives:** Classic Device Simulator (rejected: legacy).

## D-009 Scene built by running code in the Editor (Phase 1)
- **Decision:** Scenes, materials, volume and prefabs were created by Editor scripts run through the Unity CLI. Runtime scripts (Palette, InfoPanel, AudioManager, HapticsHelper) are normal `.cs` files.
- **Reason:** Editor validates every change; runtime scripts are part of the product and must live in the project.
- **Alternatives:** Hand-edit scene YAML (rejected: fragile).

## D-010 Dust as GPU-instanced view-aligned quads (Phase 1)
- **Decision:** Particle renderer in Mesh mode with a 2-triangle quad, aligned to the view, with GPU instancing.
- **Reason:** The default billboard mode does not use GPU instancing. Sphere meshes would cost about 230k triangles for 300 particles.
- **Alternatives:** Billboards (no instancing), sphere meshes (too many triangles).

## D-011 Keep `SampleScene` in Build Settings for now (Phase 1)
- **Decision:** `Foundation` is scene 0; `SampleScene` stays until the hub scene exists (Phase 6), as agreed in D-003.
- **Reason:** The Foundation scene is not the hub.

## D-012 Postpone Quest graphics setup (Phase 1)
- **Decision:** Do not install Android Build Support or run the Quest URP/OpenXR setup yet.
- **Reason:** About 2.5 GB download, 8.5 GB disk, long Android re-import. The demo is tested in the Editor with the simulator first. Chosen by Bushra.
- **Consequence:** HDR is off in the current URP asset, so emissive glow is weaker than on the final Quest build. Bloom threshold is 0.8 as a workaround. Quest numbers (72 fps, foveation) are untested.
- **Alternatives:** Install now (rejected by Bushra for now).

## D-013 One reusable rig prefab variant (Pre-Phase 2)
- **Decision:** Create `Prefabs/LightSwitchRig.prefab`, a variant of the template's `Complete XR Origin Set Up Variant`. All rig settings live there; every scene uses it.
- **Reason:** One place to change comfort or camera settings for all scenes. The template is untouched and every setting stays revertible (overrides).
- **Alternatives:** Re-apply the same overrides in each scene (rejected: easy to forget, drifts apart).

## D-014 Hide tooltips by switching off gaze detectors (Pre-Phase 2)
- **Decision:** Disable the template's `CalloutGazeController` components in the variant.
- **Reason:** Tooltips only appear after a gaze dwell that these components detect. Deactivating the callout objects instead produced coroutine errors in other template scripts.
- **Alternatives:** Deactivate the callout objects (rejected: errors); clear tooltip references (rejected: tooltips would then stay visible at start); delete them (rejected: breaks the template link).

## D-015 Screenshot tool: save dialog, forced folder, render request (Pre-Phase 2)
- **Decision:** Menu item opens a save-file dialog for the name; the file is always written to `docs/screenshots/`. Rendering uses URP `SingleCameraRequest` into a 1920x1080 render texture.
- **Reason:** Unity menus have no text-input prompt; a save dialog is the simplest way to type a name. A render request gives an exact resolution independent of the Game view size and works in Edit mode.
- **Alternatives:** `ScreenCapture.CaptureScreenshot` (Play mode only, uses Game view size); a custom editor window (more code for the same result).


## D-016 Model everything procedurally from Python scripts (Phase 2)
- **Decision:** Build all four hero assets with Blender Python scripts kept in `art_source/`, plus a saved `.blend`.
- **Reason:** Clean, controllable low-poly topology and exact triangle budgets; no licensing questions; any asset can be rebuilt or tweaked in seconds. The scripts survived a Blender scene reset that destroyed the live objects.
- **Alternatives:** Poly Haven / Poly Pizza models (allowed, but none fit organelle-level cells and the style would not match); AI generators (not allowed); hand-modelling in the Blender UI (slow and not reproducible).

## D-017 Separate parts, pivots at joints, UV `u` along fibres (Phase 2)
- **Decision:** Each model is split into named parts. Pivots: channel halves at the pore centre; flagella, tail and ears at their base; mouse head at the neck. On the neuron's axon and dendrites, UV `u` is the distance from the soma.
- **Reason:** Lets Unity animate by moving or rotating parts (no skeleton) and lets a shader send a spike along the axon with one UV coordinate. Keeps Phases 3-5 simple.
- **Alternatives:** One merged mesh per asset (cannot animate halves or limbs); a skinned rig (more work, little gain for this demo).

## D-018 Name parts by the animal's own sides and by Unity axes (Phase 2)
- **Decision:** `_L`/`_R` mean the animal's own left/right (in Unity, `_L` is at -X). Channel halves are `Channel_Half_PosX` and `Channel_Half_NegX`, by Unity axis.
- **Reason:** Blender (front = -Y) and Unity (front = +Z) mirror X on import; names chosen in Blender's view were wrong in Unity.
- **Alternatives:** Keep Blender-view names and document the swap (rejected: bug trap).

## D-019 FBX export and import settings (Phase 2)
- **Decision:** Export Y-up, forward -Z, apply scale, no materials, no animation. In Unity: material import None, no animation, no cameras or lights, not readable, no mesh compression.
- **Reason:** 1 unit = 1 m with scale 1.0; our own emissive materials are made in Unity; smaller assets.
- **Alternatives:** Embedded materials (rejected: the brief says materials are made in Unity).

## D-020 Emissive materials need the RealtimeEmissive flag (Phase 2)
- **Decision:** Emissive URP Lit materials set `globalIlluminationFlags = RealtimeEmissive` and the `_EMISSION` keyword.
- **Reason:** URP re-derives the keyword from that flag; `None` turns emission off silently.
- **Alternatives:** Unlit materials (no lighting at all); a custom shader (Phase 3 will add one for the travelling spike).

## D-021 ModelPreview scene, kept out of Build Settings (Phase 2)
- **Decision:** A separate `ModelPreview` scene for looking at and screenshotting the assets.
- **Reason:** Shows the assets without touching `Foundation`; useful for the report.
- **Alternatives:** Put models into `Foundation` (rejected: clutter in the base scene).
