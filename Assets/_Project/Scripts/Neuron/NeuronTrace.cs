using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LightSwitch
{
    /// <summary>
    /// Live trace, in the style of the Nobel figure: a row of blue ticks (light pulses) above a voltage line
    /// that jumps at every spike. Drawn into a small texture on a RawImage, scrolling left. Simplified: the
    /// spike shape is stylised and widened so 30 spikes per second stay readable.
    /// </summary>
    public class NeuronTrace : MonoBehaviour
    {
        [SerializeField] RawImage target;
        [SerializeField] Palette palette;
        [SerializeField] int width = 640;
        [SerializeField] int height = 220;
        [SerializeField] float windowSeconds = 1.5f;
        [SerializeField] float updateRate = 30f;

        const float RestMv = -70f, PeakMv = 30f, MinMv = -85f, MaxMv = 45f;

        Texture2D tex;
        Color32[] pixels;
        Color32 bg, grid, lightCol, lineCol;
        readonly List<float> lightTimes = new List<float>();
        readonly List<float> spikeTimes = new List<float>();
        float nextDraw;

        public void RecordLightPulse() => lightTimes.Add(Time.time);
        public void RecordSpike() => spikeTimes.Add(Time.time);

        /// <summary>Wipe the trace (used by Demo Mode reset).</summary>
        public void Clear()
        {
            lightTimes.Clear();
            spikeTimes.Clear();
        }

        void Awake()
        {
            tex = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            pixels = new Color32[width * height];
            if (palette == null) palette = ScriptableObject.CreateInstance<Palette>();
            bg = new Color(0.01f, 0.03f, 0.07f, 1f);
            grid = new Color(0.2f, 0.35f, 0.5f, 0.35f);
            lightCol = palette.blueLight;
            lineCol = palette.cyan;
            if (target != null) target.texture = tex;
            Draw();
        }

        void OnDestroy()
        {
            if (tex != null) Destroy(tex);
        }

        void Update()
        {
            if (Time.time < nextDraw) return;
            nextDraw = Time.time + 1f / updateRate;
            Draw();
        }

        // Stylised spike: sharp rise and fall (about 10 ms wide), then a small undershoot.
        static float Voltage(float dt)
        {
            if (dt < 0f || dt > 0.05f) return 0f;
            float up = Mathf.Exp(-Mathf.Pow((dt - 0.008f) / 0.0045f, 2f));
            float under = -0.12f * Mathf.Exp(-Mathf.Pow((dt - 0.022f) / 0.01f, 2f));
            return up + under;
        }

        void Draw()
        {
            float now = Time.time;
            float t0 = now - windowSeconds;
            Trim(lightTimes, t0 - 0.1f);
            Trim(spikeTimes, t0 - 0.1f);

            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            // faint grid: vertical every 0.25 s, horizontal lines at the voltage rows
            for (int s = 0; s <= (int)(windowSeconds / 0.25f); s++)
            {
                int x = Mathf.Clamp(Mathf.RoundToInt((s * 0.25f) / windowSeconds * (width - 1)), 0, width - 1);
                for (int y = 0; y < height; y++) pixels[y * width + x] = grid;
            }
            int lightRowTop = height - 1, lightRowBottom = Mathf.RoundToInt(height * 0.80f);
            int vTop = Mathf.RoundToInt(height * 0.75f), vBottom = 4;
            HLine(Mathf.RoundToInt(lightRowBottom - 3), grid);
            HLine(VoltageToY(RestMv, vBottom, vTop), grid);

            // light pulse ticks (5 ms pulses, drawn at least 3 px wide so they stay visible)
            foreach (float t in lightTimes)
            {
                int x = Mathf.RoundToInt((t - t0) / windowSeconds * (width - 1));
                for (int dx = -1; dx <= 1; dx++)
                    for (int y = lightRowBottom; y <= lightRowTop; y++)
                        Put(x + dx, y, lightCol);
            }

            // voltage line, one sample per pixel column
            int prevY = -1;
            for (int x = 0; x < width; x++)
            {
                float t = t0 + x / (float)(width - 1) * windowSeconds;
                float v = 0f;
                foreach (float st in spikeTimes)
                {
                    float dt = t - st;
                    if (dt > 0f && dt < 0.05f) v += Voltage(dt);
                }
                float mv = RestMv + v * (PeakMv - RestMv);
                int y = VoltageToY(mv, vBottom, vTop);
                if (prevY < 0) prevY = y;
                int lo = Mathf.Min(prevY, y), hi = Mathf.Max(prevY, y);
                for (int yy = lo; yy <= hi; yy++) { Put(x, yy, lineCol); Put(x, yy + 1, lineCol); }
                prevY = y;
            }

            tex.SetPixels32(pixels);
            tex.Apply(false);
        }

        static void Trim(List<float> list, float before)
        {
            int n = 0;
            while (n < list.Count && list[n] < before) n++;
            if (n > 0) list.RemoveRange(0, n);
        }

        int VoltageToY(float mv, int bottom, int top)
        {
            float f = Mathf.InverseLerp(MinMv, MaxMv, mv);
            return Mathf.RoundToInt(Mathf.Lerp(bottom, top, f));
        }

        void HLine(int y, Color32 c)
        {
            if (y < 0 || y >= height) return;
            for (int x = 0; x < width; x++) pixels[y * width + x] = c;
        }

        void Put(int x, int y, Color32 c)
        {
            if (x < 0 || x >= width || y < 0 || y >= height) return;
            pixels[y * width + x] = c;
        }
    }
}
