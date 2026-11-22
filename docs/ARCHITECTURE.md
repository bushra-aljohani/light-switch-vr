# Architecture

Updated each phase. Current state: **end of Phase 2 (hero assets)**.

## Scenes
| Scene | Path | Status |
|---|---|---|
| Foundation | `Assets/_Project/Scenes/Foundation.unity` | Built. Dark void, fog, dust, volume, rig, info panel, audio manager. |
| ModelPreview | `Assets/_Project/Scenes/ModelPreview.unity` | Built. Foundation environment plus the four hero models. Not in Build Settings. |
| Neuron, Causal Lab, Gate, Algae, Hub | — | Planned (Phases 3–7). |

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
