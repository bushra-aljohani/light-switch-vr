# Project brief: "Light Switch" — VR optogenetics demo (CS732)

You are building a **demo** of a Unity VR educational experience for a meeting with a neurologist and a
faculty member. The demo must show *how the experience will feel*, not every final feature.
Owner: Bushra (solo student, beginner in Unity). Explain what you do in plain language.

## The idea in one paragraph
The 2026 Nobel Prize in Physiology or Medicine (Deisseroth, Hegemann, Nagel) was awarded for
light-gated ion channels and optogenetics: a light-sensitive algal protein (channelrhodopsin-2)
that, when put into nerve cells, lets scientists switch those cells on with blue light and test
*causal* links between cells and behaviour. Existing VR neuroscience tools are mostly guided
anatomy tours. Our novelty: the learner **does causal experiments** (hypothesis → light
intervention → control condition → conclusion), helped by an AI lab partner whose answers are
grounded in a small **knowledge graph** and whose reasoning path is shown in the scene.

## Hard constraints
- Unity 6000.6.4f1, URP, XR Interaction Toolkit (VR template already in this project).
- Target: Meta Quest 2/3 at 72 fps. Test in Editor with the **XR Device Simulator**.
- Performance budget: ≤ 150 draw calls, ≤ 500k triangles per scene, bloom used sparingly
  (Quest-friendly settings), baked or simple lighting, GPU-instanced particles.
- Comfort: teleport locomotion + snap turn; world-space UI at 1.5–2 m, large readable text
  (TextMeshPro); no forced camera motion.
- Never put API keys or secrets in the project. The AI partner in this demo runs **offline**
  (deterministic knowledge-graph mode). An LLM backend comes later.
- Do not edit files inside `Packages/` or the template's sample folders. All new work goes in
  `Assets/_Project/` (Scenes, Scripts, Art/Models, Art/Materials, Audio, Data, Prefabs).
- Scientific honesty: label it "simplified educational model". Do not show surgery, injections
  or electric shocks. Blue light = activate (ChR2 lets positive ions in → nerve signal).

