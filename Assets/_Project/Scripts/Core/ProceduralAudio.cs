using UnityEngine;

namespace LightSwitch
{
    /// <summary>Makes small sounds from code, so the demo needs no audio files. (Procedurally generated.)</summary>
    public static class ProceduralAudio
    {
        const int SampleRate = 44100;

        /// <summary>A soft warning tone: two gentle beeps (660 Hz then 880 Hz), about 1.6 s, with smooth fades. Mono.</summary>
        public static AudioClip WarningTone()
        {
            int n = (int)(SampleRate * 1.6f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float f = t < 0.8f ? 660f : 880f;
                float local = t < 0.8f ? t : t - 0.8f;
                float env = Mathf.Clamp01(local / 0.05f) * Mathf.Clamp01((0.8f - local) / 0.15f);
                data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.35f;
            }
            var clip = AudioClip.Create("Warning tone (procedural)", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>A soft "clunk" for a channel opening or closing: low thump plus a click. Mono, about 110 ms.</summary>
        public static AudioClip Clunk(int seed = 3)
        {
            var rng = new System.Random(seed);
            int n = (int)(SampleRate * 0.11f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float thump = Mathf.Sin(2f * Mathf.PI * (150f - 600f * t) * t) * Mathf.Exp(-t * 28f);
                float click = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 400f) * 0.5f;
                data[i] = Mathf.Clamp((thump + click) * 0.8f, -1f, 1f);
            }
            var clip = AudioClip.Create("Clunk (procedural)", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>A tiny bright "tick" for one ion passing through the pore. Mono, about 30 ms.</summary>
        public static AudioClip IonTick(int seed = 5)
        {
            int n = (int)(SampleRate * 0.03f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = Mathf.Sin(2f * Mathf.PI * 2300f * t) * Mathf.Exp(-t * 170f) * 0.35f;
            }
            var clip = AudioClip.Create("Ion tick (procedural)", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>A short electrical "crackle": a few random clicks over a fast-fading noise burst. Mono, about 70 ms.</summary>
        public static AudioClip Crackle(int seed = 7)
        {
            var rng = new System.Random(seed);
            int n = (int)(SampleRate * 0.07f);
            var data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * 0.55f;                         // soften the hiss
                data[i] = lp * Mathf.Exp(-t * 55f) * 0.7f;
            }
            for (int c = 0; c < 4; c++)                              // sharp clicks
            {
                int at = rng.Next(0, n / 2);
                float amp = 0.5f + (float)rng.NextDouble() * 0.5f;
                float sign = rng.Next(0, 2) == 0 ? -1f : 1f;
                for (int k = 0; k < 40 && at + k < n; k++)
                    data[at + k] += sign * amp * Mathf.Exp(-k * 0.18f);
            }
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
            var clip = AudioClip.Create("Crackle (procedural)", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
