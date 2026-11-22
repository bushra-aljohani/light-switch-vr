# Testing

Environment: Unity 6000.6.4f1, Editor Play mode. No headset yet; XR Interaction Simulator available.
"Actual" is only what was measured. Items marked **TODO (Bushra)** need a human in the Editor or headset.

## Test cases
| ID | Phase | Steps | Expected | Actual | Result |
|---|---|---|---|---|---|
| T-001 | 1 | Recompile project | 0 compile errors | 0 errors, up to date | Pass |
| T-002 | 1 | Enter Play mode in `Foundation`, read console | No errors | 0 errors. 1 expected warning (no eye-tracking device), 1 OpenXR loader log | Pass |
| T-003 | 1 | Play mode: count dust particles | About 300 | 300 | Pass |
| T-004 | 1 | Play mode: `AudioManager.Instance` exists | Not null | True | Pass |
| T-005 | 1 | Rig read-back | 1 linked rig, 1 camera, 1 listener, smooth motion/turn off, teleport inputs set | Matches | Pass |
| T-006 | 1 | Play mode with simulator: simulator prefab spawns | Simulator object present, no errors | Present, 0 errors | Pass |
| T-007 | 1 | Teleport with simulator (aim at floor, release) | Rig moves to the aimed point | Not tested | **TODO (Bushra)** |
| T-008 | 1 | Look at InfoPanel in Game view | Readable, about 1.75 m ahead, footer visible | Panel centred in view (viewport 0.50, 0.52), dark navy with cyan border, text readable in a 1920x1080 capture. Bushra to re-check in the Editor | Pass (Claude), **re-check Bushra** |
| T-009 | 1 | Check look: dark navy void, fog, glowing rim, dust | Matches visual direction | Not tested | **TODO (Bushra)** |
| T-010 | Pre-2 | Play mode: tooltips hidden | 0 visible Lazy Tooltips, no errors | 0 of 7 active; 0 errors | Pass |
| T-011 | Pre-2 | Reopen scene from disk, read rig back | Variant linked, yaw 0, smooth motion/turn off, 0 of 4 gaze detectors enabled | Matches | Pass |
| T-012 | Pre-2 | Call screenshot capture in Play mode | 1920x1080 PNG, correct colours | Written; opened and checked visually | Pass |
| T-013 | Pre-2 | Use menu Tools > Light Switch > Capture Screenshot with the dialog | PNG in docs/screenshots with typed name | Not tested (dialog needs a human) | **TODO (Bushra)** |

## AI partner tests
Not applicable yet (Phase 4). Minimum 3 will be added there.

## Performance
Measured in Editor Play mode (Game view). **Not** headset numbers.
| Metric | Budget | Measured (Phase 1) |
|---|---|---|
| Draw calls | ≤ 150 | 5 |
| Triangles | ≤ 500k | 2,743 (render stats); about 21k in static mesh filters, including rig models |
| Frame time (CPU / GPU) | 72 fps = 13.9 ms | 1.8 ms / 0.14 ms (Editor, no headset; not representative) |
| Quest 72 fps | 72 fps | **TODO**: test on device in a later phase |

## Usability notes
- Panel text is 40–64 pt on a 1.2 m panel at 1.75 m. To confirm readability in the headset.
- Bloom is weak until HDR is enabled. The Quest graphics setup is postponed (D-012), so judge the glow with that in mind.

## Phase 2 test cases
| ID | Steps | Expected | Actual | Result |
|---|---|---|---|---|
| T-014 | Import the 4 FBX files in Unity; count triangles | Within budget (8k / 3k / 4k / 6k) | 4,508 / 720 / 1,192 / 2,432 | Pass |
| T-015 | Compare Unity triangle counts with Blender | Identical | Identical | Pass |
| T-016 | Check scale and UVs after import | Scale 1.0, 1 unit = 1 m, UVs present | Scale (1,1,1); sizes match Blender; UVs present on all | Pass |
| T-017 | Check orientation in Unity | Mouse nose and algae front toward +Z, up = +Y | Nose at z = +0.50; algae flagella at z = +0.48; channel pore axis is Y | Pass |
| T-018 | Check part names and sides in Unity | `_L` at -X, `_R` at +X; `PosX` at +X, `NegX` at -X | `_L` at -0.08...-0.12, `_R` at +0.08...+0.12; halves at +0.31 / -0.31 | Pass (after fix, see DEVLOG) |
| T-019 | Emission keyword in Play mode on the 3 glowing materials | `_EMISSION` stays on | True, flag `RealtimeEmissive` | Pass (after fix, see DEVLOG) |
| T-020 | Play `ModelPreview`, read console | No errors | 0 errors; 1 expected eye-tracking warning | Pass |
| T-021 | Capture `ModelPreview` and look at it | All four models visible and recognisable | All visible; shapes recognisable; shading plain | Pass (look needs polish) |
| T-022 | Run each `art_source` script in a default Blender scene | Rebuilds the model | Neuron rebuilt after the scene reset with identical triangles (4,508); channel, algae and mouse were re-run after the naming fix and exported. The saved `.blend` itself has not been re-opened yet | Pass (scripts); **TODO** re-open the `.blend` once |
| T-023 | Look at the four models in the headset | Readable scale and shapes at 2-4 m | Not tested | **TODO (Bushra, headset)** |

## Performance (ModelPreview, Editor Play mode)
| Metric | Budget | Measured |
|---|---|---|
| Draw calls | ≤ 150 | 51 (mouse is 12 parts; SRP Batcher: 2 batches) |
| Triangles | ≤ 500k | 28,133 |
| Models alone | — | 8,852 triangles for all four assets together |

Not headset numbers. Quest 72 fps is still untested (Quest setup postponed, D-012).

## Usability notes (Phase 2)
- The neuron is about 11 m wide at import scale; it must be scaled down (the preview uses 0.25–0.4).
- Models read as flat silhouettes under strong emission. Needs a shader with a darker body and a rim or travelling glow (Phase 3).
