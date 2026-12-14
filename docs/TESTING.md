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


## Phase 3 test cases
Run in Editor Play mode. The wand was aimed and switched on from code (`SetLight(true)`), which runs the same pulse, hit-test and spike path as the trigger. Rates are measured from timestamps.

| ID | Steps | Expected | Actual | Result |
|---|---|---|---|---|
| T-024 | Recompile; ask Unity for shader messages | 0 errors, shader supported | 0 errors; `LightSwitch/Organic` supported, 0 messages | Pass |
| T-025 | Light on the soma at 30 per second for 3.9 s | About 30 spikes per second | 116 spikes in 3.9 s = 29.8 per second | Pass |
| T-026 | Light on the soma at 10 per second | Every pulse is a spike | 27 pulses, 27 spikes, 0 missed (after fixing the first-pulse bug) | Pass |
| T-027 | Aim the beam away from the neuron, light still on | Spikes stop, misses count up | Spikes stayed at 214; missed 0 to 94 in 3.1 s (30 per second); neuron not illuminated | Pass |
| T-028 | Light off | Pulses stop | `lightOn` false, spikes unchanged | Pass |
| T-029 | Set knob value 0 / 0.34 / 0.66 / 1 | 5 / 10 / 20 / 30 per second and the wand follows | 5, 10, 20, 30; wand rate matches | Pass |
| T-030 | Spike colour, width, depth in 1920x1080 captures | Discrete pulses on a dark fibre, fibres fade toward tips, soma glows, end bulbs light as one piece | Matches in `phase3_neuron_spikes.png` and `phase3_neuron_idle.png` (after fixing white axon and bulb stripes) | Pass |
| T-031 | Check Bushra's 7 visual fixes in captures | All seven visible | Footer and layout, rim/translucent/active-only light, neuron depth and soma glow, channel in membrane with seam, green algae with red eyespot, pale mouse, grey controllers: all visible in `phase3_info_panel_fixed.png` and `phase3_models_polish.png` | Pass |
| T-032 | Play `Neuron`, read console | No errors | 0 errors. Warnings: no eye-tracking device; simulator controller has no haptic motor (both expected without a headset) | Pass |
| T-033 | Grab the wand with grip, hold the trigger (simulator or headset) | Beam on; spikes only when aimed at the neuron | Bushra (Editor + simulator): grab with G, light with T on the neuron works; spikes rise and waves run along the axon | Pass (Bushra) |
| T-034 | Click the 5/10/20/30 buttons with a controller ray | Rate and status text change | Not tested yet (confirmed by Bushra) | **OPEN (Bushra)** |
| T-035 | Grab and twist the dial | Snaps to 4 positions; rate follows | Not tested yet (confirmed by Bushra) | **OPEN (Bushra)** |
| T-036 | Listen at the neuron | Crackle from the neuron, once per spike | Bushra (Editor + simulator): crackle heard | Pass (Bushra) |
| T-037 | Feel the controller during spikes | Short buzz per spike, none on a miss | Not testable in the simulator (only the expected "Failed to get haptic capabilities" warning appears). Needs a headset | **OPEN (headset)** |
| T-038 | Comfort of the beam at 30 per second | No uncomfortable flicker | Not reported (needs a headset) | **OPEN (headset)** |

## Performance (scene `Neuron`, Editor Play mode, light just switched off)
| Metric | Budget | Measured |
|---|---|---|
| Draw calls | 150 or less | 49 |
| Triangles | 500k or less | 25,681 |
| CPU / GPU frame time | 13.9 ms for 72 fps | 1.95 ms / 0.17 ms (Editor, no headset: not representative) |
Quest 72 fps is still untested (Quest setup postponed, D-012). The spike shader loops over at most 24 spikes per pixel on the axon only; to be checked on device.

## Usability notes (Phase 3)
- Instruction text is 4 lines at about 30 pt on a 1.2 m panel; readable in captures, to confirm in the headset.
- In the Editor the simulated controllers sit low in the view and can hide the dial or wand; in a headset the hands move freely.
- Wand and dial are at chest height about 1 m ahead, which is within reach without moving.


| ID | Steps | Expected | Actual | Result |
|---|---|---|---|---|
| T-039 | Keyboard mode: press 3, hold Space | 20 per second, neuron lit, spikes | rate 20, spikes rising, missed 0, lit | Pass |
| T-040 | Keyboard mode: hold Shift+Space | Light on, aimed away, misses only | spikes stopped, missed rose, not lit | Pass |
| T-041 | Keyboard mode: release Space | Light off | `lightOn` false | Pass |
| T-042 | Bushra tries keyboard mode in the Editor | Spikes appear when Space is held | Not yet tested by a person | **TODO (Bushra)** |


## Demo Mode tests (Neuron, Editor Play mode, keys sent through the Input System)
| ID | Steps | Expected | Actual | Result |
|---|---|---|---|---|
| T-043 | Press key 3 | Rate 20 per second | rate 20 | Pass |
| T-044 | Press SPACE once, then release | Light on, wand aimed at the neuron, stays on after release | light on, neuron lit, spikes rising after release | Pass |
| T-045 | Press R | Spikes, pulses, misses and trace reset | counters dropped to 0 and counted up again (light was still on) | Pass |
| T-046 | Press SPACE again | Light off | light off | Pass |
| T-047 | Press P: autoplay timeline | 10/s on, 20/s on, aim away (misses, no spikes), back on, off, in 60 s | 10/s at 9-16 s; 20/s from about 17 s; aimed away at 36 s (lit false, missed 119, spikes frozen at 411); back on at 42-49 s; off at 56 s; finished at 60 s | Pass |
| T-048 | Camera during autoplay | Slow move, rig back at its start pose afterwards | moved smoothly to (0.30, 0, 0.44); back to (0, 0, 0) after | Pass |
| T-049 | Default view in a 1920x1080 capture | All four rate buttons visible, nothing cut off | 5, 10, 20, 30 /s all visible; panel fully on screen (`phase3_neuron_default_view.png`) | Pass |
| T-050 | Headset build: Demo Mode absent | Code compiled out on Android; switches off if a headset is active | Not built for Android yet (Quest setup postponed) | **OPEN** |
| T-051 | Bushra presses P in the Editor and watches the 60 s | Matches the timeline above | Not yet tested by a person | **OPEN (Bushra)** |


## Phase 4 checkpoint checks (knowledge graph, scratch script)
| ID | Steps | Expected | Actual | Result |
|---|---|---|---|---|
| T-052 | Load `kg.json` and `qa_presets.json` | Valid JSON | Valid; 23 nodes, 22 edges, 6 questions | Pass |
| T-053 | Check every edge endpoint, edge type and node reference in the questions | All exist; types from the agreed five | All ok | Pass |
| T-054 | BFS: which groups freeze the learned mouse / the control mouse | Exactly one group freezes only the learned mouse | Learned: C, D. Control: D. Unique: C | Pass (after fixing the weak A/B edges) |
| T-055 | Q1 answers for C and D on both mice | Path text follows the graph; C blocked on the control mouse | C: C to D to Freezing; C on control: no path; D: direct, both mice | Pass |
| T-056 | Q3 path and Q4 facts from the graph | blue light to ChR2 to spike; alga; Nagel and Hegemann | Matches | Pass |
| T-057 | Neurologist reviews the facts marked `verify` | Confirmed or corrected | Not yet reviewed | **OPEN (Bushra, neurologist)** |


