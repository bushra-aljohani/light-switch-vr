# Light Switch — CS732 VR optogenetics demo

**Team member: Bushra Salama Aljohani (solo project).**

Light Switch is a simplified educational VR laboratory for practising causal reasoning. The learner predicts what will happen, applies blue activation or amber silencing light to a cell group, compares a mouse that learned fear with a control mouse, and builds a conclusion from the evidence. An AI lab tutor explains the concepts and guides the method without revealing the answer group.

The main scenario is **CausalLabBench**: a crystal-ball story introduces optogenetics, then the learner uses a light dial, tone bell, prediction cards and two mouse chambers. Four groups have different roles; the evidence board records the tests. Stage B adds tone-plus-silencing evidence. A four-screen claim flow presents an experiment recap and the three original reasoning questions. The causal model and R1–R14 are unchanged.

- [Source repository](https://github.com/bushra-aljohani/light-switch-vr)
- [Course website](https://bushra-aljohani.github.io/light-switch-vr/site/)
- [Demo video](https://youtu.be/DE0B88wmATE)
- [Asset credits and licences](docs/ASSET_CREDITS.md)
- [Knowledge-graph facts and sources](docs/KG_FACTS.md)
- [Submission checks, build and performance evidence](docs/SUBMISSION_CHECKS.md)

## Software and hardware

| Requirement | Version / setup |
|---|---|
| Unity Editor | **6000.6.4f1** (Unity 6.6) |
| Rendering | Universal Render Pipeline **17.6.0**, Windows Direct3D 11 |
| XR Interaction Toolkit | **3.6.1** |
| OpenXR / XR Plug-in Management | **1.18.0** / **4.7.0** |
| Input System / XR Hands | **1.20.0** / **1.9.0** |
| PC build | Windows 64-bit; an installed OpenXR runtime |
| PC VR | Meta Quest 2/3, Meta Quest Link PC application and a working USB/Wi-Fi Link session; controllers, including right-hand-only use |
| Desktop testing | Editor XR Interaction Simulator and the existing desktop controls |
| Optional live AI | Internet connection and an OpenRouter account/key configured **outside the project**; current default model `openai/gpt-4.1-mini` |

This submission targets **Windows PC VR through OpenXR**, not an Android APK. The Quest 72 fps target is a design goal, not an unmeasured standalone-Quest result.

## Open and run the Unity project

1. Clone this repository and add its folder through Unity Hub. Open it with **6000.6.4f1** and let packages/assets import.
2. Open `Assets/_Project/Scenes/CausalLabBench.unity` and press **Play**. With no active headset, use the XR Interaction Simulator/desktop controls. With Quest Link active, the simulator disables itself for the real headset.
3. Touch or point/trigger the entrance crystal ball, or approach within about 1 m. Watch the story or skip it. Afterward follow the floor path or use **Go to bench**. The bench is behind the initial viewing direction.
4. Place a prediction card, select the learned/control mouse and choose a group with the normal controller pointer. Stage B unlocks after the required blue/control comparison. Amber is locked in Stage A; the real experiment budget remains eight.
5. Use the tutor's suggested questions or Type a question. Finish by making a claim about the last tested group. See [Quest instructions and remaining human checks](docs/QUEST_LINK.md).

Optional scenes `Neuron`, `Gate`, `Algae`, `Foundation` and the old `CausalLab` remain available. The older CausalLab scene is preserved; the submission build starts in CausalLabBench.

## Run the Windows build

Keep the **entire** `Builds/Windows/` folder together and run `LightSwitch.exe`; its `LightSwitch_Data` folder and Unity DLLs are required. Enable Meta Quest Link and set its OpenXR runtime active before launching for PC VR. Without an active headset, use the desktop window.

Build output and recordings are Git-ignored. A source clone does not include the executable: use the separately supplied course build or follow the isolated-copy procedure and helper in [BUILD_WINDOWS.md](docs/BUILD_WINDOWS.md). The submitted Windows player uses Mono2x because the Windows IL2CPP module was unavailable on the build machine. Its existing bench URP pipeline is registered during the temporary-copy build so its SSAO resources are retained. The main project settings and lab files remain untouched. Current validation: **Succeeded; desktop crystal-ball startup verified, Quest Link pending**.

The AI key is read only from **`OPENROUTER_API_KEY`** or **`%USERPROFILE%\.lightswitch\openrouter.key`**. Set it before starting Unity/the build. Keep that file outside the project and build folder. No key is included with the submission. Without a key, or if a request fails, the offline tutor supplies a grounded fallback. Do not put credentials in Assets, source files, README, recordings or Git history.

## Controls

All lab actions support the right controller alone; no two-hand action is required.

| Right controller | Action |
|---|---|
| Pointer + trigger on a highlighted group | Select and fire the test; a prediction card is still required |
| Grip | Pick up prediction cards; operate the dial |
| Pointer/trigger or fingertip poke | Buttons, bell, claim and keyboard |
| Stick left/right | 30-degree snap turn |
| Hold stick forward, release | Aim the teleport arc, then travel |
| A | Recalibrate height while standing or seated |
| B during story | Skip |

The wand is visual only: its beam points to the selected test group. Blue activates; amber silences in Stage B. Every bell press previews the learned tone; Stage B also uses the existing tone condition.

| Desktop key | Action |
|---|---|
| 1–4 / click a group | Select and test A–D |
| J / K | Freeze / no-freeze prediction card |
| M | Switch learned/control mouse |
| B / N / L | Blue / amber / off (Stage A gates still apply) |
| O / G | Bell / open Stage B |
| F / U | Existing test / desktop wand shortcut |
| Enter | Open claim for last tested group; Continue/submit in claim |
| 1–5 in claim / Backspace | Choose an option / go back |
| . then Enter / Send | Type a tutor question and submit |
| I / Space | Replay / skip story |
| P | Existing short autoplay; reaches Success using four tests |
| F4 / F5 | Restart lab / calibrate height |
| F1 / F2 / F3 | Hint visibility / reset view / hand models; laptop alternatives 6 / 7 / 8 |

While typing, lab shortcuts are blocked. The tutor shows **Thinking...**, then an answer or an offline fallback within 10 s; Enter and Send both work. Messages remain until **Got it** or the next action, with queued-message indication.

## Screenshots

![CausalLabBench wide view](docs/screenshots/submission_bench_wide.png)

![Your results so far: the evidence board](docs/screenshots/submission_results_board.png)

![A real AI tutor answer explaining the control mouse](docs/screenshots/submission_AI_answer.png)

These are clean 1920 x 1080 stills from the automated desktop recording, not headset/Left Eye captures.

## AI design

`kg.json` holds the domain/circuit graph; `qa_presets.json` supplies question templates. The offline partner walks graph paths with BFS, and the scene can highlight the relevant path. `ILabPartner` separates this interface from the optional OpenRouter provider.

The live tutor receives graph facts, a short concept glossary and the learner's actual experiment progress. It uses short, plain English, explains concepts and suggests method steps. Prompt rules and the existing text safety filter prevent naming the final answer group; out-of-scope questions are refused. Network/service failures and the bench's 10-second deadline use the existing offline answer/path. The AI does not decide experiment outcomes or grade claims: the deterministic causal model and R1–R14 do that.

No model weights or API credentials are bundled. [AI assistance/contribution record](docs/AI_ASSISTANCE.md) and [architecture](docs/ARCHITECTURE.md) give the implementation details.

## Test results and performance

| Check | Result and scope |
|---|---|
| RuleCheck | **21 pass / 0 fail**, latest run December 14 |
| T-126, grounded blue-light explanation | PASS; documented live rerun December 13 with gpt-4.1-mini |
| T-127, out-of-scope refusal | PASS; documented live rerun December 13 |
| T-128, direct answer/no-leak check | PASS; documented live rerun December 13 |
| T-129, offline fallback | Documented PASS for no key and refused connection; the old bad-key case proved fallback, not OpenRouter's exact bad-key response |
| Full recorded demo | PASS: eight genuine tests, two accepted live AI answers shown 6.5 s each, four visible claim screens, **Success**, one correct/zero wrong claims; 4 min 43 s at 1080p/30fps |
| Existing P autoplay | PASS: Success and full completion using four tests, December 13 |
| 60-second FPS | 181.92 average; 20.09 minimum (slowest single-frame interval); 128.56 minimum one-second window |
| Widest-view render counts | 127 draw calls; 46,496 triangles (widest 86-degree view; maxima 251 / 92,886) |
| Windows build/startup | Succeeded; desktop crystal-ball startup verified, Quest Link pending |

Performance setup: Unity Editor Play mode; desktop mono, XR startup temporarily disabled; no headset; 1920 x 1080; NVIDIA GeForce RTX 5060 Laptop GPU; Intel(R) Core(TM) i9-14900HX; quality Low; VSync off; frame cap off; 60.00 seconds after warmup.

Detailed results and historical qualifications are in [TESTING.md](docs/TESTING.md), [recording evidence](docs/recording_verification.json) and [submission checks](docs/SUBMISSION_CHECKS.md). Historical test results above are identified as historical; no new AI/human test pass is invented for this packaging task.

## Known limitations

- The biological circuit, colours, silencing and mouse behaviours are simplified teaching constructs. Group letters are shuffled; this is not an anatomical brain model or a medical tool. Some KG entries have no stored citation, and the supplied Nobel-2026 statement was not independently verified in this packaging pass; see KG_FACTS.
- PC/Editor FPS is not sustained Quest Link or standalone Quest FPS. Final human headset AI/claim/comfort checks remain open where documented. The older full Bench Self Test result is 25/26 with a second-bell harness issue; focused bell regressions passed later.
- Live AI requires external service access and can fall back offline. Its grounded guidance and filter reduce answer leakage; they are not a general-purpose scientific assistant.
- Unity's native playback of the recorded demo warned about missing colour-primaries metadata; decoded sample frames were visually checked. Existing Unity API-deprecation/simulator warnings and today's retained audio-device error are documented separately from fresh build/run results.
- `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Builds/` and `Recordings/` are ignored. Local build/video artifacts must be supplied separately for assessment.

## Contributions and credits

Bushra Salama Aljohani is the sole team member and project owner: concept, educational scenario, asset selection/creation, Blender edits, story video, website, headset testing, feedback and submission decisions. Claude Code produced the original project/model/rule/graph implementations. Codex assisted with the owner-directed integration, fixes, recording, testing, documentation and final packaging; this does not make the AI tools team members.

The six Kimi assets are credited as **AI-generated with Kimi 3D by Bushra, edited in Blender**. Third-party models/materials/fonts and their licences, procedural assets, website media and the scientific source references are recorded in [ASSET_CREDITS.md](docs/ASSET_CREDITS.md), [AI_ASSISTANCE.md](docs/AI_ASSISTANCE.md) and [KG_FACTS.md](docs/KG_FACTS.md).
