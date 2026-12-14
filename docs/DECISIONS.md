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


## D-022 One shared custom shader, `LightSwitch/Organic` (Phase 3)
- **Decision:** Every cell, body, membrane, wand and beam uses one hand-written URP shader.
- **Reason:** One look everywhere (fresnel rim, depth gradient, translucency, active-only glow). One place for the spike effect. Simple maths, one light, no shadows: Quest-friendly. Includes the stereo macros that single-pass rendering needs.
- **Alternatives:** Shader Graph (cannot be written or reviewed as text); URP Lit with emission (no rim, no gradient, no spikes; emission always on, which breaks "light carries meaning").

## D-023 Spikes travel along UV `u`, driven by a list of spike ages (Phase 3)
- **Decision:** `NeuronCell` keeps up to 24 live spikes and sends their ages to the shader as a global array. The shader lights the fibre where `u = age x speed`.
- **Reason:** Each wand pulse is exactly one spike on screen (no assumption of regular timing). No per-frame mesh work. Bushra asked to keep the spike driven by `u`.
- **Alternatives:** A periodic wave formula in the shader (breaks when the rate changes mid-train); particles along a curve (more objects, not tied to the model).

## D-024 Light only on active things (Phase 3)
- **Decision:** Resting cells have no emission; only the soma while lit, spikes, the wand tip and beam glow. Blue is used only for active light.
- **Reason:** Bushra's requirement: light must carry meaning, so a glow tells the learner something is happening.
- **Alternatives:** Always-on glow (looks nice, teaches nothing).

## D-025 A pulse counts only if the beam really hits the neuron (Phase 3)
- **Decision:** Each pulse sphere-casts from the wand tip; the nearest thing hit decides. Neuron: spike. Anything else: miss (counted, shown, no spike).
- **Reason:** This is the causal experiment: no light on the cell, no response. Also lets the learner try a control (aim away).
- **Alternatives:** Spike on every pulse (no causal logic).

## D-026 Soft beam modulation instead of a hard strobe (Phase 3)
- **Decision:** The beam stays on while the trigger is held; each pulse only brightens it briefly (alpha 0.10 to 0.22).
- **Reason:** 20-30 hard on/off flashes per second is in the range that can trigger photosensitive reactions. The pulse timing is still exact for spikes, sound and the trace.
- **Alternatives:** Full on/off flashing (more literal, less safe).

## D-027 Dial = template `XRKnob` plus buttons (Phase 3)
- **Decision:** Use the VR template's `XRKnob` (angle increment snaps to four positions) and add four buttons on the instruction panel that set the same value.
- **Reason:** The brief asks for a dial; buttons give a reliable fallback in the simulator and for users who struggle with twisting.
- **Alternatives:** Custom twist script (more code); buttons only (not a dial).

## D-028 Procedural crackle sound, no audio files (Phase 3)
- **Decision:** `ProceduralAudio.Crackle()` builds a 70 ms noise-and-click clip at start; played through `AudioManager` at the neuron.
- **Reason:** No licensing or files; short and pitch-varied so 30 per second stays pleasant.
- **Alternatives:** Recorded clip (later, if wanted).

## D-029 Build tools instead of one-off scripts (Phase 3)
- **Decision:** `AssetFactory` and `SceneBuilders` are menu items in the project; every material, prefab and scene of this phase is rebuilt by them.
- **Reason:** Repeatable (fix a value, press one button), and reusable for the next scenes. Replaces the throwaway scratch scripts used in Phase 1-2.
- **Alternatives:** Hand-built scenes (not reproducible).

## D-030 InfoPanel layout rows (Phase 3)
- **Decision:** Panel is a vertical layout (title, body that fills, footer). `AddRow(height)` inserts a fixed row for buttons or a plot. Body text shrinks to fit (min 26) instead of being cut.
- **Reason:** Fixes the cut-off footer and the gap under the title; nothing can overlap.
- **Alternatives:** Hand-placed anchors per panel (the cause of the original gap).

## D-031 Controllers neutral grey by material override on the rig variant (Phase 3)
- **Decision:** `LightSwitchRig` overrides all controller materials with `ControllerGrey`; the scene light is neutral-cool, not saturated blue.
- **Reason:** The template materials were already grey; the blue came from the light. Blue is reserved for active light.
- **Alternatives:** Edit the template materials (not allowed).


## D-032 Keyboard demo mode for the Neuron scene (Phase 3 addendum)
- **Decision:** Hold Space = wand auto-aims at the neuron and shines light; Shift+Space = aim away; 1-4 = rate.
- **Reason:** Simulator aiming with a mouse is hard for a first try, and the same mode makes the 90-second demo recording reliable.
- **Alternatives:** Only the simulator controls (works, but fiddly); a separate test scene (duplicate work).


## D-033 Demo Mode is a reusable base class, in every scene (Phase 3 addendum)
- **Decision:** `Core/DemoMode.cs` is an abstract base. Each scene adds a small subclass with its own keys and its own 60-second timeline. Common to all: `P` autoplay, `F1` hide hint, on-screen hint, slow camera dolly, `R` reset (changed to `F4`, see D-067). Replaces the earlier `DemoKeyboard` (D-032).
- **Reason:** Bushra's rule: the same pattern in every later scene; reliable recording of the demo video; easy first try without aiming a simulated controller.
- **Alternatives:** One script per scene with copy-pasted code (drifts apart); the simulator only (hard to aim, not repeatable).

## D-034 Demo Mode is desktop-only and invisible in headsets (Phase 3 addendum)
- **Decision:** The code is wrapped in `UNITY_EDITOR || UNITY_STANDALONE`, so Android (Quest) builds contain only an empty stand-in class. On a desktop build with a headset active, it switches itself off.
- **Reason:** Bushra's requirement: off in headset builds. An empty stand-in keeps scenes loading without missing-script warnings.
- **Alternatives:** A runtime flag only (the code would still ship).

