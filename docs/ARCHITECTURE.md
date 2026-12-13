# Architecture

## Current bench flow — 2026-12-13

This diagram supersedes the physical-wand/primitive-story diagram in the historical December 12 section.

```mermaid
flowchart LR
  Right[Normal right-controller UI ray and trigger] --> Buttons[Four group button faces and hover highlight]
  Mouse[Desktop click or keys 1–4] --> Select[BenchGroupSelection / BenchDemoMode]
  Buttons --> Select
  Select --> API[Existing SelectGroup and FireNow]
  API --> Model[Unchanged CausalLabModel and R1–R14]
  Model --> Evidence[Existing evidence board and logs]
  API --> Event[TestStarted recorded group]
  Event --> Beam[Visual-only wand beam]
  Intro[BenchIntro facade] --> Ball[BenchCrystalBall fixed entrance exhibit]
  Ball --> Video[VideoPlayer: owner MP4, audio off]
  Video --> Cards[Scientist and mission cards]
  Cards --> Path[Screen shrinks and floor path lights]
  Facts[KG observations plus concept glossary and progress] --> AI[OpenRouter gpt-4.1-mini]
  AI --> Filter[Existing no-answer-leak filter / offline fallback]
  Filter --> Tutor[Fixed tutor panel and Got it queue]
```

The right-hand ray uses the same TrackedDeviceGraphicRaycaster, Button and UI press pipeline as other working controls. Each hit face follows its own GroupNode; no ray-target decision is made by the wand. Runtime group colliders use a free layer without editing TagManager. GroupNode's added PointerHovered property is visual state only. Original CausalLab remains on its original interaction path.

Presentation references remain in BenchPresentation.asset and the BenchBuilder presentation hook. Video source remains Assets/_Project/Video/Light_Switch_Story.mp4. Legacy copied gate/neuron assets are inactive in the new intro; original optional scenes are neither moved nor edited. GroundingFacts.Build adds glossary/progress only; hidden-role suppression, graph traversal and safety rules remain.

Updated each phase. Current state: **Phase 4 built (Causal Lab + offline partner)**.

## Scenes
| Scene | Path | Status |
|---|---|---|
| Foundation | `Assets/_Project/Scenes/Foundation.unity` | Built. Dark void, fog, dust, volume, rig, info panel, audio manager. |
| ModelPreview | `Assets/_Project/Scenes/ModelPreview.unity` | Built. Foundation environment plus the four hero models. Not in Build Settings. |
| Neuron | `Assets/_Project/Scenes/Neuron.unity` | Built (Phase 3). Wand, dial, spikes along the axon, live trace. |
| CausalLab | `Assets/_Project/Scenes/CausalLab.unity` | Built (Phase 4). Four groups since 2026-11-27 (was six), behaviour monitor, 8 tests, control, results, offline and optional AI partner. |
| Gate | Phase 5 | Done. |
| Algae | Phase 7 | Built, see below. |
| Hub | — | Planned (Phase 6). |

## Main scripts (`Assets/_Project/Scripts/`)
| Script | Role |
|---|---|
| `Core/Palette.cs` | ScriptableObject with every colour. Single source of truth. Asset: `Data/Palette.asset`. |
| `Core/AudioManager.cs` | Pool of spatial AudioSources. `PlayAt(clip, position)` for one-shots, `CreateSource` for loops. One per scene. |
| `Core/HapticsHelper.cs` | Static helper. `Pulse(component)` vibrates one controller, `PulseAll()` vibrates all. Uses XRI `HapticImpulsePlayer`. |
| `UI/InfoPanel.cs` | World-space TMP panel. `Build(palette)` creates it, `SetContent(title, body)` edits it, `PlaceInFront(head)` positions it. Prefab: `Prefabs/InfoPanel.prefab`. |
| `Editor/ScreenshotTool.cs` | Menu `Tools > Light Switch > Capture Screenshot`: 1920x1080 PNG of the main camera into `docs/screenshots/`. Editor only. |

