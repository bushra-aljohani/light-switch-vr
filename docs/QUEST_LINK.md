# Quest 3 through Meta Quest Link

Use PC VR, not an Android build. Enter Meta Quest Link and keep the headset awake before Play in CausalLabBench. Standalone OpenXR and installed Oculus Touch / Meta Quest Touch Plus profiles are reused; controller input takes priority over optional hand tracking. Simulator is disabled only while a real headset is active. No installation or system/security changes.

Spawn is 1.2 m in front of the entrance crystal ball, facing it; bench behind. Ball is 3 m behind bench centre near the opposite wall ([top-down proof](screenshots/submission_2026-12-13/layout_top_down.png)). Idle shows only pedestal/ball/touch hint. Approach within 1 m or point and trigger: screen grows, plays the 72 s story video and two lab cards, then shrinks and reveals the path around to the bench. B skips; Replay is visible during playback; leave and return to replay afterward. Audio from the video is off.

| Right controller | Action |
|---|---|
| A | Stand/sit comfortably, calibrate eye height to 1.6 m; repeat anytime |
| Stick left / right | Snap turn 30 degrees (no modifier) |
| Hold stick forward, then release | Aim teleport arc, then travel |
| Grip | Grab/release prediction cards or dial |
| Normal UI ray + trigger on highlighted group | Select AND run test; prediction card still required |
| Trigger on UI / fingertip | Press/poke buttons, claim, keyboard and bell |
| B during story | Skip and reveal path |

The wand is visual only and stays on its holder: its beam animates toward the recorded group. Do not grab/aim it. Both the group highlight and evidence board should match the letter under the normal pointer. Signal propagation may light other groups afterward. Desktop: click group or keys 1–4, J/K prediction, B/N/L light, Space skip, I replay, P autoplay. Desktop U is only a recording shortcut and is disabled in a headset.

After the story/Skip, read “Your lab bench is behind you. Turn around.” Follow the lit floor path or press Go to bench to teleport to the approach facing the board. The directions are fixed in the room and disappear at the bench. A small travel plate is on the pedestal. Continuous stick movement is disabled in this checkpoint; room-scale walking, floor tracking and stable calibration offset remain. F5 calibrates; comfort panel near the bench offers native floor and seated +0.4 m. No camera glides in VR. Everything is usable with the right hand. Claim appears close at chest height; tutor stays at the left-end stand, one message until Got it with queued-message count. What should I do next? gives progress-based method guidance without the final answer group.

## Acceptance status

Fresh controller simulator UI A:A/B:B/C:C/D:D, desktop clicks/keys, video/full cards, RuleCheck21 and autoplay Success passed. Bushra reports selected-group lighting and ball placement are good in headset. A full human A–D sequence and final travel/AI/claim checks, Left Eye screenshots and focused Link fps remain pending. Prior approval of fixed tutor and clearer claim wording is retained. Test movement/teleport height and right-hand keyboard/buttons. Refresh=72 Hz alone does not prove sustained 72 fps. Historical second-bell Self Test issue remains open (25/26).

Rollback checkpoint: pre-polish (bdd530e); preserve current work before any rollback. No pre-travel, no Android build, no Arabic/new packages. Do not reset unrelated files.
