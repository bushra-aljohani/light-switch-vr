using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LightSwitch.EditorTools
{
    /// <summary>
    /// Tools > Light Switch > Capture Screenshot
    /// Renders the main camera (what the Game view shows) at exactly 1920x1080 and saves a PNG
    /// into docs/screenshots/. You type the file name in the save dialog; the file always goes into
    /// docs/screenshots/ even if you browse elsewhere. Works in Edit mode and Play mode
    /// (Play mode is better: particles and the simulator are running).
    /// </summary>
    public static class ScreenshotTool
    {
        public const int Width = 1920;
        public const int Height = 1080;

        public static string ScreenshotDir =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "screenshots"));

        [MenuItem("Tools/Light Switch/Capture Screenshot")]
        static void CaptureFromMenu()
        {
            Directory.CreateDirectory(ScreenshotDir);
            string picked = EditorUtility.SaveFilePanel(
                "Capture screenshot (1920x1080) - type a name, e.g. phase1_foundation_view",
                ScreenshotDir, "phase_description", "png");
            if (string.IsNullOrEmpty(picked)) return;   // cancelled

            string fileName = Path.GetFileName(picked);
            if (!fileName.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) fileName += ".png";
            string path = Path.Combine(ScreenshotDir, fileName);

            if (Capture(path, out string message))
            {
                Debug.Log($"[Light Switch] Screenshot saved: {path} ({message})");
                EditorUtility.RevealInFinder(path);
            }
            else
            {
                EditorUtility.DisplayDialog("Screenshot failed", message, "OK");
            }
        }

        /// <summary>Render a camera (default: the main camera) at 1920x1080 (or the size given: use 960x540 to check a small Game view) and save it. Returns false and a reason on failure.</summary>
        public static bool Capture(string path, out string message, Camera camera = null, int width = Width, int height = Height)
        {
            var cam = camera != null ? camera : FindCamera();
            // The first frames of Play mode can show start-up artefacts (default ray lines before the rig has updated): wait a moment.
            if (Application.isPlaying && Time.frameCount < 90) { message = "Play mode just started: wait a few seconds, then capture again."; return false; }
            if (cam == null) { message = "No enabled camera found in the open scene."; return false; }

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previousActive = RenderTexture.active;
            Texture2D tex = null;
            try
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                if (!RenderPipeline.SupportsRenderRequest(cam, request))
                {
                    message = "The active render pipeline does not support render requests (URP expected).";
                    return false;
                }
                RenderPipeline.SubmitRenderRequest(cam, request);

                RenderTexture.active = rt;
                tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, tex.EncodeToPNG());
                message = $"camera '{cam.name}', {width}x{height}";
                return true;
            }
            finally
            {
                RenderTexture.active = previousActive;
                rt.Release();
                Object.DestroyImmediate(rt);
                if (tex != null) Object.DestroyImmediate(tex);
            }
        }

        static Camera FindCamera()
        {
            if (Camera.main != null && Camera.main.isActiveAndEnabled) return Camera.main;
            foreach (var c in Object.FindObjectsByType<Camera>())
                if (c.isActiveAndEnabled && c.targetTexture == null && c.cameraType == CameraType.Game)
                    return c;
            return null;
        }
    }
}