## How the Foundation scene connects
```mermaid
flowchart TD
    Palette[Palette.asset] --> InfoPanel
    Palette --> Env[Fog / Dust / Floor / Volume colours]
    Rig[LightSwitchRig - variant of template rig] -->|teleport + snap turn| Floor[Floor TeleportationArea]
    Rig -->|controllers| Haptics[HapticsHelper]
    Rig -->|XRUIInputModule + TrackedDeviceGraphicRaycaster| InfoPanel
    Mgr[XR Interaction Manager] --- Rig
    Audio[AudioManager] -->|PlayAt / CreateSource| Sounds[3D sounds - later scenes]
    Volume[Global Volume: bloom + tonemapping] --> Rig
    Sim[XR Interaction Simulator] -.Editor Play mode only.-> Rig
```

## Scene objects (Foundation)
Soft Light, XR Interaction Manager, EventSystem (XRUIInputModule), Audio Manager, Global Volume, rig (`LightSwitchRig` prefab variant), Floor (Teleport Area, interaction layer `Teleport`), Floor Glow Rim, Floating Dust, InfoPanel.

## Rules for later phases
- All colours from `Palette`. All text via `InfoPanel` or TextMeshPro, world space, 1.5–2 m.
- Sounds through `AudioManager`; vibration through `HapticsHelper`.
- Each scene needs: XR Interaction Manager, EventSystem with XRUIInputModule, one rig, one Audio Manager.

## Art pipeline (Phase 2)
```mermaid
flowchart LR
    Scripts[art_source/*.py<br/>Blender Python] --> Blend[LightSwitch_HeroAssets.blend]
    Scripts -->|FBX export| FBX[Assets/_Project/Art/Models/*.fbx]
    FBX --> Inst[Model instances in scenes]
    Mat[Art/Materials: NeuronGlow, ChannelProtein, AlgaeGlow, MouseSoft] --> Inst
    Palette[Palette.asset] --> Mat
```
To change a model: edit its script in `art_source/`, run it in Blender (`exec(open(path).read())`), export, and Unity re-imports it.

## Hero models (Unity view: 1 unit = 1 m, front = +Z, up = +Y)
| Model | Parts (object names) | What later phases do with it |
|---|---|---|
| `Neuron.fbx` | `Neuron_Soma`, `Neuron_Dendrites`, `Neuron_Axon` | Phase 3: shader pulse along UV `u` of the axon and dendrites. About 11 m wide: scale it for the scene. |
| `Channel.fbx` | `Channel_Half_PosX` (+X), `Channel_Half_NegX` (-X) | Phase 5: move each half along X to open. Pore axis is Y. |
| `Algae.fbx` | `Algae_Body`, `Algae_Flagellum_Left/Right`, `Algae_Eyespot` | Phase 7: swim toward light; wiggle flagella around their base pivot. |
| `Mouse_Stylised.fbx` | `Mouse_Body/Head/Nose`, `Mouse_Eye_L/R`, `Mouse_Ear_L/R`, `Mouse_Foot_Front/Back_L/R`, `Mouse_Tail` | Phase 4: walk by moving feet and bobbing; freeze by stopping. `_L` is at -X. |

## Scene "Neuron" (Phase 3)
Scene file: `Assets/_Project/Scenes/Neuron.unity` (copy of Foundation plus the items below). Built by `Tools > Light Switch > Build > Neuron Scene`.

| Script | Where | Role |
|---|---|---|
| `Neuron/NeuronCell.cs` | `Neuron` prefab | Keeps the live spikes (age list), sends them to the shader as globals `_LS_Spikes` and `_LS_SpikeCount`, drives the soma glow (lit by light, flash on a spike). `Fire()` starts a spike. |
| `Neuron/LightWand.cs` | `LightWand` prefab (XRGrabInteractable) | Trigger on: pulses at the dial's rate. Each pulse sphere-casts from the tip; the neuron is lit only if it is the nearest hit. Raises `Pulse(hit)`. Soft beam modulation. |
| `Neuron/PulseRateDial.cs` | `PulseDial` prefab (XRKnob) | 5/10/20/30 per second. `SetIndex(i)` for buttons and tests; raises `RateChanged`. |
| `Neuron/NeuronTrace.cs` | Trace panel | Draws blue light ticks and the voltage line into a texture (scrolling, 1.5 s window). |
| `Neuron/NeuronExperiment.cs` | scene object | Connects everything: on a hit pulse it fires the neuron, plays the crackle at the soma, buzzes the wand's controller, marks the trace; updates the status text. |
| `Core/ProceduralAudio.cs` | static | Builds the crackle clip in code. |
| `Shaders/Organic.shader` | all materials | Rim, depth gradient along UV `u`, core glow, translucency, active glow, spikes. |
| `Editor/AssetFactory.cs`, `Editor/SceneBuilders.cs` | menu `Tools > Light Switch > Build` | Rebuild materials, meshes, prefabs and scenes. |

