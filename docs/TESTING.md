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
| T-008 | 1 | Look at InfoPanel in Game view | Readable, about 1.75 m ahead, footer visible | Not tested | **TODO (Bushra)** |
| T-009 | 1 | Check look: dark navy void, fog, glowing rim, dust | Matches visual direction | Not tested | **TODO (Bushra)** |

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
