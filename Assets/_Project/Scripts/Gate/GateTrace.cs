using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LightSwitch
{
    /// <summary>
    /// Live "patch-clamp" style trace for the Gate: a blue band while the light is on, and below it the inward current,
    /// which drops (downwards) when the channel opens, peaks, settles a little, and returns to zero when the light is off.
    /// Drawn into a small texture on a RawImage, scrolling left. Simplified educational model (arbitrary units).
    /// </summary>
    public class GateTrace : MonoBehaviour
    {
        [SerializeField] RawImage target;
        [SerializeField] Palette palette;
        [SerializeField] GateChannel channel;
        [SerializeField] int width = 640;
        [SerializeField] int height = 220;
        [SerializeField] float windowSeconds = 10f;
        [SerializeField] float updateRate = 30f;

        struct Sample { public float t; public bool lit; public float current; }

        Texture2D tex;
        Color32[] pixels;
        Color32 bg, grid, lightCol, lineCol;
        readonly List<Sample> samples = new List<Sample>();
        float nextDraw;

        public void Clear() => samples.Clear();

        void Awake()
        {
            tex = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            pixels = new Color32[width * height];
            if (palette == null) palette = ScriptableObject.CreateInstance<Palette>();
            bg = new Color(0.01f, 0.03f, 0.07f, 1f);
            grid = new Color(0.2f, 0.35f, 0.5f, 0.35f);
            lightCol = palette.blueLight;
            lineCol = palette.ion;                      // current = flow of positive ions
            if (target != null) target.texture = tex;
            Draw();
        }

        void OnDestroy() { if (tex != null) Destroy(tex); }

        void Update()
        {
            if (channel != null) samples.Add(new Sample { t = Time.time, lit = channel.IsLit, current = channel.Current });
            if (Time.time < nextDraw) return;
            nextDraw = Time.time + 1f / updateRate;
            Draw();
        }

        void Draw()
        {
            float now = Time.time, t0 = now - windowSeconds;
            int cut = 0;
            while (cut < samples.Count && samples[cut].t < t0 - 0.1f) cut++;
            if (cut > 0) samples.RemoveRange(0, cut);

            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;
            for (int s = 0; s <= (int)windowSeconds; s += 2)
            {
                int x = Mathf.Clamp(Mathf.RoundToInt(s / windowSeconds * (width - 1)), 0, width - 1);
                for (int y = 0; y < height; y++) pixels[y * width + x] = grid;
            }

            int bandBottom = Mathf.RoundToInt(height * 0.84f);     // light band on top
            int zeroY = Mathf.RoundToInt(height * 0.76f);          // zero current
            int fullY = 6;                                          // full inward current
            for (int x = 0; x < width; x++) pixels[zeroY * width + x] = grid;

            int prevY = zeroY;
            int si = 0;
            for (int x = 0; x < width; x++)
            {
                float t = t0 + x / (float)(width - 1) * windowSeconds;
                while (si + 1 < samples.Count && samples[si + 1].t <= t) si++;
                bool have = samples.Count > 0 && samples[si].t <= t + 0.05f && t <= now;
                bool lit = have && samples[si].lit;
                float cur = have ? samples[si].current : 0f;
                if (lit) for (int y = bandBottom; y < height; y++) pixels[y * width + x] = lightCol;
                int yy = Mathf.RoundToInt(Mathf.Lerp(zeroY, fullY, cur));
                int lo = Mathf.Min(prevY, yy), hi = Mathf.Max(prevY, yy);
                for (int y = lo; y <= hi; y++) { Put(x, y, lineCol); Put(x, y - 1, lineCol); }
                prevY = yy;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false);
        }

        void Put(int x, int y, Color32 c)
        {
            if (x < 0 || x >= width || y < 0 || y >= height) return;
            pixels[y * width + x] = c;
        }
    }
}