```mermaid
flowchart TD
    Trigger[Trigger held on wand] --> Wand[LightWand: pulses at dial rate]
    Dial[PulseRateDial / XRKnob / 4 buttons] -->|rate| Wand
    Wand -->|sphere-cast hits NeuronCell?| Exp[NeuronExperiment]
    Exp -->|hit| Cell[NeuronCell.Fire]
    Exp -->|hit| Snd[AudioManager: crackle at soma]
    Exp -->|hit| Hap[HapticsHelper: buzz wand controller]
    Exp --> Trace[NeuronTrace: light tick + spike]
    Cell -->|spike ages as shader globals| Shader[Organic shader: bright band at u = age x speed]
    Wand -->|beam on neuron| Cell
    Exp --> Status[Status text on trace panel]
```
A pulse that misses the neuron only increases the "Missed pulses" counter and adds a light tick to the trace.

## Shared look (Phase 3)
- All bodies use `LightSwitch/Organic`; colours come from `Palette`. Resting cells never emit light; the wand tip, beam, lit soma and spikes do. Blue is reserved for active light.
- Reusable prefabs (all in `Assets/_Project/Prefabs/`): `Neuron`, `Algae`, `Mouse`, `ChannelPatch` (channel in a translucent membrane), `LightWand`, `PulseDial`, `InfoPanel`, `LightSwitchRig`.
- `InfoPanel`: vertical layout (title, body that fills and shrinks to fit, footer). `AddRow(height)` adds a fixed row for buttons or images.

## Demo Mode (all scenes, Phase 3 addendum)
`Core/DemoMode.cs` (abstract, desktop only) + one subclass per scene, placed on a scene object by the scene builder. Common keys: `P` 60-second autoplay, `F1` hide the hint, `F2` camera views, `F3` hide the simulated hands, `F4` reset or restart. The scene subclass adds its own keys (Neuron and Gate: `L` light, `K` light aimed away, Neuron `1`-`4` rate; Causal Lab: see D-067). No Demo Mode key may overlap the XR Interaction Simulator's keys (D-067). Compiled out of Android builds. Later scenes must add their own subclass (see CLAUDE.md).

Camera views and hands (2026-11-24): each Demo Mode subclass overrides `Views` (named yaw / pitch / field of view). `F2` cycles them (`SetView`), `F3` hides or shows the simulator's controllers and rays (`SetControllersHidden`), autoplay starts in view 1, hides the controllers and restores everything when it ends. Both are Play-mode only. Layout rule for scenes: one arc, see D-064 (`InfoPanel.SetFontSizes`, `SceneBuilders.Arc`, `PanelScale`).

## Scene "Causal Lab" and the lab partner (Phase 4)
Built by `Tools > Light Switch > Build > Causal Lab Scene`.

| Script | Role |
|---|---|
| `Knowledge/KnowledgeGraph.cs` | Loads `Data/kg.json`; edge flags `when` (needs learned fear) and `weak`; BFS shortest path. |
| `CausalLab/CausalLabModel.cs` | Rules: 5 tests, mouse choice, control runs, submit rules, letters A-D shuffled (4 groups since 2026-11-27), `Fire()` walks the graph. |
| `CausalLab/CircuitView.cs`, `GroupNode.cs`, `MeshFactory.cs` | Draw the groups and pathways from the graph; play a test (blue light, travelling pulses, weak and closed links); highlight the partner's path. |
| `CausalLab/MouseMonitor.cs`, `MouseActor.cs` | Two glass boxes; procedural mouse animation (pace, freeze, alert, faster, approach). |
| `CausalLab/CausalLabController.cs` | Ties it together; builds the control, partner and results panels; public actions used by Demo Mode. |
| `Partner/ILabPartner.cs`, `OfflineLabPartner.cs`, `GroundingFacts.cs` | Partner contract; offline implementation (BFS plus templates in `qa_presets.json`); facts and forbidden phrases for a future LLM. |
| `CausalLab/CausalLabDemoMode.cs` | Demo Mode: keys, 60-second autoplay. |

