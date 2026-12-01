# Next steps (status 2026-11-27)

Working folder: `C:\Users\Bushr\CS732_Final` only. Another agent is working on Lab 8 (separate folder; do not touch).

## Where we are
- Phases 0-5 done and committed (foundation, Neuron with real morphology NMO_113909, Causal Lab with offline lab partner, Gate). Last commit before this work: `4f8c8a4`.
- Phase 7 (Algae) built 2026-11-25. Phase 6 (hub) not started.

## Update 2026-11-27 (read this first)
- **Hub cancelled.** The Causal Lab has its own start screen (Start, optional Neuron warm-up); the Neuron has a "Back to Causal Lab" button.
- **Done and committed:** guided mode, 3-screen claim form, 4 groups (Hearing, Fear memory, Freeze command, Walking), short text, wand aiming, start screen, AI partner through OpenRouter (default `openai/gpt-4o-mini`), R1-R14 re-run (21/21), autoplay run, retaken `pres_lab_*` screenshots. Rollback tag: `pre-usability`.
- **Checkpoint:** waiting for Bushra's OK. **Feature freeze: Nov 29** (bug fixes and docs only; README, TESTING, ASSET_CREDITS must be complete).
- **Bushra to do:** set `OPENROUTER_API_KEY` (restart Unity afterwards) and run T-126 to T-128; hand tests T-137; T-138 performance with the wand.
- **Still missing for the freeze:** `README.md` in the project root (none exists yet); ASSET_CREDITS check.

## Agreed order
1. **Causal Lab upgrade: necessity vs sufficiency** (built 2026-11-24, awaiting Bushra's review; tests T-102 to T-106 open). Two stages (A: blue + control mouse; B: tone + amber silencing light), predictions, claim form, rule-based diagnosis, anonymous local log, kg.json update, Demo Mode, tests, docs.
1b. **Readability pass** (done 2026-11-24, awaiting Bushra's review): arc layout at 1.5-2.3 m, bigger text, F2 camera views, F3 hide hands, grey shape explained (D-064 to D-066). Open: T-108, T-114, T-115, T-116. Evidence for T-087 and T-112 exists (script-driven), see TESTING.md.
2. ~~T-087 and T-089~~ (done 2026-11-25): re-play the Neuron scene after the `ILightTarget` change; measure draw calls, triangles and fps in the Gate scene.
3. ~~Phase 7: Algae~~ built 2026-11-25 (T-122 to T-124 pass, T-125 open for Bushra). Screenshot `phase7_algae_light_on.png`.
4. **Phase 6 as a training programme**: hub with sessions 1 Algae, 2 Gate, 3 Neuron, 4 Causal Lab; progress board; one prediction question before each experiment; 2 multiple-choice questions after; final summary. **Show Bushra the question list before wiring.** Then polish and the 90-second recording path.

## Open tests (not passed, need Bushra or a later step)
| ID | What | Owner |
|---|---|---|
| T-034 | open since Phase 3 (see TESTING.md) | Bushra |
| T-035 | open since Phase 3 (see TESTING.md) | Bushra |
| T-069 | hand play in the Causal Lab (simulator/headset) | Bushra |
| T-082 | look at the realistic neuron (spines and myelin readable at 2-4 m) | Bushra |
| T-102 | Causal Lab Demo Mode keys by hand (new keys, D-067) | Bushra |
| T-121 | hand test of the new keys and the claim form hint | Bushra |
| T-103 | Causal Lab hand play with the new panels | Bushra |
| T-104 | Causal Lab headset layout of the larger panels | Bushra |
| T-105 | Partner answers for tone and amber tests, full read-through | Claude |
| T-106 | Ethics approval and consent before any real-student use of the log | Bushra |
| T-088 | hand play in the Gate (clunk, ion ticks, haptics) | Bushra |
| T-108 | read the three scenes in your own Game view (wide and F2 views) | Bushra |
| T-114 | hand play with the new arc layout (buttons, wand, claim form) | Bushra |
| T-115 | headset layout of the arcs | Bushra |
| T-116 | claim result after selecting "Both" with the mouse: exact text needed (her note was cut off) | Bushra |
| T-125 | hand play in the Algae scene | Bushra |
| T-126 to T-128 | AI partner tests (grounded answer, out-of-scope refusal, no answer leak): need the API key | Bushra |
| T-137 | hand test: guided mode, 3-screen claim, start screen, wand | Bushra |
| T-138 | Lab draw calls and triangles with the wand | Claude / Bushra |
| T-089 | Gate performance: done on PC Editor (max 44 draw calls, 22k tris, 6-9 ms); Quest fps still open | Bushra / headset |

## Other open items
- T-050 Android build check, T-051 autoplay by a person, T-070 headset layout, Quest graphics setup (D-012), SampleScene still in Build Settings until the hub exists.
- Research use: the reasoning log is local and anonymous, but **any use with real students needs ethics approval and consent first.**

| T-144 | hand test of the lab bench (dial, bell, cards, chambers, wand, board buttons) in the simulator and headset | Bushra |
| T-145 | fingertip poke on the bell and the board buttons (hand tracking) | Bushra |
| T-146 | AI partner bubble in the bench with the key | Bushra |

| T-149 | story intro: timing, subtitle size, wording | Bushra |
| T-150 | click the board and partner buttons with the mouse in the simulator | Bushra |
| T-155 | view lock while a tool is held, F2 resets the view | Bushra |
| T-156 | case files: touch a note button to choose a job | Bushra |
| D-085 | decide whether the flow layout (it follows the roles) is acceptable or the slots should be shuffled | Bushra |

| T-168 | hand test of the clean intro (timing, subtitle size, Skip and Start by mouse, Space) | Bushra |
| T-166 | draw calls about 156 in the widest view (goal 150): merge the chamber frame edges and room boxes | Claude Code (needs approval) |
| - | retake `pres_bench_beam`, `_chambers`, `_wand_held` in the new design | Claude Code |

| - | Hand test of: card into the slot with a real mouse, wand firing, typing a question, classic panel, partner flying in front, F keys / 6 7 8 | Bushra |
| - | Priority 4 not done: room props from CC0 sources (shelf, plant, poster, sink) and a tighter 60 degree layout | Claude Code (after approval) |
| - | VR keyboard and everything else only a headset can show | Bushra after Dec 6 |
