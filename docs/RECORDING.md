# Automated submission recording

The Editor-only recording tool plays the existing lab. It does not rebuild or save scenes, change layout, alter the eight-test budget, or replace causal rules, AI grounding or experiment records. The MP4 is labelled **Automated demo run**.

## Record again

1. Stop Play mode. Keep the existing OpenRouter credential configured outside Assets; do not put a key in this repository.
2. Choose **Tools > Light Switch > Recording > Record submission demo**. Leave Unity running until Play mode stops automatically. A rehearsal menu runs the same sequence with shorter pauses and no movie.
3. Find the timestamped folder under `Recordings/`. It contains `Light_Switch_Automated_Demo.mp4`, six PNGs in `Stills/`, and `manifest.json` with actual trial outcomes, timestamps and live reply metadata.

Unity Recorder **5.1.8** captures the Game view at **1920 x 1080, 30 fps**, H.264 High, custom 20 Mbps target, with lab audio. Output is ignored by Git. The camera stays at 1.6 m and eases slowly between tools, board and tutor; simulator/controller overlays are hidden for capture. These camera changes exist only during the recording Play session. Standalone XR startup is temporarily disabled for desktop capture and restored afterwards, along with the previous Play-start scene.

## Run sequence

- Crystal ball activation, approximately the first 20 seconds of Bushra's story video, then the two existing scientist/mission title cards. The source video remains unchanged.
- Slow turn to the bench. Ask the visible blue-light suggested question using the real provider; keep the accepted answer visible for at least 6 seconds.
- Predict and run blue-light learned-mouse tests on A, B, C and D, then control-mouse tests on the two groups that actually caused freezing. Show the result and evidence board after each test.
- Ask the visible control-mouse question using the live provider, again holding the reply for at least 6 seconds.
- Open Stage B; ring the bell; run the required tone-only/light-off baseline, then amber on the memory group. These are tests seven and eight, preserving the existing evidence checks.
- Open the claim for the last tested group. Show the four approved screens, choose Both, Yes and the memory role, and finish on Success.

Normal group/button input uses the existing simulator/controller ray. Existing desktop shortcuts place cards, switch mice, enter Stage B and answer the claim. No trial history or Success result is inserted directly. Live-model failure, wrong target or an unexpected result stops the run and retains the incomplete take; offline replies are never passed off as live answers.

## Output and verification

Final movie: `Recordings/Light_Switch_Submission_2026-12-13_201409/Light_Switch_Automated_Demo.mp4`.

Duration **4 min 43.233 s**; **276,930,548 bytes** (about 277 MB), 8,497 video frames at 30 fps, 1920 x 1080 H.264, stereo AAC at 48 kHz. Six stills are in that folder's `Stills/`. Both actual gpt-4.1-mini answers were accepted and visible for 6.5 s each; costs were $0.0002932 and $0.0003252. The run ended Success with eight tests, one correct claim, zero wrong claims and two questions.

PASS: compilation, final RuleCheck **21/21**, existing P autoplay **Success at four tests and full completion**, six PNG dimensions and visual review, and five decoded MP4 samples including the ending. No Editor UI or simulator HUD remains in the movie. Post-playback Console: **0 errors / 5 warnings**; final compilation: **0 errors / 19 existing API-deprecation warnings**. Scene/runtime source audit is unchanged against a2d4e1d; old CausalLab also matches handoff-claude. Play is off, auto tick off and Standalone XR startup restored. See [machine-readable evidence](recording_verification.json).

Playback note: Unity's Windows decoder warns that Recorder output has unknown colour primaries and uses its default. Sampled playback decoded successfully and looked consistent with the stills. Existing eye-tracking/simulator haptics warnings remain. No ffmpeg fallback was needed; incomplete probes/rehearsals were retained.

The six stills are crystal ball, bench wide, blue-light test, results board, live AI answer and Success. They are clean 1920 x 1080 camera captures without simulator HUD or the recording label. This desktop video does not establish headset comfort or Quest Link performance.
