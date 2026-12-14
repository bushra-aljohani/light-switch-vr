# AI Assistance Record

Honest record of what Claude Code (AI) produced versus what Bushra did. Updated each phase.

## Phase 0
- **Claude Code:** read the brief, inspected the project (packages, scenes, template folders), proposed the plan and two questions.
- **Bushra:** wrote the project brief, answered the questions (reuse the template rig; keep SampleScene), added the documentation requirement, connected Blender MCP.

## Phase 1
- **Claude Code:**
  - Wrote all four runtime scripts (Palette, InfoPanel, AudioManager, HapticsHelper).
  - Ran Editor scripts to create folders, materials, the volume profile, the Foundation scene, the info panel prefab, and to import and enable the simulator.
  - Diagnosed the compile error (unused `ai.assistant` package) and, after approval, removed it.
  - Set up git and `.gitignore`. Wrote the docs in `docs/`.
  - Read the Unity skill instructions and followed them for the rig and post-processing setup.
- **Bushra:**
  - Approved decisions: remove the package, Quest setup after the commit, CLI update only if needed.
  - Focused the Unity Editor window so the CLI could connect.
  - **TODO:** run the visual and teleport tests (T-007 to T-009) and take the screenshots.
- **Verification:** Claude Code checked compile state, console, rig read-back and performance counters through the Editor connection. It has not seen the scene visually.

## Before Phase 2 (screenshot tool, tooltips)
- **Claude Code:** wrote `ScreenshotTool.cs`; built the `LightSwitchRig` variant; hid the tooltips; found and fixed four problems it had introduced or inherited (tooltip coroutine errors, rig facing 130 degrees, panel at floor height, teal panel background) by capturing and looking at the result; updated the docs.
- **Bushra:** requested the screenshot menu item and the tooltip removal.
- **TODO (Bushra):** try the menu item once (T-013), because its save dialog needs a human. Screenshot `phase1_info_panel.png` was made by Claude Code with the tool; the other Phase 1 screenshots are still yours.

## Phase 2
- **Claude Code:**
  - Wrote the Blender helper library and the four model scripts; modelled, previewed and exported all four assets through the Blender connection.
  - Set the FBX import settings in Unity, created the four materials and the `ModelPreview` scene.
  - Checked results by measurement and by looking at renders: triangle counts, part positions in Unity, material state, and Play-mode captures. Found and fixed its own mistakes (swapped left/right names, ears, the emission flag, scene layout).
  - Wrote the docs for this phase.
- **Bushra:**
  - Connected Blender MCP and ruled out AI generation services.
  - Approved the phase plan.
  - **TODO:** check the models in the Editor (`ModelPreview` scene, Play mode) and in the headset when available; take your own screenshots if you want different angles.
- **Not Claude's work:** the Blender scene reset mid-phase happened on the Blender side (cause unknown). It did not change any result because the assets are rebuilt from scripts.

## Phase 3
- **Claude Code:**
  - Wrote the shader, the five Neuron scripts, the procedural sound, the InfoPanel rewrite, and the two Editor build tools; built the Neuron scene and all new prefabs; fixed the neuron end-bulb UVs in Blender.
  - Checked its own work as requested: after every build it captured a 1920x1080 image with the screenshot tool and looked at it. That found and fixed: the first pulse counted as a miss, text hidden under the buttons, a white-washed axon, striped end bulbs, a half off-screen dial, a label covering the trace, and spike timing and aim-away behaviour (measured from timestamps).
  - Wrote the docs for this phase.
- **Bushra:**
  - Reviewed the screenshots and gave the seven visual fixes, the instruction to keep the spike driven by UV `u`, and the self-check rule.
  - **TODO:** the hands-on tests T-033 to T-038 (grab the wand, click the buttons, twist the dial, hear the crackle, feel the vibration, check beam comfort at 30 per second). Claude Code could only drive the wand from code and could not hear or feel anything.
- **Note:** the Editor was found in Play mode twice (start and end of this phase). The cause is unknown (a Claude Code stop command that did not finish, or Play started in the Editor). It was stopped each time, and stops are now verified.

