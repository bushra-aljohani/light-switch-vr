# Next steps (latest baseline 2026-12-02; historical updates below)

## Latest headset-feedback fixes — 2026-12-13

Scope: typed tutor replies, simpler display/claim wording, readable results, bell feedback and amber availability only. Fixed positions, locomotion, crystal-ball layout/video, causal model, R1–R14, real eight-test budget, graph and logger are unchanged. Bushra approved the four-screen wording and explicitly prohibited git reset/clean/checkout/restore or file deletion without approval; none is needed for this work. Preserve the pre-existing uncommitted font changes and unrelated handoff document.

Typed questions now show Thinking immediately, use the same Send/Enter submission path, display that request's reply before unrelated queued messages, and fall back offline after at most ten seconds. Real tests of both requested questions passed; spatial Enter, physical Enter and the Send button submitted once each. A stalled-task test displayed the offline blue-light answer at 10.01 s; late completion did not replace it.

Main board shows Your results so far and one plain result line per test. The large eight-test counter is replaced by Step 1–4 presentation; model budget and checks stay intact. Claim screens: actual tests (Continue), What happened? (approved blue/amber/both/neither/insufficient choices), Did you need the control mouse to reach your answer? (actual control-result note, Yes/No), What does this group do? (memory / passes the freeze signal / not part of fear response). No separate hearing-role claim was invented.

Bell sound/short ring cue runs in both stages; Stage A sound is a preview and does not enable the experiment's tone condition. Stage B preserves the existing tone on/off condition. Dial explains Amber unlocks in Stage B; board and dial announce when available. Trigger polling uses the sustained pressed state plus a local edge: the simulator reported pressed=true but its one-frame performed flag stayed false on these tools. Final tool/grab verification is recorded in TESTING.

## Latest checkpoint correction — 2026-12-13

Bushra reported in-headset that the wand now lights the selected group and the crystal-ball position is good. She has not tested the AI partner or claim in this revision. These remain pending, along with actual Left Eye captures and focused fps; no complete human A–D sequence is inferred from the qualitative report.

After the story or Skip, a fixed world-space message says **Your lab bench is behind you. Turn around.** The existing soft floor path lights up. A **Go to bench** button offers an explicit user-chosen teleport to the bench approach, facing the board, preserving eye height. The message stays at its placed position and disappears on arrival. A small pedestal plate explains travel.

Updated right-hand controls supersede earlier smooth-move/B-modifier/stick-click notes: **stick left/right = 30° snap turn; stick forward = aim teleport; release = go**. No B modifier or stick click is needed; continuous stick movement is disabled. A still calibrates, B skips story, normal trigger/group UI and grip/poke remain. Room-scale walking is unchanged. Latest travel controls need Bushra's next Link test.

The original submission-candidate-2 checkpoint is 8bd9d4c. Save this follow-up separately as submission-candidate-2.1; preserve the earlier tag. No additional AI/claim work until Bushra enables Link and says ready.

## Current submission revision — 2026-12-13

This entry supersedes the December 12 physical-wand and primitive-intro notes below. Bushra stopped that diagnosis and requested the normal controller UI ray. The bench now uses controller hover/trigger, desktop click, or keys 1–4 to select and fire; a prediction card is still required. The wand is a visual beam source only. No causal model, diagnosis rule, graph or logging changes.

The ball is 3 m behind the bench centre, near the opposite wall. Spawn is 1.2 m in front, facing the ball with the bench behind. The idle exhibit shows only the ball, pedestal and touch hint. Its fixed 1.6 m screen plays Bushra's 72 s video, then only the scientist and mission cards; full playback took 80.80 s including transitions. B/Space skips, Replay restarts during playback, leaving/reapproaching replays afterward. See [top-down proof](screenshots/submission_2026-12-13/layout_top_down.png).

