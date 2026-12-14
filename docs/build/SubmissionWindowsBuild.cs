#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

// Build-only helper. Place in an isolated temporary copy of the Unity project.
// It registers the bench's already configured pipeline so URP retains its SSAO
// resources, then builds the existing bench scene without editing runtime code.
public static class SubmissionWindowsBuild
{
    public static void Perform()
    {
        string copy = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, ".."));
        string task = Directory.GetParent(copy).FullName;
        string sourceRoot = Directory.GetParent(Directory.GetParent(task).FullName).FullName;
        string output = Path.Combine(sourceRoot, "Builds/Windows/LightSwitch.exe");

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        var presentation = AssetDatabase.LoadAssetAtPath<LightSwitch.BenchPresentationSettings>(
            "Assets/_Project/Data/BenchPresentation.asset");
        if (presentation == null || presentation.pcPipeline == null)
            throw new InvalidOperationException("The existing bench PC pipeline is missing.");

        GraphicsSettings.defaultRenderPipeline = presentation.pcPipeline;
        int previousQuality = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = presentation.pcPipeline;
        }
        QualitySettings.SetQualityLevel(previousQuality, false);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/_Project/Scenes/CausalLabBench.unity" },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.DetailedBuildReport
        };
        var report = BuildPipeline.BuildPlayer(options);
        File.WriteAllText(Path.Combine(task, "windows_build_report.json"),
            Newtonsoft.Json.JsonConvert.SerializeObject(new
            {
                result = report.summary.result.ToString(),
                path = output,
                bytes = report.summary.totalSize,
                seconds = report.summary.totalTime.TotalSeconds,
                errors = report.summary.totalErrors,
                warnings = report.summary.totalWarnings,
                backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone).ToString()
            }, Newtonsoft.Json.Formatting.Indented));

        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Windows build failed: " + report.summary.result);
    }
}
#endif