## Phase 3 hands-on tests (added after Bushra's test session)
- **Bushra ran the hands-on tests** in the Editor with the simulator. Reported result: grabbing the wand (G) and shining light (T) on the neuron works; spikes rise and waves run along the axon (T-033, pass).
- Vibration cannot be tested in the simulator (T-037). The report for the crackle sound, the rate buttons and the dial was sent with template placeholders left in, so those results (T-034, T-035, T-036) are recorded as open until Bushra confirms. Claude Code did not fill them in.
- **Claude Code** then added Demo Mode (see below) and verified it by sending key presses through the Input System.

## Demo Mode (Neuron)
- **Claude Code:** wrote the reusable `DemoMode` base class, `NeuronDemoMode`, the reset methods, and tested the keys and the full 60-second autoplay with timed readings.
- **Bushra:** specified the keys and the autoplay timeline, and the rule that every later scene gets the same pattern.
- **TODO (Bushra):** press P once and watch the 60 seconds (T-051).


## Phase 4 (Causal Lab and lab partner)
- **Claude Code:** wrote the knowledge-graph loader and the lab rules, the circuit and mouse-monitor visuals and animation, the partner interface, the offline partner, the grounding facts, the controller and panels, the Demo Mode and the scene builder. Tested the rules, hints and partner answers by script (including a spoiler check against 19 answers), played the whole flow through the Demo Mode keys, ran the 60-second autoplay, and found and fixed its own layout and look problems by looking at screenshots and measuring panel corners.
- **Bushra:** decided the spoiler policy, the hint rule, the letter shuffle, the wording and the facts; confirmed the citations and the Nobel press release; reported that the crackle sound was heard (T-036, pass); asked for the Causal Lab, Demo Mode and the later neuron upgrade.
- **Subagent:** a read-only web-fetch helper read NeuroMorpho.Org's terms for Phase 4b. It downloaded nothing; its findings are reported to Bushra for approval.
- **TODO (Bushra):** play the Causal Lab by hand (T-069), judge whether 5 tests and the partner make it solvable and fair (T-071); T-034 and T-035 from Phase 3.


## Phase 4 follow-up and Phase 4b preparation
- **Claude Code:** fixed the mouse-out-of-box bug found while taking the presentation screenshot; captured `presentation_causal_lab.png`; ran the NeuroMorpho candidate search through a read-only helper (official API only, three attempts, nothing downloaded) and reported what it found, including that its first two attempts returned unusable results; added the SWC safety net to `.gitignore`; recorded Bushra's decisions.
- **Bushra:** accepted the 5-test budget (T-071); decided the data policy (she downloads the SWC herself, outside the repo; only the mesh, script and citations are committed); will choose the neuron.
- **Open (Bushra):** T-069 result (placeholder left in), T-034, T-035.


## Phase 4b (realistic neuron)
- **Claude Code:** inspected the SWC file, wrote the Blender script that turns it into the 7-part mesh (truncation, simplification, designed thickness, spines, myelin and nodes, arrival-time UVs), extended the shader, built the materials and prefab, repositioned the scene, captured and looked at close-ups, measured the speed difference from the mesh data, and recorded the source, citations and every change to the real data. A read-only helper searched the NeuroMorpho API and read the metadata; it downloaded nothing.
- **Bushra:** chose the neuron, the truncation, the myelin rule and the attribution approach; downloaded the SWC file herself.
- **Not done by Claude Code:** the PubMed record could not be read (cookie page), so the region mismatch is open; the myelin sheath positions and the spine placement are design choices, not measurements.
- **TODO (Bushra):** T-081, T-082, T-069, T-034, T-035.

## Phase 5 (Gate)
- **Claude Code:** wrote all Gate scripts, the builder, sounds and the particle setup; captured and checked screenshots; tested keys with injected input.
- **Bushra:** approved the phase; still to do: hand play (T-088), headset check.


## Causal Lab upgrade: necessity vs sufficiency
- **Claude Code:** proposed the circuit rules, claim options, every diagnosis rule and its text for Bushra's approval; then wrote the model, diagnosis, log, UI, partner changes, kg.json update, Demo Mode, 26 automated checks and the docs.
- **Bushra:** decided the two-stage design, the context-specific wording ("necessary for freezing to the tone"), the "Neither" option, 3 attempts with a walkthrough, budget 8, confirmed the four papers, and set the ethics condition for the log.
- **Not verified by Claude Code:** DOIs and page ranges of the four papers (written from memory); real hand play; headset layout.