## D-035 Autoplay moves the XR rig, not the camera (Phase 3 addendum)
- **Decision:** During autoplay the rig root glides slowly (about 0.5 m, with a 6 degree turn, eased) and is put back at the end.
- **Reason:** Moving the simulated headset directly is overwritten by the simulator each frame; moving the rig is stable. Desktop recording only, so the "no forced camera motion" comfort rule for headsets still holds.
- **Alternatives:** A separate recording camera (needs a second camera and does not match the player's view).


## D-036 The circuit has exactly one answer, found by the control (Phase 4)
- **Decision:** Six groups: A sound, B place, C fear memory (answer), D freezing relay, E reward, F walking. Learned mouse freezes when C or D is lit; the control mouse freezes only when D is lit. A and B feed C weakly (one input is too weak alone).
- **Reason:** The control experiment now matters: D freezes both mice (output, not memory), C freezes only the mouse that learned (memory). Decoys A, B, E, F give other or no behaviours.
- **Alternatives:** Only C freezes (the control would add nothing); A and B also freeze (four groups look alike, no unique answer; found and rejected by the check).

## D-037 Spoiler policy: the partner explains, never names the answer (Phase 4)
- **Decision:** Answers describe what a test showed and why, and refer to groups only as Group A to F. Hidden roles stay in `hidden_role` and are never printed by the partner.
- **Reason:** The partner should teach reasoning, not give the solution.
- **Alternatives:** A hint mode that names the answer after N tests (could be added later).

## D-038 Graph conditions instead of hard-coded outcomes (Phase 4)
- **Decision:** Edge flags `when` (needs a learned fear) and `weak` decide which routes are walked, so the same BFS explains both mice.
- **Reason:** The explanation comes from the graph, as the brief asks ("answers from graph traversal"), and an LLM backend can later use the same facts.
- **Alternatives:** One hand-written answer per scenario (not graph-based).

## D-039 Facts and sources are flagged for the neurologist (Phase 4)
- **Decision:** Nodes about people and papers carry `source` and `verify: true`. The 2026 Nobel statement comes from the project brief only.
- **Reason:** The scientific claims must be checked by an expert before the demo; the brief's Nobel claim could not be checked independently.
- **Alternatives:** Leave sources out (not honest for a science demo).


## D-040 The knowledge graph drives the experiment, not only the explanations (Phase 4)
- **Decision:** `CausalLabModel.Fire()` walks `kg.json` (edge flags `when` and `weak`) to decide which groups fire and what the mouse does.
- **Reason:** The partner can never contradict what the player saw; one source of truth, as Bushra asked.
- **Alternatives:** Hard-coded outcomes plus a separate knowledge graph for text (could disagree).

## D-041 Letters shuffled at every restart; roles named by id (Phase 4)
- **Decision:** Groups have role ids (`grp_memory`, `grp_freeze`, ...); the letters A-F are assigned at random on each restart. Layout is by role.
- **Reason:** Bushra's decision: the answer cannot be memorised; the wiring stays readable.
- **Alternatives:** Fixed letters (answer memorised after one game).

## D-042 Control rule: the answer needs a control run; final decision after the last test (Phase 4)
- **Decision:** Submitting a group before its control run is refused without penalty. After the 5th test the player may still make one final decision: success needs the right group and its control, otherwise failure.
- **Reason:** The brief says success needs the correct group and the control; failure when the budget runs out. A final decision avoids locking a player who used all tests on the last one.
- **Alternatives:** End the game immediately at 0 tests (harsh).

## D-043 ILabPartner contract for a later LLM (Phase 4)
- **Decision:** `ILabPartner.AskAsync(query, experimentState)` returns text, a highlight path, the facts used and a grounded flag. `GroundingFacts` gives a backend only visible facts plus a forbidden-phrase list. Free text is optional (`SupportsFreeText`).
- **Reason:** Bushra's plan: the graph stays the source of truth and the offline fallback; an LLM answers free text grounded only in graph facts and the current state, with credentials supplied outside the project.
- **Alternatives:** Let an LLM see the whole graph (would leak the answer).

## D-044 Two panel layouts: simulator and headset (Phase 4)
- **Decision:** In the Editor the panels sit in the screen areas the simulated controllers do not cover; when a headset is active they are larger and flank the circuit at eye level.
- **Reason:** The simulated controllers cover the lower corners of the Game view; a headset has no such problem and needs larger text. The headset layout is untested.
- **Alternatives:** One layout (either unreadable in the simulator or too small in a headset).

## D-045 Demo Mode for the Causal Lab solves the puzzle the right way (Phase 4)
- **Decision:** Autoplay tests the memory group, asks why, runs the control, asks why we need it, tests the relay group, then answers correctly; fixed letters (seed 12345) for repeatable recordings.
- **Reason:** The demo video should show the method (hypothesis, test, control, conclusion), not luck.
- **Alternatives:** A random run (not repeatable).


## D-046 NeuroMorpho data policy (Phase 4b)
- **Decision:** The SWC file is downloaded by Bushra from the NeuroMorpho.Org website and stays outside the repository (ignored by `.gitignore`). The repository holds only the Blender mesh, the Blender script and the citations (original paper, "NeuroMorpho.Org (RRID:SCR_002145)", Tecuatl et al. 2024, and the NMO ID).
- **Reason:** NeuroMorpho forbids programmatic access outside its API or direct links, and does not say whether the SWC files may be redistributed; CC BY 4.0 asks for attribution. Keeping the source file out of the repo avoids any redistribution question.
- **Alternatives:** Commit the SWC (redistribution not stated by the site); have Claude Code download it (conflicts with the access rule).

## D-047 Any procedural change to the real morphology is documented (Phase 4b)
- **Decision:** If the real axon is incomplete or has to be extended, shortened or rescaled for the scene, the change is written in this file and in `ASSET_CREDITS.md`, and the scene labels it as a simplified model based on a real neuron.
- **Reason:** Scientific honesty: the viewer must be able to tell what is real data and what is added.
- **Alternatives:** Silent edits (not acceptable).


## D-047 (extended) What was truncated or added to the real morphology (Phase 4b)
- **Decision:** Keep the first 450 um of the real main axon plus 4 collaterals (about 220 um, one 90 um side branch each) with swollen terminals; the main axon ends at the cut. Everything is labelled as a simplified model based on NMO_113909.
- **Reason:** Bushra chose truncation. The real axon is 64.7 mm long in total (6.9 mm from the soma to its farthest tip), about 100 times longer than the dendritic tree, which would not fit a room-scale scene.
- **Alternatives:** Compress the whole axon (distorts branch geometry); procedurally extend an incomplete axon (not needed: the axon is "Axon Complete").

## D-048 Intermittent myelin on the main axon only (Phase 4b)
- **Decision:** Five myelin sheaths on the main axon (internodes at 45-105, 113-175, 183-235, 300-360 and 368-430 um from the soma, nodes about 8-12 um wide, exaggerated) with a longer bare stretch in the middle; none on the collaterals or in the first 45 um. Documented as a simplification.
- **Reason:** Bushra's instruction: layer 2-3 pyramidal axons are only partly myelinated (e.g. Tomassy et al., 2014, Science), so uniform myelin would be wrong. Exact sheath positions are our design, not measured.
- **Alternatives:** Uniform myelin (not accurate); no myelin (loses the nodes of Ranvier teaching point).

## D-049 Saltatory spike timing baked into a second UV set (Phase 4b)
- **Decision:** UV0.x stays the path distance from the soma (0 to 1) so the old shader mode works. A second UV set holds the spike arrival time in seconds and a glow mask. The `Organic` shader has an optional "arrival time" mode that uses it. Unmyelinated speed 16 units/s; myelinated 5x faster; 25 ms pause at each node; core glow hidden under the sheath (mask 0.22) so the spike appears to jump between nodes.
- **Reason:** Bushra asked that the spike visibly jump between the gaps and be faster over myelin, and to keep UV u. Speeds are scaled for visibility, not physiological.
- **Alternatives:** Change the speed in the shader by region (needs per-part parameters); animate separate objects (more objects, drift).
- **Measured:** about 14 units/s on bare parts and about 69 units/s under sheaths in the imported mesh (design 16 and 80; averaged over 5 um buckets that include the node delays).

## D-050 Scale 50 um per unit; designed thickness; enlarged soma (Phase 4b)
- **Decision:** 1 Blender unit = 50 um. The file has no real diameters, so thickness tapers with sub-tree size and is exaggerated about 10x for dendrites; the soma is an enlarged ellipsoid with a nucleus.
- **Reason:** At 100 um per unit the dendritic tree was tiny next to the axon; at 50 um per unit soma, dendrites and spines are readable at room scale.
- **Alternatives:** True proportions (thin invisible fibres, 1.7 um soma).

## D-051 Orientation: axon along +X, slight upward slope in the scene (Phase 4b)
- **Decision:** The cell is rotated so the kept axon runs along +X (to the left in Unity), then tilted 10 degrees in Blender and 18 degrees up in the scene, so the axon passes above the panels.
- **Reason:** The file has no real apical dendrite type and the real axon curves; this gives a clear left-to-right flow and keeps the panels uncovered.
- **Alternatives:** Upright pyramidal orientation (axon would descend below the floor).

## D-052 Spike array renamed to `_LS_SpikeAges`, 32 spikes (Phase 4b)
- **Decision:** The global shader array now holds 32 spike ages and is named `_LS_SpikeAges`.
- **Reason:** At 30 pulses per second with the longer axon about 27 spikes can be alive at once; Unity keeps a global array at its first size (24) until the Editor restarts, so a new name avoids the restart.
- **Alternatives:** Restart the Editor after changing the size (easy to forget).

## D-053 One wand, shared `ILightTarget` (Phase 5)
- **Decision:** The wand now lights anything that implements `ILightTarget` (neuron, Gate channel, later algae). `LightWand.Buzz()` vibrates the hand that holds the wand.
- **Reason:** Reuse the wand and its beam in every scene. The old haptics call used the wand object, which is not the controller once grabbed.
- **Alternatives:** A separate wand per scene (duplicate code).

## D-054 Gate channel kinetics are slowed and simplified (Phase 5)
- **Decision:** Opening takes about 0.12 s, closing about 0.35 s, and under steady light the current peaks then settles to 70% (desensitisation). Real channelrhodopsin-2 is much faster.
- **Reason:** So the learner can watch the halves move. The peak-then-settle shape matches the published ChR2 current qualitatively. Labelled "simplified educational model".
- **Alternatives:** Real millisecond timing (not visible); instant on/off (loses the point).

## D-055 Gate ions: GPU-instanced particles, no physics (Phase 5)
- **Decision:** Outside ions drift in a box above the membrane; a stream of up to 60 ions/s runs down the pore and spreads out inside. Positive ions are orange-red (palette `ion`).
- **Reason:** Cheap on Quest (2 particle systems, max 340 particles, one shared material).
- **Alternatives:** Rigidbody ions (costly, not needed).


## D-056 Causal Lab in two stages (necessity vs sufficiency)
- **Decision:** Stage A (sufficiency): blue light on a group, learned mouse and control mouse only. Stage B (necessity) unlocks after one blue test and its control on the same group: adds the warning tone and the amber silencing light. One short instruction line per stage.
- **Reason:** Cognitive load: one idea at a time. Stage B needs the idea of a control first.
- **Alternatives:** Everything at once (too many controls for a beginner).

## D-057 Claim form and rule-based diagnosis (exact feedback text)
- **Decision:** At the end the learner picks a group, a claim (sufficient for freezing / necessary for freezing to the tone / both / neither / cannot conclude yet), whether a control was needed, and the group's role (holds the fear memory / passes the signal on / not involved). Feedback is deterministic and is a question, never the answer. The first matching rule is shown. Source: `ReasoningDiagnosis.cs`.
- **Evidence that counts:** sufficiency = blue light, learned mouse, no tone; control = same with the control mouse; necessity = amber on the group during the tone (learned mouse) compared with the tone alone.
- **Rules (in order) and exact text:**
  - R8 cannot conclude although blue, control, amber and tone-alone were all run (counts as wrong): "You have run activation, silencing and the control on these cells. Is there anything left that these results cannot tell you?"
  - R9 cannot conclude with evidence missing (never counts): "Good to hold back. Which test is still missing before you could say more?"
  - R1 claims sufficiency or memory without a blue test in the control mouse (nudge): "You have not compared this with the mouse that never learned fear. What could that comparison show that this test cannot?"
  - R1b "no control needed" (counts): "You said no control was needed. If the control mouse froze too, what would that tell you about where the freezing comes from?"
  - R2 claims necessity without an amber test (nudge): "Switching these cells on shows what they can do. Does it show they are needed for freezing to the tone? What could you do to find out?"
  - R2b amber test but no tone-alone baseline (nudge): "You silenced these cells, but did the mouse freeze to the tone with no light at all? What do you need to compare the amber test against?"
  - R3 claims sufficiency without a blue test on the learned mouse (nudge): "Silencing these cells stopped the freezing to the tone. Does stopping a behaviour show these cells can start it on their own? What would you try?"
  - R13 claims "necessary" only, without a blue test (nudge): "You say these cells are needed but not enough on their own. Which test shows whether switching them on is enough?"
  - R12 claims "neither" without both kinds of test (nudge): "To say neither, what two kinds of test would you need on these cells?"
  - R5 calls the sound group the memory (counts): "Silencing these cells stopped the freezing to the tone. It also stops the mouse hearing the tone. How could you separate 'needed to hear' from 'needed to remember'?"
  - R4 calls the freezing relay the memory (counts): "These cells made the control mouse freeze too, and it never learned fear. Can a memory that was never learned explain that? What else could these cells be doing?"
  - R6 calls another group the memory (counts): "Look at what lighting and silencing these cells changed. Did either change freezing? What does that say about their role?"
  - R7 under-claim, the other test already showed an effect (counts): "Your other test also showed an effect on freezing. What does that add to what you can say about these cells?"
  - R14 claim right, role wrong (counts), three texts: memory missed: "Compare the two mice: which one froze when these cells were lit, and what does that suggest about where the fear came from?"; "not involved" for cells that matter: "Silencing these cells changed the freezing to the tone. Can cells be 'not involved' if taking them away changes the behaviour?"; others: "What changed when these cells were lit or silenced? If nothing changed, what does that suggest about their role?"
  - R11 claim true but incomplete (nudge): "What you claim is supported so far. Is there another kind of test that could add to it?"
  - R10 fallback (counts): "Compare your claim with your own results for these cells: what did blue do, and what did amber do?"
  - Correct: memory group (solves the lab): "Correct. These cells are sufficient to make a mouse that learned fear freeze (the control mouse did not), and they are necessary for freezing to the tone. This says nothing about other kinds of freezing." Other groups with a correct claim, role and control get a "Correct for these cells ... Keep investigating." message and the lab continues.
- **"Nudge" rules** (missing evidence) only count as a wrong claim when no tests are left, so the learner can go and run the missing test.
- **Alternatives:** An LLM judge (not deterministic, needs a key); a single score (no scaffold).

## D-058 Precision: necessity is context-specific
- **Decision:** The claim is worded "necessary for freezing to the tone" everywhere (buttons, feedback, partner answers, kg text). The memory group is never described as necessary for all freezing.
- **Reason:** Silencing a group during a tone says nothing about other kinds of freezing (Bushra's rule).

## D-059 Tone and amber rules in the circuit
- **Decision:** The tone drives the sound group. The edge sound to memory carries a new flag `recall: tone`: strong only when the tone is on and the mouse learned fear, weak otherwise. Amber: the lit group cannot fire, so a signal that reaches it stops there (drawn as a stopped pulse). Amber with no tone changes nothing.
- **Result (checked by simulation):** tone alone freezes the learned mouse only; amber on memory or relay blocks the freezing; amber on sound blocks it too (the mouse cannot hear); amber on place, reward, walk changes nothing. The relay freezes both mice when lit but is not the memory.
- **Ground truth** (sufficient, necessary, role) is computed by simulating these rules, not from a table, so feedback always matches what the learner could see.
- **Alternatives:** A hand-written truth table (can drift from the rules).

## D-060 Three wrong claims, then a guided walkthrough; budget 8
- **Decision:** After the third wrong claim the lab ends with a walkthrough of the evidence for that group only: what blue showed, what the control showed, what the tone alone showed, what amber showed, marking which tests the learner ran. Also a cap of 6 claims in total. Budget is 8 tests (blue, amber, tone-only and control tests all count); a prediction is required before each test.
- **Reason:** Bushra's choice. 5 tests were too few for two stages.

## D-061 Reasoning log: local, anonymous
- **Decision:** One JSON file per run in `persistentDataPath/LightSwitchLogs/` with predictions, tests, partner questions, claims and diagnoses. A random session id, the shuffle seed and seconds since start; no name, device name or clock time. Nothing is sent anywhere.
- **Ethics:** Any use of these logs with real students needs ethics approval and consent first.
- **Alternatives:** Cloud logging (needs consent, a server and secrets: not now).

## D-062 Sources and `verify` in kg.json
- **Decision:** New nodes and edges carry a `source` field. The four papers (Liu 2012, Zhang 2007, Chow 2010, Tovote 2016) are confirmed by Bushra, `verify` is false. `sufficient_for` and `necessary_for` edges are kept out of `GroundingFacts` because they would give the answer away to the partner.

## D-063 Two Unity Editors on this PC
- **Decision:** While another agent works on Lab 8 in its own Editor, this project's Editor is opened separately and every CLI call sets `UNITY_PROJECT_PATH` to `C:\Users\Bushr\CS732_Final`. Nothing is sent to the other Editor.
- **Reason:** The CLI auto-detects "the" Editor; with one Lab 8 Editor open it sent early commands there (read-only status checks and one recompile, no changes). Noticed from a foreign error message, corrected immediately.

## D-064 One viewing arc, 1.5-1.9 m, big text, few words (readability rule for every scene)
- **Decision:** Content sits on one arc in front of the player: the hero object (circuit, neuron, membrane patch) in the middle at 1.9-2.3 m, panels at +-27 deg and 1.5 m, panel scale 0.00066 (0.79 m wide), body text 46-50 canvas units, buttons 44-60, one short instruction line per stage, no sentence longer than needed. In a headset the Lab uses a slightly larger scale and eye-level height.
- **Reason:** Bushra's screenshot: the circuit was 3.6 m away and panel text was small (roughly 10-15 px high at 1920x1080). With a 60 deg vertical (91 deg horizontal) field of view, three zones fit only if each panel is under about 0.8 m wide at 1.5 m.
- **Alternatives:** Bigger panels (they run off screen); fewer panels (the partner and the controls are both needed); changing the field of view only (does nothing for VR).

## D-065 Demo Mode camera views (F2) and autoplay framing
- **Decision:** `DemoMode.Views` lists named views (yaw, pitch, field of view). `F2` cycles them; view 0 is always the normal wide view and releases the rig again. Autoplay starts in the first close view and switches views at the right moments. The rig is turned about the head, not the floor.
- **Reason:** A close view makes panel text readable in a normal-size Game view and in the recorded video; the wide view stays the honest default.
- **Alternatives:** Moving the rig closer (teleports the learner); one fixed zoom (cannot frame both the circuit and a panel).

## D-066 The grey shape is the simulated controller and its ray; F3 and autoplay hide them
- **Decision:** `F3` hides or shows the simulator's controller models, rays and reticles (ray objects are switched off because the interactors switch their line renderers back on every frame). Autoplay hides them while it runs and puts them back. In normal play they stay visible (they are how you click in the Editor). Only in Play mode.
- **Reason:** The simulator is in point-and-click mode: the controllers turn to aim at the mouse pointer, so the grey controller body or the white ray is drawn at the pointer, very close to the camera (reproduced, `phase5c_ray_ribbon_cause.png`).
- **Alternatives:** Switch off point-and-click (clicking in the Editor would stop working); shrink the controller models (would also shrink them in a headset); move the content (the pointer can be anywhere).

## D-067 Demo Mode keys must not overlap the XR Interaction Simulator's keys
- **Decision:** The simulator binds `W A S D` and `Q E` (move), `Z X C V` (axis constraints and menus), `R` (reset), `H`, `Y`, `0`, `9`, `[` `]`, Tab, Space, Shift, the arrow keys and the backquote (read from its input actions file). Demo Mode now uses only keys outside that list:
  - All scenes: `P` autoplay, `F1` hide hint, `F2` camera view, `F3` hide hands, `F4` reset or restart.
  - Neuron and Gate: `L` light on or off (aimed at the target), `K` light aimed away (press again for off), Neuron `1`-`4` pulse rate.
  - Causal Lab: `1`-`6` group, `J` / `K` predict freeze / no freeze, `F` fire, `M` mouse, `B` / `N` / `L` blue / amber / no light, `O` tone, `G` go to Stage B, `Enter` claim form, `T` next partner question.
  - The on-screen hint lists the keys and always ends with `F1 hide hint   F2 camera view   F3 hide hands`.
- **Reason:** Bushra's hand test: Q, W, S, E moved the player instead of predicting. Space and R were also clashing (quick action, reset). The simulator's own keys cannot be rebound without editing the sample, which is off limits.
- **Alternatives:** Pausing simulator movement while Demo Mode keys are active (the simulator would need changes and would stop moving the player at the wrong times); keeping the letters and telling the user not to move (bad usability).
- **Rule for later scenes:** pick Demo Mode keys only from `B F G I J K L M N O P T U`, digits `1`-`8`, `Enter`, `F1`-`F12`.

## D-068 Algae: steering toward the light, no light target (Phase 7)
- **Decision:** `AlgaeSwarm` reads the wand's `IsLightOn`, tip and forward directly. Algae inside a 22-degree cone swim toward the tip and hover 0.5 m from it. No colliders and no `ILightTarget`, so the beam is not blocked and the wand code did not change.
- **Reason:** the wand is made for single targets; the swarm needs a cone test for each cell. Simple and cheap on Quest. 18 algae keep draw calls near 85 (24 gave up to 134, too close to 150).
- **Alternatives:** an `ILightTarget` per alga (24 spherecasts hits, more code); particles (cannot turn toward a light); merging the 4 meshes of the prefab (later, if more algae are wanted).
- **Honesty note:** speeds and cone are made up for clarity. Real algae sense light with an eyespot where channelrhodopsins sit; labelled "simplified educational model" in the panel.

## D-069 Guided mode (Causal Lab)
- **Decision:** one instruction of at most 12 words, derived from the model state; the next button pulses yellow, the others are dimmed but stay clickable; "Guided: ON/OFF" toggle; reset to ON at every start; toggling is logged.
- **Reason:** a first-time user found too many buttons and too much text at once. Deriving the step from the state means the guide can never be wrong after the learner skips ahead.
- **Alternatives:** a fixed tutorial script (breaks when the learner does things in another order); locking the other buttons (rejected by Bushra: they must stay clickable).

## D-070 Claim form in three screens, `Diagnosis.Screen`
- **Decision:** three screens, one question each; the first answer moves on; the yellow question shows only on its own screen. R1b belongs to screen 2; R4, R5, R6, R14 to screen 3; all others to screen 1. Earlier answers stay marked after a wrong claim.
- **Reason:** fewer choices at once; the feedback sits next to the thing it is about. `Screen` is display only: the rules and their texts did not change (checked by `RuleCheck`, T-132).

## D-071 Four groups
- **Decision:** Hearing, Fear memory, Freeze command, Walking. Place and Reward removed. Walking stays unconnected as the "not involved" distractor. Budget stays 8 tests.
- **Reason:** simpler circuit, same logic. Every rule still has a group that triggers it (R4 by the Freeze command, R5 by Hearing, R6 by Walking). The `kg.json` note for `grp_sound -> grp_memory` no longer names a letter.
- **Alternatives:** keep six groups (too much for a first-time user); remove Walking (loses the "not involved" case).

## D-072 Wand aiming reuses `LightWand` and `ILightTarget`
- **Decision:** `GroupNode` is an `ILightTarget`. A beam that starts to hit a group selects and fires (one test per aim). FIRE and clicking still work. The wand glows amber for the amber light.
- **Reason:** a second way to act that is not pointing, with no new input code. Blue is reserved for activation, so the silencing light must not look blue.
- **Alternatives:** firing on trigger release; a new interactor. Both are more code for the same effect.

## D-073 Start screen instead of a hub
- **Decision:** the Lab opens with a start screen (goal, Start, optional Neuron warm-up). The Neuron has a "Back to Causal Lab" button. No score, no progress board.
- **Reason:** Bushra cancelled the hub to keep the project small before the feature freeze.

## D-074 AI partner through OpenRouter
- **Decision:** `OpenRouterLabPartner` wraps the offline partner. R1-R14 stay the only judge. The LLM only answers partner questions and rewrites the scaffold question. Facts sent: `GroundingFacts.Build` (never hidden roles, never edge notes) plus the test results. The system prompt says: answer only from the facts, never reveal the claim, two sentences at most, otherwise "I can't answer that from the lab facts". The reply is cut to two sentences and rejected (offline answer used) if it contains a forbidden phrase or one sentence that names a group together with memory or storing. Key from `OPENROUTER_API_KEY` or a file in the user profile, never in the project. 8 s timeout for answers, 4 s for the rewrite. The highlighted path, the hint and the fallback text always come from the offline partner. Quest builds have no environment variable and stay offline (accepted by Bushra).
- **Reason:** Bushra's requirement. Keeping the offline partner as the base means the demo never depends on the network.
- **Model options (a one-line swap via `llmModel` or `OPENROUTER_MODEL`):** `openai/gpt-4o-mini` (default, chosen by Bushra), `deepseek/deepseek-chat`, `moonshotai/kimi-k2`. IDs and prices still to be checked on openrouter.ai before use.
- **Privacy:** no seed, no user data and no identifiers are sent. The log stays local and anonymous. Learner-typed questions would go to a third party when AI mode is on (the panel has preset questions only today). Use with real students still needs ethics approval and consent first.

## D-075 AI tests as an Editor menu, not in the scene
- **Decision:** the three AI tests run from `Tools > Light Switch > Run AI Tests` and use the real `OpenRouterLabPartner` with free text. Results are printed, not written to TESTING.md by Claude Code.
- **Reason:** partner questions in the scene are preset buttons, so free-text prompts (out-of-scope, "just tell me the answer") cannot be tried by hand. The PASS/FAIL rules are simple checks (refusal sentence exact; no group named as the answer; grounded answer mentions channel/ions/firing). A T-128 answer that the safety filter had to replace is reported as "PASS only because the filter caught it".
- **Alternative:** a free-text box in the panel (rejected for now: sends learner-typed text to a third party, needs the ethics review first).

## D-076 Bright lab room; only active things emit (replaces the dark "bioluminescent" look for the bench scene)
- **Decision:** the bench scene is a bright, clean room. The glow rule stays: resting things never emit; only active things do (a lit group: bright blue plus a halo ring; the beam and the wand tip; the active dial marker; the bell ring while the tone is on; the selected chamber's under-glow; the partner orb when it speaks; the guide arrow). Blue still means "activate", amber means "silence". `CLAUDE.md` says so.
- **Reason:** Bushra's redesign (approved concept image). A light room reads as a lab and makes the physical tools easy to see.
- **Alternatives:** keep the dark void (rejected by Bushra).

## D-077 The bench is a new scene; shared scripts only get additive changes
- **Decision:** `CausalLabBench.unity` is new; `CausalLab.unity` stays as the fallback and keeps working. `CausalLabController` has a `benchMode` switch and events; nothing in the classic scene listens to them. Rollback: tag `pre-bench`.
- **Reason:** safety before the deadline; the model, R1-R14, the partner and the log must not change.

## D-078 Claim form on the board: three large buttons, plus two small ones on screen 1
- **Decision:** one question at a time on the evidence board. Screens 2 and 3 have two or three large buttons. Screen 1 has five answers in the model (sufficient, necessary, both, neither, cannot conclude yet), so it shows three large buttons and two small ones. The third answer on screen 3 sends the claim; Back and Next/Submit change a claim after feedback.
- **Reason:** the five answers are part of R1-R14 and must not change.

## D-079 HDR switched on in the URP assets
- **Decision:** `Performance URP Config` and `Quality URP Config` now have HDR on (requested). This affects every scene; the classic Lab was re-checked (T-142).
- **Reason:** bright emission can bloom. **Cost:** a little more GPU time on Quest; not measured there.

## D-080 Poke, ray and keys for every action; the physical tools follow the model
- **Decision:** every tool is an XR Interaction Toolkit interactable (bell: select or fingertip trigger; dial: the angle comes from where the ray points or the hand touches; cards: grab, socket, or trigger-while-holding drops into the slot; chambers: touch or aim the wand; groups: touch to select, wand to fire). Every action also has a Demo Mode key. The tools show the model's state, so keys, autoplay and Restart move the dial, cards and chambers too.
- **Reason:** works in the simulator (ray) and in a headset, and autoplay can be recorded.

## D-081 No third-party assets in the bench scene
- **Decision:** the room, bench, tools and icons are made from code and Unity primitives; the mouse is our own model with new materials. Kenney Furniture Kit and Poly Haven were not used (nothing needed them, and each would need its licence read and logged first). The rat pack was not used (Bushra's decision).
- **Reason:** no licence risk and no download step.

## D-082 Short question after each test: fixed templates, not the LLM
- **Decision:** the partner bubble speaks after each test with a fixed one-line question (`BenchPartner.AfterTest`). After a wrong claim it shows the R1-R14 scaffold question (rewritten by the AI if the key is set, as before). After a button it shows the partner's answer cut to two sentences.
- **Reason:** the LLM only rewrites the scaffold question and answers partner questions (D-074); the new per-test question is a presentation text and decides nothing.

## D-083 Story intro before the lab (about 55 s, skippable, replayable)
- **Decision:** a cinematic intro in six beats ends with the mission and a Start button. Skip with the button or Space; replay from the board or with I. No voice yet (subtitles only, with a slot for a recorded clip per line).
- **Reason:** the hand test showed the task was unclear. The intro tells who the player is, what the mouse learned, what the four groups are and what the tools do, without saying which letter has which job.
- **Comfort:** the camera glide only happens on the desktop; in a headset the head is never moved. Nothing flashes (D-026).

## D-084 Case files: the learner's own note about each group
- **Decision:** the board shows one case file per group with the tests done and a note of the job the learner guesses (?, Hearing, Fear memory, Freeze command, Walking). It is only a note and does not change any rule; it is logged as `note_role:<group>=<job>`.
- **Reason:** the letters A-D felt meaningless. A note gives them a purpose and shows the learner's reasoning to the researcher.

## D-085 The circuit as a flow (a possible answer leak, Bushra's decision)
- **Decision:** the hologram shows "tone in" (ear) on the left and "freezing out" (snowflake) on the right, the groups in a chain with the unrelated group apart.
- **Note:** the positions follow the roles (left = hears the tone, middle = links tone to danger, right = freeze command, apart = walking), so a learner who reads the picture can guess the middle group without testing. R1-R14 still require the control run and the right reasoning for a correct claim. This was already true of the chain of edges in the classic scene. If the leak is not wanted, the slots could be shuffled per seed (the flow icons would then have to go).
- **Bushra's decision (2026-11-30):** keep the flow layout (clarity matters more). It becomes a teaching point: on the first test the partner says the fixed line "The wiring gives you a guess. Only an experiment can prove it." (`BenchPartner.WiringLine`, followed by the usual scaffold question), and the same line is the second subtitle of intro beat 4.

## D-086 Claim target and keys
- **Decision:** the claim form opens about the last tested group. Only tested groups can be chosen (chips on the form). While the form is open number keys, touch and the wand cannot change the group. Keys 1-5, Enter, Backspace work on the form.
- **Reason:** the hand test claimed the wrong group.

## D-087 The gaze interactor's hover-to-select is switched off on the bench
- **Decision:** `BenchController` sets `hoverToSelect = false` on the rig's `XRGazeInteractor`.
- **Reason:** it clicked any UI button looked at for one second (it ended the story by itself). Not changed in the other scenes.

## D-088 View lock while a tool is held (desktop only)
- **Decision:** `BenchViewLock` sets the simulator's mouse rotation speed to zero while an interactor holds something, unless Left Shift or Space (the simulator's keys to move a controller) are pressed. F2 resets the view.
- **Reason:** the mouse moved the camera while the player tried to click. **Open:** not tried by hand.

## D-089 One design system for the bench UI: Inter, Lucide, one palette
- **Decision:** all bench UI uses the Inter font (three weights as TextMeshPro SDF assets), the Lucide icon set (white PNGs, tinted in code), and one palette: white panels, dark navy text (`BenchUi.Ink`), one blue accent (`BenchUi.ButtonBlue`), amber only for silencing. Panels are rounded cards with a soft shadow (`BenchUi.Card`), buttons are rounded blue with a white label and an optional icon. It is applied to the intro, the mission card, the evidence board, the partner bubble, the claim screens and the role cards. A one-time pass at start switches every text that still uses the default font (3D labels, the Demo Mode hint) to Inter.
- **Sources (licences read before use):** Inter 4.1 (rsms/inter, SIL OFL 1.1), Lucide (lucide-icons/lucide, ISC; a few icons derived from Feather are MIT). Only font and image files were downloaded; no scripts, packages or tools.
- **Why not the XR Interaction Toolkit samples:** not needed. The panels and buttons are already built with the toolkit's own UI raycaster; the samples would only add template prefabs. Not used.
- **Changes to meaning colours:** the guide arrow was amber, which breaks "amber = silencing". It is now white. The claim feedback text was amber and is now navy; the success title is the blue accent.
- **Alternatives:** Material Symbols or Tabler (also fine); one set was chosen (Lucide) to keep one stroke style.

## D-090 The intro is a clean cinematic mode
- **Decision:** while the story plays, everything that does not belong to the current beat is hidden or dimmed: the simulated hands and rays, the Demo Mode hint and the simulator overlay, the board, the partner bubble and its question buttons, the circuit (except in its own beat) and the partner orb (except in beat 1). The room lights go down to about a fifth, with a soft light on whatever the beat is about. Subtitles sit alone on a solid dark band above the lower letterbox bar (one line, the size shrinks to fit). The letterbox bars are 8 % of the screen height each. The last beat dims the whole scene and shows ONE centred mission card ("Your mission", "Which group stores the fear memory?", a normal Start button, "or press Space"). When the story ends or is skipped, the hands, the hint, the board, the buttons and the circuit come back, so the board is visible as soon as the lab starts.
- **Why a screen-space canvas:** the first version was a world-space canvas in front of the camera; the controllers and the chamber frames were nearer than the canvas and drew over the subtitles. The intro UI is now a screen-space camera canvas, always drawn on top, 1000 units high at any aspect ratio, with a 16:9 safe area for the Skip button and the card.
- **Hologram plate rejected:** a dark plate behind the circuit made the labels easier to read but covered the board and the partner buttons in the wide view. Removed; the labels are navy and the room is only dimmed to about 60 % in the circuit beat.

## D-091 The board stores its own position (the "missing board" bug)
- **Decision:** `BenchBoard` keeps its position as plain serialized data (`SetPose`, applied in `Build`).
- **Reason:** the board is a world-space canvas on a root object, so its position is saved as an anchored position. When the saved scene was loaded later (not freshly built), the board sat at x = 0, y = 0, out of sight. This was the real cause of "the evidence board was missing during and after the intro" in Bushra's hand test; it was not the intro. It only showed after a scene reload, which is why my own script runs (fresh builds) did not see it until the visual QA run after a reload.
- **Check:** the scene was rebuilt, reloaded from disk, and the board position read back as (-1.15, 2.10, 2.06).

## D-092 Intro framing and lighting (Bushra's screenshot review)
- **Decision:** the story uses its own camera view ("Intro bench", yaw 2, pitch 26, fov 72) for the chamber and tool beats, so the chambers and the dial sit above the subtitle band. The subtitle band is fully opaque (the floor captions showed through at 97 %). Dimming is mild: the room lights are scaled to 70 % (ambient to about 75 %) and a point light (intensity 7, range 2.2 m, 0.45 m above and in front of the subject) follows the subject of the beat. The mission beat adds a 62 % dark layer under the card.
- **Reason:** in the first version the subject of beats 2 and 5 was behind the band, and the room was grey and gloomy.

## D-093 The wand cannot enter the chambers or the bench; it returns to its holder
- **Decision:** `BenchWandGuard` tests seven points from the handle to the tip against the two chamber boxes (grown by 7 cm) and against the solid bench (floor to bench top). If a point is inside, the wand is moved out by the shortest way (up preferred). It runs late and just before rendering, after the grab has placed the wand. A wand that is not held for 1.5 s goes back to its holder. The desktop hold offset was changed to 0.22 m right of the hand and slightly forward (the old offset put the wand under the bench top when the simulated hand was at its usual height).
- **Reason:** the held wand lay inside the learned chamber in the screenshot. A real hand can still move the wand anywhere; the guard only shows it outside the glass.
- **Note:** the wand follows the simulated controller's direction (mouse), so in the screenshot it points where that controller points.

## D-094 Controller models hidden by default on the desktop; F3 toggles them
- **Decision:** in the bench scene the simulated controller models are hidden (renderers switched off every 0.2 s because they appear late); the ray stays. F3 shows or hides the models (`DemoMode.ToggleHands`, a new virtual method; the other scenes still hide the whole controller). Not active in a headset.
- **Reason:** the models covered the bench in the claim screenshots.

## D-095 One place for the scaffold question; no role legend on the board
- **Decision:** the question after a wrong claim is shown only in the partner bubble. The claim screen shows "Read the lab partner's hint on the right." The tiny role legend at the bottom of the case files was removed (the role cards in the story and the note buttons already name the roles); the case-file tiles got the space (bigger letters, icons and note buttons).

## D-096 Draw calls: merge the static boxes at start
- **Decision:** `BenchBatching.MergeScene` (run by `BenchController.Start`) merges, by material, the room walls and the bench boxes into one mesh each, and the 12 frame edges of each chamber into one mesh per chamber. The original renderers are only switched off (colliders stay), so nothing changes visually. The chamber's frame glow now acts on the merged renderer.
- **Numbers (Editor `UnityStats`, wide view):** before 156 draw calls and 33.5k triangles; after about 115 to 117 draw calls and about 20k triangles. 23 of the saved calls come from the controller models (hidden now, D-094), about 22 from the merged frames, the rest from the merged room. Quest not measured.

## D-097 Solid bench: hands, held cards and the wand stop at surfaces
- **Decision:** `BenchSolids` holds the solid volumes (bench from the floor to its top, both chambers, the room box). `BenchHandGuard` (desktop only, on both simulated controllers) pushes a hand out of them, `BenchSolidTransformer` does the same for a held card (a grab transformer that runs after the normal one), the wand keeps its own guard (`BenchWandGuard`). Walls, ceiling and bench body got real colliders in the builder.
- **Reason:** Bushra's hand test: hands and held cards went under the table. A first version moved the card in `LateUpdate`; the grab interactable moves it again later in the same frame, so only a transformer in the grab pipeline works.
- **Not done:** in a headset nothing blocks a real hand (that is normal in VR).

## D-098 Prediction slot: generous catch area, snap assist, feedback
- **Decision:** catch sphere radius 0.15 m (was 0.06), on the Ignore Raycast layer (otherwise the simulator's aiming ray stopped on it). A card held (hand or ray) within 0.34 m of the slot lights the slot groove softly; released there it snaps in with a soft click and a haptic pulse on the hand that held it. The two cards now lie in front of the slot (z 0.50), so the ray from the player reaches them without a chamber in the way. J/K still work.
- **Reason:** a far-held card hangs at the end of the ray at a fixed distance, so it rarely ends within 6 cm of the slot.

## D-099 Keys: F1-F3 also on 6, 7, 8; Tab is not used
- **Decision:** F1/F2/F3 also work as 6 (hint), 7 (reset view), 8 (hand models). Classic controls = 5 (and the board's "Panel" button), type a question = `.`, Escape = dismiss the partner / cancel typing. No Demo Mode key is read while a text box has the keyboard. The XR Interaction Simulator uses Tab (switches between head and controllers), so Tab is NOT used for the classic panel (it would also switch the simulator).
- **Reason for F keys:** with a simulated keyboard F1, F2, F3 work in Play mode (tested). The most likely cause on Bushra's laptop is the Fn row (F keys then need Fn). Not proven: open.

## D-100 Names on the bench were half hidden: the text sank into the bench top
- **Cause:** the caption (a tilted text) had its centre on the bench surface, so its lower half was inside the bench top mesh.
- **Decision:** captions raised 17 mm and moved to z 0.41, the "SELECTED" label to z 0.34. Checked in a screenshot of the whole row.

## D-101 The partner flies in front of the player
- **Decision:** when the partner speaks (after a test, a wrong claim, an answer) the orb and the bubble fly to about 0.8 m in front of the head, 0.28 m to the right, at eye height (yaw only, lazy follow, bubble 60 % size). They stay until "Got it", Escape, a test or another action (tool, claim opened), then fly back to the wall; the text stays in the wall bubble. Not during the story.
- **Reason:** Bushra had to turn away from the bench to read.

## D-102 Classic controls, UI reachable by a plain mouse
- **Decision:** `BenchClassicPanel`: group A-D, Freeze / No freeze, Off / Blue / Amber, Stage B, Tone, Learned / Control, Fire, Make a claim. It calls the same methods as the keys. World canvases got a plain `GraphicRaycaster` next to the XR one, so the simulator (point and click) can see a button and press the trigger, and a mouse can click.
- **Found by the walk-through:** a button's transform is its top left corner, so aiming at `transform.position` missed or hit the edge.

## D-103 Ask your own question
- **Decision:** the partner bubble has "Type a question" (key `.`): the player types, Enter sends it through the same pipeline as the preset buttons (`CausalLabController.AskFree` -> `ILabPartner.AskAsync` with `PartnerQuery.Free`): same grounding, same safety checks, offline fallback unchanged (the offline partner answers "I can't answer that from the lab facts." for free text it cannot match). While typing the simulator's key bindings are switched off (switching the simulator itself off resets the head pose, found by testing). In a headset the official XRI Spatial Keyboard sample (imported with the Package Manager into `Assets/Samples`) is opened; its manager prefab is in the scene. **Not tested in a headset.**

## D-104 Hands, rays, hover
- **Decision:** the simulated controller models are shown small (60 %) and see-through; F3 / 8 switches them off. The pointer ray is only drawn while it points at something usable. Tools that can be grabbed or touched (dial, bell, cards, wand) grow 6-10 % and glow softly while hovered (`BenchHover`); buttons grow when pointed at and shrink while pressed (`BenchButtonFx`); the bell dome moves down when pressed.

## D-105 Wand
- **Decision:** the holder moved to the back right of the bench (x 0.80, z 1.16), inside the picture. On the desktop a held wand is carried like a tool in the hand (beside and below the ray, turned so its beam meets the ray's end), not at the far end of the ray. It returns to the holder 0.8 s after it is let go. Demo Mode's wand shot (`WandFire`, bench only) first moves the wand straight in front of the node: from the side its beam hit another group first (found when the autoplay test failed).

## D-106 Camera views
- **Decision:** the default view is pitched 12 degrees down with a 86 degree field of view (the captions at the bench front and the board both fit), the board and the partner were lowered 0.1 m. Mouse alert pose: 14 degree rise instead of 38 (it looked like standing on the hind legs).

## D-107 How the interactions were tested (rule from Bushra: no direct method calls)
- `BenchSimDriver` (Editor only) drives the XR Interaction Simulator: virtual keyboard events for keys and typing; the simulator's "mouse point" and "mouse click" inputs switched to manual values, so the simulator itself aims its right controller and presses grip (object) or trigger (button); the wand trigger is a manual value on the right interactor's activate input (the simulator's Space toggle did not reach the controller). Everything after that is the normal XRI path (ray, hover, grab, socket, UI). The driver never calls a lab method.


## D-108 Controlled baseline before Unity Assistant visual work (2026-12-02)

- Decision for this assessment: run existing checks and capture current interior without rebuilding/redesigning. Preserve existing dirty state, recovery files, core logic and old scene; record 25/26 honestly.
- Reason: builder rewrites scene and some material fields; runtime factories create much of UI/companion. Direct edits to generated objects can disappear.
- Proposed next decision, pending Bushra: explicit visual prefab/theme references preserving interaction roots and causal/AI behavior (ARCHITECTURE ownership/workflow). No implementation or laboratory redesign approved by this entry.
- Checkpoint recommendation: review Assistant package/settings and separate recovery/font churn; then narrowly stage a baseline commit, optionally tag baseline-before-polish-2026-12-02. No commit/tag created. Existing handoff-claude remains; selected-file pre-test ZIP preserves dirty files meanwhile. Do not create pre-travel.


## D-109 — stable presentation ownership (2026-12-12)

BenchPresentation.asset owns imported visuals, materials, volume and a bench-only PC URP asset. BenchPresentationSetup reapplies these after BenchBuilder. Edit these assets/prefab children, not generated interaction roots. Kimi visuals inherit the existing actor/tool transforms; original physical colliders, XRKnob and bell poke behavior stay in place. Source art lives outside Assets under art_source/Kimi.

## D-110 — right-hand Link comfort and physical targeting

Real head tracking takes ownership from the simulator only while a headset is active. Floor origin, unit rig scale, stable camera-offset calibration; no desktop autoplay glides in a headset. Right stick moves at 1.5 m/s; B + horizontal stick snaps 30 degrees; held stick click aims teleport, release completes; A calibrates height. Grip/trigger stay available for tools and UI. XRI's installed vignette prefab is reused without modifying Samples or installing packages. The exact bench wand tip ray selects the experiment target; desktop U is blocked in a headset.

## D-111 — furniture tutor and entrance story

Bushra rejected the moving companion after headset testing. The orb and panel now stay on one left-end stand; no following, flying or re-anchoring. Messages queue until Got it (or desktop Escape) acknowledges the current message; the fixed progress button gives a small then larger method hint without naming a solution group. Claim choices use plain ON/OFF wording mapped to the same enum values and unchanged diagnosis rules.

Bushra explicitly requested a crystal-ball story at the entrance. Story visuals are copies confined to that fixed framed stage, with a pedestal subtitle plate; existing Gate/Neuron models remain in their original scenes. Proximity or a pointed UI press starts/replays; B/Space skips; a gentle static floor path appears on completion. The mission requires an explicit finish/Start. Optional Arabic is deferred while core headset acceptance remains open.

## D-112 — simple controller group selection (2026-12-13)

Bushra explicitly replaced wand ray targeting before submission. Reuse the normal tracked UI ray/trigger already used by lab buttons. Four independent transparent sphere-sized button faces select and fire through existing controller methods; prediction validation stays in the model. Hover uses the existing cell highlight. Desktop clicks and 1–4 use the same target letters. The ungrabbable wand only animates a beam to TestStarted.groupId, so it cannot choose an end-of-row target. This supersedes D-110's physical-targeting sentence; locomotion/calibration are retained.

## D-113 — owner video in the entrance exhibit

Use the supplied 72-second clip without rebuilding its animation. VideoPlayer renders to a fixed 1.6 m world screen 2 m from spawn, audio off. Only two 3.5 s lab cards follow; observed total 80.80 s, deliberately superseding the old approximately-75-second primitive-intro target. Ball at z=-2.125 is exactly 3 m behind bench centre z=0.875. Spawn at z=-0.925 faces away from the bench toward the ball. Path routes around the left approach. Idle screen/buttons are inactive; skip closes and shrinks; proximity/trigger can replay.

## D-114 — clearer grounded tutor

Default openai/gpt-4.1-mini, verified on OpenRouter at $0.40/M input and $1.60/M output tokens on December 13. A 16 KB prompt-content guard and 180-output-token cap keep ordinary default-model requests under one cent at these rates; explicit environment overrides may have different prices. Glossary explains control, sufficient, necessary, ChR2/blue, amber, freezing and fear memory. Explain observed evidence and guide next experiments without identifying the answer group. Maximum three short sentences; fixed dock, acknowledgement queue and unchanged safety filter. No new AI architecture or causal decisions. Five actual request costs: $0.0007792–$0.0008004.

Source: https://openrouter.ai/openai/gpt-4.1-mini/providers

## D-115 — explicit exit directions and simpler travel

First-time headset users did not know the bench was behind them. After story/Skip, place a short world-space direction panel once in front of the current position; do not attach it to the head. Keep the gentle floor route and offer Go to bench as an explicit button teleport preserving height and facing the board. Hide directions at the bench. Pedestal shows the controls. Right stick sideways snaps 30°, forward holds teleport aim and release completes. This supersedes D-110's smooth movement/B modifier/click mapping at Bushra's request. Real walking and normal trigger/grip inputs remain. No automatic camera turn or travel.

## D-116 — requested replies have a visible lifecycle

An explicit question acknowledges the currently shown message. Show Thinking immediately, then its answer directly; retain unrelated queued messages. Keep only one request active to avoid Send/Enter duplication. VR Typing now owns keyboard shortcuts, and the same-frame close consumes Enter so it cannot open a claim. Use the existing provider/offline interface; bench controller has a 10 s request deadline and ignores late results. Do not change prompts, grounding, filtering or log schema.

## D-117 — plain progress and rule-preserving claims

Display four workflow steps while preserving the actual eight-test budget. Add a read-only actual-test recap before the three existing rule questions; visible steps 2/3/4 map to diagnosis screens 1/2/3. Bushra approved the wording after being told that observed control behavior cannot substitute for controlNeeded and that Hearing is not a separate RoleKind. Keep actual control outcome as a note, and grade Yes/No on whether it was needed. Result lines state action, mouse and outcome directly.

## D-118 — physical tool feedback and reliable press detection

Play the existing procedural warning tone and a gentle ring pulse on every bell press, independent of stage. Only the existing Stage B callback changes the tone condition in the causal model. The dial labels Stage A's amber lock and Stage B availability; actual positions/markers remain. The tool ray hit/hover was correct, but transient InputAction performed-frame flags were not visible to the tool Update in the simulator; read held state and detect its rising edge instead. Preserve colliders, bindings, one-hand use and model gates.

D-118 verification: the grip diagnostic also had held=true and edge=false with no XRI selection at a valid amber angle. Use local held-grip tracking for the existing stationary dial, keeping normal selection and both original stage gates. Final ray/grip/tool tests passed.

## D-119 - submission capture stays outside the lab (2026-12-13)

Bushra requested an automated course video and approved official Unity Recorder. Use Recorder 5.1.8 and an Editor-only driver, leaving all existing runtime code and scenes unchanged. Genuine prediction/input/controller paths produce the eight experiments and original claim result. The extra tone-only baseline is required by the unchanged rules. Two accepted live provider replies are required; fallback aborts the take. Camera framing, simulator-overlay hiding, the corner label and shortening video playback exist only during this recording session. Keep the camera route outside the crystal's 1 m replay zone. Restore temporary XR startup and Play-start settings after stopping. Retain incomplete attempts; Recordings/ was already ignored. No scene regeneration, model/rule change or asset deletion.


## D-120 - isolate the Windows packaging build (2026-12-14)

Keep build-specific backend and URP pipeline registration inside an isolated project copy. Windows IL2CPP support was unavailable, so use the installed Mono backend for this PC artifact. Register the bench's existing PC pipeline for the temporary build so URP retains its existing SSAO resources. This leaves the source project's backend, graphics settings, runtime assets and scenes unchanged. See `BUILD_WINDOWS.md`.