Automated checks: compilation succeeded, RuleCheck 21/21, autoplay reached Success with 4 tests and completed. Fresh simulated controller UI A:A/B:B/C:C/D:D; desktop clicks and number keys also A:A/B:B/C:C/D:D. Latest wide Editor sample: 130 draw calls, 62,062 triangles (before polish: 141 / 33,476). Human Quest acceptance and focused Link frame rate remain open until recorded; desktop evidence is not Left Eye evidence.

Tutor default: openai/gpt-4.1-mini, concept glossary and progress guidance, at most three short sentences. Existing no-answer-leak filter and offline fallback remain. Live T-126–T-128 passed; five actual replies cost $0.0007792–$0.0008004 each. Full replies are in [AI_EXAMPLES.md](AI_EXAMPLES.md). Cleanup checkpoint is bdd530e / pre-polish; submission-candidate-2 is the requested final tag, pending final review/commit.

Use the Current submission revision section above. Older dated entries below are historical and do not override Bushra's December 13 instructions.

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

## Handoff (2026-12-01, tag `handoff-claude`)
**Done:** bench scene complete and walked end to end with simulated input (intro, card into slot, wand, control, Stage B, bell, amber, classic panel, claim, Success, typed question offline); collisions; generous slot; captions fixed; partner flies in front; hover and hands; wand holder; VR keyboard sample imported and wired; RuleCheck 21/21; autoplay Success; old scene unchanged.
**Open:**
- Bushra's hand test (real mouse, dial sweep, wand, F keys / 6 7 8 on the laptop, partner in front, classic panel).
- Sound and haptic when a card snaps into the slot (coded, not heard / felt).
- Typing a question with the AI key (OpenRouter free text not run; set `OPENROUTER_API_KEY`, restart Unity).
- Priority 4: CC0 room props (shelf, plant, poster, sink), tighter 60 degree layout (not started, not approved).
- Quest build and fps (draw calls 122 in the Editor wide view, goal 120), headset test of the VR keyboard, hands and hold pose.
- Tag `pre-travel` (only when Bushra says so).

**How to run the tools**
- Test menus: `Tools > Light Switch > Check Diagnosis Rules`, `Bench Self Test` (Play mode in CausalLabBench), `Run AI Tests`, `Build > Build Lab Bench` (rebuilds the scene).
- `BenchSimDriver` (Editor only): in Play mode, `LightSwitch.BenchSimDriver.Ensure()` creates it. Keys: `d.Press(Key.X)`, typing: `d.TypeChars("text")`. Mouse for the simulator: `d.UseManualMouse()`, then `d.MouseMove(screenPos)`, `d.MouseButton(true/false)`; wand trigger: `d.UseManualTrigger()`, `d.TriggerHand(true/false)`. `d.ScreenOf(worldPoint)` gives a screen position. Start coroutines with `d.StartCoroutine(...)`. Aim at the centre of a UI button, not its transform position (that is its top left corner). Wait for `CausalLabController.Busy == false` between tests. Used through `unity ... script eval`; never call lab methods in tests.


## Latest checkpoint - 2026-12-02 (supersedes older status above)

- Bushra reports Unity AI Assistant active. Baseline only; no redesign/Priority 4. HEAD and handoff-claude: bc9d527.
- Compilation status clean; RuleCheck 21/21; Bench Self Test **25/26** (second bell); full autoplay Success (4 tests, 1 correct), expected reset. See T-193 to T-201 and screenshots/baseline_2026-12-02/. Play off, saved bench clean.
- Wide Editor sample 123 calls / 18,732 triangles: within original 150/500k, three over later 120 target. Quest fps open. Assistant Markdown renderer exception remains; successful sign-in does not mean a clean Console.
- Review ARCHITECTURE's ownership table/workflow before art: builder replaces scene/resets materials; runtime creates board/companion/intro. Proposed first step is narrow visual prefab/theme reference layer, pending approval.
- Existing Assistant manifest/lock/settings, font churn, recovery files and handoff document retained. Fonts changed further during rendering. Selected-file pre-test ZIP in ignored Logs. No commit/tag; review intentional setup separately from generated/recovery churn before baseline commit.
- Await approval before implementation. No pre-travel. Manual simulator feel, bell release/repress, audio/haptics, VR keyboard, Quest build/fps remain open. AI mode title observed; grounding/refusal/free-text suite not repeated.
- Reconciliation: Nov 27 missing-README/pending AI-test notes are historical. README exists; TESTING records Bushra's Nov 29 T-126 to T-128 results. Nov 27 hub cancellation supersedes older hub plan. Use dated draw-call measurements; old-scene autoplay and human tests were not newly certified here.