```mermaid
flowchart TD
    KG[kg.json] --> Graph[KnowledgeGraph]
    Graph --> Model[CausalLabModel: rules, budget, letters]
    Model -->|TestResult: lit groups, weak and closed edges, behaviours| Circuit[CircuitView]
    Circuit -->|signal reaches monitor| Mouse[MouseMonitor / MouseActor]
    Model -->|ExperimentState| Partner[ILabPartner]
    Presets[qa_presets.json] --> Offline[OfflineLabPartner]
    Graph --> Offline
    Offline -.implements.-> Partner
    LLM[Later: LLM partner] -.implements.-> Partner
    Facts[GroundingFacts: visible facts only] -.input of.-> LLM
    Partner -->|answer + highlight path| Panel[Partner panel]
    Partner -->|nodes and edges| Circuit
    Controller[CausalLabController] --> Model
    Controller --> Panel
    Demo[CausalLabDemoMode] --> Controller
```

## Realistic neuron pipeline (Phase 4b)
```mermaid
flowchart LR
    NM[NeuroMorpho.Org NMO_113909 .swc<br>kept outside the repo] --> Script[art_source/neuron_pyramidal.py<br>truncate, simplify, build tubes, sheaths, spines]
    Script --> FBX[NeuronPyramidal.fbx<br>7 parts, UV0 = distance, UV1 = arrival time + glow mask]
    FBX --> Prefab[Neuron prefab + NeuronCell]
    Prefab --> Shader[Organic shader: arrival-time spike mode]
    Cell[NeuronCell: spike ages _LS_SpikeAges x32] --> Shader
```
Parts: `NeuronPyr_Soma` (translucent), `NeuronPyr_Nucleus`, `NeuronPyr_Dendrites`, `NeuronPyr_Spines`, `NeuronPyr_Axon`, `NeuronPyr_Terminals`, `NeuronPyr_Myelin`. The old simple `Neuron.fbx` is kept in the project but no longer used.

## Scene "Gate" (Phase 5)
```mermaid
flowchart LR
    Wand[LightWand] -- beam hits ILightTarget --> Channel[GateChannel]
    Channel -- Opened/Closed --> Exp[GateExperiment]
    Channel -- Current --> Ions[IonStream]
    Channel -- Current, IsLit --> Trace[GateTrace]
    Exp --> Audio[AudioManager: clunk, ion ticks]
    Exp -- Buzz --> Wand
    Demo[GateDemoMode] --> Wand
```
`GateChannel` (on the `ChannelPatch` prefab instance) slides the two halves and exposes `Current`. A trigger box named "Light Target" lets the wand find it. Scripts in `Assets/_Project/Scripts/Gate/`; builder: Tools > Light Switch > Build > Gate Scene.


## Causal Lab: necessity and sufficiency
```mermaid
flowchart LR
    KG[kg.json: nodes, edges, flags when / weak / recall, sources] --> Model[CausalLabModel: Simulate, Fire, stages, evidence]
    Model --> View[CircuitView: blue, amber, tone, stopped pulses]
    Model --> Mon[MouseMonitor: freeze / alert]
    Model --> Diag[ReasoningDiagnosis: rules R1-R14, walkthrough]
    Model --> Log[ReasoningLog: local anonymous JSON]
    Ctl[CausalLabController: control, claim, results, partner panels] --> Model
    Ctl --> Partner[OfflineLabPartner via ILabPartner]
    Demo[CausalLabDemoMode] --> Ctl
```
`Simulate(group, light, tone, learned)` is pure: the same function runs the tests and computes the ground truth for the diagnosis and the walkthrough.

## Scene "Algae" (Phase 7)
```mermaid
graph LR
    Wand[LightWand] -- IsLightOn, Tip, forward --> Swarm[AlgaeSwarm]
    Swarm -- spawns 18 --> Prefab[Algae.prefab]
    Swarm -- count in beam --> Status[Status Panel]
    Demo[AlgaeDemoMode] --> Wand
    Demo --> Swarm
```
`AlgaeSwarm` moves each alga: random wandering inside a box, or swimming toward the wand tip if it is inside the beam cone. Scripts in `Assets/_Project/Scripts/Algae/`; builder: Tools > Light Switch > Build > Algae Scene.