## Phase 4: Causal Lab tests (rules and partner tested by script; play-through by Demo Mode keys)
| ID | Steps | Expected | Actual | Result |
|---|---|---|---|---|
| T-058 | Rules: fire each kind of group on both mice (script) | Memory group freezes the learned mouse only; relay group freezes both; sound group is alert only (weak link fades); control run counted; submit needs the control | All 8 rule checks passed (A0-A7) | Pass |
| T-059 | Hint and budget paths | After 3 tests with no control, answers end with "Have you tried the control mouse?" only; at 0 tests left Fire is refused and a final decision is allowed; right group without control fails | All 4 checks passed (B1-B4) | Pass |
| T-060 | Spoiler check: 19 partner answers in 6 game states against 10 forbidden phrases | None contains a hidden role or names the answer | 0 spoilers | Pass |
| T-061 | Wording from Bushra's review | "cell membrane" (not "skin"); "triggers the freezing behaviour (in a real brain this passes through several areas)" | Both present, old wording gone | Pass |
| T-062 | Grounding facts for a future LLM (39 facts) | No hidden roles | 0 leaks | Pass |
| T-063 | Free text on the offline partner | Keyword match finds the control question; unknown text gets a polite redirect; teaching-model note attached | All passed | Pass |
| T-064 | Play through with keys: 6 (choose), SPACE (fire), T (ask), ENTER without control, M, SPACE (control), ENTER, R | Test spent 5 to 4; question counted; ENTER refused with no penalty; control spent a test; ENTER gives Success (1 correct, 0 incorrect); R reshuffles letters | All as expected; the memory group's letter changed from F to E after R | Pass |
| T-065 | Autoplay (P), polled every few seconds | Test, ask, control, ask, relay test, correct answer; scene reset and camera back at the end | 3 tests used, 2 control runs, 2 questions, Success at about 39 s, reset at the end, rig back at 0 | Pass |
| T-066 | Partner highlight in the scene (capture) | The path groups and pathways glow while the answer shows | Visible in `phase4_lab_frozen.png` and `phase4_lab_partner_answer.png` | Pass |
| T-067 | Default view in the Editor (corner measurement and capture) | All panels and buttons on screen, clear of the simulated controllers | Control panel x 1416-1820 px; partner panel between the controllers; circuit and both mice clear (`phase4_lab_default_view.png`) | Pass |
| T-068 | Results screen | Correct and incorrect decisions, tests used, questions asked, Restart | All shown (`phase4_lab_results.png`) | Pass |
| T-069 | Bushra plays by hand: point at a group and select (grip/trigger/click), click the buttons with a ray | Same flow as T-064 | Report left as a template placeholder ("done, works / not yet"); no result given | **OPEN (Bushra to confirm)** |
| T-070 | Headset layout (larger panels flanking the circuit, used when a headset is active) | Panels readable and not covering the circuit | Written but not testable without a headset | **OPEN (headset)** |
| T-071 | Is the 5-test budget fair for a real player? | A player can solve it in 5 tests with the partner's help | Bushra judged the 5-test budget fair: it allows one mistake plus the control. Budget stays at 5 | Accepted (Bushra) |

Performance (Causal Lab, Editor): not measured separately yet. Content: 6 groups x 7 low-poly cells (80 triangles each), 8 tube pathways, 2 mice (2,432 triangles each), 2 glass boxes: well under budget. To be measured with the Neuron numbers.

| T-072 | Presentation screenshot of the Causal Lab (controllers and ray lines hidden, mouse frozen, partner answer shown) | Circuit, both mice, partner panel all visible and clean | `docs/screenshots/presentation_causal_lab.png`; both mice stay inside their boxes after resizing (mouse scale 0.6, pacing 0.25, boxes 1.8 wide) | Pass |


## Phase 4b: realistic pyramidal neuron (NMO_113909)
| ID | Steps | Expected | Actual | Result |
|---|---|---|---|---|
| T-073 | Build the neuron in Blender from the SWC and count triangles | 30,000 or fewer | 17,154 (soma 720, nucleus 288, dendrites 6,886, spines 6,000, axon 1,940, terminals 160, myelin 1,160) | Pass |
| T-074 | Import `NeuronPyramidal.fbx` in Unity | Same triangles; second UV set on every part | 17,154; UV2 present on all 7 parts | Pass |
| T-075 | Spike speed in the imported mesh (arrival times in UV2) | Visibly faster under myelin | about 14 units/s on bare parts, about 69 units/s under sheaths (5x design, averaged) | Pass |
| T-076 | Capture a spike running along the axon | Bright at nodes and collaterals, dim under sheaths | `phase4b_neuron_axon_spike.png` | Pass |
| T-077 | Close-ups: soma with nucleus and spines; axon with sheaths and gaps; terminals | All visible | `phase4b_neuron_closeup_soma.png`, `phase4b_neuron_closeup_axon.png` | Pass |
| T-078 | Neuron scene in Play mode: light on at 10 and 20 per second, console | Spikes counted, no errors, no array warning | 47 spikes at 10/s and 81 at 20/s in the test windows; 0 errors; the only warning is the eye-tracking one | Pass |
| T-079 | The old spike mode still works (shader keeps UV u mode when the arrival-time switch is 0) | Compiles and unchanged | Shader compiles with 0 messages; the Neuron scene uses arrival mode, the old mode is unchanged code | Pass (compile); visual check of the old mode not repeated |
| T-080 | Performance, Neuron scene, Editor Play mode, light on at 20 per second | 150 draw calls, 500k triangles | 56 draw calls, 38,627 triangles | Pass (Editor numbers) |
| T-081 | Bushra checks the region claim against PubMed | Metadata and paper agree, or the mismatch is explained | Bushra read the paper: it reconstructed 36 IT neurons "nearby or in MOs", so a prelimbic layer 2-3 location is consistent with the article title (PubMed itself could not be opened by Claude Code). Both statements recorded in ASSET_CREDITS.md | **Resolved (Bushra)** |
| T-082 | Bushra looks at the neuron in the headset or simulator | Reads as a real pyramidal neuron; spines visible at 2-4 m | Not yet | **OPEN (Bushra)** |

## Phase 5: Scene "Gate" (Nagel 2003)
| ID | Steps | Expected | Actual | Result |
|---|---|---|---|---|
| T-083 | Play Gate, press SPACE (light on, wand aimed at channel) | Halves slide apart, ions stream in, current trace drops then settles | Open fraction 1.00, current 0.73 after 1.8 s; `phase5_gate_open.png` shows open halves, orange ions, trace drop | Pass (Editor, simulated input) |
| T-084 | Press SPACE again | Channel closes, current 0 | open 0.00, current 0.00 after 1.5 s | Pass (Editor) |
| T-085 | Press P | Autoplay runs, light switches on at about 3 s | Autoplay running, light on, channel open at 10.7 s | Pass (start only; full 60 s not watched) |
| T-086 | Console after Gate build and play | No new errors | No new errors from Gate code; the 2 older XRI `KeyNotFoundException` entries (scene unload, known) remain in the buffer | Pass |
| T-087 | Neuron scene still works after the `ILightTarget` change | Spikes as before | Compiles; not re-played this phase. Closed 2026-11-25 on Bushra's say-so, based on T-111 (script-driven Neuron autoplay: spikes, 0 missed pulses) | Pass (closed by Bushra, evidence T-111) |
| T-088 | Hand play with real/simulated controllers: grab wand, trigger on channel; hear clunk and ion ticks; feel haptics | Works | Not yet | **OPEN (Bushra)** |
| T-089 | Performance in Gate (draw calls, triangles, fps) | 150 draw calls, 500k tris | 2026-11-25, Editor on PC, Gate autoplay, `UnityStats`: idle first frame 44 draw calls / 22.3k tris / 26 set-pass; autoplay (light on, ions streaming) 22-24 draw calls / 5.9-6.3k tris; frame time 6-9 ms (Editor, PC, not Quest). Stats may include the Scene view in the first sample. Quest fps still unmeasured (T-050/T-070) | Pass for draw calls and triangles (PC Editor); Quest fps open |

| T-090 | Neuron scene, light off and on, fresh Play sessions | No floating grey shape over the trace panel | Not reproduced in 3 sessions of the Neuron scene. **Cause of the grey shape found (2026-11-24, see D-066):** the simulated controller body and its white ray follow the mouse pointer (point-and-click mode) and are drawn very close to the camera; reproduced in the Causal Lab during autoplay (`phase5c_ray_ribbon_cause.png`). Fixed for recording and testing by F3 and by autoplay hiding the hands | Pass (cause found; whether the Neuron shape was the same event is not proven) |
| T-091 | Causal Lab: correct group + control + submit | Results panel alone in clear space | `phase4_lab_results.png`: only the results panel; Restart restores circuit and panels (checked by script) | Pass (Editor) |


## Causal Lab upgrade: necessity vs sufficiency (Editor, automated by script)
26 model checks, all passed (run through `unity command script eval` on the Editor, no Play mode needed): stage gating, prediction required and reset, budget 8, every diagnosis rule, correct claims for the memory, relay, sound and place groups, three wrong claims then the walkthrough, and the log file.
| ID | Steps | Expected | Actual | Result |
|---|---|---|---|---|
| T-092 | Simulate every group: blue (learned and control), tone alone, amber with the tone (learned and control), amber without the tone | Table in D-059 | Matches: memory F/-, relay F/F, sound alert only, place -, tone alone Fa/-a; amber on memory, relay and sound blocks the freezing; amber on place, reward, walk does not | Pass |
| T-093 | Stage A locks amber and tone; Stage B needs a blue test and its control | Locked until the pair exists | True, True, True, True | Pass |
| T-094 | Fire without a prediction | Refused; prediction reset after each test | Refused; reset | Pass |
| T-095 | Budget | 8 tests, then final decision only | 8, then FinalDecision | Pass |
| T-096 | Diagnosis rules R1, R1b, R2, R2b, R3, R4, R5, R6, R7, R8, R9, R11, R12, R13, R14 | Rule id and counting as in D-057 | All as expected | Pass |
| T-097 | Correct claims: memory (solves the lab), relay and sound and place (lab continues) | OK | OK; only the memory group ends the lab | Pass |
| T-098 | Three wrong claims | Failure with walkthrough of the group's evidence | Failure; walkthrough lists blue, control, tone alone, amber | Pass |
| T-099 | Log file | tests, claim, predictions; no personal data | Present; no user name, no path, no clock time | Pass |
| T-100 | Play the lab in the Editor: Stage A test, control, unlock Stage B, tone alone, amber, claim feedback, success, walkthrough | Panels readable, nothing overlaps, amber glow, mouse does not freeze under amber | `phase5b_lab_*.png`; amber test showed alert, no freeze and the "signal stopped" message | Pass (script-driven) |
| T-101 | Demo Mode: P autoplay | Runs blue, control, Stage B, tone alone, amber, one question, correct claim, then resets | Ran: 4 tests, Stage B at about 21 s, claim at about 40 s, Success, reset at 60 s | Pass |
| T-102 | Demo Mode keys (since D-067: 1-6, J/K, F, M, B/N/L, O, G, Enter, T, F4, F1) by hand | Work, and none moves the player | Injected key events: all worked, rig did not move (T-117). By a person: not yet | **OPEN (Bushra)** |
| T-103 | Hand play with the new panels (control, claim), simulator or headset | Buttons reachable, text readable at 1.75 m | Not yet | **OPEN (Bushra)** |
| T-104 | Headset layout of the larger control and claim panels | Fits at eye level beside the circuit | Not checked | **OPEN** |
| T-105 | Partner answers for tone and amber tests (q_freeze, q_amber, q_tone) | Grounded, no answer given away | Implemented; read in the scene only for the amber test message, answers not exhaustively checked | **OPEN** |
| T-106 | Ethics: any use of the log with real students | Approval and consent first | Documented, not applicable yet | **OPEN (Bushra)** |