## Latest authorized scope — 2026-12-12 (supersedes earlier pending-work notes)

Bushra explicitly authorized Kimi visual props, Quest Link corrections, tutor wording/queue/dock and the crystal-ball intro. These approvals supersede the older "Priority 4 not approved" notes for these specific supplied props; no unrelated features are planned. Cleanup was committed as bdd530e and tagged pre-polish.

Before submission, complete human Quest Link acceptance: aim and trigger at A–D; confirm correct direct group before propagated activity, comfortable motion and stable height, right-hand-only tools/claim/keyboard, fixed partner readability and queued messages, crystal-ball proximity/replay/skip and floor path. Take actual Left Eye captures, not camera renders labelled as headset tests. Confirm focused 72-Hz Link delivery on the actual PC/headset; Editor update rate is not headset fps.

Keep the historical 25/26 Bench Self Test second-bell harness issue open until physically checked; no fabricated all-green result. No Android build or pre-travel tag. Arabic is optional only after required checks pass; currently deferred. Stop after the reviewed commit/report and wait for Bushra.


### Final checkpoint status — 2026-12-12

Visual-polish art work froze at the three-hour limit. Required follow-up input/acknowledgement corrections are documented separately. Latest wide sample: **144 draw calls / 62,846 triangles** (before 141 / 33,476; Editor view/pose differ). Crystal gate opening/ions and neuron, mission, floor path, plain claim and docked tutor were captured and inspected at 1920x1080; these are **desktop camera captures**, not Left Eye evidence.

Final autoplay after the glass-ray correction: Success, tests 4, correct 1, completed and returned to Testing. RuleCheck 21/21. Simulator investigation: first grab harness did not acquire the wand; mouse-driven harness acquired it and recorded three aimed groups correctly, but the low group missed. After glass-ray correction the low position still missed in the repeated run when letters shuffled. The ray-isolation A-D checks passed; full simulator A-D aiming is **not passed**. Under AGENTS.md's two-failure rule, no more aiming retries are made in this checkpoint. Aimed lower-group geometry/input must be inspected before acceptance.

Latest Link probes reported no active display. Human A-D aiming, Left Eye screenshots, all-right-hand reach/keyboard, comfort after movement and focused 72-Hz delivery remain OPEN. No submission-candidate tag until these blockers are resolved. Arabic deferred. The latest tutor policy is acknowledgement-only: new actions/questions queue messages instead of replacing the message being read. Stand now reaches the floor beside the left bench end.

No protected model, diagnosis, graph, grounding-fact, logging or optional-scene file changes; the CausalLabController difference is only the headset guard on desktop U. Cleanup package/font versions will be restored again after rendering. Unrelated handoff document remains unstaged. Existing unsaved Foundation state is preserved; a bench-only Play-start target prevents duplicate rigs during the next review.

### Candidate 2 final audit — 2026-12-13

Compilation completed with no compiler errors; RuleCheck 21/21, autoplay Success, fresh simulated controller UI A–D, desktop mouse/keys and live AI T-126–T-128 passed. Protected-file hash audit passed with only the explicitly authorized input/partner/glossary exceptions; original model, R1–R14, KG and logger and old scenes are unchanged. Packages/manifest.json, packages-lock.json and all three Inter SDF files were restored to bc9d527 after rendering. Credential-pattern scan found none in the reviewed candidate files.