## Causal Lab after the usability pass (2026-11-27)
```mermaid
flowchart LR
    Wand[LightWand] -- beam hits group: ILightTarget --> Node[GroupNode]
    Node -- GroupBeamed / GroupClicked --> Ctl[CausalLabController]
    Start[Start screen] --> Ctl
    Ctl -- NextStep: guided mode --> Panels[Control, claim 3 screens, partner, results]
    Ctl --> Model[CausalLabModel: 4 groups, letters A-D, 8 tests]
    Model --> Diag[ReasoningDiagnosis R1-R14 + Screen]
    Ctl --> Partner[OpenRouterLabPartner : ILabPartner]
    Partner -- always first --> Off[OfflineLabPartner]
    Partner -- facts from GroundingFacts + tests, only if OPENROUTER_API_KEY is set --> LLM[OpenRouter]
    Partner -- rewrites the yellow question, display only --> Ctl
    Ctl --> Log[ReasoningLog: guided_on/off, feedback_rephrased]
```
- Four groups: `grp_sound`, `grp_memory`, `grp_freeze`, `grp_walk`. `GroupNode` is an `ILightTarget`, so the same wand as in the Neuron and the Gate fires a test.
- The LLM never judges: `ReasoningDiagnosis` decides; the LLM only words the answers and the scaffold question. Any failure falls back to the offline partner.
- `SceneLink` (Core) loads a scene by name: the Lab start screen opens the Neuron warm-up, the Neuron has "Back to Causal Lab".
- `Editor/RuleCheck.cs` re-runs all diagnosis rules without a scene.

## Lab bench scene (2026-11-29)
```mermaid
flowchart LR
    Hand[Hand / ray / wand] --> Tools[Bench tools: dial, bell, cards and slot, chambers, groups]
    Tools -- same public methods as the classic panels --> Ctl[CausalLabController benchMode]
    Keys[Demo Mode keys and autoplay] --> Ctl
    Ctl --> Model[CausalLabModel + R1-R14 + log, unchanged]
    Ctl --> Partner[OpenRouterLabPartner : ILabPartner, unchanged]
    Ctl -- Changed, TestStarted, TestFinished, PartnerAnswered, FeedbackGiven --> BC[BenchController]
    BC --> Tools
    BC --> Board[BenchBoard: evidence, claim, results]
    BC --> Bubble[BenchPartner: orb, bubble, suggestions]
    BC --> Guide[BenchGuide: arrow and line]
    Ctl --> Holo[CircuitView: hologram]
    Holo --> Mon[BenchMouseMonitor: chambers, poses, icons]
```
- Scripts in `Scripts/CausalLab/Bench/`, builder `Editor/BenchBuilder.cs`, tests `Editor/BenchSelfTest.cs`. The bench only presents and forwards input; the lab model decides everything.
- `CausalLabController` in `benchMode` builds the classic panels but keeps them under an inactive object. The classic scene is unchanged.
- Layout (metres, user at the origin looking along +Z): bench top at y 0.92 from z 0.40 to 1.15; tools at z 0.62; hologram centre (0, 1.26, 1.05); back wall z 2.14, evidence board (-1.0, 2.03, 2.06), partner (1.05, 1.90, 2.04).

- **Clarity pass (2026-11-30):** `BenchIntro` (story, subtitles, letterbox, music) locks the lab through `CausalLabController.SetInputLocked`, flies the partner orb with `BenchPartner.OrbOffset`, points with the guide arrow through `BenchGuide.Suspend`, and uses the same `BenchRoles` (names and jobs of the four possible roles) as the case files on `BenchBoard`. `BenchViewLock` (desktop only) freezes the simulator's mouse look while a tool is held. `CircuitView.benchLayout` moves the unrelated group apart.


## Visual ownership audit before polish (2026-12-02)

Verified by reading builder and runtime scripts; the builder was not run.

