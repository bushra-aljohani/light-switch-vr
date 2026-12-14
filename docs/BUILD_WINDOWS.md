# Windows PC VR build

The submitted player is `Builds/Windows/LightSwitch.exe` (Windows x86-64, Mono backend, OpenXR enabled). Keep the entire generated folder together. The Windows IL2CPP module was not installed on the build machine, so this artifact uses Unity's installed Mono backend. It contains no AI key; the optional live tutor reads `OPENROUTER_API_KEY` or `%USERPROFILE%\.lightswitch\openrouter.key` at runtime.

## Reproducing the build

The bench selects its existing PC URP pipeline at runtime. Registering that same pipeline as a build-time quality/default pipeline is needed so URP keeps the existing SSAO resources in the player. This build-only helper does not edit the project settings or any runtime source.

1. Make a temporary project copy outside the submitted source tree, including `Assets/`, `Packages/`, and `ProjectSettings/`; do not copy `Library/`. Open the copy in Unity **6000.6.4f1** and wait for import/compilation.
2. In the temporary copy, create `Assets/_Project/Scripts/Editor/` and place [SubmissionWindowsBuild.cs](build/SubmissionWindowsBuild.cs) there.
3. Run the Unity Editor for that copy with `-executeMethod SubmissionWindowsBuild.Perform`. The method builds only `Assets/_Project/Scenes/CausalLabBench.unity` for Windows x86-64 into `<source-root>/Builds/Windows/LightSwitch.exe`, and writes a summary JSON beside the temporary copy.
4. Keep the main project's scripting backend, render-pipeline settings, scenes, assets and packages untouched. The build output and the temporary copy are ignored by Git.

Build report: success, **0 build errors**, 495 Unity/package warnings, Mono2x, 182,805,398 bytes. The executable was launched on Windows and rendered the crystal-ball room. No headset was active during that check, so this is a desktop startup check, not a Quest Link acceptance test.