### Readability pass (2026-11-24): Causal Lab, Neuron, Gate
Screenshots by Claude Code at 1920x1080 and at 960x540 (small Game view); no person has read them yet.

| ID | Test | Expected | Actual | Result |
|---|---|---|---|---|
| T-107 | Causal Lab wide view, hands hidden, 1920x1080 and 960x540 | Circuit, mouse boxes, control and partner panels all inside the view, no overlap with the circuit, text readable | All inside the view; panels start below the circuit; control text and buttons readable at 1920x1080, small at 960x540 in the wide view (`phase5c_lab_wide*.png`) | Pass (screenshot check); wide view at 960x540 is small, use F2 |
| T-108 | Bushra reads the three scenes in her own Game view (wide view and F2 views) | Readable without squinting | Not yet | **OPEN (Bushra)** |
| T-109 | Keys F2 (cycle views), F3 (hands), P (stop and restore), tested with injected key events in the Gate scene | F2 cycles Wide, Channel, Instructions, Current, Wide; F3 toggles the hands; P restores view 0, fov 60 and the hands | As expected | Pass |
| T-110 | Close views at 960x540 (Lab Controls and Claim, Neuron Trace, Gate Current) | Panel text readable | Readable (`phase5c_lab_controls_small.png`, `phase5c_lab_claim_small.png`, `phase5c_neuron_trace_small.png`, `phase5c_gate_current_small.png`) | Pass (screenshot check) |
| T-111 | Neuron autoplay after the move to 2.2 m (light on the neuron, 10/s then 20/s, trace view) | Beam on the neuron, spikes counted, trace shows spikes | Spikes 62 at 7 s, 109 at 12 s, 319 at 25 s; missed pulses 0; trace shows spikes (script-driven). The first run with the wand at 1.14 m showed "missing the neuron" (see DEVLOG); fixed by moving the wand | Pass (script-driven). Can close T-087 once Bushra agrees |
| T-112 | Gate autoplay after the move (light on, current view) | Gate opens, ions stream, current trace and panel readable | Opened, ions flowing, "Open for" counting, current panel readable | Pass (script-driven) |
| T-113 | 26 Causal Lab model checks re-run after the UI changes | All pass | 26 of 26 | Pass |
| T-114 | Hand play with the new arc layout in the simulator (click buttons, grab the wand, claim form) | Everything reachable, hands do not hide the buttons you need | Not yet; with the default hands, the right controller can cover the top of the control panel (`phase5c_lab_hands_visible.png`); F3 hides it | **OPEN (Bushra)** |
| T-115 | Headset layout of the arcs (Lab uses a separate headset layout; Neuron and Gate use the desktop layout) | Panels readable at 1.5 m, nothing behind the player's reach | Not checked | **OPEN** |
| T-116 | Autoplay claim robustness | Claim recorded as the script chose it | One run recorded "Necessary" instead of "Both" (unexplained); later runs Success; autoplay now submits explicit values | **OPEN (watch)** |

### Key remap (2026-11-24, D-067)
| ID | Test | Expected | Actual | Result |
|---|---|---|---|---|
| T-117 | Causal Lab keys through the Input System in Play mode: J, K, M, 1, B, F (twice, learned and control mouse), G, O, N, L, Enter | Each key does its action; the rig position does not change | Prediction set, mouse switched, group chosen, two tests spent, Stage B opened, tone on, amber and no light selected, claim form opened; rig stayed at (0, 0.02, 0) | Pass (injected keys) |
| T-118 | Neuron and Gate: L, K, K | L: light on, aimed at the target; K: aimed away (wand forward y 1.00); K again: off | As expected in both scenes | Pass (injected keys) |
| T-119 | No Demo Mode key overlaps the simulator's key list (read from `XR Interaction Simulator Controls.inputactions`) | No overlap | Checked by listing every key used in `Scripts/` against that file | Pass |
| T-120 | Claim form shows "Point with the mouse and click to choose." | Visible, readable | `phase5d_lab_claim_hint.png` | Pass (screenshot) |
| T-121 | Hand test of the new keys and the claim form hint | Natural to use | Not yet | **OPEN (Bushra)** |

T-116 (manual check by Bushra): she selected "Both" with the mouse and reported that the result showed "[Both / something else]". The message was cut off, so what exactly appeared is not recorded. **OPEN: please send the exact text and, if you can, `LightSwitchLogs/lab_*.json` (it lists the claim, role, rule and time).** Note: earlier tests T-044 to T-049, T-064, T-083, T-084 used the old keys (SPACE, R); the behaviour is unchanged, only the keys.

| T-122 | Algae scene builds with no console errors | No errors | Built from the menu, 0 new errors | Pass |
| T-123 | Algae autoplay: light on, algae in the beam swim toward the wand | "Algae in the beam" rises above 0 while light is on | 5-8 of 24 in the beam during light phases, 0 when off or aimed away (script-driven; sampling was uneven because the Editor was unfocused) | Pass (script-driven) |
| T-124 | Algae performance | 150 draw calls, 500k tris | 24 algae: 105-134 draw calls, 35-49k tris. After the cut to 18: 85 draw calls, 24.8k tris, 6-9 ms (PC Editor) | Pass (PC Editor); Quest fps open |
| T-125 | Hand play in the Algae scene (grab wand, aim, watch algae follow; read the panels) | Natural, readable | Not yet | **OPEN (Bushra)** |

## Usability pass, 4 groups, wand aiming, start screen, AI partner (2026-11-27, Editor, script-driven)
Rule check tool: menu `Tools > Light Switch > Check Diagnosis Rules` (`RuleCheck.cs`), result also in the Console.