| Owner | Current responsibility | Persistence consequence |
|---|---|---|
| Editor/BenchBuilder.cs | Copies Foundation into bench scene; creates room/bench primitives, dial, bell, cards/slot, chamber shells/frames, captions, stand, controller roots, board/partner/circuit anchors and references | Build Lab Bench replaces saved scene; manual edits to generated objects can be lost |
| Existing prefabs/assets | Foundation rig, LightWand.prefab, Mouse.prefab, official XRI keyboard manager; Bench materials, BenchPalette, BenchVolume, Inter fonts, Lucide images | Assets persist, but overrides win: wand pose/beam settings are overridden, mice receive runtime materials. No saved companion-orb prefab owns its geometry |
| Builder material/look helpers | Mat loads existing materials, reapplies setup and dirties them; BenchPalette reapplies blue; BuildLook resets lighting, floor/camera and enables HDR if needed | Manual edits to controlled material/palette fields are overwritten. Existing BenchVolume is reused, created only if missing; builder assigns shared profile |
| BenchController.Start and factories | Builds board, partner, guide, intro, classic controls, hover/hands and font pass. BenchBoard creates evidence/claim/results; BenchPartner creates orb/eyes/ring/bubble; BenchIntro creates story UI | Play-mode edits disappear. Many colors/layout values are in BenchUi/factories rather than prefabs |
| CircuitView, BenchMouseMonitor | Generate cells/edges/labels; instantiate/pose mice from existing model | Preserve graph roles, state signals and behavior; change only approved presentation references |
| BenchBatching.MergeScene | Merges room/bench/chamber frame meshes, disables original renderers, retains colliders | Merged runtime meshes are outputs, not persistent art sources |

```mermaid
flowchart LR
    Builder[BenchBuilder and Foundation] --> Saved[Saved CausalLabBench]
    Assets[Prefabs, materials, fonts, icons, volume] --> Builder
    Saved --> Runtime[BenchController and visual factories]
    Assets --> Runtime
    Runtime --> Output[Runtime UI, orb, mice, circuit and merged meshes]
    Model[Existing causal model and AI interfaces] -->|unchanged state and events| Runtime
```

### Proposed asset-preservation workflow (not implemented; approval pending)

1. First add a small reviewed presentation extension point: explicit prefab/theme references consumed by builder and runtime factories. Keep interaction roots, colliders, sockets, event wiring and guide anchors intact. A standalone prefab is insufficient if the generators never load it.
2. Give Unity Assistant one bounded asset task at a time in Edit mode, in a dedicated _Project art/prefab folder with .meta files. Assets own the look; builder owns placement/wiring and must stop resetting the selected artist-owned fields. Use bench-specific wand/mouse variants to avoid affecting other scenes.
3. Keep causal model, ReasoningDiagnosis, KG/data, ILabPartner/grounding/backend and old CausalLab out of scope. Preserve resting/no-emission, blue activation, amber silencing and active-state material updates. Unity Assistant is an Editor tool separate from the in-game OpenRouter/offline partner.
4. After approval, validate one asset through reload and deliberate regeneration in a disposable scene/worktree. Compare interior screenshots, run RuleCheck, Bench Self Test and autoplay, recheck performance. Do not save Play-mode outputs as art sources.
5. Review/stage only the asset, its integration and evidence. Avoid concurrent Codex/Assistant edits to the same files. Priority 4 props and laboratory redesign remain unapproved.


## Submission presentation and Link input ownership (2026-12-12)

```mermaid
flowchart LR
  Builder[BenchBuilder] --> Setup[BenchPresentationSetup]
  Setup --> Settings[BenchPresentation settings and own URP assets]
  Settings --> Visuals[BenchPresentation / KimiVisuals / CircuitAccents]
  Link[BenchQuestLinkSupport] --> Native[BenchNativeXRInput]
  Link --> Comfort[BenchRightHandComfort and XRI vignette]
  Ray[LightWand exact tip ray] --> Node[GroupNode BeamHit]
  Node --> Controller[CausalLabController existing input API]
  Controller --> Model[Unchanged CausalLabModel and R1-R14]
  Controller --> Board[BenchBoard near claim form]
  Controller --> Tutor[BenchPartner fixed dock and message queue]
  Offline[OfflineLabPartner graph traversal] --> Words[PlainPartnerText]
  AI[OpenRouter grounded answer and existing safety filter] --> Tutor
  Words --> Tutor
  Intro[BenchIntro public controls] --> Crystal[BenchCrystalBall entrance exhibit]
  Crystal --> Copies[Visual copies and BenchNobelVisuals fixed stage]
```

