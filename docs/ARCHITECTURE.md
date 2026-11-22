# Architecture

Updated each phase. Current state: **end of Phase 1 (Foundation)**.

## Scenes
| Scene | Path | Status |
|---|---|---|
| Foundation | `Assets/_Project/Scenes/Foundation.unity` | Built. Dark void, fog, dust, volume, rig, info panel, audio manager. |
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