## Visual direction (must NOT look like the default lab template)
"Bioluminescent microscopic world": deep navy/black background, soft volumetric-looking fog,
emissive cyan and blue light as the hero colour, warm orange-red for ions (+), subtle bloom,
floating dust particles for depth, smooth organic shapes. Calm, scientific, beautiful.
**Exception, scene `CausalLabBench` (D-076, Bushra's redesign):** a bright, clean lab room (light grey walls and floor, HDR and soft bloom) with a bench of physical tools. The glow rule is unchanged: resting things never emit; only active things do (lit group, beam, wand tip, active dial marker, ringing bell, speaking partner orb, guide arrow). Blue = activate, amber = silence. The other scenes keep the dark look.
Use one shared colour palette (define it in a ScriptableObject `Palette`). Replace the template's
grey room and props in our scenes.

## Demo content (build in this priority order)
1. **Foundation**: `_Project` folders, palette, post-processing volume, environment (dark void
   with fog + particles), XR rig with teleport, a reusable world-space info panel, an audio
   manager with spatial audio sources, controller haptics helper.
2. **Scene "Neuron" (Deisseroth 2005)**: one large glowing neuron. The player grabs a light
   wand and turns a dial (5 / 10 / 20 / 30 pulses per second). Each blue pulse triggers a spike:
   a light wave travels along the axon, a crackle sound plays from the neuron, the controller
   vibrates. Show a live trace line on a panel (like the Nobel figure).
3. **Scene "Causal Lab" (core novelty)**: a small circuit of 6 cell groups (nodes) connected by
   glowing pathways, plus a "behaviour monitor" (a stylised mouse that walks, or freezes when the
   fear-memory group is active). Light budget = 5 tests. The player picks a group, fires blue
   light, watches the signal propagate along edges and the behaviour change. Before submitting an
   answer, the player must run the **control condition** (same group, mouse that never learned
   fear → no freezing). Success = correct group + control done; failure = budget runs out.
   Results screen: correct/incorrect decisions, tests used, AI questions asked, Restart.
4. **AI lab partner (offline mode)**: knowledge graph in `Assets/_Project/Data/kg.json`
   (nodes: scientists, proteins, organisms, experiments, cell groups, behaviours; edges:
   discovered, expressed_in, activates, projects_to, causes). A floating panel with 4–6 preset
   questions (e.g. "Why did the mouse freeze?", "Why do we need the control mouse?"). Answers come
   from graph traversal (BFS path) + template sentences, and the path is highlighted in the scene.
   Design an interface `ILabPartner` so an LLM backend can replace it later.
5. **Scene "Gate" (Nagel)**: membrane patch with one channel (two halves). Shine the wand on it →
   halves open, ion particles stream in, current trace drops, sound + haptics. Light off → closes.
6. **Scene "Algae" (Hegemann)** (only if time allows): algae swim toward the wand's light.
7. **Intro + navigation**: title, objective, controls, buttons to enter each scene, return to hub.

## 3D assets (Blender, only if the Blender MCP tools are available)
Make only these hero assets, low-poly, clean topology, real-world-agnostic scale, exported as
FBX to `Assets/_Project/Art/Models/`:
- `Neuron.fbx` (soma, 5–7 dendrites, long axon with a few branches; ≤ 8k tris)
- `Channel.fbx` (channel protein as two separate halves so Unity can animate open/closed; ≤ 3k tris)
- `Algae.fbx` (oval cell, two flagella, separate eyespot mesh; ≤ 4k tris)
- `Mouse_Stylised.fbx` (simple stylised mouse; ≤ 6k tris; a separate idle/walk is optional)
Materials are made in Unity (emissive URP). If Blender is not available, build simple
procedural meshes in Unity instead and tell Bushra.

## How to work (very important — the owner has a limited usage budget)
- Work in **phases**. At the end of each phase: stop, list the files you created/changed, say how
  to test it in the Editor, report console errors, and **wait for Bushra's approval** before the
  next phase.
- Keep each change small. Prefer prefabs and reusable scripts. No large refactors.
- Initialise git with a Unity `.gitignore` in phase 1 and commit at the end of each phase.
- If something fails twice, stop and explain instead of retrying.

## Phase plan
- Phase 0: read this file, inspect the project, propose a short plan. No changes yet.
- Phase 1: Foundation (item 1).
- Phase 2: Blender hero assets (or procedural fallback).
- Phase 3: Scene "Neuron".
- Phase 4: Scene "Causal Lab" + AI partner offline mode.
- Phase 5: Scene "Gate".
- Phase 6: Intro hub + polish + a 90-second recording path for the demo video.
- Phase 7 (optional): Scene "Algae".

## Documentation (for the final report)
Update these files in docs/ at the end of every phase, before the commit:
- docs/DEVLOG.md: dated progress log (phase, what was built, files changed, problems and how they were solved).
- docs/DECISIONS.md: each design/technical decision, the reason, and alternatives considered.
- docs/ARCHITECTURE.md: scenes, main scripts and how they connect, with a Mermaid diagram.
- docs/TESTING.md: test cases (ID, steps, expected, actual, pass/fail), at least 3 AI partner tests, performance numbers (fps, draw calls, triangles), usability notes.
- docs/ASSET_CREDITS.md: every third-party asset with source and license ("procedurally generated" for ours).
- docs/AI_ASSISTANCE.md: honest record of what Claude Code produced vs. what Bushra did.
- At the end of each phase, tell Bushra which screenshots to take and save them as docs/screenshots/phaseN_description.png.
Clear English, short sections, no filler.

## Standing rules from Bushra's reviews (apply to every scene)
- **Demo Mode in every scene** (Editor/desktop only, compiled out of Android/headset builds, off if a headset is active). Make a small subclass of `Core/DemoMode.cs` (example: `Neuron/NeuronDemoMode.cs`) with: scene keys, an on-screen key hint, `R` = reset, `P` = 60-second autoplay for recording the demo video (with the slow camera move), `F1` = hide the hint. Add it with the scene builder. Test the keys and the autoplay.
- **Light carries meaning:** resting things never glow; only active things (spikes, lit cells, wand tip and beam) emit light. Blue is reserved for active light. Use the `LightSwitch/Organic` shader for everything (fresnel rim, translucent membranes). Controllers neutral grey, floor near-black, the mouse pale so it stands out.
- **Panels:** build with `InfoPanel` and `AddRow`; all buttons must be visible in the default view and clear of the simulated controllers; text readable at 1.75 m.
- **Self-check visuals:** after building a scene, capture a 1920x1080 screenshot with the screenshot tool (Play mode), look at it, and fix obvious problems before reporting.
- **After any Play-mode test, verify Play mode is really off** (read `Application.isPlaying`); it has been found on unexpectedly.
- **Never fill in or guess test results** that Bushra has not reported; mark them open.
- **Phase 4 checkpoint:** show `kg.json` and the full preset Q&A and wait for approval before wiring the AI partner.

---

# Current state (handoff from Claude Code, 2026-12-01; git tag `handoff-claude`)

## Rules for any agent
- Work only inside `C:\Users\Bushr\CS732_Final`. Do not touch other folders.
- No secrets in the repo. The AI partner reads `OPENROUTER_API_KEY` from the environment (or a file outside Assets). Never ask Bushra for the key and never write one into a file.
- Third-party assets: CC0 or clearly licensed only, in `Assets/ThirdParty/<source>/` with the licence file next to them and an entry in `docs/ASSET_CREDITS.md`. No third-party scripts or editor extensions (official Unity packages only).
- Keep the old scene `Assets/_Project/Scenes/CausalLab.unity` unchanged and working (opening it in the Editor re-serializes it: `git checkout -- Assets/_Project/Scenes/CausalLab.unity` afterwards).
- Visual QA before every report: screenshot, look at it, fix overlaps / cut-off text / hidden objects first.
- Update `docs/` (DEVLOG, DECISIONS, ARCHITECTURE, TESTING, ASSET_CREDITS, AI_ASSISTANCE, README, NEXT_STEPS) after each piece of work. Never fill in test results Bushra has not reported (mark them open).
- Do not start Priority 4 (room props) and do not tag `pre-travel` until Bushra says so.
- Unity CLI stays at beta.12 (never `unity self-update`).

## Scenes
- `Assets/_Project/Scenes/CausalLabBench.unity`: the current main scene (physical lab bench). Rebuilt by `Tools > Light Switch > Build > Build Lab Bench` (BenchBuilder.cs). Code is in `Assets/_Project/Scripts/CausalLab/Bench/`.
- `CausalLab.unity`: the older panel version (must stay as is). Also `Neuron`, `Gate`, `Foundation` and others.

## How to test
- `Tools > Light Switch > Check Diagnosis Rules` (RuleCheck): must say 21 pass, 0 fail.
- `Tools > Light Switch > Bench Self Test` (Play mode, CausalLabBench): 25 of 26 pass (known: second bell press, harness issue).
- `Tools > Light Switch > Run AI Tests` needs the key.
- Autoplay: key P in Play mode, about 52 s to Success (bench and old scene).
- Walk-through with simulated input: `BenchSimDriver` (Editor only, `Assets/_Project/Scripts/CausalLab/Bench/BenchSimDriver.cs`); see `docs/NEXT_STEPS.md`.

## Key map (Demo Mode, Editor/desktop only)
1-4 group, J/K prediction card, F fire, M chamber, B/N/L light blue/amber/off, O bell, G Stage B, U wand shot, Enter claim, T question, I story, P autoplay, F4 restart.
F1 or **6** hide hint, F2 or **7** reset view, F3 or **8** hand models, **5** classic button panel, **.** (full stop) type a question to the partner, Escape dismisses the partner. Tab is NOT used (the XR Interaction Simulator uses it). While the question box is open no other key is read.

## Status
RuleCheck 21/21, bench autoplay Success, old scene unchanged. Wide-view draw calls 122 (target 120, Editor numbers). See `docs/DECISIONS.md` D-089 to D-107 and `docs/TESTING.md` T-158 to T-192.
