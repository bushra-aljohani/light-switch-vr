# Development Log

Dated progress log. One entry per phase: what was built, files changed, problems and fixes.

---

## 2026-11-22 — Phase 0: Project inspection and plan

**Goal:** Read the brief, inspect the project, propose a plan. No project changes.

**What was done**
- Read `CLAUDE.md` (project brief).
- Inspected the Unity project: version, packages, scenes, template folders.
- Proposed a phased plan (Phases 1–7) and asked two questions.

**Findings**
- Unity 6000.6.4f1, URP 17.6.0, XR Interaction Toolkit 3.6.1, OpenXR 1.18, Meta OpenXR 2.6.1.
- TextMeshPro essentials already imported.
- Only template scenes exist: `SampleScene` (VR template lab room, in Build Settings) and `BasicScene` (almost empty).
- `Assets/_Project/` did not exist. The project was not a git repository.
- The XR Device Simulator is not imported. It ships as a sample inside the XRI package.
- Blender MCP was not available at this point.

**Files changed:** none.

**Problems and solutions**
- A first file search ran over `Library/` and returned about 50,000 files. Fixed by searching `Assets/` only.

**Decisions made with Bushra** (details in `DECISIONS.md`)
- Reference the template's XR Origin prefab instead of building a rig.
- Keep `SampleScene` untouched; remove it from Build Settings once the hub exists.

**Follow-up requirements added after Phase 0**
- Documentation section added to `CLAUDE.md`; these `docs/` files are updated every phase.
- Use the Unity plugin skills for all Unity work.
- Blender MCP is now connected: use it for Phase 2 instead of the procedural fallback. Poly Haven and Poly Pizza are allowed (log each in `ASSET_CREDITS.md`). AI model generation services are not allowed.