Final human Link test and Left Eye captures remain OPEN: runtime Oculus, loader initialized, display.running=false, no native XR devices; a direct subsystem start also did not activate a display. No headset pass or sustained fps is claimed. Two retained Pipeline transport errors remain visible; zero compiler errors. Console was not cleared. Play was stopped and Application.isPlaying read false; auto tick off, Standalone XR initialization enabled, bench-only Play-start retained to preserve unsaved Foundation state. Unrelated docs/HANDOFF_Light_Switch_CS732.md is excluded from the commit. Save the requested submission-candidate-2 as a code/evidence checkpoint with these manual checks pending.

Final travel check: desktop controller UI Go to bench passed (position/facing/height preserved, instructions hidden); standing capture used fixed 1.6 m desktop pose, not a headset test. Final RuleCheck 21/21, autoplay Success/full completion, compilation passed, Console 0 errors / 4 warnings. Play off and auto tick off; XR initialization restored. Core/DemoMode adds only ReleaseCameraView so an explicit desktop navigation button can release the recording camera. Optional scenes/core causal logic are unchanged. Save submission-candidate-2.1 separately and wait for Bushra to enable Link for AI/claim and new control acceptance.

### Final result of headset-feedback fix pass

PASS: compilation; RuleCheck **21/21**; final bench autoplay **Success at 4 tests**, full completion; Console **0 errors / 4 warnings**. Ten AI submission/deadline checks passed, followed by all final tool/claim checks. Spatial Enter, physical Enter and controller UI Send each submitted once and displayed the requested reply. No-reply fallback appeared at **10.01371 s**, with late completion ignored. Actual live request metadata/replies are in screenshots/feedback_2026-12-13/verification.json.

Final right-controller checks passed: Stage A amber refused; bell repeated audio in A; Stage B entry; amber, blue, off and return to amber by normal ray; grip/sweep to amber; bell on/off state and repeated sound in B. Grip originally showed held=true, edge=false, isSelected=false despite a 43.9-degree amber aim; local held-grip tracking now supplies the intended stationary knob interaction when XRI misses that edge. Existing XRI selection remains.

Four-screen preview/Continue and original Both/Yes enum mapping passed; R2 feedback still points at the correct existing rule screen, displayed as step 2. Model budget remains eight. Original causal model, R1–R14, KG, provider/prompt/filter, logging code and old CausalLab scene were not changed. Fixed positions/locomotion untouched. Human headset checklist remains pending; no audio-hearing or hardware fps result is fabricated. Historical full Bench Self Test 25/26 was not rerun; focused bell regressions above passed.

Play is off (Application.isPlaying=false), auto tick off and original Standalone XR initialization enabled. Package/sample files are untouched. Existing/generated font atlas changes and the unrelated handoff document are excluded from the commit. No git reset/clean/checkout/restore, file deletion, Console clear, installation or CLI update was used.


## Course video checkpoint - December 13

Automated submission movie is complete: **4:43**, 1080p/30fps H.264 with audio, about 277 MB. Open `Recordings/Light_Switch_Submission_2026-12-13_201409/Light_Switch_Automated_Demo.mp4`; six stills are in `Stills/`. Full eight-test run and two live answers end on Success. See [RECORDING.md](RECORDING.md) to repeat it and [verification](recording_verification.json) for measured results.

RuleCheck 21/21 and original autoplay Success/full completion passed. Lab runtime/scenes are unchanged; old CausalLab is preserved. Existing headset AI/claim usability acceptance remains open; no new feature work is planned. Watch the saved movie before course upload; Unity's native playback reports missing colour-primaries metadata but decoded samples passed visual review. Do not stage unrelated font/handoff changes. Play is off and XR startup is restored.


## Final course submission

The Windows desktop player, public website, recorded demo, three README stills, KG fact inventory and credential-pattern scans are packaged. See `SUBMISSION_CHECKS.md` and `BUILD_WINDOWS.md`. Before submission, Bushra should complete the manual Quest Link run from `QUEST_LINK.md` and note headset comfort/controller results; the Editor FPS sample is not a Quest measurement. The submitted Windows player uses Mono2x because the IL2CPP module was unavailable on this PC.
