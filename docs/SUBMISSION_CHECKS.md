# Final packaging checks — 2026-12-14

## Windows player

`Builds/Windows/LightSwitch.exe` built successfully for Windows x86-64 with OpenXR enabled. Unity reported **0 build errors and 495 warnings**; the warnings are existing Unity/package API or shader-variant warnings. Build size was 182,805,398 bytes. Startup was verified by launching the player and visually inspecting its rendered room/crystal-ball view. The OpenXR runtime was Oculus 1.208.0, but `XR_ERROR_FORM_FACTOR_UNAVAILABLE` was logged because no headset was active. Headset launch/interaction remains a manual Quest Link check. There is no key in the player; the source reads the key from the documented environment variable or the user's profile file.

Build detail and the reproducible helper are in [BUILD_WINDOWS.md](BUILD_WINDOWS.md).

## Performance sample

Measured in Editor Play mode for 60.003 seconds after a 5-second warm-up (10,916 frames): average **181.92 FPS**; slowest individual frame **20.09 FPS** (49.78 ms); lowest one-second window **128.56 FPS**. The one-frame minimum was a short capture/render hitch and is reported as measured, not hidden. Setup: Windows desktop, no headset, Unity 6000.6.4f1, NVIDIA GeForce RTX 5060 Laptop GPU, Intel Core i9-14900HX, Direct3D 11, Game view 1920×1080, Low quality, BenchLinkURP, VSync and frame cap off, static widest 86° view. This is not a Quest Link or standalone Quest performance result.

Steady widest-view sample: **127 draw calls, 46,496 triangles**. The initial sample immediately after the screenshot capture had 251 draw calls / 92,886 triangles; the remaining 10,915 samples were 127 / 46,496. Report the capture-boundary peak as well as the steady count.

## Regression and preservation

- RuleCheck: **21/21**, 0 failures, December 14.
- Bench autoplay: previously verified to reach Success at four tests; historical result dated December 13. This packaging pass did not change the lab logic.
- AI tests T-126–T-128: documented live-model passes December 13. T-129 documents offline fallback behavior; the exact service response to an invalid real credential was not newly verified.
- Full recorded demo: 4:43, 1080p/30 H.264, two real live tutor responses, all claim screens and Success. See [recording verification](recording_verification.json).
- Old `CausalLab` scene, knowledge graph, causal model, R1–R14, AI partner implementation, package configuration, and project settings were not intentionally changed for packaging. Existing local Inter SDF generated/modified assets and `docs/HANDOFF_Light_Switch_CS732.md` were present beforehand and excluded from the submission commit.
- The source Editor's unsaved Foundation and CausalLabBench states were preserved. No Console clear, destructive Git command, credential deletion, or security-setting change was used.

## Repository, site, and secret scan

The repository uses the standard Unity ignores for `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Builds/`, and `Recordings/`, plus common generated files and credential files. A pattern-based scan covered tracked and non-ignored untracked files and every local Git blob/commit/tag object, including unreachable objects. A supplementary scan covered ignored non-generated source/config files and the supplied website archive. A separate final scan covered the Windows player output. **No credential findings** were reported. The scan records locations/types only and does not print matched values. See [secret scan scope](SECRET_SCAN.md).

GitHub Pages is configured from `main` / `docs`; the live `/site/` page and its stills/story media returned HTTP 200 (the MP4 range probe returned 206). Site and repository links are in [README](../README.md).

## Remaining manual checks

Use Quest Link to launch the Windows player and check right-controller locomotion, bench interaction, claim flow and live/offline tutor. Editor/desktop performance does not establish headset comfort or Quest frame rate. The human checks already listed in [QUEST_LINK.md](QUEST_LINK.md) remain the acceptance checklist.