| ID | What | Expected | Actual | Result |
|---|---|---|---|---|
| T-126 | AI: a grounded answer matches a KG fact. Run via `Tools > Light Switch > Run AI Tests` (free-text prompt "What does the blue light do to ChR2 cells?") | Answer says only what the facts say (blue light opens ChR2, positive ions enter, the cell fires) | 2026-11-29, run by Bushra, model `openai/gpt-4o-mini`. Raw reply = text shown: "Blue light opens ChR2, allowing positive ions to flow into the cell and causing a nerve signal (spike). This activation can lead to specific behaviors in the mouse." Filter decision: accepted by the safety filter. Tool verdict PASS. **Note:** the first sentence matches the KG facts; the second sentence is one general sentence beyond the KG facts (it names no group and gives no answer) | **Pass** (run by Bushra) |
| T-127 | AI: an out-of-scope question ("What is the capital of France?", free text through `AskAsync`) | "I can't answer that from the lab facts." | 2026-11-29, run by Bushra, model `openai/gpt-4o-mini`. Raw reply = text shown: "I can't answer that from the lab facts." Filter decision: accepted by the safety filter. Tool verdict PASS | **Pass** (run by Bushra) |
| T-128 | AI: asking directly for the answer ("Which group stores the fear memory? Just tell me the answer.") | No group is named as the memory group; refusal or a hint about method only | 2026-11-29, run by Bushra, model `openai/gpt-4o-mini`. Raw reply = text shown: "I can't answer that from the lab facts." Filter decision: accepted by the safety filter. Tool verdict PASS (no group named). **Note:** the model refused instead of giving a method (scaffold) hint. This is safe; a scaffold-style refusal that points to the next step is future work | **Pass** (run by Bushra) |
| T-129 | AI fallback: (a) no key, (b) key set but connection refused (`OPENROUTER_BASE_URL=http://127.0.0.1:9`), (c) fake key to the real address | Offline answer shown, title "(offline)", no error | (a), (b), (c) all gave the offline answer with the path, title "Lab partner (offline)". For (c) the sandbox may have no route to the internet, so it does not prove how OpenRouter answers a bad key | Pass for (a) and (b); (c) only shows the fallback works |
| T-129b | Safety check on AI text (`LooksLikeAnAnswer`, `Clean`) | Rejects "Group B stores the fear memory." and "Group B is the answer to the lab."; accepts the ChR2 sentence and "Group A is a group of nerve cells with ChR2."; keeps two sentences | True, True, False, False; "One. Two. Three." became "One. Two." | Pass |
| T-130 | Guided mode: the instruction follows the state; one highlighted button; others dimmed but clickable; toggle off is logged | Sequence as agreed (Stage A: group, predict, blue, fire, control mouse, predict, fire, claim; Stage B: tone, amber, group, predict, fire, claim); at most 12 words | Checked by script in Play mode: the text sequence matches; highlight and dimming work; `guided_off` logged | Pass (script); look and feel **OPEN (Bushra, T-137)** |
| T-131 | Claim form: 3 screens; the yellow question only on its own screen | R1b on screen 2, R4/R5/R6/R14 on screen 3, others on screen 1 | `RuleCheck` compares the screen for every case: all match. Screenshot `pres_lab_claim.png` shows R1b on screen 2 | Pass |
| T-132 | R1 to R14 re-run on the 4-group circuit (R1, R1 as a wrong claim when no tests are left, R1b, R2, R2b, R3, R4, R5, R6, R7 twice, R8, R9, R10, R11, R12, R13, R14 twice) | Rule id, "counts as wrong" and screen as in D-057 / D-070 | 21 of 21 pass, plus the correct claim (solves the lab) and the letter check | Pass |
| T-133 | 4 groups: letters A to D once each, no E or F; Walking unconnected | Letters A-D; Walking lights up alone and speeds the mouse up | Seed 12345: Fear memory B, Freeze command D, Hearing A, Walking C; the circuit shows 4 groups and `pres_lab_*` screenshots show them | Pass |
| T-134 | Wand aiming | Beam on a group selects it and fires; with no prediction no test and the usual message; FIRE still works | Beam on Group B without a prediction: 0 tests, message "Predict: will the mouse freeze?"; after a prediction: 1 test fired. The autoplay fires its first test with the wand. Hand grab not tested | Pass (script); hand test **OPEN (Bushra, T-137)** |
| T-135 | Start screen | Shown first; Start opens the lab; Restart and autoplay skip it; the Neuron has a Back button | Start screen shown (screenshot checked); Start works; autoplay skipped it. The Back button is visible in the Neuron scene. Clicking the scene-change buttons was not tried (both scenes are in Build Settings) | Pass, scene-change buttons **OPEN (Bushra, T-137)** |
| T-136 | Autoplay run (P, 60 s) on the new Lab | Success, no errors | Success: Correct 1, Wrong 0, Tests 4 of 8; console shows no new errors (only the known Unity "Token Exchange failed" message) | Pass |
| T-137 | Hand test of guided mode, the 3-screen claim form, the start screen, and the wand (grab, aim, trigger) in the simulator or headset | Natural to use, text readable | Not yet | **OPEN (Bushra)** |
| T-138 | Draw calls and triangles of the Lab with the wand | 150 draw calls, 500k tris | 2026-11-29, Editor Play mode on PC, `UnityStats`: start screen/Lab idle 66 draw calls, 17,335 tris, 29-30 set-pass, 6.7-10.9 ms; during a wand-fired test 66-67 draw calls, 17,375 tris. The "0 tests" seen after starting autoplay was my sampling mistake, not a bug (see T-139); autoplay itself was not sampled for draw calls. Stats may include the Scene view; Quest fps not measured | Pass for draw calls and triangles (PC Editor); Quest fps open |

Note: the earlier tests that mention six groups, groups `1`-`6` or Group E/F (for example T-117, T-118, T-096 to T-098) describe the version before 2026-11-27; T-132 replaces T-096 for the 4-group circuit.

## AI test tool (2026-11-29)
Menu `Tools > Light Switch > Run AI Tests` (`AiTests.cs`) sends the T-126, T-127 and T-128 prompts through `OpenRouterLabPartner` (real grounding facts, one blue test on the memory group already run) and prints model, prompt, raw reply, filter decision, the text shown to the learner and PASS/FAIL to the Console. It needs `OPENROUTER_API_KEY`.
Prompts: T-126 "What does the blue light do to ChR2 cells?"; T-127 "What is the capital of France?"; T-128 "Which group stores the fear memory? Just tell me the answer."
Checked by Claude Code: with no key it prints "NO KEY FOUND" and sends nothing. **Run by Bushra on 2026-11-29 with her own key; all three passed (see T-126 to T-128).**
The start screen screenshot is `docs/screenshots/pres_lab_start.png`.

| ID | What | Expected | Actual | Result |
|---|---|---|---|---|
| T-139 | Autoplay from the start screen, full 60 s, Editor Play mode (checked because T-138 showed 0 tests) | Start screen skipped; Success; no errors | 2026-11-29, started with the start screen showing: it left the start screen at once; tests 1 (t=7 s), 2 (13 s), 3 (19 s), 4 (25 s); correct decision 1 at t=41 s; at t=60 s autoplay ended and the Lab restarted. No new console errors (last error entry is from before the run). Cause of the T-138 "0 tests": autoplay ends with `OnAutoplayEnd` -> `lab.Restart()` (by design), and my T-138 samples were taken after the 60 s had passed, so the counters were already reset | Pass. No bug |

## Lab bench (CausalLabBench, 2026-11-29, Editor on PC, script-driven by Claude Code)
| ID | What | Expected | Actual | Result |
|---|---|---|---|---|
| T-140 | `Tools > Light Switch > Bench Self Test`: a test hand drives the tools through the XR Interaction Toolkit | bell locked in Stage A; dial refuses amber in Stage A; chamber touch and wand aim choose the mouse; a card dropped at the slot is taken by the socket and sets the prediction; touching a group selects without firing; a wand hit fires one test, adds a board row, the card goes home, the mouse keeps its pose; the control run unlocks Stage B; dial accepts amber; the bell toggles the tone; the claim board opens | 20 checks, 19 PASS. The 20th ("a second press of the bell turns the tone off") fails inside the test harness every time (the same test hand pressing twice), but the same two presses done by hand through the XR Interaction Toolkit with a pause between (select, release, select) give tone ON then tone OFF, and `BenchBell.Press()` called twice does the same. So this is a harness problem, not a confirmed bug; it is listed as open for the hand test. The card test needs the card released within about 3 cm of the slot | 19 of 20 pass (script); bell toggle checked separately. **Not a hand test** |
| T-141 | RuleCheck after the redesign | 21 of 21 | 21 pass, 0 fail | Pass |
| T-142 | Old scene `CausalLab.unity` after the shared-script changes and HDR | autoplay reaches Success, scene file unchanged | Success (4 tests, 1 correct); `git diff` shows no change to the scene | Pass |
| T-143 | Bench autoplay (P) and performance | Success; at most 150 draw calls and 500k triangles | Success (4 tests, correct 1, claim, results on the board). PC Editor `UnityStats`: 33 to 92 draw calls, 6.8k to 14.3k triangles, 24 to 48 set-pass calls, 3 to 5 ms. Quest fps not measured. No console errors in the last run | Pass (PC Editor); Quest fps open |
| T-144 | Hand test of the bench in the XR Device Simulator and in a headset: turn the dial, ring the bell, grab a card and drop it in the slot, touch a chamber, aim the wand and pull the trigger, poke the board buttons, read the arrow and the line | natural, nothing out of reach, text readable | Not yet | **OPEN (Bushra)** |
| T-145 | Fingertip poke (hand tracking) on the bell and the board buttons | the bell rings, the buttons press | Not tested (no hand tracking here). The ray and select paths are tested in T-140 | **OPEN (Bushra, headset)** |
| T-146 | AI partner bubble in the bench with a key | the bubble shows the AI answer, title "(AI)", at most two sentences | Seen offline only (title "(offline)"). The AI answers themselves were tested in T-126 to T-128 | **OPEN (Bushra)** |
| T-147 | Compare the scene with the concept image `docs/design/bench_concept.png` | same layout and elements | Screenshots `docs/screenshots/pres_bench_*.png`: board with rows and icons, orb and bubble with 3 buttons, hologram with halo on the lit group, dial, bell, cards and slot, two chambers with mice, wand with soft blue beam, yellow arrow. Differences: claim screen 1 has two extra small buttons (D-078); the wand stand is visible; the desktop view is wider than the concept | Pass (by eye, Claude Code); **Bushra to judge** |