## Readability pass and the grey shape (2026-11-24)
- **Claude Code:** investigated the grey shape (read the simulator's fields, reproduced the ray ribbon, added F3 and the autoplay hiding), moved and resized the three scenes' content and panels, shortened texts, added camera views (F2), a screenshot size option, took and checked screenshots at 1920x1080 and 960x540, tested keys with injected input, re-ran the 26 model checks, wrote the docs.
- **Bushra:** reported the problem with her own screenshot and set the rules (1.2-1.8 m arc, larger text, fewer words, closer Demo Mode framing, same rules for Neuron and Gate, investigate the shape).
- **Not verified by Claude Code:** reading comfort in Bushra's own Game view, hand play with the new layout, headset layout; one unexplained autoplay claim (T-116); whether the earlier Neuron "polygon" was the same event.

## Demo Mode key remap (2026-11-24)
- **Claude Code:** read the simulator's bindings, remapped every Demo Mode key in three scenes, added the claim form hint, tested with injected keys, updated hints and docs.
- **Bushra:** found the clash in her hand test and asked for the remap and the hint.
- **Not verified by Claude Code:** the hand feel of the new keys (T-121); the T-116 manual result (message incomplete).

## Gate numbers and Phase 7 Algae (2026-11-25)
- **Claude Code:** measured the Gate (T-089), wrote `AlgaeSwarm`, `AlgaeDemoMode` and the scene builder, built the scene, tested it with script-driven autoplay, took a screenshot, cut the swarm from 24 to 18 for draw calls, updated docs.
- **Bushra:** agreed to close T-087, pointed Claude Code to the Unity CLI and the right project.
- **Not verified by Claude Code:** hand play and look in the headset (T-125); Quest fps.

## Usability pass, wand aiming, start screen and AI partner (2026-11-27)
- **Claude Code:** guided mode, the 3-screen claim form, the 4-group circuit (including the `kg.json` removals Bushra approved), shorter panel text, wand aiming (`GroupNode` as `ILightTarget`, amber wand tint), the start screen and the Neuron back button, `OpenRouterLabPartner` (grounding, fallback, safety checks), `RuleCheck`, the retaken `pres_lab_*` screenshots, tests and docs.
- **Bushra:** asked for the usability work, chose the 4 groups, the 8-test budget, guided-mode-always-ON, cancelled the hub, chose the default model `openai/gpt-4o-mini`, and will set her own API key.
- **Not verified by Claude Code:** the AI answers (T-126 to T-128 need her key); the hand feel of guided mode, the claim screens, the start screen and the wand (T-137); performance with the wand (T-138). Claude Code never saw or asked for the API key.

## AI test menu, start screen shot, README, T-138 (2026-11-29)
- **Claude Code:** `AiTests.cs`, the two test-hook properties on the partner, `README.md`, ASSET_CREDITS update, the `pres_lab_start.png` capture, the T-138 measurement, docs.
- **Bushra:** asked for the menu and its pass rules, the screenshot and the README; will run the AI tests with her own key and paste the output.
- **Not verified by Claude Code:** the AI test results (needs her key).

## AI test results (2026-11-29)
- **Bushra:** ran the AI tests with her own key and supplied the output; Claude Code never saw the key. Claude Code only copied the output into TESTING.md.
- The "not verified by Claude Code" status of the AI answers is now: T-126 to T-128 verified by Bushra (PASS). Still open: hand tests T-137, Quest fps.

## Lab bench redesign (2026-11-29)
- **Claude Code:** the plan and the whole bench scene: builder, presentation scripts, materials, icons, mouse poses, additive changes to the shared scripts, the self test, the screenshots, the tests and the docs.
- **Bushra:** asked for the redesign, supplied the concept image `docs/design/bench_concept.png`, approved the plan, answered the questions (bright room, dial off/blue/amber, ray fallback and keys, own mouse model, no rat pack, licences first), and will hand-test.
- **Not verified by Claude Code:** how the tools feel by hand in the simulator or headset (T-144, T-145); the AI partner bubble with a key (T-146); Quest frame rate.

## Lab bench clarity pass (2026-11-30)
- **Claude Code:** the story intro, case files, flow layout, claim target and keys, the click fixes, the wand holder and hold pose, the chamber, card and board changes, the view lock, tests, screenshots and docs.
- **Bushra:** the hand test and the list of problems, the beats and wording of the story, the role names and jobs, and the decisions (skippable, no voice yet, no flashing).
- **Not verified by Claude Code:** real mouse clicks on the board and partner buttons, the view lock, how the story feels and reads (T-149, T-150, T-155, T-156).

## Lab bench: clean intro and professional design (2026-11-30)
- **Claude Code:** the cinematic intro mode (hiding and dimming, subtitle band, 8 % bars, screen-space canvas, mission card), the design system (Inter font assets, Lucide icon import and tinting, cards with shadows, buttons with icons), the restyle of the board, partner bubble, claim screens and role cards, the visual QA screenshots and their review, the tests and the docs.
- **Bushra:** the hand test and the list of problems, the design direction (one font, one icon set, one palette), the allowed asset sources and safety rules, the new visual QA rule.
- **Not verified by Claude Code:** how the intro feels in the simulator window (timing, music level), real mouse clicks on the Skip and Start buttons (Space also works), the look in a headset, fingertip poke, Quest performance.

## Polish pass (2026-11-30)
- **Claude Code:** the framing and lighting changes, the wand guard, hiding the models, the claim and case-file changes, the mesh merging, the retaken screenshots and their inspection, the tests and the docs.
- **Bushra:** the review of the screenshots, the list of fixes, the performance target (under 120), the timeline (freeze on the evening of Dec 2, tag `pre-travel`, headset testing after Dec 6).
- **Not verified by Claude Code:** the feel of the intro and the wand guard with a real mouse-driven hand, F3, Quest performance.

## Hand test 3 follow-up (2026-12-01)
- **Claude Code:** the simulator driver and the walk-through, collisions, slot, keys, captions, partner position, classic panel, typed questions, hands and hover, wand, views, tests and docs.
- **Bushra:** the hand test and the list of problems; the rule that interactions must be tested with simulated input.
- **Not verified by Claude Code:** feel with a real mouse, F keys on the laptop, sound and haptics, OpenRouter with a key, the VR keyboard, Quest.


## Controlled polish baseline (2026-12-02)

- Bushra reported successful Unity AI Assistant activation and requested baseline/workflow before visual changes.
- Codex audited Git/package/recovery/cloud state, read visual ownership, preserved selected-file snapshot, queried compilation, ran existing RuleCheck/Self Test, drove existing autoplay with virtual P, captured/inspected 11 images, checked Console and hashes, updated docs. Temporary eval scripts outside Assets in ignored Temp; intro/view methods used for capture. Not a fresh full mouse-driven walk-through.
- Existing Claude Code implementation retained: no causal rules, KG, AI architecture, builder, production source or scene assets edited. Rendering updated three already-dirty dynamic fonts; pre-test copies retained.
- Unity Assistant package/settings inspected; no art task issued to it. Editor Assistant is separate from in-game partner.
- Not verified: Quest build/fps, human interaction/comfort/audio/haptics, fresh grounding/refusal/free-text tests, preservation through actual rebuild. Proposed visual extension point unimplemented, approval pending.

## Submission cleanup (2026-12-12)

Bushra authorized removal of Unity Assistant and bounded Quest Link / visual polish work for Dec 14. Codex performed the exact cleanup, retained committed Inference, ran existing rules/autoplay and captured before images. No causal/AI/logging code changed. Kimi models have not arrived; no Kimi assets credited as used. Later visual work will be recorded separately.


## 2026-12-12 — Codex submission pass

Bushra supplied and checked the six FBXs and source files: **AI-generated with Kimi 3D by Bushra, edited in Blender** — Cute_Lab_Mouse, Lab_Control_Knob, Brass_Service_Bell, Modern_Lab_Wall_Shelf, Potted_Lab_Plant and Modern_Lab_Sink. Bushra performed the Quest Link tests and reported comfort, targeting, layout and accessibility problems.

Codex removed the approved Assistant/recovery churn, created the pre-polish checkpoint, remapped source materials to URP, integrated visual children/room props, added bench-only lighting/material presentation, adapted real-headset input/comfort, changed claim and partner wording/queue/docking at Bushra's request, and replaced the floating intro with the requested crystal-ball exhibit. Codex ran Editor checks and captured/inspected screenshots. Scripted ray checks are identified separately from human/controller tests; no manual acceptance was invented.

The existing Claude-built causal model, R1-R14, knowledge graph, grounding facts, logging architecture and optional scenes were retained. A single input guard in CausalLabController prevents desktop U from redirecting a headset-held wand. Partner changes are presentation and method-hint wording explicitly authorized by Bushra; safety/no-leak checks remain. No Arabic integration was attempted while required tests remained open. No secrets, credentials or unrelated handoff document were staged.

## 2026-12-13 — owner-directed submission corrections

Bushra supplied Light_Switch_Story.mp4, chose the simpler normal-controller selection flow, specified exact ball/spawn placement and the two final cards, and requested a stronger tutor with concept explanations. Codex integrated the existing video, replaced bench target input, added glossary/progress grounding, tested real OpenRouter replies, and updated documentation/evidence. No claim is made that Codex authored Bushra's video.

All six hero/room models: **AI-generated with Kimi 3D by Bushra, edited in Blender**. Their source FBX/Blender assets and colours are retained. Claude's original causal model, R1–R14 diagnosis, knowledge graph and logger remain unchanged. Existing no-answer-leak filter retained. AI answers are generated live only if the existing external key is available; deterministic offline text remains the fallback. No credentials recorded. No Arabic package installed.

## December 13 travel feedback

Bushra tested in the headset and confirmed selected-group lighting and crystal placement. She requested clearer post-story directions and simpler right-stick travel, and explicitly left AI/claim tests pending. Codex added the directions/path/Go to bench integration and control hint; no partner/model/rule/graph/logger changes in this follow-up. No human test results were invented.

## December 13 final headset feedback

Bushra supplied the issue list and approved exact four-screen text after Codex explained two mappings that the unchanged rules cannot represent. Codex traced the hidden tutor replies in the live Editor, repaired submission/display/deadline behavior, simplified results/progress, and fixed bell/dial feedback/input. Two requested questions were exercised against the existing live OpenRouter provider; timeout/late-result tests used temporary test doubles in ignored Temp only. No provider/model prompt, causal rules, graph or logger changes. Fixed positions preserved. No reset, clean, checkout/restore or file deletion used; pre-existing font/handoff work is kept outside the commit.

## December 13 course recording

Bushra specified the complete automated experiment/claim sequence, human pacing, live questions and capture format, and approved official Unity Recorder. Codex wrote Editor-only automation and recording instructions, installed Recorder through Unity Package Manager, rehearsed the genuine input sequence, reviewed camera framing and captured the movie/stills. The source lab, rules, graph, tutor architecture/prompts, logger and scenes are retained. Bushra supplied the story animation and existing models; automation is openly labelled in the video. A recording camera initially entered the crystal replay radius; only the recording route was corrected. Runtime headset performance is not inferred from a desktop recording.


## December 14 submission packaging

Bushra supplied the website archive, repository URL, exact solo-team name and submission requirements. Codex scanned repository/history without printing credentials, inventoried graph facts/provenance, prepared the static website and mechanically resized/copied recorded screenshots. Website/story authorship remains with Bushra. Build/performance/final publication results are documented after completion; the lab, scenes, model, R1-R14, graph and AI behaviour are not changed by this packaging work.


## December 14 final packaging

Codex generated the KG fact inventory from the committed graph, used Bushra's supplied site archive/URLs and approved recording stills to prepare the website and README, measured performance in an isolated Editor test run, and built/launched the Windows player from a temporary project copy. The source project's scenes, causal model, R1-R14, graph, AI architecture/behavior and project settings were preserved. Credential scans reported locations/types only and did not print values. Quest Link acceptance remains a manual owner check.
