# Design and Technical Decisions

Format: **Decision**, reason, alternatives considered.

---

## D-001 Work in phases with approval gates (Phase 0)
- **Decision:** Build in small phases; stop after each and wait for Bushra's approval.
- **Reason:** Limited usage budget, and a beginner owner who needs to understand each step.
- **Alternatives:** Build the whole demo in one pass (rejected: hard to review, costly to redo).

## D-002 Reuse the template's XR Origin prefab by reference (Phase 0)
- **Decision:** Reference the VR template's XR Origin prefab in our scenes instead of building a rig from scratch.
- **Reason:** It already has teleport, snap turn and controller setup tuned for Quest. Less work, fewer bugs. We do not edit the template files.
- **Alternatives:** Build a minimal rig from scratch (rejected: more work, easy to get input wiring wrong).

## D-003 Keep `SampleScene` untouched (Phase 0)
- **Decision:** Leave the template's `SampleScene` as is. Remove it from Build Settings once our hub scene exists.
- **Reason:** Brief says not to edit template sample content. Our scenes live in `Assets/_Project/Scenes`.
- **Alternatives:** Delete or edit it (rejected: breaks the "do not touch template" rule).

## D-004 Assemble scenes with code run through the Unity Editor connection (Phase 0)
- **Decision:** Build scenes and assets by running C# in the open Editor (Unity CLI `script eval`), not by hand-editing `.unity` or `.prefab` files.
- **Reason:** The Editor validates changes; hand-edited YAML can corrupt scenes. It also makes setup repeatable and saves Bushra's clicks.
- **Alternatives:** Hand-edit scene YAML (rejected: fragile); ask Bushra to click everything (rejected: slow for a beginner).
