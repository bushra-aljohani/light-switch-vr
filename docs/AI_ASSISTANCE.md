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