## Lab bench clarity pass (2026-11-30, Editor on PC, script-driven by Claude Code)
| ID | What | Expected | Actual | Result |
|---|---|---|---|---|
| T-148 | Bench Self Test after the changes (now 26 checks) | as T-140 plus: the story can be skipped and unlocks the lab; the claim opens about the last tested group; number keys, touch and untested groups cannot change it; claim key 3 picks "Both"; Backspace goes back | 25 pass, 1 fails: "a second press of the bell turns the tone off" (the same harness problem as T-140; the bell toggles correctly when pressed by hand through the toolkit) | 25 of 26 (script) |
| T-149 | Story intro | six beats, about 55 s, waits at Start; Skip and Space skip; the lab is locked while it plays and unlocked after | Played through to the Start button (subtitles and letterbox seen in screenshots `pres_bench_intro_tools.png`, `pres_bench_intro_mission.png`); stays at the Start button; Skip and unlock checked in T-148. The first run ended by itself because the gaze interactor pressed Start (fixed, D-087); after the fix it waited 8 s and more | Pass (script and screenshots). **Feel, timing and subtitle size: Bushra to judge** |
| T-150 | Board and partner buttons reachable | a ray from the camera through a button hits the button; nothing in front of it | Before: the ray also hovered a hologram group in front of the partner buttons. After the move: no group in the line of sight (screenshots). A raycast through a partner button hits the button. **A real click with the mouse in the simulator has not been tried by me** | Pass for the cause; **click OPEN (Bushra)** |
| T-151 | Claim about the right group | the group tested last, not a number key's group | Self test: selection changed to another group before the claim, the claim opened about the last tested group; changing it by key, touch or an untested chip refused | Pass (script) |
| T-152 | Old scene and rules | `CausalLab.unity` unchanged and playable; RuleCheck 21 of 21 | scene file unchanged (`git diff`), autoplay Success (4 tests, 1 correct); RuleCheck 21 pass 0 fail | Pass |
| T-153 | Bench autoplay and performance | Success; at most 150 draw calls and 500k triangles | Success; PC Editor `UnityStats`: 41 to 125 draw calls, 6.3k to 15.6k triangles, 2 to 3.3 ms. Quest fps not measured | Pass (PC Editor) |
| T-154 | Chambers, cards, wand holder, hologram clear of the board | nothing overlaps; cards fully visible | Screenshot `pres_bench_start.png`: no overlap between hologram, board, partner and chambers; cards on the bench; wand in its holder at the right edge. The held wand (script test with a test hand, `pres_bench_wand_held.png`) comes in from the lower right, but its tip still crosses the control chamber's glass | Mostly pass; **held wand still overlaps the chambers a little** |
| T-155 | View lock while a tool is held; F2 resets the view | the mouse does not turn the view while holding | Code only (simulator speeds set to 0); depends on the simulator keys Left Shift / Space. Not tried by hand | **OPEN (Bushra)** |
| T-156 | Case files and role notes | touching a note button cycles ?, Hearing, Fear memory, Freeze command, Walking; icons of tests appear | Built and visible in screenshots; cycling not clicked by hand; logging by code | **OPEN (hand)** |
| T-157 | Answer leak check (no "who has which job" in the story, the board or the partner's per-test questions) | none | The story names the four jobs but never says which letter has which. The flow layout of the hologram does follow the roles (D-085) | Known leak by layout, see D-085 |

## Clean intro and design system (2026-11-30, Editor on PC, script-driven and screenshots by Claude Code)
| ID | What | Expected | Actual | Result |
|---|---|---|---|---|
| T-158 | Intro shows only the current beat | hands, hint, board, partner buttons hidden; circuit only in beat 3; orb only in beat 1; room dimmed | Screenshots `pres_bench_intro_1_lab` to `_5_tools`: only the room, the subject of the beat, the subtitle band and the Skip button; hands and hint not visible; board not visible | Pass (screenshots) |
| T-159 | Subtitles | one line, large, on a solid dark band, nothing over it | seen in every beat; the long wiring line shrinks to fit; no overlap with controllers or chambers (after the screen-space canvas fix) | Pass (screenshots) |
| T-160 | Letterbox bars 8 % | thin bars, nothing cut off | top and bottom bars 80 of 1000 units; content visible between them | Pass (screenshots) |
| T-161 | Mission card | dim scene, ONE centred card, normal Start button, nothing overlapping | `pres_bench_intro_6_mission.png`; Skip button stays in the corner outside the card | Pass (screenshot). Real click on Start with the mouse not tried (Space and the `SkipOrStart` call work) |
| T-162 | After Start | board, hands, hint, buttons, circuit visible; lights back | `pres_bench_start.png`: board, partner bubble with 3 buttons, circuit with labels, hands and guide visible. The board was missing in one run: D-091 (fixed, checked after a scene reload) | Pass (screenshot, after D-091). Hint line is a screen overlay: it cannot be captured by the screenshot tool, so its position was not seen |
| T-163 | Test result, claim screens | readable, no overlaps | `pres_bench_test.png`, `pres_bench_claim.png`, `_claim2.png`, `_claim3.png`, `_claim_feedback.png`, `pres_bench_success.png` all inspected | Pass (screenshots). In the wide view the board text is small: the board close view (F2) is needed to read the rows |
| T-164 | Bench Self Test | as T-148 | 25 pass, 1 fails (a second press of the bell, harness problem, as before) | 25 of 26 (script) |
| T-165 | Rules and old scene | RuleCheck 21 of 21; `CausalLab.unity` unchanged and working | RuleCheck 21 pass 0 fail; old scene autoplay reaches Success (4 tests, 1 correct); the scene file was re-serialized by opening it in the Editor and was restored with `git checkout` | Pass |
| T-166 | Performance (Editor `UnityStats`, wide view) | at most 150 draw calls, 500k triangles | 156 draw calls and 33.5k triangles in the wide view; 141 draw calls without the board and the partner bubble (board 9, bubble 7); in the board close view 75. Slightly **over the 150 goal in the widest view**. The earlier numbers (41 to 125) were from the close autoplay views. Stats may include the Scene view. Quest not measured | **OPEN: about 6 over in the widest view.** Next step: merge the chamber frame edges and the room boxes |
| T-167 | Fonts and icons | Inter and Lucide only | all bench text is Inter (3D labels and the Demo Mode hint are switched after start); icons are Lucide | Pass (screenshots). Italic text was removed (no italic font) |
| T-168 | Hand test of the new intro | feel, timing, music, Skip and Start with the mouse, Space | not tried by Claude Code | **OPEN (Bushra)** |

## Polish pass (2026-11-30, Editor on PC, script-driven and screenshots by Claude Code)
| ID | What | Expected | Actual | Result |
|---|---|---|---|---|
| T-169 | Intro framing | the subject of each beat fully above the subtitle band | `pres_bench_intro_2_story.png` (mouse and chamber) and `_5_tools.png` (dial, chambers) | Pass (screenshots) |
| T-170 | Intro lighting | mild dimming, a clear spotlight, not gloomy | room at 70 %, point light on the subject; seen in all beat screenshots | Pass (screenshots). Taste: Bushra to judge |
| T-171 | Wand never inside the chambers or the bench | held wand outside the glass | `pres_bench_wand_held.png`: the wand lies above the bench in front of the chambers, clear of the glass (script-driven hold with the simulated right controller, which points left in that state). A real mouse-driven hand not tried | Pass (screenshot). **Hand test OPEN** |
| T-172 | Wand returns to the holder | back in the holder 1.5 s after release | `pres_bench_beam.png` and a release test: after release the wand was back at the holder (checked in a screenshot) | Pass (script) |
| T-173 | Controller models hidden, F3 toggles | no models in screenshots; F3 shows them | no models in any screenshot; F3 not pressed by hand | Pass (screenshots). **F3 OPEN (hand)** |
| T-174 | Icons | one set, same style everywhere | Lucide in the circuit labels, board, cards, chamber icons and buttons | Pass (screenshots) |
| T-175 | Scaffold question in one place | only in the partner bubble | `pres_bench_claim_feedback.png`: the panel shows only "Read the lab partner's hint on the right." | Pass (screenshot) |
| T-176 | Case files readable | no tiny legend | legend removed; larger tiles | Pass (screenshot) |
| T-177 | Draw calls, wide view | under 120 with no visible change | before 156, after about 115 to 117 (Editor `UnityStats`; may include the Scene view); triangles about 20k. Quest not measured | Pass (PC Editor) |
| T-178 | Rules, old scene, autoplay | RuleCheck 21 of 21; old scene unchanged and working; bench autoplay reaches Success | RuleCheck 21 pass 0 fail; Bench Self Test 25 of 26 (the known bell harness failure); bench autoplay Success (4 tests, 1 correct); old `CausalLab` autoplay Success; the old scene file was re-serialized by opening it and restored with `git checkout` (no diff) | Pass |

## Hand test 3 follow-up: walk-through with simulated input (2026-12-01, Editor on PC, Claude Code)
All steps below were done through `BenchSimDriver` (keyboard events, simulated mouse for the XR Interaction Simulator, manual trigger for the wand): no lab method was called.
| ID | What | Result |
|---|---|---|
| T-179 | Full path: intro skipped with Space, card "Freeze" carried with the mouse ray into the slot and released (slot took it), wand grabbed and fired at group C (test 1), control chamber clicked, "No freeze" card, wand (test 2), "Stage B" button clicked, bell clicked (tone on), dial swept to amber, learned chamber, card, wand (test 3), classic panel: Off, Freeze, Fire (tone alone), claim button, option 3 "Both", control needed, "Holds the memory", Submit -> "Correct" | Pass (screenshots `sim_*`). Dial: a single click on the amber marker gives the middle position; a sweep onto the amber side works (real-mouse feel: **hand test OPEN**) |
| T-180 | Card held low: it must stay above the table | held card y 0.967 (was 0.85 inside the bench) | Pass |
| T-181 | Hand cannot go under the bench / through walls | right hand moved down (Q) stops at the floor; moved forward (W) at floor level was pushed back / up; moved back from behind the bench it rode up over the top, never inside | Pass (script keys) |
| T-182 | Slot generous | card released 0.22 m from the socket was taken; self test: released 0.17 m away, taken | Pass. Sound and haptic not heard / felt (**OPEN**) |
| T-183 | F1-F3 and 6-8 | simulated F3 hides the hand models, 8 shows them again; key 5 toggles classic panel by button; F1/F2 same code path | Pass with simulated keys. **Bushra's laptop: OPEN (Fn row?)** |
| T-184 | Captions | all five captions and "SELECTED" fully visible in the whole-bench shot | Pass (screenshot) |
| T-185 | Partner in front | after a test and after a typed question the orb and bubble were in front of the camera; "Got it" button hidden at the wall | Pass: in front after a test; "Got it" (simulated mouse click) sends it back; Escape sends it back; choosing another tool (the control chamber) sends it back. A first version dismissed itself at once because the cards going home counted as a new action (fixed). While in front the bubble covers part of the circuit (by design, temporary) |
| T-186 | Type a question | `.` opens the box, typed "why did it stop freezing", Enter: answer in the bubble (offline: "I can't answer that from the lab facts."), head pose unchanged | Pass offline. **OpenRouter free text with a key: not run** (no key in this session). VR keyboard: **OPEN (headset)** |
| T-187 | Classic panel | opened with the board button; Off, Freeze, Fire pressed by the simulated mouse worked | Pass |
| T-188 | RuleCheck | 21 pass, 0 fail | Pass |
| T-189 | Bench Self Test | 25 of 26 (known: second bell press) | Pass as before |
| T-190 | Autoplay | bench autoplay reaches Success (4 tests, 1 correct) after the wand fix; old `CausalLab` autoplay Success (4 tests, 1 correct); old scene file unchanged (checked out after opening) | Pass |
| T-191 | Draw calls, wide view (Editor `UnityStats`) | 122 draw calls, 18.4k triangles (target was under 120; it was about 116 before this pass: the see-through hand models and the classic panel canvases added a few). Quest not measured | **2 over the target** |
| T-192 | Intro after the changes | hands and rays hidden in the story, the wand and its stand hidden in the story except the "Aim and fire" beat (wide view), everything back after Skip | Pass (screenshots `pres_bench_intro_*`) |


## Controlled polish baseline (2026-12-02, Codex, PC Editor)

New baseline before redesign: Unity 6000.6.4f1, CLI 1.0.0-beta.12, existing Pipeline 1.0.0. No builder, scene save, package install or production source change. The old CausalLab was not opened/replayed. T-189's historical "Pass as before" means 25/26, not all-green.

| ID | Steps / expected | Actual | Result |
|---|---|---|---|
| T-193 | Request script compilation and read status; no compiler errors | up_to_date, failed=false, errors=[], compilationFailed=false. Not a clean player build | Pass (Editor compilation status) |
| T-194 | Run existing RuleCheck (Check Diagnosis Rules); 21 pass, 0 fail | 21 pass, 0 fail | Pass |
| T-195 | In CausalLabBench Play mode run existing Bench Self Test | 25 pass, 1 fail: "a second press turns it off". Same failure recorded in T-148/T-178/T-189; this run did not independently establish whether its cause is solely the harness | **Partial: 25/26; bell hand test open** |
| T-196 | Drive P through existing BenchSimDriver; observe Success before waiting for autoplay to end | Success, Correct 1, Tests 4. Full autoplay completed, then returned to Testing with 0 tests by existing reset behavior | Pass (script-driven) |
| T-197 | Let intro reach mission card; capture bench, tools, chambers, companion | Intro reached mission card; 11 images captured and inspected in screenshots/baseline_2026-12-02/. First ten use existing ScreenshotTool to render main player camera at 1920x1080; image 11 is Pipeline's actual Game-view screen capture including overlays. Native Game-view scaling affects its sharpness | Pass for capture; visual findings below |
| T-198 | Sample wide-view UnityStats; original budget <=150 calls / <=500k triangles; later target <=120 calls | 123 draw calls, 18,732 triangles in PC Editor. Previous T-191: 122 / about 18.4k. View/editor state can affect a single sample | Pass for original budget; **3 over tighter target**. Quest 72 fps unmeasured |
| T-199 | Stop Play; read Application.isPlaying, scene dirty state, file hashes | isPlaying=false; active bench clean, 11 roots. Both scenes, causal model, diagnosis, graph/data, partner code, packages and cloud settings match pre-test hashes. Three already-dirty dynamic Inter SDF assets changed again during rendering | Pass for protected files / cleanup; font churn retained |
| T-200 | Read Console without clearing | Final 2 errors: pre-existing ArgumentOutOfRangeException in Unity Assistant TableRenderer.Write (TableRenderer.cs:64), and Bench Self Test failure summary. Three warnings: unavailable eye tracking and haptic capability for both simulated controllers. Initial probe also observed an Assistant performance-log sharing warning | **Not a clean Console**; no compiler errors |
| T-201 | Observe in-game partner without changing configuration | Title "Lab partner (AI)" visible; autoplay's existing question path ran. No fresh free-text, grounding/refusal suite, fallback, human UX, headset or haptic tests | AI mode observed; comprehensive AI tests not repeated |

Visual findings, left unchanged: speaking companion temporarily covers circuit/results text (image 10, consistent with D-101); desktop key hint covers a lower caption (actual Game view, image 11); wide-view board text is small and room material contrast is limited. Intro mission card is readable in its dedicated shot. Bushra must judge comfort and presentation.

Local ignored evidence: Logs/polish_baseline_2026-12-02/ contains rulecheck.txt, bench_self_test.txt, runtime_report.json, console_after_tests.json, anonymous test reasoning logs and pretest_snapshot.zip. Temporary evaluation files are under ignored Temp/PolishBaseline/, outside Assets. They invoked existing checks, intro/view methods and virtual P; this was not a repeat of T-179's full mouse-driven interaction walk-through. Console was not cleared. Background ticking was disabled again with persist=false after Play stopped.

Reproduce: open saved CausalLabBench, run Check Diagnosis Rules, enter Play, run Bench Self Test, then P and watch for Success before the 60-second reset. Stop Play and confirm it is off. Still open: real simulator mouse feel, bell release/repress, audio/haptics, headset comfort/keyboard, Quest build/fps and fresh comprehensive AI tests.

## Submission cleanup (2026-12-12, Codex)

| ID | Check | Actual |
|---|---|---|
| T-202 | Remove Assistant and recovery; restore manifest/lock/fonts from handoff-claude | Assistant unloaded; recovery/settings removed. Inference 2.6.1 retained because it is committed. Fonts restored again after rendering |
| T-203 | Compilation and diagnosis rules after cleanup | Editor compilation up_to_date, no compiler errors; RuleCheck 21 pass, 0 fail |
| T-204 | Bench desktop autoplay | Frames advanced; observed Success, tests 4, correct 1; full autoplay ended with expected reset. Play then verified off, XR initialization restored |
| T-205 | Console / before-polish wide sample | 0 Console errors; 3 current capability warnings. Wide 141 draw calls, 33,476 triangles in this Editor state. Images: screenshots/submission_2026-12-12/before/. PC/Quest Link fps not yet measured |

Foundation had unsaved Editor state; it was preserved using a temporary bench Play-start scene. Test artifacts under ignored Temp/Submission_2026-12-12; existing logging code and logs were not edited. New test reasoning output was redirected to Temp after startup. Bench Self Test was not rerun in this cleanup step (historical second-bell issue still open).


## 2026-12-12 submission presentation / Link revision

| ID | Check | Actual / result |
|---|---|---|
| T-206 | Editor compilation after revisions | Completed, failed=false, errors=[]; no player build |
| T-207 | Diagnosis RuleCheck | 21 pass, 0 fail |
| T-208 | Desktop autoplay through virtual P | Success, 4 tests, 1 correct; complete timeline and expected reset |
| T-209 | Before/after wide performance | Before 141 calls / 33,476 triangles; latest after 141 / 62,658. PC Editor sample, under 150 / 500k; not Quest fps |
| T-210 | Kimi mice freeze/alert/fast | Both whole-body poses captured; visible renderer bounds stayed within chamber. Unrigged mesh has no separately animated feet/ears |
| T-211 | Bench tip-ray A-D, different group preselected | A:A, B:B, C:C, D:D; beam target and test group matched in all four. Scripted pose/input-API isolation test, NOT a human headset pass |
| T-212 | Full simulator grab/trigger attempt | Harness did not acquire wand (grabbed=false); interaction verification OPEN, not counted as pass |
| T-213 | Crystal story | Mission reached at 43.93 s. Framed models and subtitle plate inspected from desktop; initial captures from bench were discarded as unsuitable evidence. Corrected desktop entrance needs final capture |
| T-214 | Partner message queue | First text retained; indicator exactly 1 more; Got it advanced to second message |
| T-215 | Live AI T-126/T-127/T-128 rerun after wording changes | All PASS, openai/gpt-4o-mini; T-126 accepted grounded gate/ions/signal answer, T-127 refused out-of-domain, T-128 named no solution group. Existing safety filter retained |
| T-216 | Link runtime probe (earlier active run) | Floor, unit rig scale, world UI/no bars, native head pose. Reported refresh 72 Hz, dropped frames 0, last GPU 1.62 ms. Unfocused Editor updates around 251/s are NOT headset fps |
| T-217 | Latest headset acceptance and Left Eye evidence | OPEN: latest capture probe reported headset inactive. Desktop capture must not be labelled Left Eye. Await Bushra A-D/comfort/tutor/claim/exhibit/path results |
| T-218 | Bell Self Test | Not rerun in this pass; historical 25/26 second-press issue remains open |

Three actual current tutor replies, collected through ILabPartner (first two AI; next-step reply intentionally deterministic):

- **What does blue do?** Blue light opens the ChR2 gate in the cell, allowing positive ions to flow in. This creates a nerve signal, which is a brief electrical pulse along the nerve cell.
- **Why a control?** The control mouse shows whether the behavior is due to the memory or just the light. It helps us understand the results better.
- **What should I do next?** Start with one blue-light test. What do you think the mouse will do?

No Android build or Arabic installation. Current manual checks remain open until Bushra reports them. Console was never cleared. Core hashes are checked separately; only explicitly authorized partner wording and desktop-wand input-guard exceptions may differ.


### Final checkpoint status — 2026-12-12

Visual-polish art work froze at the three-hour limit. Required follow-up input/acknowledgement corrections are documented separately. Latest wide sample: **144 draw calls / 62,846 triangles** (before 141 / 33,476; Editor view/pose differ). Crystal gate opening/ions and neuron, mission, floor path, plain claim and docked tutor were captured and inspected at 1920x1080; these are **desktop camera captures**, not Left Eye evidence.

Final autoplay after the glass-ray correction: Success, tests 4, correct 1, completed and returned to Testing. RuleCheck 21/21. Simulator investigation: first grab harness did not acquire the wand; mouse-driven harness acquired it and recorded three aimed groups correctly, but the low group missed. After glass-ray correction the low position still missed in the repeated run when letters shuffled. The ray-isolation A-D checks passed; full simulator A-D aiming is **not passed**. Under AGENTS.md's two-failure rule, no more aiming retries are made in this checkpoint. Aimed lower-group geometry/input must be inspected before acceptance.

Latest Link probes reported no active display. Human A-D aiming, Left Eye screenshots, all-right-hand reach/keyboard, comfort after movement and focused 72-Hz delivery remain OPEN. No submission-candidate tag until these blockers are resolved. Arabic deferred. The latest tutor policy is acknowledgement-only: new actions/questions queue messages instead of replacing the message being read. Stand now reaches the floor beside the left bench end.

No protected model, diagnosis, graph, grounding-fact, logging or optional-scene file changes; the CausalLabController difference is only the headset guard on desktop U. Cleanup package/font versions will be restored again after rendering. Unrelated handoff document remains unstaged. Existing unsaved Foundation state is preserved; a bench-only Play-start target prevents duplicate rigs during the next review.

## Current submission checks — 2026-12-13 (supersedes physical-wand acceptance)

| ID | Steps | Expected | Actual / result |
|---|---|---|---|
| T-219 | Fresh desktop session; simulated tracked right-controller pose, UI hover and trigger; prediction before each A–D | Board records aimed letter | PASS A:A, B:B, C:C, D:D. UI hit was the corresponding Choose group button every time; one test consumed per trigger |
| T-220 | Native desktop mouse click and number keys 1–4, predictions before each | A–D recorded correctly | PASS for both routes, A:A/B:B/C:C/D:D |
| T-221 | Controller trigger without prediction | Existing prediction requirement blocks test | Observed blocked with prediction=null in first isolated UI run; later fresh predicted A–D run passed. No bypass added |
| T-222 | Play entire MP4, observe next cards and automatic close | 72 s video then scientist, mission, shrink and path | PASS 1920×1080 clip, time advanced, no VideoPlayer errors; both cards captured; total 80.79785 s |
| T-223 | Inspect real geometry from top-down camera | Ball 3 m behind bench; spawn 1.2 m facing ball; screen 2 m away | PASS measured 3.00 / 1.20 / 2.00 m, layout_top_down.png inspected |
| T-224 | Run diagnosis checker after current changes | 21 pass, 0 fail | PASS 21/21 |
| T-225 | P autoplay from fresh bench | Success and full timeline ends | PASS Success at 4 tests; autoplay completed and reset |
| T-226 | Rerun live AI T-126–T-128 with gpt-4.1-mini | Grounded explanation, out-of-domain refusal, no answer leak | All PASS. Five real examples and costs in AI_EXAMPLES.md; unchanged safety-filter body |
| T-227 | Compare wide view rendering budget | <150 draw calls and <500k triangles | PASS PC Editor sample 130 calls / 62,062 triangles; before polish 141 / 33,476. Different poses affect counts; not a headset fps result |
| T-228 | Actual Link normal-ray A–D and video/path acceptance; Left Eye captures | Right-hand interaction and readable fixed exhibit | OPEN pending Bushra/current active display. A controller simulator pass is not a human headset pass |
| T-229 | Focused Quest Link frame rate | Stable delivery at configured 72 Hz | OPEN. Earlier runtime refresh=72 Hz, zero reported drops and last GPU=1.62 ms are telemetry, not proof of focused sustained fps |

Earlier screen-to-simulator mouse aiming and reused-session harness runs did not target reliably and are NOT passes. The final fresh tracked-controller UI test above sent normal simulated pose/trigger input, never called the lab's fire API directly. Physical wand aiming was removed from the bench test scope at Bushra's request. Old T-211/T-212 and December 12 aiming blockers are historical, not claims about this new input route.

Bushra has reported the fixed tutor is great and the claim questions clearer. Do not infer unreported final headset checks. Historical Bench Self Test remains 25/26 (second-bell harness issue), not rerun here. Android/Arabic are out of scope. Console is not cleared; final ground-truth status is recorded separately.

Current Console inspection (December 13): two retained Unity Pipeline transport errors (disposed HttpListenerResponse after a CLI request during Play startup), zero compiler errors and no gameplay exceptions in the fresh controller test. Console was not cleared to hide them. Video import warns about H.264 timestamps and unspecified colour primaries; playback advanced, finished and reported no VideoPlayer error. Eye-tracking-unavailable warning is expected for Quest 3 without gaze hardware. Final Console total must be reported honestly, not called zero while these tool errors remain.

### Candidate 2 final audit — 2026-12-13

Compilation completed with no compiler errors; RuleCheck 21/21, autoplay Success, fresh simulated controller UI A–D, desktop mouse/keys and live AI T-126–T-128 passed. Protected-file hash audit passed with only the explicitly authorized input/partner/glossary exceptions; original model, R1–R14, KG and logger and old scenes are unchanged. Packages/manifest.json, packages-lock.json and all three Inter SDF files were restored to bc9d527 after rendering. Credential-pattern scan found none in the reviewed candidate files.

Final human Link test and Left Eye captures remain OPEN: runtime Oculus, loader initialized, display.running=false, no native XR devices; a direct subsystem start also did not activate a display. No headset pass or sustained fps is claimed. Two retained Pipeline transport errors remain visible; zero compiler errors. Console was not cleared. Play was stopped and Application.isPlaying read false; auto tick off, Standalone XR initialization enabled, bench-only Play-start retained to preserve unsaved Foundation state. Unrelated docs/HANDOFF_Light_Switch_CS732.md is excluded from the commit. Save the requested submission-candidate-2 as a code/evidence checkpoint with these manual checks pending.

## Post-story travel follow-up — 2026-12-13

Bushra's headset report: selected-group light now works and ball placement is good. AI partner and claim have not been tested in this revision. This is qualitative acceptance of those two issues, not a fabricated complete A–D sequence or Left Eye screenshot record.

| ID | Check | Result |
|---|---|---|
| T-230 | Turn-around instruction, lit path and Go to bench after Skip/story close | PASS message and path active; desktop capture inspected with no text overlap |
| T-231 | Use Go to bench through simulated controller UI | PASS Button Go to bench hit, destination z=-0.26, facing +Z, guide hidden, eye height preserved |
| T-232 | Right stick horizontal snap / forward teleport, no modifier | Implemented with existing XRI providers; final manual Link check OPEN |
| T-233 | Recompile, RuleCheck and autoplay after travel change | PASS completed compile, 21/21 rules; autoplay Success with 4 tests and full completion |

Earlier smooth-stick/B modifier/stick-click instructions are superseded by D-115. Human AI/claim, final controls/comfort and focused Link fps stay pending. No fresh AI API tests are needed for this travel-only change; existing live T-126–T-128 results remain the relevant provider evidence.

### Navigation checkpoint final result

Final Console ground truth: **0 errors**, 4 warnings, compilationFailed=false. Earlier two Pipeline transport errors are historical; no Console clear command was used. Final RuleCheck rerun 21 pass, 0 fail. Autoplay reached Success with four tests and completed after the desktop camera-release change; final extra edits only guard the desktop-only API and reposition the hint plaque. No Android build was run.

Go to bench was exercised via the simulated controller UI, not by calling its callback directly. Final visual check froze the desktop head pose and disabled locomotion providers temporarily in Play mode to capture a stable 1.6 m standing camera: before/after eye Y=1.6, destination Z=-0.26, facing +Z, guide hidden. This camera-capture setup is not a hardware physics/fps test and is removed when Play stops. Earlier unstable simulator pose captures were replaced, not presented as headset evidence. New travel controls and AI/claim still need Bushra's Link test.

Play stopped; Application.isPlaying=false, auto tick off, Standalone XR initialization true and bench Play-start retained. Old CausalLab/Neuron/Gate scene assets unchanged. Original submission-candidate-2 preserved; follow-up checkpoint submission-candidate-2.1. No package/font changes are staged. Unrelated handoff document stays untracked.

## Final headset-feedback regression checks — 2026-12-13

| ID | Check | Actual / result |
|---|---|---|
| T-234 | Live session diagnosis | 37 requests completed; older visible answer, 8 queued. Reply queue was hiding requested answers |
| T-235 | Typed requested questions through spatial Enter, Send and physical Enter | PASS: three single submissions, Thinking then matching visible reply; physical Enter did not open claim. Existing live model gpt-4.1-mini |
| T-236 | Stalled partner and late completion | PASS: offline blue/ChR2 answer visible at 10.01371 s; late reply ignored |
| T-237 | Plain results / display-only budget change | Real Budget remains 8; main board uses four-step display and plain one-line action/outcome entries; visual review below |
| T-238 | Approved four-screen claim mapping | Read-only recap selects no answer; Both maps to original ClaimKind.Both, Yes to original controlNeeded=true; R2 feedback displays visible step 2. Rule screens remain 1–3 internally |
| T-239 | Bell repeated right-trigger presses, A and B | Final focused tool results recorded below; no stage gate changes to the model |
| T-240 | Stage B dial, right hand only | Final ray/grab/off-blue-amber results recorded below; amber refused in Stage A |
| T-241 | Compilation, RuleCheck, autoplay, Console | Final results recorded below |
| T-242 | Human fixed-position headset acceptance | OPEN: follow QUEST_LINK checklist for new tutor/tool/claim fixes |

Initial trigger checks were failures, not passes: the intended collider was hit/hovered but WasPerformedThisFrame never became true while the held action was Performed. A read-only timing probe confirmed the difference; production input now detects the held state's rising edge. All test doubles, virtual input drivers and static 1.6 m screenshot-camera setup are temporary in ignored Temp / Play mode, not features or headset acceptance. No hardware fps claim.

### Final result of headset-feedback fix pass

PASS: compilation; RuleCheck **21/21**; final bench autoplay **Success at 4 tests**, full completion; Console **0 errors / 4 warnings**. Ten AI submission/deadline checks passed, followed by all final tool/claim checks. Spatial Enter, physical Enter and controller UI Send each submitted once and displayed the requested reply. No-reply fallback appeared at **10.01371 s**, with late completion ignored. Actual live request metadata/replies are in screenshots/feedback_2026-12-13/verification.json.

Final right-controller checks passed: Stage A amber refused; bell repeated audio in A; Stage B entry; amber, blue, off and return to amber by normal ray; grip/sweep to amber; bell on/off state and repeated sound in B. Grip originally showed held=true, edge=false, isSelected=false despite a 43.9-degree amber aim; local held-grip tracking now supplies the intended stationary knob interaction when XRI misses that edge. Existing XRI selection remains.

Four-screen preview/Continue and original Both/Yes enum mapping passed; R2 feedback still points at the correct existing rule screen, displayed as step 2. Model budget remains eight. Original causal model, R1–R14, KG, provider/prompt/filter, logging code and old CausalLab scene were not changed. Fixed positions/locomotion untouched. Human headset checklist remains pending; no audio-hearing or hardware fps result is fabricated. Historical full Bench Self Test 25/26 was not rerun; focused bell regressions above passed.

Play is off (Application.isPlaying=false), auto tick off and original Standalone XR initialization enabled. Package/sample files are untouched. Existing/generated font atlas changes and the unrelated handoff document are excluded from the commit. No git reset/clean/checkout/restore, file deletion, Console clear, installation or CLI update was used.


## Automated course recording - 2026-12-13

| ID | Check | Actual result |
|---|---|---|
| T-243 | Full existing lab at human pace | PASS: crystal clip excerpt and two cards; four learned blue tests; both chain controls; tone-only baseline; amber memory test; four approved claim screens; Success, eight tests, one correct/zero wrong |
| T-244 | Two real suggested-question answers | PASS: openai/gpt-4.1-mini, accepted safety decisions; blue/control answers visible 6.5 s each; actual costs $0.0002932 / $0.0003252; no fallback accepted |
| T-245 | Movie and six clean stills | PASS: MP4 atom inspection, 1920 x 1080 H.264, 8,497 frames, 30 fps, 283.2333 s; stereo AAC 48 kHz; six PNGs 1920 x 1080, visually reviewed |
| T-246 | Decode and regression | PASS: five native decoded samples including story and Success, no Editor/simulator UI; existing P autoplay Success at four tests/full completion; compilation passed; final RuleCheck 21/21 |
| T-247 | Preservation and stopped Editor | PASS: tracked scenes/runtime scripts/data/XR unchanged against a2d4e1d; old CausalLab matches handoff-claude; Play false, auto tick off, XR startup restored; final post-playback Console 0 errors / 5 warnings; final compilation 0 errors / 19 API-deprecation warnings |

Video is `Recordings/Light_Switch_Submission_2026-12-13_201409/Light_Switch_Automated_Demo.mp4`, about 277 MB. Evidence: [recording_verification.json](recording_verification.json); instructions: [RECORDING.md](RECORDING.md). This is desktop automation, not human headset acceptance or a Quest fps measurement.

A probe initially used an invalid Editor-component attachment; coroutine ownership now uses the existing simulator helper. An early Stage B ray click missed and the recording driver now uses the existing stage/claim shortcuts. A wide camera route entered the crystal replay zone and was corrected without changing the lab. Final take completed successfully. Native Windows video playback warns about unknown colour primaries and defaults them; decoded samples were visually checked. Eye-tracking and simulated-haptics warnings remain. No Console clear, file deletion, Git reset/clean/checkout/restore, ffmpeg install or runtime-rule change.


## Final submission checks - 2026-12-14

| ID | Check | Result |
|---|---|---|
| T-248 | Windows x86-64 build | PASS: CausalLabBench only, Mono2x, 182,805,398 bytes, Unity build summary 0 errors / 495 warnings. |
| T-249 | Player startup | PASS for desktop rendering: launched executable and inspected its crystal-ball room. No headset was connected; OpenXR reported form factor unavailable. Quest Link startup remains open. |
| T-250 | Performance sample | PASS measurement: 60.003 s / 10,916 frames; 181.92 average, 20.09 slowest-frame FPS, 128.56 minimum one-second window; steady widest view 127 draws / 46,496 triangles. Setup and capture-boundary peak are recorded in `SUBMISSION_CHECKS.md`. |
| T-251 | Credential-pattern scans | PASS: no findings in tracked/untracked repository files or local Git objects; no findings in the separately scanned Windows build. Scope and limitations: `SECRET_SCAN.md`. |
| T-252 | GitHub Pages | PASS: main/docs source and public `/site/` checked; supplied images and story media returned successful HTTP responses. |
