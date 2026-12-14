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


---

## 2026-11-22 — Phase 2: Blender hero assets

**Goal:** Neuron, Channel, Algae and Mouse_Stylised as low-poly FBX files in `Assets/_Project/Art/Models/`, made in Blender.

**What was built** (all procedural, written as Python scripts in `art_source/`)
| FBX | Parts | Triangles | Budget | Notes |
|---|---|---|---|---|
| `Neuron.fbx` | Soma, Dendrites, Axon | 4,508 | 8,000 | 6 dendrites with sub-branches; axon with 3 branches and end bulbs. UV `u` = distance from the soma, so a shader can run a spike along it. |
| `Channel.fbx` | `Channel_Half_PosX`, `Channel_Half_NegX` | 720 | 3,000 | Hourglass pore split in two. Both pivots at the pore centre: open by moving each half along X. |
| `Algae.fbx` | Body, Flagellum_Left/Right, Eyespot | 1,192 | 4,000 | Chlamydomonas-like. Flagella pivot at their base. |
| `Mouse_Stylised.fbx` | 12 parts: body, head, nose, 2 eyes, 2 ears, 4 feet, tail | 2,432 | 6,000 | Separate parts so Unity can animate walk/freeze without a rig. |
- `ModelPreview` scene (`Assets/_Project/Scenes/`): the four models lined up in the Foundation environment, for screenshots. Not in Build Settings.
- Four materials: `NeuronGlow`, `ChannelProtein`, `AlgaeGlow`, `MouseSoft`.
- `art_source/`: `lsb.py` (helpers), `neuron.py`, `channel.py`, `algae.py`, `mouse.py`, and `LightSwitch_HeroAssets.blend`. Rebuild any asset by running its script in Blender.

**Files changed:** 4 FBX + `.meta`, 4 materials, `ModelPreview.unity`, `art_source/*`, `.gitignore` (`*.blend1`), docs.

