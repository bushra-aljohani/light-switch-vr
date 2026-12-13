# Light Switch: a VR optogenetics demo (CS732)

Submission recording: the Editor-only **Tools > Light Switch > Recording > Record submission demo** command records the existing lab with live AI answers. MP4, six stills and verification metadata are saved under the Git-ignored `Recordings/` folder. See [recording instructions and results](docs/RECORDING.md).

Current headset-feedback revision (December 13): typed tutor questions show Thinking and a visible reply, with offline fallback by 10 s; Send and Enter are supported. Results use plain lines and four-step progress. Four short claim screens preserve the same diagnosis checks. Bell presses give sound/cue in both stages; amber lock/unlock is explained. Fixed positions and the real test budget are unchanged. See [current test results](docs/TESTING.md) and [exact headset checklist](docs/QUEST_LINK.md).

Latest December 13 correction: after the video, a fixed turn-around message, glowing floor path and **Go to bench** button guide first-time users. RIGHT stick left/right snaps 30°; forward aims teleport, release travels. This supersedes older movement shortcuts. Bushra confirmed selected-group lighting and ball placement in headset; final travel, AI and claim acceptance remain pending. See [Quest controls](docs/QUEST_LINK.md).

Current submission revision (December 13): Quest Link uses the normal right-controller UI ray to select/fire A–D; the wand is visual only. The entrance ball plays Bushra's 72 s video plus two short lab cards. Tutor default is gpt-4.1-mini with plain glossary/progress guidance. RuleCheck 21/21, desktop/controller A–D and autoplay passed. Final human Link acceptance remains open. See [Quest controls](docs/QUEST_LINK.md), [test evidence](docs/TESTING.md), [top-down layout](docs/screenshots/submission_2026-12-13/layout_top_down.png) and [five real AI replies](docs/AI_EXAMPLES.md).

A short VR experience about the 2026 Nobel Prize in Physiology or Medicine (Deisseroth, Hegemann, Nagel): light-gated ion channels and optogenetics.
The learner does a **causal experiment** (prediction, light test, control mouse, conclusion) with a lab partner whose answers come from a small knowledge graph.
It is a **simplified educational model**, not a map of a real brain. No surgery, injections or shocks are shown. Blue light always means "activate".

Made by Bushra (solo student project, CS732). Code written with Claude Code; see `docs/AI_ASSISTANCE.md` for who did what.

## What is in it
| Scene | What you do |
|---|---|
| `CausalLabBench` (the lab bench, new 2026-11-29) | The same lab as a bright room with physical tools: turn the light dial (off / blue / amber), ring the tone bell, drop a prediction card in the slot, touch a chamber to choose the learned or the control mouse, point the right controller at a highlighted group and pull the trigger (the wand only draws the recorded test beam). The evidence board fills itself, the partner orb talks, a yellow arrow shows the next tool. Build it with the menu Tools / Light Switch / Build / Build Lab Bench. |
| `CausalLab` (the classic version, kept as the fallback; opens with a start screen) | Find which cell group stores the fear memory. 4 cell groups, 8 light tests, a normal mouse and a control mouse, then a 3-screen claim form. Stage B adds a tone and an amber silencing light. A guided mode shows the next step. Fire with the FIRE button or by aiming the light wand at a group. |
| `Neuron` | Grab the light wand, turn the dial (5 / 10 / 20 / 30 pulses per second); every blue pulse sends a spike along the axon. Live trace on a panel. |
| `Gate` | Shine the wand on a membrane channel: the two halves open and ions stream in. |
| `Algae` | A swarm swims toward the wand light. |
| `Foundation`, `ModelPreview` | Development scenes (rig and environment, model preview). |

## Requirements
- Unity **6000.6.4f1**, Universal Render Pipeline, XR Interaction Toolkit 3.6.1 (already in the project).
- Windows PC for the demo and the video. The Quest (2/3) target is the design goal; the Quest build has **no AI partner** (see below) and was not fully tested (see `docs/TESTING.md`).

## Run it
1. Open the folder in Unity 6000.6.4f1.
2. Open `Assets/_Project/Scenes/CausalLabBench.unity` (the lab bench) or `CausalLab.unity` (the classic version) and press Play (the XR Device Simulator and Demo Mode are on in the Editor). In the bench scene the Demo Mode keys are the same, so you can play it without the tools: `J` / `K` card, `B` / `N` / `L` light, `O` bell, `M` chamber, `U` wand, `Enter` claim, `P` autoplay.
3. In CausalLabBench, approach or trigger the entrance crystal ball to play the story; B/Space skips. Follow the floor path to the bench, place a prediction card, then point the right controller at a group and trigger. On desktop click the group or press 1–4. The classic CausalLab retains its original Start/wand controls.