The new ray option defaults off, preserving other scenes. CausalLabController has only a headset guard on the desktop WandFire shortcut. Model, diagnosis, knowledge graph, grounding facts and logging code are unchanged. New partner text changes only wording and progress-method hints. Shared sample prefabs/action assets are read/reused, not edited. No package installation is required.

Regeneration: author Kimi materials/source prefabs and BenchPresentation.asset; apply via Tools > Light Switch > Polish > Apply Submission Presentation. Builder's explicit hook restores presentation references after rebuild. Avoid editing generated scene children as the sole source of a visual change. Keep old CausalLab/Neuron/Gate scenes unchanged.

### Story exit and travel correction (D-115)

BenchCrystalBall.Close now reveals the path and a fixed, once-placed Story exit directions canvas. Its GoToBench button uses the existing XROrigin to preserve current eye height, face +Z and move to (0, current eye Y, -0.26). Explicit button input is required; no automatic camera motion. Directions hide at the bench or on replay and are destroyed on scene exit. Right-stick travel hint is generated on the pedestal.

BenchRightHandComfort still owns real-headset input only. It feeds horizontal stick to the existing 30° SnapTurnProvider and forward-hold/release to the existing teleport interactor. ContinuousMoveProvider is disabled/restored with other owned providers. Desktop simulator behavior and the model API are unchanged. Existing movement vignette remains available for snap turn; no new package.

Core/DemoMode.ReleaseCameraView only releases desktop camera ownership before the explicit Go to bench teleport. Existing scene behavior changes only when this new API is called by the bench; the call is guarded for Editor/Standalone. No Android certification is claimed.

## Typed questions and simplified bench UI

```mermaid
flowchart LR
  Keyboard[Spatial keyboard Enter / desktop Enter / Send] --> Submit[BenchPartner unified typing submission]
  Submit --> Ask[CausalLabController AskRoutine: one active bench request]
  Ask --> Thinking[PartnerQuestionStarted: show Thinking immediately]
  Ask --> Provider[Existing OpenRouterLabPartner]
  Provider --> Reply[PartnerAnswered: show this answer directly]
  Ask -->|failure or 10 s deadline| Offline[Existing OfflineLabPartner]
  Offline --> Reply
  Reply --> Queue[Other messages remain queued for Got it]
  Model[Unchanged causal model and R1–R14] --> Results[Plain result lines and four-step display]
  Results --> Recap[Claim step 1: actual-test recap]
  Recap --> Rules[Steps 2–4: original three rule answers]
```

VR keyboard onTextUpdated/onTextSubmitted/onClosed are subscribed/unsubscribed by BenchPartner; no sample changes. Typing and its closing frame block Demo Mode shortcuts. Request timeout/fault goes through the same offline answer format and normal answer event; late tasks cannot publish another reply. Question logging still happens once with the existing event/schema.

Bell sound/pulse is local feedback; the existing BenchController Stage B callback still owns Model.ToneOn. Dial label changes with AmberUnlocked, which still comes from Model.InStageB. Right-trigger edge detection uses existing XRI action readers; dial geometry reads the normal curve origin. No locomotion/fixed-position/scene changes.

The stationary dial also tracks a right-hand grip that begins while hovered, then follows the normal pointer plane until release. This preserves grip/sweep behavior if XRI misses the performed-frame flag; it does not move the tool body, alter bindings or change model gates.

## Submission recording (Editor only)

`Scripts/Editor/SubmissionDemoRecording.cs` owns launch/restore, a guarded coroutine, temporary camera and label, Recorder configuration and still captures. It runs coroutines on the existing BenchSimDriver; no new runtime component is attached to a saved scene. Package Manager installed the approved official Recorder and resolved its dependencies. The runtime lab remains the same.

```mermaid
flowchart LR
  Menu[Editor recording menu] --> Driver[SubmissionDemoRecorder / guarded run]
  Driver --> Input[Existing BenchSimDriver ray and desktop shortcuts]
  Input --> Lab[Unchanged lab, model, rules and live tutor]
  Lab --> Board[Existing results and claim presentation]
  Driver --> Capture[Unity Recorder Game view and camera PNG capture]
  Capture --> Output[Ignored Recordings folder: MP4, six PNGs, actual metadata]
```