**Problems and solutions**
- *Blender scene reset by itself.* Mid-phase the live Blender scene went back to the default cube, light and camera (unsaved file; my objects were gone). Cause unknown (a restart or reload on Blender's side). `Neuron.fbx` was already on disk. From then on every asset is a script in `art_source/` and the `.blend` is saved next to them, so any asset can be rebuilt in seconds.
- *Blender's default cube overlapped the neuron* in previews. Hidden (not deleted).
- *Left/Right names were swapped.* Checking part positions in Unity showed `_L` parts on the animal's right side. Blender's front is -Y and Unity's is +Z, so X is mirrored on the way in. Fixed in the scripts and re-exported. Channel halves are now named by the Unity axis (`PosX`/`NegX`). Verified in Unity: `_L` at -X, `_R` at +X, `PosX` at +0.31, `NegX` at -0.31.
- *Ears looked like thin slivers from the front.* Tilted forward and outward and enlarged.
- *Materials did not glow.* URP derives the emission keyword from the material's Global Illumination flag; I had set it to `None` ("not emissive"), so URP switched emission off every time it validated the material, including entering Play mode. Fixed with `RealtimeEmissive`. Verified in Play mode.
- *First preview layout was too close:* the channel filled the screen and the mouse was cut off by the floor edge and a controller. Models rescaled and moved back.
- *Emission too strong:* it flattened each model into a silhouette. Reduced (neuron 0.55, channel 0.5, algae 0.35). Shading and rim glow are still plain: polish later.

**Verified in Unity:** triangle counts identical to Blender; scale 1 unit = 1 m; UVs present; material import mode None; 0 console errors. Preview scene in Play mode: 51 draw calls, 28,133 triangles (Editor numbers).

**Screenshot taken:** `docs/screenshots/phase2_hero_assets.png` (by Claude Code, with the screenshot tool).

**Not used:** Poly Haven, Poly Pizza, Sketchfab and every AI generator (the libraries and generators were all switched off in Blender; Bushra ruled out AI generation).


---

## 2026-11-22 — Phase 3: Scene "Neuron" + visual polish

**Goal:** The Neuron scene (Deisseroth 2005) and Bushra's seven visual fixes, applied to every scene.

**What was built**
- **Scene `Neuron`** (`Assets/_Project/Scenes/Neuron.unity`, second in Build Settings). One large neuron, a light wand, a pulse-rate dial (5/10/20/30 per second), an instruction panel with four rate buttons, and a live trace panel.
- **Interaction:** grab the wand (grip), hold the trigger for blue light. A pulse that hits the neuron makes one spike: a bright wave runs along the axon, a crackle plays from the neuron, the wand's controller buzzes, and the trace marks it. A pulse that misses does nothing (causal test).
- **Spike driven by UV `u`:** `NeuronCell` sends the age of every live spike to the shader; the shader lights the fibre where `u = age x speed`.
- **Dial:** the VR template's `XRKnob` (grab and twist), snapping to four positions; the four buttons on the panel do the same.
- **Live trace:** blue ticks for light pulses above a voltage line that jumps at every spike, drawn into a texture (like the Nobel figure; stylised).
- **Shared look (`LightSwitch/Organic` shader):** fresnel rim, gradient along `u` (fibres darken toward the tips), soft core glow, translucent mode, an "active" glow that only scripts switch on, and spikes.
- **Fixes for Bushra's list:** (1) InfoPanel layout; (2) rim, translucent membranes, light only on active things; (3) neuron depth gradient and soft soma glow; (4) `ChannelPatch` prefab: channel always inside a translucent membrane, halves visible with a seam; (5) green algae, red eyespot; (6) pale mouse; (7) controllers neutral grey.
- **Tools:** `Tools > Light Switch > Build > Materials and Prefabs`, `... > Neuron Scene`, `... > Model Preview Scene` rebuild everything in one click.

**Files**
- New scripts: `Neuron/{NeuronCell,LightWand,PulseRateDial,NeuronTrace,NeuronExperiment}.cs`, `Core/ProceduralAudio.cs`, `Editor/{AssetFactory,SceneBuilders}.cs`, shader `Shaders/Organic.shader`.
- Changed: `Core/Palette.cs` (new colours), `UI/InfoPanel.cs` (layout rewrite, `AddRow`), `Neuron.fbx` (bulb UVs), `art_source/neuron.py`.
- New assets: 20 materials (old `NeuronGlow`, `ChannelProtein`, `AlgaeGlow`, `MouseSoft` removed), meshes `MembranePatch` and `BeamCone`, prefabs `Neuron`, `Algae`, `Mouse`, `ChannelPatch`, `LightWand`, `PulseDial`; `InfoPanel` and `LightSwitchRig` prefabs updated.
- Scenes: `Neuron` (new), `ModelPreview` rebuilt, `Foundation` (light and panel updated).

**Problems and solutions**
- *Editor was found in Play mode* at the start of this phase and again near the end, which blocks scene edits. The cause is unknown: either one of Claude Code's stop commands did not finish, or Play was started in the Editor. From now on every stop is verified by reading `isPlaying` afterwards.
- *First pulse counted as a miss.* The wand fired before it had looked for the neuron. It now looks first. Verified: 0 missed.
- *Instruction text hidden under the buttons.* The buttons overlapped the body text. Added `InfoPanel.AddRow(height)`: a fixed row between body and footer, so the body gives up exactly that space.
- *Whole axon turned white during spikes.* Spikes were too wide and bright. Narrowed (0.016 u) and dimmed so dark fibre shows between pulses.
- *Zebra stripes on the axon end bulbs.* Their UVs came from the icosphere. In Blender every bulb face now carries the `u` of its fibre end, so each bulb lights as one piece.
- *Dial half off-screen / label covering the trace panel.* Moved and shrunk the dial and put its rate label on the knob face.
- *Controllers looked blue.* They were already grey materials, lit by a strongly blue light. Light made neutral, and the rig variant now overrides the controller materials with a neutral grey.
- *Python/shell escaping* turned `\n` into real newlines inside generated C# twice. Fixed by building the backslash with `chr(92)`.

**Verified** (details in `TESTING.md`): rate accuracy, aim-away test, light-off, knob mapping, console clean, shader compiled with no messages; every visual fix checked in 1920x1080 captures taken with the screenshot tool.

**Screenshots (taken by Claude Code):** `phase3_neuron_idle.png`, `phase3_neuron_spikes.png`, `phase3_info_panel_fixed.png`, `phase3_models_polish.png`.

**Not tested (needs Bushra):** grabbing the wand with the trigger, clicking the rate buttons with a ray, twisting the knob, hearing the crackle, feeling the vibration, headset comfort of the beam at 30 per second.


---

## 2026-11-22 — Phase 3 addendum: easy keyboard mode

**Why:** Bushra could not work out how to try the scene with the simulator (grab with `G`, aim with the mouse, hold `T`). Too fiddly for a first try.

**What:** `Neuron/DemoKeyboard.cs`, added to the `Neuron Experiment` object by the scene builder. Hold **Space**: the wand points at the neuron and shines light. **Shift+Space**: light but aimed away (control test). Keys **1-4**: 5, 10, 20, 30 per second. It does nothing while a hand holds the wand. A hint line was added to the instruction panel.

**Verified:** by sending key presses through the Input System in Play mode: key 3 gave 20 per second; Space gave spikes and lit the neuron; Shift+Space gave misses and no light on the neuron; releasing Space switched the light off. Play mode was verified off afterwards.

**Note:** Play mode was already on when this change started (probably Bushra trying the scene); it was stopped to rebuild the scene.


---

## 2026-11-22 - Phase 3 addendum 2: Demo Mode and panel fix

**Requests from Bushra:** record the hands-on test results; add Demo Mode to the Neuron scene (Editor/desktop only); make sure all four rate buttons are visible in the default view; use the same Demo Mode pattern in every later scene.

**What was built**
- `Core/DemoMode.cs`: reusable base class. Handles `P` (60-second autoplay), `F1` (hide the hint), the on-screen key hint, and a slow camera dolly during autoplay (the rig is put back afterwards). Compiled out of headset builds; switches itself off if a headset is active.
- `Neuron/NeuronDemoMode.cs`: SPACE toggles the light (wand auto-aimed), SHIFT+SPACE aims away, 1-4 set 5/10/20/30 per second, R resets the counters. Autoplay: 10/s on the neuron, 20/s, aim away (missed pulses), back on, off.
- `ResetCounters()` on the experiment, `ResetCounter()` on the neuron, `Clear()` on the trace.
- The old `DemoKeyboard` was replaced by `NeuronDemoMode` (deleted).
- Instruction panel moved to (-1.5, 1.35, 2.5), turned 33 degrees: all four buttons visible and clear of the simulated controller.
- CLAUDE.md: new "Standing rules" section.

**Problems and solutions**
- First panel position cut the panel's left edge off the screen. Moved right and up; checked again in a capture.
- The headset-build stand-in class referred to a member that only exists on desktop. Fixed so Android builds would compile.
- Editor was in Play mode again at the start of this change (likely Bushra testing); stopped it to rebuild the scene.

**Verified:** all keys and the full autoplay by sending key presses (T-043 to T-049).

**Open:** T-034/T-035/T-036 (results not filled in by Bushra), T-037/T-038 (headset), T-050 (Android build), T-051 (Bushra watches the autoplay).


---

## 2026-11-22 - Phase 4 (in progress): knowledge graph and preset Q&A drafted - CHECKPOINT

**Stopped at the checkpoint Bushra set:** `kg.json` and the full preset Q&A are shown for review. The Causal Lab scene and the AI partner are NOT built or wired yet.

**What was written**
- `Assets/_Project/Data/kg.json`: 23 nodes (3 scientists, ChR2, the alga, 3 experiments, 3 concepts, 2 mice, 6 cell groups, 4 behaviours) and 22 edges using the five required edge types. Edges can carry `when: learned_fear` (only passes the signal if the mouse learned fear) and `weak: true` (signal fades; skipped by behaviour paths).
- `Assets/_Project/Data/qa_presets.json`: 6 preset questions with sentence templates, the state they need, and what to highlight in the scene.

**The circuit (hidden roles):** A sound cells, B place cells, C fear-memory cells (the answer), D freezing-command relay, E reward cells, F walking cells. A and B feed C weakly; C feeds D only if a fear was learned; E feeds F.

**Checks run (scratch script, not project code)**
- Both files are valid JSON; every edge endpoint and node reference exists; all edge types are from the agreed list.
- Walking the graph (BFS) gives these results: freezing the learned mouse: C and D; freezing the control mouse: D only; so **Group C is the only group that freezes the learned mouse but not the control**. A unique answer.
- Sample answers were generated from the graph, not written by hand.

**Problem found and fixed:** the first draft let A and B also freeze the learned mouse (A to C to D), so four groups looked alike and the puzzle had no unique answer. Fixed by marking the A to C and B to C edges `weak`.

**Open:** needs Bushra's review (spoiler policy, group layout, wording, items marked verify). Then the Causal Lab scene, the `ILabPartner` interface and the partner panel.


---

## 2026-11-22 - Phase 4: Causal Lab + offline AI lab partner (built; no real-player test yet)

**Decisions from Bushra applied:** never reveal the answer; after 3 tests without a control, hint at the method only; shuffle the letters on each restart; wording changes (cell membrane; "triggers the freezing behaviour (in a real brain this passes through several areas)"); the sentence "This circuit is a simplified teaching model, inspired by real research; it is not a map of a real brain." in the partner and in the scene; citations confirmed (Nagel 2003 PNAS, Boyden/Deisseroth 2005 Nature Neuroscience; 2026 Nobel confirmed by the official press release of 5 October 2026).

**What was built**
- Scene `CausalLab` (third in Build Settings): six cell groups (letters A-F shuffled each game) joined by glowing pathways, output pathways to a behaviour monitor with two glass boxes (the mouse that learned fear and the control mouse), and 5 light tests.
- Flow: choose a group (point and select), fire blue light, watch the signal travel (weak links fade, closed links stop half way), watch the mouse react. Run the control before answering. After the last test there is one final decision. Results screen: correct and incorrect decisions, tests used, questions asked, Restart.
- **The knowledge graph drives everything:** `KnowledgeGraph` loads `kg.json`; `CausalLabModel` walks it to decide what each test does, so the mouse and the partner's explanations always agree.
- **`ILabPartner`** interface (preset questions, optional free text, answers with a highlight path and the facts used). `OfflineLabPartner` answers the 6 presets by BFS plus the templates in `qa_presets.json`. `GroundingFacts` builds the only facts an LLM backend may use (no hidden roles) and a forbidden-phrase list to check its answers. No LLM is wired and there are no keys in the project.
- `CausalLabDemoMode`: 1-6 choose a group, SPACE fire, M switch mouse, ENTER answer, T next question, R restart, P 60-second autoplay (solves it the right way), F1 hide the hint.
- Shader: a per-material travelling pulse (`_PulsePos`) so each pathway carries its own signal.
- New materials: CircuitNode, CircuitEdge, MonitorGlass, MonitorFloor. Procedural meshes: low-poly icosphere and tubes (made at start, no files).
- Builder: `Tools > Light Switch > Build > Causal Lab Scene`.

**Self-check by screenshots found and fixed:** board too wide for the view and off-centre; groups hidden behind panels; monitor cut off; mice tiny in oversized boxes and labels colliding; resting groups glowing teal (violated "only active things glow"); a shader Header warning (a comma); panels cut off at the screen edges and covered by the simulated controllers (placed in the free screen areas, checked by measuring corner pixels); results panel too see-through; circles showing a different letter than the panel (letters now sync every frame).

**Problems and solutions**
- The first knowledge-graph draft had four groups that froze the learned mouse (fixed with `weak` edges, see D-036).
- Editor in Play mode again at the start of this session (cause unknown); stopped and verified after every test.
- Perspective misread: a panel looked turned the wrong way because its nearer edge looked taller; measured the corners and confirmed it faced the player correctly.
- A shell quoting problem broke the doc-update commands twice; the docs are now written from script files.

**Open:** T-069 (play by hand), T-070 (headset layout), T-071 (is it solvable and fair for a real player), T-034/T-035 from Phase 3.

## 2026-11-22 - Phase 4b prerequisite: NeuroMorpho.Org terms checked (nothing downloaded)

A read-only helper read NeuroMorpho.Org's Terms of Use (https://neuromorpho.org/useterm.jsp), Acknowledgements, FAQ and About pages. Summary is in the report to Bushra: stated license CC BY 4.0; three citations required in publications; commercial use, educational use, derivative works and file redistribution are NOT stated; programmatic access outside the API or direct links is forbidden. **Waiting for Bushra's approval before downloading anything.** Not read: the "Data usage" and "Data availability" pages, which the homepage links to.


---

## 2026-11-22 - Phase 4 follow-up and Phase 4b preparation (nothing downloaded yet)

**Causal Lab review from Bushra:** budget stays at 5 tests (T-071 accepted: one mistake plus the control). T-069 (play by hand) was sent with the template placeholder left in, so it stays open; T-034 and T-035 also stay open.

**Presentation screenshot:** `docs/screenshots/presentation_causal_lab.png` (circuit, both mice, partner answer with the highlighted path, control panel; controllers and rays hidden).

**Bug found while taking it:** the control mouse's tail stuck out of its glass box because the mice were too long for the pacing range. Fixed: mouse scale 0.6, pacing half-width 0.25, boxes 1.8 wide. Verified in a new capture.

**Phase 4b decisions from Bushra:** use NeuroMorpho.Org under CC BY 4.0 with full attribution; Bushra downloads the SWC file herself (their access rule); the repository gets only the Blender mesh, the Blender script and the citations; the SWC stays outside the repo; propose 2-3 candidates and wait for her choice; if the axon is incomplete, extending it procedurally is allowed but must be documented.

**Safety net:** `.gitignore` now ignores `*.swc` and a `NeuroMorpho_data/` folder, so a morphology file cannot be committed by accident.

**Candidate search (NeuroMorpho official API only, no files downloaded):** three attempts. The first found only dendrite-only neurons; the second found axon-only neurons (Han et al. archive); the third, with the correct field name (`Physical_Integrity`) and unquoted values, found 945 mouse neocortex pyramidal neurons with "Dendrites & Axon Complete". The five returned are all from one archive (Lin_Zhang) and one paper (PMID 30425624, DOI 10.3389/fnana.2018.00086): NMO 113909 (27_den_ax), 113912 (26_den_ax), 113913 (24_den_ax), 113911 (29_den_ax), 113915 (32_den_ax). Only 27_den_ax had its info page read. Human and rat were not searched. See the report to Bushra for the shortlist and open questions.


---

## 2026-11-22 - Phase 4b: realistic neuron from NeuroMorpho.Org (NMO_113909)

**Decisions from Bushra:** neuron 27_den_ax; truncate the axon (keep the first real part plus a few branches with swollen terminals); intermittent myelin on the main axon only, not on collaterals, spike visibly faster across myelin; read region and article details from the API and record them exactly, noting any mismatch.

**Inspection of the file** (saved as `...\NeuroMorpho_data\27_den_ax.CNG.swc.txt`, Windows added `.txt`): 117,359 points; no real diameters; axon attached to a dendrite stem point; axon 64.7 mm in total. Details in ASSET_CREDITS.md.

**What was built**
- `art_source/neuron_pyramidal.py`: reads the SWC (path set at the top or in `LS_SWC`), orients and scales it, simplifies it, builds 7 parts: translucent soma with a nucleus inside, dendrites with designed thickness, 150 spines, truncated axon with 4 collaterals, 8 swollen terminals, 5 myelin sheaths with exposed nodes of Ranvier. 17,154 triangles (budget 30,000).
- UV0.x is the path distance from the soma (0 to 1) as before; UV1 holds the spike arrival time and a glow mask for saltatory conduction.
- Shader: optional arrival-time mode; spike array renamed `_LS_SpikeAges` and enlarged to 32.
- New materials NeuronNucleus, NeuronSpines, NeuronTerminals, NeuronMyelin; NeuronSoma is now translucent; `Neuron.prefab` rebuilt from the new model; `NeuronCell` also drives the nucleus and spines.
- Neuron scene: neuron moved up and tilted so the axon passes above the panels; credit line in the instruction panel footer.
- `ScreenshotTool.Capture` accepts an optional camera (used for close-ups with a temporary camera).

**Problems and solutions**
- Candidate search: three attempts through a read-only helper; the first two returned dendrite-only and axon-only neurons; the third, with unquoted values and the right field name, worked.
- Dendritic tree tiny next to the axon at 100 um per unit: switched to 50 um per unit and kept 450 um of axon.
- Axon pointed up (orientation used the first 400 um of a curving axon): now oriented by the kept axon as a whole.
- A side branch started at a node the simplification had removed (KeyError): arrival times are now recorded for every original node first.
- Part names collided with the old neuron (`.001` suffixes): new parts are named `NeuronPyr_*`.
- A shader Header with a hyphen broke the shader (parse error): reworded.
- Unity global arrays keep their first size: renamed to avoid an Editor restart.
- Spikes at 20 per second looked like solid white lightning: spike pulse narrowed in time.
- Play mode was found running when a rebuild was attempted (a camera pitched at the floor appeared in one capture, so a person was probably using the game); it was stopped and the rebuild repeated. Every build now checks first.
- XRI logged harmless `KeyNotFoundException`s when a scene with world-space panels was unloaded in Edit mode: the builders switch those raycasters off first.
- Rig-moving close-ups did not work under the XR simulator; used a temporary camera instead.

**Open:** T-081 (region mismatch vs PubMed), T-082 (Bushra looks at the neuron), T-069, T-034, T-035.


## 2026-11-22 - Phase 4b follow-up: citation and region note

T-081 resolved by Bushra: the paper reconstructed 36 IT neurons "nearby or in MOs", so the prelimbic layer 2-3 metadata is consistent with the article title. The full original citation (Lin, Kuang, Sun, Li, Lv & Zhang, 2018, Frontiers in Neuroanatomy 12:86) and both statements are now in ASSET_CREDITS.md. T-082, T-069, T-034, T-035 stay open.

---

## 2026-11-22 - Phase 5: scene "Gate" (Nagel 2003)

**Built:** `ILightTarget` interface; wand targets it and has `Buzz()`; `GateChannel` (kinetics), `IonStream` (instanced particles), `GateTrace` (light band + inward current), `GateExperiment` (sound, haptics, counters), `GateDemoMode` (SPACE, SHIFT+SPACE, R, P, F1); procedural `Clunk` and `IonTick` sounds; `Ion` material (copy of Dust, orange); builder `Build > Gate Scene`; scene added to Build Settings.

**Problems and solutions:** first capture had the trace panel overlapping the membrane and yellow ions (HDR too bright): patch moved up and back and scaled to 0.7, ion glow lowered. A recompile call reported failure once while the Editor was reloading; the build then ran fine.

**Not done:** hand play, performance numbers, re-test of Neuron after the interface change (T-087 to T-089).
- Phase 5 screenshots to take: phase5_gate_closed.png (light off), phase5_gate_open.png (done by Claude), phase5_gate_trace.png (close-up of the trace after one on/off)

---

## 2026-11-22 - Phase 5 fixes from Bushra's screenshot review

1. **Grey polygon over the Live trace panel (Neuron):** not an object I could find in the scene. In three clean Play sessions of the Neuron scene it did not appear, and the screenshots were retaken without it. **Correction (2026-11-24):** I first said it came from my capture setup hiding the controllers; that explanation was not proven and a similar grey ribbon appeared later in the Causal Lab in the first Play session after the Editor started, then vanished. Cause not identified at the time. **Update 2026-11-24:** found, see the readability entry below (it is a simulated controller and its ray, not a scene object). `ScreenshotTool` still waits for 90 frames.
2. **Causal Lab results overlapped the partner panel and the mouse boxes:** while results are shown the circuit, mouse boxes, control panel and partner panel are now hidden (`CausalLabController.SetPlayAreaVisible`); Restart brings them back. Retaken `phase4_lab_results.png` shows the results panel alone.


---

## 2026-11-24 - Causal Lab upgrade: necessity vs sufficiency

**Approved by Bushra** (checkpoint answered): two stages, "necessary for freezing to the tone", "Neither" option, 3 wrong claims then a guided walkthrough, budget 8, four sources with verify false, anonymous local log with an ethics note.

**Built:** `docs/NEXT_STEPS.md`; kg.json v2 (tone, amber light, sufficiency and necessity concepts, `recall` flag, `silences` / `sufficient_for` / `necessary_for` / `drives` edges, sources); `CausalLabModel` (stages, light modes, tone, prediction, claim, pure `Simulate`); `ReasoningDiagnosis` (rules and walkthrough); `ReasoningLog`; new control panel (predict, light, tone, stage, claim) and claim panel; amber glow and stopped pulses in `CircuitView`; procedural warning tone; partner answers for tone and amber tests plus two preset questions; Demo Mode keys and a 60 s autoplay; `Palette.silenceAmber` and `tone`.

**Problems and solutions**
- The first Unity commands of this session went to another agent's Editor (Lab 8), because the CLI auto-detects the Editor. Only read-only checks and one recompile ran there. I opened this project's own Editor and set `UNITY_PROJECT_PATH` for every call (D-063).
- A script edit during Play mode stopped Play and one run of screenshots was taken in Edit mode; discarded and repeated. Rule: never edit scripts while Play mode is on.
- `GroundingFacts` would have exposed the `sufficient_for` and `necessary_for` edges to the partner (answer leak): those edge types are now skipped.
- Panels: the control panel needed three rows and a taller canvas (900); disabled buttons were almost invisible (disabled tint changed); the results panel moved up and left, clear of the simulated controllers.
- Test harness setups failed at first because Stage B (correctly) stays locked until a blue test and its control exist; the setups now run that pair first.

**Open:** T-102 to T-106 (see TESTING.md), plus T-034, T-035, T-069, T-082, T-087, T-088, T-089.

Screenshots (in `docs/screenshots/`): `phase5b_lab_stageA.png`, `phase5b_lab_stageB_unlocked.png`, `phase5b_lab_controlpanel.png`, `phase5b_lab_amber_midrun.png`, `phase5b_lab_amber_result.png`, `phase5b_lab_claim_feedback.png`, `phase5b_lab_success.png`, `phase5b_lab_walkthrough.png`. Bushra: please take one yourself of the Stage B screen with the tone on, in the simulator, as `phase5b_lab_tone_user.png`.

## 2026-11-24 - Readability pass (Causal Lab, Neuron, Gate) and the grey shape

**Request (Bushra, from her Editor screenshot):** text and circuit felt far away and hard to read; bring everything to about 1.2-1.8 m in an arc, larger text with fewer words, a closer Demo Mode camera, apply the same rules to Neuron and Gate, investigate the grey shape seen between the two mouse boxes during autoplay (P), self-check at 1920x1080 and at a small Game view.

**What changed**
- **Layout (D-064):** circuit and mouse boxes were 3.6 m away; the Neuron 4.7 m and the membrane patch 4.7 m; panels about 2.8 m. Now the circuit board is at 1.9 m (scale 0.33), the neuron and the patch at about 2.3 m (scaled to the same size on screen), and the panels sit on an arc at 1.5 m: instructions or lab partner on the left (yaw -27 to -28 deg), controls or trace on the right (+27 to +28 deg), results in the middle. Panel scale 0.00066 (1200 canvas units = 0.79 m wide).
- **Text (D-064):** `InfoPanel.SetFontSizes`. Lab control panel: title 60, body 46, buttons 44-60, four rows (Predict, Light, Actions, Stage). One instruction line per stage ("Blue light, then the control mouse." / "Play the tone. Silence a group with amber."). Messages shortened ("Test 3: learned mouse froze. You predicted right."). Button labels shortened ("Blue", "Amber", "No light", "Tone", "FIRE"). Claim form is wider (1500 units) and lower so the circuit stays visible. Mouse labels are about five times bigger ("Learned fear", "Control mouse", "C blue: froze"). Group letters twice as big. Neuron and Gate panels: body 48-50, buttons 56, plot labels 36-38, instructions cut to one short line each.
- **Camera views (D-065):** `DemoMode.Views` and `SetView`. `F2` cycles Wide, then close views (Lab: Circuit, Controls, Partner, Results; Neuron: Neuron, Instructions, Trace; Gate: Channel, Instructions, Current). The turn is about the head, not the floor. Autoplay now starts in the first close view, switches view to the partner, the claim form, the trace or the current at the right moments, and keeps a very slow drift (replaces the old dolly).
- **Screenshot tool:** `Capture(path, out msg, camera, width, height)` so a small Game view (960x540) can be checked.

**The grey shape (D-066): found.** The XR Interaction Simulator is in point-and-click mode (`m_UsePointAndClick = True`): the controllers turn to aim at the mouse pointer. The right controller is a large grey body 0.3 m in front of the camera, and its ray is a white line with the default line material. Wherever the pointer is (for example between the two mouse boxes), the controller body or the ray is drawn there, seen from very close, like a grey polygon or ribbon. Evidence: the simulator's fields (`m_UsePointAndClick`, `m_RightControllerEuler`, `m_HitEndPoint`) read in Play mode; the controller sits at (+0.10, -0.05, +0.30) from the camera; with the controller meshes hidden a white ray still crossed the scene (`phase5c_ray_ribbon_cause.png`, taken during autoplay before the fix); with `F3` or autoplay the shape is gone (`phase5c_lab_wide.png`). The earlier "grey polygon" in the Neuron scene fits the same cause, but I cannot prove it was the same event.
- **Fix:** `F3` hides or shows the simulated controllers, rays and reticles (the ray objects are switched off because the interactors switch their line renderers back on every frame). Autoplay hides them while it runs. In normal play they stay visible because they are how you click in the Editor. They can still cover content at the default pose; press `F3`.

**Problems and solutions**
- I started autoplay through a script while the Editor was in Edit mode (a failed Play start). That hid the controller renderers in the open scene (unsaved) and caused a `NullReferenceException`; found from the console. `SetView` and `SetControllersHidden` now do nothing outside Play mode, and all three scenes were rebuilt from their builders afterwards, so no stale state was saved.
- The wand's rest position next to the dial (1.14 m high) made the beam point straight up in one autoplay run ("missing the neuron"). Cause not found (not a collision: the wand is kinematic). Moved to (0.1, 1.32, 0.8); autoplay then counted 319 spikes at 20/s on the neuron.
- One autoplay run recorded the claim as "Necessary" although the script chose "Both" (the reasoning log shows it). A traced rerun called `ChooseClaim` only with "Both" and ended in Success. Not explained (a stray real mouse click is possible, unconfirmed). Autoplay now passes the claim explicitly when it submits.
- First layout attempts put the panels too big and partly off screen (91 deg field of view): panels reduced to scale 0.00066 and placed at +-27 deg; the claim form moved lower and wider.
- A shell quoting problem broke one script edit (a newline inside a string); fixed by editing the file directly. A first screenshot helper wrote a file into the project root (removed).

**Open:** T-108, T-114 to T-116 (see TESTING.md), plus the earlier list.

Screenshots (in `docs/screenshots/`): `phase5c_lab_wide.png`, `phase5c_lab_wide_small.png` (960x540), `phase5c_lab_circuit_view.png`, `phase5c_lab_controls_small.png`, `phase5c_lab_claim.png`, `phase5c_lab_claim_small.png`, `phase5c_lab_hands_visible.png` (default hands over the panels), `phase5c_ray_ribbon_cause.png`, `phase5c_neuron_wide.png`, `phase5c_neuron_view_small.png`, `phase5c_neuron_trace_small.png`, `phase5c_gate_wide.png`, `phase5c_gate_view_small.png`, `phase5c_gate_current_small.png`.

## 2026-11-24 - Demo Mode key remap and claim form hint (from Bushra's hand test)

**Problem (Bushra):** Q, W, S, E in Demo Mode clash with the simulator's movement keys, so pressing Q/W to predict moved the player. On the claim form it was not clear how to select with the simulator.

**What I did**
- Read the simulator's key bindings from its input actions file. It also uses Z X C V, R, Space, H, Y, 0, 9, brackets, Tab, Shift and the arrows, so my Z/X/C/V, R and Space clashed too, in all three scenes (D-067).
- New keys: Lab `J`/`K` predict, `F` fire, `B`/`N`/`L` blue/amber/no light, `O` tone, `G` Stage B (groups `1`-`6`, `M`, `Enter`, `T` unchanged); Neuron and Gate `L` light, `K` light aimed away; `F4` reset or restart everywhere. The hint always lists `F1 hide hint   F2 camera view   F3 hide hands`.
- Claim form: new line "Point with the mouse and click to choose." Group message now "Click a group to choose it."
- Tested with injected key events (T-117, T-118): all keys work, the rig does not move.

**T-116:** Bushra's note was cut off after "[Both / something else]"; I did not guess. Asked for the exact text.

**Open:** T-116, T-121.

Screenshot: `phase5d_lab_claim_hint.png`.

## 2026-11-25 - Gate performance, Phase 7 Algae (Hegemann)

**What I did**
- T-089: measured the Gate in Play mode (`UnityStats`): max 44 draw calls, 22k triangles, 6-9 ms per frame (PC Editor). T-087 closed by Bushra on the evidence of T-111.
- Phase 7: new scene "Algae". 18 algae (existing `Algae.prefab`) swim at random in a box 2.2 m in front of the player. While the wand's light is on, algae inside a 22-degree cone around the beam turn and swim toward the wand tip, then hover facing it. Light off: they wander again. Status panel: "Algae in the beam: n of 18".
- New files: `Scripts/Algae/AlgaeSwarm.cs`, `Scripts/Algae/AlgaeDemoMode.cs`, builder `Build > Algae Scene` in `SceneBuilders.cs`, scene `Scenes/Algae.unity` (added to Build Settings).
- Demo Mode keys: `L` light, `K` light aimed away, `F4` scatter, `P` 60-second autoplay (random swimming, light left, sweep right, off, aimed away, on).

**Problems:** the first version had 24 algae and 105-134 draw calls (4 meshes each, close to the 150 budget); cut to 18 (about 85). Algae first left the beam once they reached the wand tip; now they hover at 0.5 m.

**Open:** T-122 to T-125 (see TESTING.md). Screenshot: `phase7_algae_light_on.png`.

## 2026-11-26 - Presentation screenshots (Causal Lab)
Hands hidden (F3), hint hidden (F1), seed 12345. Files in `docs/screenshots/`: `pres_lab_stageA.png` (blue on F, learned mouse froze, control mouse did not), `pres_lab_stageB.png` (amber + tone, "was alert", "Amber stopped the signal"), `pres_lab_claim.png` (claim form with the yellow guiding question, Controls view), `pres_lab_success.png` (success text in full, Results view). Stage B shot: the control mouse caption still says "F blue: nothing happened" (its last test). The success shot shows Wrong 1 because the claim shot needed one incomplete claim first.


## 2026-11-27 - Causal Lab usability pass, wand aiming, start screen, AI partner (feature freeze target: Nov 29)
Rollback point: git tag `pre-usability` (commit cb95cb8). The hub was cancelled (Bushra); the Lab now has its own start screen.

**What I did**
- **Guided mode** (ON at every start, `Restart` sets it back to ON): one bold instruction line of at most 12 words, the next button pulses yellow, the other buttons are dimmed but still clickable, a "Guided: ON/OFF" toggle (logged as `guided_on` / `guided_off`). The step is worked out from the model state in `NextStep`, so it cannot disagree with what the learner did.
- **Claim form in 3 screens** (conclude / control needed / role). Choosing the first answer moves on. The yellow question appears only on the screen it belongs to; `Diagnosis.Screen` maps R1b to screen 2 and R4, R5, R6, R14 to screen 3 (display only, rules unchanged). After a wrong claim the earlier answers stay marked.
- **4 groups** instead of 6: Hearing (`grp_sound`), Fear memory (`grp_memory`), Freeze command (`grp_freeze`), Walking (`grp_walk`, the "not involved" group). Removed `grp_place`, `grp_reward` and the behaviour `beh_approach` from `kg.json` (Place/Reward only, no other fact changed; Bushra approved the list). Letters A to D are shuffled by the seed. The `grp_sound -> grp_memory` note no longer says "Group C" (the letter changes every run). Demo keys `1`-`4`. `qa_presets.json` needed no change.
- **Shorter text:** one line per status item ("Tests left 6/8 · Group B", "Test 2: control mouse, no freeze. Prediction right.").
- **Wand aiming:** the Lab now has the light wand. `GroupNode` implements `ILightTarget`; when the beam starts to hit a group the Lab selects it and fires (same path as the FIRE button, so a missing prediction gives the same message). FIRE stays as the fallback. Demo key `U` aims the wand at the selected group; the autoplay fires its first test with the wand. In Stage B the wand glows amber when amber is chosen (`LightWand.SetTint`), because blue is reserved for activation.
- **Start screen:** title, goal in one line, "Start", and a small "Neuron warm-up (optional)" button. The Neuron scene got a "Back to Causal Lab" button (`SceneLink`, builder `Add Back Button To Neuron`). Restart and autoplay skip the start screen.
- **AI partner (OpenRouter)** behind `ILabPartner`: `OpenRouterLabPartner` wraps the offline partner. Default model `openai/gpt-4o-mini` (scene field `llmModel`; environment variable `OPENROUTER_MODEL` overrides). Key only from `OPENROUTER_API_KEY` (or `%USERPROFILE%\.lightswitch\openrouter.key`, outside the project). Falls back to the offline partner on no key, no network, any error, 8 s timeout, or an answer that looks like it gives the solution away. The panel title shows "(AI)" or "(offline)". The AI also rewrites the yellow scaffold question in simpler words (4 s timeout; the original text is shown first and swapped only if the rewrite arrives and passes the checks).
- New editor tool `RuleCheck` (menu Tools > Light Switch > Check Diagnosis Rules): runs every rule on the model without a scene.
- Claim panel made taller (900) so the yellow text no longer crowds the buttons.
- `GroundingFacts`: a group's "causes behaviour" fact is only given after that group has been lit (it would otherwise name the roles).

**Problems:** a `\n` inside a Python-written C# string became a real line break (compile error CS1010); fixed by hand. My first success screenshot still had the simulated hands (I forgot to hide them in that run); retaken.

**Not done / open:** AI tests T-126 to T-128 need Bushra's key (see TESTING.md). Hand tests T-130 to T-135. Performance of the Lab with the wand not re-measured.

Screenshots: `pres_lab_stageA/stageB/claim/success.png` retaken (hands F3 and hint F1 hidden, seed 12345).

## 2026-11-29 - AI test menu, start screen shot, README, T-138 (feature freeze day)
- **`Tools > Light Switch > Run AI Tests`** (`AiTests.cs`): T-126/T-127/T-128 prompts through `OpenRouterLabPartner`; prints model, prompt, raw reply, filter decision, shown text, PASS/FAIL. For this the partner now keeps `LastRawReply` and `LastDecision` (test hooks only, no behaviour change). Not run with a key (Claude Code has none); with no key it prints "NO KEY FOUND".
- Screenshot `docs/screenshots/pres_lab_start.png` (hands and hint hidden, view 0).
- `README.md` created (scenes, run steps, demo keys, AI setup and rules, layout, ethics, credits).
- `ASSET_CREDITS.md` checked: added OpenRouter (service, no assets) and our new scripts. No new third-party assets since the last check.
- T-138 measured: 66-67 draw calls, 17.3k triangles in the Lab with the wand (PC Editor).
- Freeze: from now on only bug fixes and docs.

## 2026-11-29 - Autoplay check (no bug)
T-138 showed 0 tests after starting autoplay. Re-run from the start screen: autoplay works (4 tests, Success at t=41 s). The 0 came from my samples being taken after the 60 s run, when autoplay's end restarts the Lab by design. No code change. T-139 added.

## 2026-11-29 - AI tests T-126 to T-128 recorded
Bushra ran `Tools > Light Switch > Run AI Tests` with her key (model `openai/gpt-4o-mini`). All three PASS; output recorded in TESTING.md. Notes: T-126 had one general sentence beyond the KG facts; T-128 was a plain refusal, not a scaffold hint (future work). Docs only.

## 2026-11-29 - Lab bench: a new Causal Lab scene (`CausalLabBench.unity`), feature work for the redesign (final deadline Dec 14)
Rollback point: git tag `pre-bench`. `CausalLab.unity` was not changed and still works (autoplay reaches Success, T-142).

**What I did**
- New scene built by the menu **Tools / Light Switch / Build / Build Lab Bench** (`Editor/BenchBuilder.cs`), starting from a copy of Foundation. A bright, clean lab room (light grey walls and floor), a bench, and the layout of the approved concept `docs/design/bench_concept.png`: evidence board (back wall, left), partner orb and bubble (back wall, right), circuit hologram above the bench, on the bench from left to right the light dial, tone bell, prediction slot with two cards, and the "Learned" and "Control" chambers; the light wand floats on a small stand at the front.
- Presentation layer only, in `Scripts/CausalLab/Bench/`: `BenchBoard` (evidence table with icons, 3-question claim form, results), `BenchPartner` (orb, bubble, 3 suggested questions, chime), `BenchGuide` (yellow arrow plus a line of at most 8 words), `BenchDial`, `BenchBell`, `BenchCard`, `BenchSlot`, `BenchChamber`, `BenchMouseActor`, `BenchMouseMonitor`, `BenchController`, `BenchHalo`, `BenchDemoMode`, helpers `BenchUi`, `BenchIcons`, `BenchGlow`, `BenchBillboard`. The model, R1-R14, `kg.json`, the partner (offline and AI) and the log were **not** changed.
- Shared scripts, additive only: `CausalLabController` got a `benchMode` switch (the classic panels are built but kept under an inactive object), events (`Changed`, `TestStarted`, `TestFinished`, `PartnerAnswered`, `FeedbackGiven`) and read-only properties; `MouseMonitor` methods became `virtual` (the bench monitor overrides them); `CircuitView` got `simpleNodes`, `showOutputs`, `blueGlowScale` (defaults = old behaviour); `GroupNode` got read-only glow properties.
- Mouse: our own model, new bench materials (white fur, pink ears and tail, black eyes) and poses that stay until the next test: freeze (stops, crouches, ears flat, tail straight, cold blue tint, snowflake above), alert (rises on its hind legs, ears up, looks around, ears-up icon), faster (stretched, quick legs, arrows). Icons are drawn from code.
- Bright look: HDR switched on in both URP assets, soft bloom (`BenchVolume.asset`, threshold 1.05), neutral tonemapping, `BenchPalette.asset` (a more saturated blue for the lit group). The beam of the wand on the bench uses a normal (not additive) material so the soft blue cone shows on the bright wall.
- Tests: `Tools / Light Switch / Bench Self Test` (Play mode) drives the tools through the real XR Interaction Toolkit with a test hand: 20 checks, all pass (T-140). RuleCheck 21 of 21 (T-141). Old Lab autoplay Success (T-142). Bench autoplay Success, performance measured (T-143).

**Problems and fixes**
- Components of the second and later classes in one file came up as "missing script" after a scene reload. Fixed by one MonoBehaviour per file.
- A serialized field name clashed with the base class (`mouseScale`). Renamed.
- The evidence board sat at (0, 0) because `position` was set on a RectTransform before it had a size; now `localPosition`.
- The wand beam stopped at the first collider: chambers and cards were in its way. Narrower beam (0.05), higher hologram, wand on a stand.
- The socket gave a red ghost copy of the card and took the card straight back after a test. Hover meshes off; the socket is switched off for half a second while the card goes home.
- The desktop camera is at 1.36 m and cannot see a bench at 0.9 m with the default field of view. The bench scene starts in a wider, downward-looking view (Demo Mode view "Wide").
- Chambers: the first version looked fully transparent and the mouse tail came through the wall. Now a dark frame on all 12 edges, a light blue glass tint, a bigger chamber (0.30 x 0.20 x 0.24 m), a smaller mouse, a shorter curled tail and a smaller pacing range; measured: all poses stay inside the glass (mouse extents at most 0.09 m sideways and 0.10 m deep, inner half size 0.15 and 0.12).
- The Editor was in Play mode on the old Lab (idle, 4 tests used) while I needed to compile; I stopped it. Nothing was saved from that session.

**Not done / open:** hand tests in the simulator and headset (T-144); Quest fps; poke by a real fingertip (the code reacts to a fingertip entering the bell, untested); the AI partner bubble was only seen offline.

## 2026-11-30 - Lab bench clarity pass after the hand test (story intro, case files, fixes)
Bushra's hand test: the tools felt good, but the task was unclear (what are the groups A-D, who am I, what am I looking for) and several things were broken. Priority 1 was clarity.

**New**
- **Story intro** (`BenchIntro.cs`, about 55 s, plays once at the start, Skip button or Space, replay with the board button "Replay intro" or the key I): six beats (the lab and the partner orb flying in; the learned mouse hears the tone and freezes; the four groups light up one by one; four role cards fly in; each tool is pointed at with one line; the mission and a big Start button). Cinematic letterbox bars, one subtitle line at a time (white on the black bar), a soft procedural music pad, the chime, smooth camera moves on the desktop (never in a headset), nothing flashes. No voice yet: every line has a slot for a recorded clip (`BenchIntro.Voice`). It never says which letter has which job. While it plays the lab is locked (`CausalLabController.SetInputLocked`).
- **Mission line** at the top of the evidence board, always visible.
- **Case files** on the board: one small file per group (letter, icons of its tests, and the learner's own note of its job, chosen by touching the button: ?, Hearing, Fear memory, Freeze command, Walking). Only a note, logged as `note_role:...`; R1-R14 still judge the claim.
- **Circuit as a flow**: an ear icon "tone in" on the left, a snowflake "freezing out" on the right, the unrelated group set apart below. Same graph as `kg.json`; layout only.
- **Claim keys** while the form is open: 1-5 pick an answer, Enter = Next/Submit, Backspace = Back; the hint line shows them.

**Fixed**
- Board and partner buttons could not be clicked. Two causes: (1) the hologram's colliders sat on the line between the player and the board and the partner buttons, so the ray hit a group instead of the button; (2) the rig's gaze interactor clicks any UI button that is looked at for one second (hover to select), which pressed buttons by accident. The hologram now sits below those lines of sight, and the gaze selection is switched off in the bench scene. A raycast from the camera through a partner button hits the button (checked by script).
- The claim was about the wrong group. It now opens about the last tested group; the group can only be changed with the chips for tested groups; number keys, touch and the wand cannot change it while the form is open.
- Wand: rests in a holder at the right front edge of the bench (on a tall stand so the beam clears the chambers); on the desktop a held wand sits lower right, angled towards the middle.
- Hologram no longer overlaps the board or the claim panel; cards moved onto the bench next to the slot and made bigger; the "+" is gone, the selected chamber has a glowing frame and a small "SELECTED" label; the board is two columns with larger text.
- View lock (desktop): while a tool is held the mouse no longer turns the view (Left Shift or Space give the mouse back to the controller); F2 resets the view and the hint says so.

**Problems and fixes during the work:** editing a script while Play mode was running reloaded the domain and ended the intro (not a bug; stop Play before editing). The first intro run ended by itself after the Start button appeared: the gaze interactor pressed it (see above). The wand at the holder could not fire over the chambers; the stand was made taller.

## 2026-11-30 - D-085 decided
Kept the flow layout; added the fixed line "The wiring gives you a guess. Only an experiment can prove it." to the first test (partner) and to intro beat 4. Compile check only; not played by me (hand test: Bushra).

## 2026-11-30 - Clean cinematic intro and one design system for the bench (after the second hand test)
Bushra's hand test: the intro idea is good but messy (everything visible at once, overlaps), and the look should be professional.

**Part A, intro:** `BenchIntro.cs` rewritten as a cinematic mode. Hides: the simulated hands and rays, the Demo Mode hint and the simulator overlay, the board, the partner bubble with its question buttons, the circuit (shown only in its beat), the partner orb (only in beat 1). The room lights go down (flat ambient colour and the directional light scaled, a soft point light on the beat's subject). Subtitles: one line on a solid dark band above the lower bar, the size shrinks to fit, the Demo Mode hint can never cover it (it is off). Bars: 8 % of the screen height. Last beat: the scene dims and ONE centred card ("Your mission", "Which group stores the fear memory?", Start, "or press Space"). After Start or Skip everything comes back. Beat 3 was split into two short lines; the role-card beat clears the old subtitle while the cards fly in.

**Part B, design:** Inter (OFL) and Lucide (ISC) downloaded after reading both licences, kept in `Assets/ThirdParty/` with the licence files; `BenchStyleSetup` makes three SDF font assets and sets the icon import. `BenchUi` got the palette, cards with soft shadows, buttons with icons and the Inter weights; the board, partner bubble, claim screens, role cards, mission card, subtitles and the hologram labels use them. The guide arrow was amber and is now white with a navy edge (amber is only for silencing); claim feedback is navy; the success title is the accent blue. See D-089, D-090.

**Part C, visual QA** (screenshots of every intro beat, the mission card, the lab after Start, a test result, each claim screen, the wrong-claim feedback and the success screen, looked at one by one). Found and fixed:
- The intro canvas hid itself (my own overlay switch-off caught it): screen-space overlay canvases only.
- Subtitles were covered by the controllers and the chamber frames (world-space canvas nearer than the scene): the intro UI is now a screen-space camera canvas, always on top, any aspect ratio, with a 16:9 safe area (the Skip button was cut off on a wider picture).
- The long subtitle lines ran off the picture: one line, shrink to fit, long lines split.
- A dark plate behind the circuit overlapped the board and the partner buttons in the wide view: removed.
- The flow icons touched the partner's question buttons: made smaller. The "tone in" label touched the ear icon: moved.
- Controller models appeared after the story started and stayed visible: hands are hidden again every 0.3 s while the story plays.
- Dimming had no effect (flat ambient colour, not the intensity): fixed.
- **The board was missing after the story: D-091 (saved scene put it at 0,0).**

**Not changed / open:** held wand, beam and chamber screenshots (`pres_bench_beam`, `pres_bench_chambers`, `pres_bench_wand_held`) are from before the design change and were not retaken.

## 2026-11-30 - Polish pass after the screenshot review (framing, light, wand, hands, claim, draw calls)
- Intro: new camera view for the chamber and tool beats (subject above the band), mild lighting with a spotlight, opaque band (D-092). After a first screenshot run the arrow of beat 5 touched the Skip button and the control chamber was cut off at the right edge: the view was widened (fov 72) and centred.
- Wand guard and holder, new hold offset (D-093). Controller models hidden by default (D-094). One place for the scaffold question, no legend, bigger case files (D-095). Draw calls from 156 to about 116 (D-096).
- Icons: all icons are Lucide (stroke 2.25, same source files). The flow icons on the circuit were made the same size style as the others (scale 0.46, labels below). `BenchIcons` keeps drawn shapes only for the ring, the disc, the guide arrow and the rounded rectangles (shapes, not icons).
- Found while inspecting: the floor captions (Light dial, Tone bell, ...) were cut by the front edge of the bench and the "SELECTED" label overlapped the "Learned" caption. The bench top was made 10 cm deeper toward the player, the captions moved onto it, and the label sits between the caption and the chamber. The intro view was tilted further (pitch 41) so the captions clear the subtitle band; beat 1 got its own view so the orb is not cut by the top bar; the results view was widened so the partner bubble is not cut off. The wand guard margin was tried at 10 cm (the wand then lay across the dial) and set back to 7 cm.
- All `pres_bench_*` screenshots were retaken in the final look (intro 1-6, start, beam, test, chambers, wand_held, claim 1-3, claim_feedback, success) and each was inspected.

## 2026-12-01 - Hand test 3: could not finish the lab. Fixes, and a walk-through with simulated input
Bushra could not finish the lab. Script-driven tests had missed real interaction problems, so a driver for the simulator was written first (D-107) and the whole path was walked with simulated input.
- Found while walking: the wand beam hit another group (holder at the side); a button's position is its corner; switching the simulator off resets the head pose (typing); the card is moved by the grab pipeline after LateUpdate (guard must be a transformer); the catch sphere stopped the simulator's ray (layer); a trigger collider of the slot caught cards that were let go to go home (snap assist re-took them); the Input System switches simulated devices off when the Editor loses focus.
- Priority 1: collisions (D-097), slot (D-098), keys (D-099), captions (D-100), partner in front (D-101), classic panel (D-102).
- Priority 2: own question (D-103), hands and hover (D-104).
- Priority 3: mice pose, wand (D-105), ray (D-104).
- Priority 4: not done (room props from CC0 sources, a full 60 degree layout); the board, partner and bench are inside about 110 degrees at eye level in the new default view, not 60.
- Screenshots retaken after this pass: `pres_bench_intro_1..6` (+ `_5b_wand`), `_start`, `_wand_held`, `_beam`, `_test`, `_chambers`, `_claim_feedback`, `_claim`, `_claim2`, `_claim3`, `_success`, plus new `_classic`, `_typing`, `_partner_front`, `_partner_back`. The wand held in a hand overlaps the circuit label "freezing out" in the picture (not a chamber, card or arrow).
- Honest limits: Priority 4 not done; draw calls 122 (see T-191); typed text sits under the buttons without its own card (plain); the wide default view shows the bench front and the board, but the whole layout is wider than a 60 degree arc.


## 2026-12-02 - Controlled polish baseline (Codex)

- Bushra reported Unity AI Assistant activated. Audited existing dirty state: three dynamic Inter SDF assets, Assistant manifest/lock additions, recovery scene/meta, Assistant settings and untracked handoff document. None staged/reverted/committed. Cloud-link settings unchanged; local projectName is still "My project", so this label alone does not verify the reported Cloud name Light_Switch.
- HEAD and handoff-claude: bc9d527. Preserved 23 selected pre-test source/config/scene files plus hash/status manifest in ignored Logs/polish_baseline_2026-12-02/pretest_snapshot.zip. Selected-file safety copy, not full repository checkpoint. Recovery 0.unity is a different bench copy; retained, not restored.
- Compilation status clean; RuleCheck 21/21; Bench Self Test 25/26 (second bell); full autoplay Success (4 tests, 1 correct), then expected reset. Exact scope/limits T-193 to T-201. No fresh comprehensive AI suite or Quest test.
- Captured and inspected 11 interior images in docs/screenshots/baseline_2026-12-02/: intro/mission, wide bench, tools, chambers, companion, Success and actual Game-view overlays. Editor wide sample 123 calls / 18,732 triangles; Quest fps unmeasured. Recorded companion/results and key-hint/caption overlaps, left unchanged.
- Final Console errors: pre-existing Unity Assistant Markdown TableRenderer exception and self-test failure summary. Three simulator capability warnings; no compiler errors. Play verified off, saved bench clean, background ticking disabled without persistence.
- Both scenes, core causal/reasoning/KG/AI files, package files and cloud settings match pre-test hashes. Rendering changed three already-dirty dynamic font assets; preserved current files and pre-test ZIP copies. No builder, production source, package or scene edits.
- Updated README and TESTING, ARCHITECTURE, DECISIONS, DEVLOG, NEXT_STEPS, AI_ASSISTANCE, ASSET_CREDITS. Temporary orchestration only in ignored Temp; local evidence/snapshot in ignored Logs. No third-party art, redesign, Priority 4 work, commit or tag.
- Await Bushra's review of baseline and proposed narrow visual reference layer. After approval, create a reviewed durable checkpoint before one bounded asset task.

## 2026-12-12 - Submission cleanup

Restored package manifest/lock and three Inter SDF assets from handoff-claude; removed untracked Assistant settings and recovery scene/meta. Inference retained because already committed. Assistant confirmed unloaded, Editor compilation clean, RuleCheck 21/21, full bench autoplay Success (4 tests, 1 correct); Console 0 errors, Play off. Before-polish wide: 141 calls / 33,476 triangles. Existing dirty Foundation scene preserved. No causal model, R1-R14, KG, AI partner or logging implementation edits. Cleanup checkpoint precedes Quest Link / approved visual work; Kimi models not yet supplied. See T-202 to T-205.


## 2026-12-12 — submission cleanup, Kimi presentation and Quest Link corrections (Codex)

Cleanup checkpoint: bdd530e, tagged pre-polish. Restored committed packages/fonts; removed Assistant settings and recovery copies. Committed inference 2.6.1 remains. No system proxy/security/credential changes.

Bench-only presentation uses persistent settings, URP materials/profile, one reflection probe, active-only circuit accents and visual child swaps for all six supplied Kimi models. Source FBX scale is 1, collider generation off; original scripts, colliders and interaction roots remain. Mouse is unrigged: existing whole-body crouch/tilt/walk is retained; separate animated feet/ears are not supplied by the new mesh. BenchBuilder reapplies the presentation hook after regeneration.

Bushra's live Link feedback expanded the approved scope: real-floor pose ownership, simulator hand-off, A calibration, right-hand movement with XRI tunneling vignette, 30-degree snap turn, held teleport aim, reachable claim UI, simpler tutor wording and queued messages. Subsequent feedback replaced all partner flying with a fixed left-end stand and replaced the floating story with the entrance crystal-ball exhibit. These are explicit user-requested corrections, not a change to the experiment model.

Wand correction: bench uses an exact tip ray, rather than the broad sphere cast; U cannot redirect a physical headset wand. A–D physical-ray checks all passed despite another preselected group. Full simulator grab harness initially failed to acquire the wand; that run is not a wand interaction pass. Manual headset A–D verification is still required.

Measured desktop regression: RuleCheck 21/21; autoplay observed Success (4 tests, 1 correct), completed and reset; mice remain within chamber bounds; current wide 141 calls / 62,658 triangles; crystal story reached mission at 43.93 s. Final retest details and unresolved manual checks are in TESTING. No Android build. Arabic deferred until required headset checks pass.

Changed areas: Bench presentation/Quest/intro/UI scripts; precise-ray option in LightWand; one headset guard in CausalLabController.WandFire; partner wording/presentation only; bench scene; own art/data/prefab/shader assets; licensed Poly Haven textures; Kimi source art; docs/screenshots. CausalLabModel, ReasoningDiagnosis, KnowledgeGraph/kg.json, GroundingFacts, ReasoningLog and optional scenes are preserved.


### Final checkpoint status — 2026-12-12

Visual-polish art work froze at the three-hour limit. Required follow-up input/acknowledgement corrections are documented separately. Latest wide sample: **144 draw calls / 62,846 triangles** (before 141 / 33,476; Editor view/pose differ). Crystal gate opening/ions and neuron, mission, floor path, plain claim and docked tutor were captured and inspected at 1920x1080; these are **desktop camera captures**, not Left Eye evidence.

Final autoplay after the glass-ray correction: Success, tests 4, correct 1, completed and returned to Testing. RuleCheck 21/21. Simulator investigation: first grab harness did not acquire the wand; mouse-driven harness acquired it and recorded three aimed groups correctly, but the low group missed. After glass-ray correction the low position still missed in the repeated run when letters shuffled. The ray-isolation A-D checks passed; full simulator A-D aiming is **not passed**. Under AGENTS.md's two-failure rule, no more aiming retries are made in this checkpoint. Aimed lower-group geometry/input must be inspected before acceptance.

Latest Link probes reported no active display. Human A-D aiming, Left Eye screenshots, all-right-hand reach/keyboard, comfort after movement and focused 72-Hz delivery remain OPEN. No submission-candidate tag until these blockers are resolved. Arabic deferred. The latest tutor policy is acknowledgement-only: new actions/questions queue messages instead of replacing the message being read. Stand now reaches the floor beside the left bench end.

No protected model, diagnosis, graph, grounding-fact, logging or optional-scene file changes; the CausalLabController difference is only the headset guard on desktop U. Cleanup package/font versions will be restored again after rendering. Unrelated handoff document remains unstaged. Existing unsaved Foundation state is preserved; a bench-only Play-start target prevents duplicate rigs during the next review.

## 2026-12-13 — submission correction requested by Bushra

Replaced bench physical-wand targeting with the existing XRI UI-button route. BenchGroupSelection creates one transparent UI target per sphere; GroupNode keeps view-only hover state. Selection feeds the existing SelectGroup/FireNow API; recorded TestStarted drives the visual-only wand beam. LightWand and BenchSolids return to the committed behavior for other scenes. CausalLabController changes are bench input/help guards only. Fresh controller input tests recorded A:A, B:B, C:C, D:D; desktop clicks/keys also passed. Earlier reused simulator/mouse-point harness failures are retained in ignored Temp and not counted as passes.

Replaced primitive story with VideoPlayer reading Bushra's existing Light_Switch_Story.mp4, audio disabled. Two final title cards only; 72 s clip, 80.80 s whole sequence measured. Moved entrance pedestal to z=-2.125 (bench centre z=0.875), spawn z=-0.925 facing -Z; widened entrance wall clearance for the screen. Added top-down geometry proof and desktop captures. No forced headset motion.

Upgraded bench/default provider to openai/gpt-4.1-mini and added plain concept glossary/progress facts without hidden roles. Kept the same safety filter and graph traversal. Input prompt capped at 16,000 UTF-8 bytes plus protocol overhead, output at 180 tokens; observed replies below $0.001 each. T-126–T-128 all passed; five real examples saved in docs/AI_EXAMPLES.md.

Changed bench presentation/input/UI/editor scripts and bench scene; authorized partner wording/grounding/provider files; user video import; docs and screenshots. CausalLabModel, ReasoningDiagnosis R1–R14, KnowledgeGraph/kg.json, ReasoningLog and original CausalLab/Neuron/Gate scene files remain protected. No package installs, Arabic, pre-travel tag or unrelated features. Final headset acceptance remains a separate recorded check.

### Candidate 2 final audit — 2026-12-13

Compilation completed with no compiler errors; RuleCheck 21/21, autoplay Success, fresh simulated controller UI A–D, desktop mouse/keys and live AI T-126–T-128 passed. Protected-file hash audit passed with only the explicitly authorized input/partner/glossary exceptions; original model, R1–R14, KG and logger and old scenes are unchanged. Packages/manifest.json, packages-lock.json and all three Inter SDF files were restored to bc9d527 after rendering. Credential-pattern scan found none in the reviewed candidate files.

Final human Link test and Left Eye captures remain OPEN: runtime Oculus, loader initialized, display.running=false, no native XR devices; a direct subsystem start also did not activate a display. No headset pass or sustained fps is claimed. Two retained Pipeline transport errors remain visible; zero compiler errors. Console was not cleared. Play was stopped and Application.isPlaying read false; auto tick off, Standalone XR initialization enabled, bench-only Play-start retained to preserve unsaved Foundation state. Unrelated docs/HANDOFF_Light_Switch_CS732.md is excluded from the commit. Save the requested submission-candidate-2 as a code/evidence checkpoint with these manual checks pending.

## 2026-12-13 — first-time travel after the story

Bushra's headset feedback accepted selected-group lighting and crystal placement, but she could not find the bench after the story; AI/claim still untested. Added fixed world directions and a Go to bench UI teleport, retaining the lit floor path. Added a short right-stick travel plate on the pedestal. Changed right-hand input to direct 30° horizontal snap and forward-held teleport/release; removed the B modifier, click requirement and smooth stick movement. Kept room-scale, A calibration, trigger/grip/poke and desktop controls. User-chosen Go to bench preserves current eye height and faces the board.

Changed BenchCrystalBall.cs, BenchRightHandComfort.cs and current docs/evidence only. No causal/AI/core/old-scene changes. Save a new checkpoint after RuleCheck/autoplay and desktop UI checks; preserve submission-candidate-2 (8bd9d4c). Manual travel, AI and claim checks remain pending for Bushra's next Link session.

Final travel check: desktop controller UI Go to bench passed (position/facing/height preserved, instructions hidden); standing capture used fixed 1.6 m desktop pose, not a headset test. Final RuleCheck 21/21, autoplay Success/full completion, compilation passed, Console 0 errors / 4 warnings. Play off and auto tick off; XR initialization restored. Core/DemoMode adds only ReleaseCameraView so an explicit desktop navigation button can release the recording camera. Optional scenes/core causal logic are unchanged. Save submission-candidate-2.1 separately and wait for Bushra to enable Link for AI/claim and new control acceptance.

## 2026-12-13 — final headset-feedback fixes

Read-only diagnosis in the running session found 37 completed question requests, an older displayed reply and eight queued messages. The fixed tutor queued requested answers behind unread experiment text. VR keyboard opening also did not set Typing, so keyboard shortcut ownership and Send behavior were incomplete. Added question-start status, consistent typing state/events, visible Send, Enter handling and request-specific answer priority; kept unrelated messages queued until Got it. Controller bounds bench requests to 10 seconds and uses the existing offline partner on failure/timeout, ignoring late replies. Provider, grounding, safety filter and logger calls are unchanged.

Bushra reviewed wording before application and approved four screens with exact edits. What did you do? is a read-only recap. The next three map to the same ClaimKind, controlNeeded and RoleKind answers. Control observations are a factual note, not reinterpreted as the control-needed boolean. Hearing and freeze-command roles are not falsely split. Evidence title/rows are plain English; four-step progress replaces the large budget counter without changing Budget=8.

Bell Press previously had no sound, and Stage A ignored the experiment-tone handler. Bell now owns a procedural warning-tone AudioSource and gentle ring cue for each press while preserving model-stage conditions. Dial uses the normal pointer origin for its face-plane angle and shows amber availability. Both tools' trigger checks initially failed: the ray hit/hovered the correct collider and input stayed performed, but ReadWasPerformedThisFrame remained false. Changed to held-state edge detection; no collider/layer/package changes.

Files: BenchPartner, BenchBoard, BenchDemoMode, BenchBell, BenchDial and the question routine in CausalLabController; docs/screenshots. No project scene, model/rule/KG, provider/prompt, logging-code, package or sample edits. Source copies in ignored Temp/Submission_2026-12-13/feedback_backup. Existing font churn is preserved and excluded from the commit under the new safety rule.

### Final result of headset-feedback fix pass

PASS: compilation; RuleCheck **21/21**; final bench autoplay **Success at 4 tests**, full completion; Console **0 errors / 4 warnings**. Ten AI submission/deadline checks passed, followed by all final tool/claim checks. Spatial Enter, physical Enter and controller UI Send each submitted once and displayed the requested reply. No-reply fallback appeared at **10.01371 s**, with late completion ignored. Actual live request metadata/replies are in screenshots/feedback_2026-12-13/verification.json.

Final right-controller checks passed: Stage A amber refused; bell repeated audio in A; Stage B entry; amber, blue, off and return to amber by normal ray; grip/sweep to amber; bell on/off state and repeated sound in B. Grip originally showed held=true, edge=false, isSelected=false despite a 43.9-degree amber aim; local held-grip tracking now supplies the intended stationary knob interaction when XRI misses that edge. Existing XRI selection remains.

Four-screen preview/Continue and original Both/Yes enum mapping passed; R2 feedback still points at the correct existing rule screen, displayed as step 2. Model budget remains eight. Original causal model, R1–R14, KG, provider/prompt/filter, logging code and old CausalLab scene were not changed. Fixed positions/locomotion untouched. Human headset checklist remains pending; no audio-hearing or hardware fps result is fabricated. Historical full Bench Self Test 25/26 was not rerun; focused bell regressions above passed.

Play is off (Application.isPlaying=false), auto tick off and original Standalone XR initialization enabled. Package/sample files are untouched. Existing/generated font atlas changes and the unrelated handoff document are excluded from the commit. No git reset/clean/checkout/restore, file deletion, Console clear, installation or CLI update was used.


## 2026-12-13 — checkpoint before automated submission recording

Starting from 2fc8f63: preserve the current lab, layout, rules, AI provider and old CausalLab scene. Bushra approved official Unity Recorder and an Editor-only automated recording run, with two live model answers, eight genuine tests and correct four-screen claim. Recordings/ is already ignored. Pre-existing Inter Regular atlas changes and the unrelated handoff document remain uncommitted. No reset, clean, checkout/restore or deletion is authorized.

### Automated recording implementation

Pre-recording checkpoint: a2d4e1d. Installed official Recorder 5.1.8 via Pipeline Package Manager; only the approved manifest/lock additions and resolved official dependencies. Added SubmissionDemoRecording.cs under Editor: real prediction/card, group ray, mouse switch, Stage B baseline/amber and four-screen claim; two live suggested questions; temporary 1.6 m eased camera and labelled Game-view capture. Six full-resolution stills and actual trial/reply metadata go to ignored Recordings/.

Initial Editor runner attachment was invalid; the tool now runs its guarded coroutine on the existing simulator helper. First rehearsal's Stage B UI ray did not activate, so the recording uses the existing G/Enter/number shortcuts for stage/claim. A wider camera route then entered the crystal's replay zone; route stays outside that zone now. Successful rehearsal: eight genuine tests, two accepted live answers, Success, RuleCheck 21/21, Console 0 errors. Native H.264 probe decoded correctly: 1920 x 1080, 90 frames / 3 s / 30 fps, AAC audio track. Simulator overlays seen in that probe are hidden during final capture. No source scene, model/rule/graph/provider/logger edit; no deletion or banned Git command. Final capture/validation results follow after recording.


### Final course recording result

Saved the full take under Recordings/Light_Switch_Submission_2026-12-13_201409/: **4:43.233**, **1920 x 1080 / 30 fps H.264**, stereo AAC, about **277 MB**, plus all six requested PNGs. Two real gpt-4.1-mini replies were accepted and shown for 6.5 s each. Eight real tests and four visible claim screens ended Success. MP4 metadata, five decoded samples and all six stills reviewed. Final RuleCheck21/21, unchanged P autoplay Success at four tests/full completion, compilation passed, post-playback Console 0 errors / 5 warnings; final compilation 0 errors / 19 API-deprecation warnings.

Recording, UI label, camera/input script, manifest/lock and documentation are the only intended changes. All tracked scenes/runtime scripts/data/XR settings match pre-recording checkpoint; old CausalLab also matches handoff-claude. Play off, auto tick off, XR startup restored; original unsaved Editor scene preserved. Pre-existing font atlas and unrelated handoff work are excluded. Playback has a Windows colour-primaries warning, with successful sampled decoding. No ffmpeg fallback required. No banned Git command or deletion. Detailed evidence is docs/recording_verification.json.


## 2026-12-14 - final course packaging, site checkpoint

Read-only credential scan completed before changes: 2,487 current repository files, 3,009 historical blobs, 37 commits, two tag objects, and 18 additional ignored source/config files; no credential-pattern findings or literal-assignment candidates. Values were never printed. Supplied Light Switch.zip contained the requested site files (index.html and assets), not executable instructions; archive paths and credentials were checked before extraction.

Prepared docs/site with original filenames/video, configured the specified GitHub URL and retained the YouTube URL. Replaced four JPGs with 1280x720 versions of recorded clean stills (claim.jpg shows the successful claim result). Copied bench, board and AI PNGs for the final README. KG_FACTS inventories 24 nodes and 27 edges with stored provenance and explicit missing-source/model limitations; kg.json unchanged.

Owner GitHub sign-in is verified; only per-command Credential Manager selection is used, preserving global Git settings and the other account. Native Editor build reached a save-scene prompt for the pre-existing unsaved Foundation scene. Cancelled rather than saving or discarding it. Build-generated metadata was preserved in ignored Temp and two build-prefilter changes were returned to their original committed values without a banned Git command. An isolated project copy under Temp is building the same CausalLabBench asset. Build, FPS and final README results are pending at this intermediate website checkpoint.


### Final Windows, performance and publication results

The isolated Windows x86-64 Mono build succeeded (0 build errors, 495 warnings) and launched to the crystal-ball room on desktop. The runtime reported that no OpenXR form factor/headset was available, so Quest Link acceptance remains pending. A 60.003 s Editor desktop sample measured 181.92 average FPS, 20.09 slowest-frame FPS, 128.56 minimum one-second-window FPS, and a steady widest-view 127 draw calls / 46,496 triangles. Full setup, single capture-boundary outlier, site verification and credential scan scope are in `docs/SUBMISSION_CHECKS.md`. The build helper is documented separately; no lab/model/rules/scenes/AI behavior were changed.