### Demo Mode keys (Editor and desktop only; compiled out of headset builds, off when a headset is active)
`P` = 60-second autoplay for recording, `F4` = reset / restart, `F1` = hide the key hint, `F2` = next camera view, `F3` = hide the simulated controllers,
digits = pick a group or dial setting, `Enter` / `F` / `J` / `K` = scene actions, `U` = aim the wand at the selected group. The on-screen hint lists the keys of the current scene.

## Optional: AI lab partner (OpenRouter)
By default the partner is **offline** (knowledge-graph walks and sentence templates, always available). To let a language model word the answers:
1. Create an OpenRouter key yourself. **Never put it in the project, a scene or git.**
2. Set the environment variable `OPENROUTER_API_KEY` (or put the key alone in `%USERPROFILE%\.lightswitch\openrouter.key`), then restart Unity.
3. Optional: set `OPENROUTER_MODEL` (default `openai/gpt-4.1-mini`).

Rules the code enforces: the rules R1 to R14 in `ReasoningDiagnosis` are the only judge, the model never decides correctness; it only rephrases the scaffold question and answers partner questions from the facts the code sends (`GroundingFacts`: relevant `kg.json` facts plus the learner's test results); replies are cut to 2 sentences and checked so they cannot name the answer; on no key, no network, an error or an 8 s timeout the offline partner answers. The panel title shows "(AI)" or "(offline)". No personal data is sent.
Keys: F1 / 6 hint, F2 / 7 reset view, F3 / 8 hand models, 5 classic buttons, . type a question to the partner. On the desktop the simulated controller models are hidden in the bench scene (F3 shows them). The bench uses one design system: Inter (font, OFL) and Lucide (icons, ISC), both in `Assets/ThirdParty/` with their licences; the story intro hides everything that is not part of the current beat. The bench opens with a short story (about 55 s): press Space or the Skip button to skip it, I or the board button "Replay intro" to see it again. While the claim form is open the keys 1-5 pick an answer, Enter is Next/Submit and Backspace is Back; F2 resets the view. Check the bench with **Tools / Light Switch / Bench Self Test** (Play mode in the bench scene). Check the AI with the menu **Tools / Light Switch / Run AI Tests** (prints model, prompt, reply, filter decision and PASS/FAIL in the Console). **Tools / Light Switch / Check Diagnosis Rules** re-runs R1 to R14 without a scene.

## Project layout
- `Assets/_Project/` : all our work (Scenes, Scripts, Art, Data, Prefabs, Shaders). The template's sample folders are untouched.
- `Assets/_Project/Data/kg.json`, `qa_presets.json` : the knowledge graph and the preset partner questions.
- `art_source/` : Blender scripts and source file for the hero models.
- `docs/` : `DEVLOG`, `DECISIONS`, `ARCHITECTURE` (with diagrams), `TESTING`, `ASSET_CREDITS`, `AI_ASSISTANCE`, `NEXT_STEPS`, and `screenshots/`.

## Ethics and privacy
The Causal Lab can write an anonymous local log of the learner's steps. Using that log with real students needs **ethics approval and informed consent first**. The log never leaves the computer. With the AI partner on, the text of the partner question and the lab facts go to OpenRouter and the chosen model provider; nothing that identifies a person is sent.

## Credits
Third-party material (Unity template and packages, the NeuroMorpho.Org neuron NMO_113909 under CC BY 4.0, cited papers) is listed with licences in `docs/ASSET_CREDITS.md`.
Science sources: Nagel et al. 2003; Boyden et al. 2005; Zhang et al. 2007; Chow et al. 2010; Liu et al. 2012; Tovote et al. 2016; Nobel Prize press release (5 October 2026). Details in `docs/ASSET_CREDITS.md`.


## Baseline before visual polish (2026-12-02)

Codex verified Editor compilation status, RuleCheck 21/21, Bench Self Test 25/26 (known second-bell check), full autoplay Success and Play mode stopped. No redesign. See [test evidence](docs/TESTING.md#controlled-polish-baseline-2026-12-02-codex-pc-editor), [visual ownership / proposed workflow](docs/ARCHITECTURE.md#visual-ownership-audit-before-polish-2026-12-02), and the latest checkpoint at the end of [NEXT_STEPS](docs/NEXT_STEPS.md). Assistant UI exception and manual/Quest tests remain open.


## Latest submission work — 2026-12-12

Cleanup checkpoint: bdd530e / pre-polish. Current bench has Kimi visuals, persistent material/lighting settings, right-hand Quest Link comfort controls, a fixed left-end tutor, plain claim choices and an entrance crystal-ball story. See docs/QUEST_LINK.md for controls and the human test checklist; docs/TESTING.md distinguishes scripted checks from headset acceptance. The old CausalLab, Gate and Neuron scenes remain preserved. Arabic is deferred. Do not use old pending-Priority-4 or Assistant-package notes as the current status.
