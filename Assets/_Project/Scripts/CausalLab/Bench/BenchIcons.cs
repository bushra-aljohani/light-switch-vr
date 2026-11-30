using System;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// Small sprites drawn from code (no image files): result icons for the evidence board and the mice, a plus badge, a ring and a rounded
    /// rectangle for panels and buttons. Procedurally generated, own work.
    /// </summary>
    public static class BenchIcons
    {
        public static readonly Color FreezeBlue = new Color(0.12f, 0.45f, 0.78f);
        public static readonly Color AlertPurple = new Color(0.58f, 0.22f, 0.74f);
        public static readonly Color FastGreen = new Color(0.12f, 0.62f, 0.32f);
        public static readonly Color DashGrey = new Color(0.45f, 0.5f, 0.56f);

        static Sprite freeze, alert, dash, fast, plus, ring, rounded, disc, downArrow, ear;

        // One icon set everywhere (D-089): Lucide (ISC), white PNGs in Assets/ThirdParty/Lucide/Resources/Lucide, tinted here.
        public static Sprite Freeze => freeze ? freeze : freeze = Tinted("snowflake", FreezeBlue) ?? Make(128, FreezeBlue, Snowflake);
        public static Sprite Alert => alert ? alert : alert = Tinted("eye", AlertPurple) ?? Make(128, AlertPurple, EarsUp);
        public static Sprite Dash => dash ? dash : dash = Tinted("minus", DashGrey) ?? Make(128, DashGrey, DashShape);
        public static Sprite Fast => fast ? fast : fast = Tinted("chevrons-right", FastGreen) ?? Make(128, FastGreen, FastArrows);
        public static Sprite Plus => plus ? plus : plus = Make(128, FreezeBlue, PlusShape);
        public static Sprite Ring => ring ? ring : ring = Make(128, Color.white, RingShape);
        public static Sprite Ear => ear ? ear : ear = Tinted("ear", new Color(0.3f, 0.36f, 0.45f)) ?? Make(128, new Color(0.3f, 0.36f, 0.45f), EarShape);

        /// <summary>A Lucide icon (white, transparent). Tint it with Image.color / SpriteRenderer.color. Null if the file is missing.</summary>
        public static Sprite Lucide(string name) => Resources.Load<Sprite>("Lucide/" + name);

        /// <summary>A Lucide icon baked in one colour (for places that only set the sprite).</summary>
        public static Sprite Tinted(string name, Color color)
        {
            var src = Lucide(name);
            if (src == null || !src.texture.isReadable) return null;
            var t = src.texture;
            var px = t.GetPixels32();
            var c = (Color32)color;
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(c.r, c.g, c.b, px[i].a);
            var tex = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = name + " tinted" };
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect);
        }

        static Sprite shadow;
        /// <summary>A soft shadow for 9-slice use: a blurred rounded rectangle (white, alpha falls off to the edge); tint with the Image colour.</summary>
        public static Sprite Shadow
        {
            get
            {
                if (shadow) return shadow;
                const int n = 64; const float inner = 30f;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Shadow (procedural)" };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - n * 0.5f) - 4f), dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - n * 0.5f) - 4f);
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / (n * 0.5f - 4f));
                        px[y * n + x] = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
                    }
                tex.SetPixels(px); tex.Apply();
                shadow = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(inner, inner, inner, inner));
                return shadow;
            }
        }
        public static Sprite DownArrow => downArrow ? downArrow : downArrow = Make(128, Color.white, DownArrowShape);
        public static Sprite Disc => disc ? disc : disc = Make(128, Color.white, DiscShape);

        /// <summary>The icon for what a mouse did in a test.</summary>
        public static Sprite For(MouseAction a)
        {
            switch (a)
            {
                case MouseAction.Freeze: return Freeze;
                case MouseAction.Alert: return Alert;
                case MouseAction.Fast: case MouseAction.Approach: return Fast;
                default: return Dash;
            }
        }

        /// <summary>A white rounded rectangle for 9-slice use (Image type Sliced); tint it with the Image colour.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded) return rounded;
                const int n = 64; const float r = 22f;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Rounded (procedural)" };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy)) - r;
                        px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                    }
                tex.SetPixels(px); tex.Apply();
                rounded = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
                return rounded;
            }
        }

        // ------------------------------------------------------------------ drawing
        // shapes return a signed distance in 0..1 texture space (negative = inside)
        static Sprite Make(int n, Color color, Func<Vector2, float> shape)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Icon (procedural)" };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = shape(new Vector2((x + 0.5f) / n, (y + 0.5f) / n));
                    px[y * n + x] = new Color(color.r, color.g, color.b, Mathf.Clamp01(0.5f - d * n));
                }
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }

        static float Seg(Vector2 p, Vector2 a, Vector2 b, float thick)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - thick;
        }

        static float Snowflake(Vector2 p)
        {
            var c = new Vector2(0.5f, 0.5f); float d = 9f;
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI / 3f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.38f;
                d = Mathf.Min(d, Seg(p, c - dir, c + dir, 0.03f));
                for (int s = -1; s <= 1; s += 2)                       // small V-shaped branches near both ends
                    for (int e = -1; e <= 1; e += 2)
                    {
                        var end = c + dir * e * 0.62f;
                        var back = new Vector2(Mathf.Cos(a + Mathf.PI + s * 0.9f), Mathf.Sin(a + Mathf.PI + s * 0.9f)) * e;
                        d = Mathf.Min(d, Seg(p, end, end + back * 0.11f, 0.024f));
                    }
            }
            return d;
        }

        static float EarsUp(Vector2 p)
        {
            float head = (p - new Vector2(0.5f, 0.36f)).magnitude - 0.22f;
            float ears = Mathf.Min(Seg(p, new Vector2(0.37f, 0.5f), new Vector2(0.33f, 0.86f), 0.07f), Seg(p, new Vector2(0.63f, 0.5f), new Vector2(0.67f, 0.86f), 0.07f));
            return Mathf.Min(head, ears);
        }

        static float DashShape(Vector2 p) => Seg(p, new Vector2(0.24f, 0.5f), new Vector2(0.76f, 0.5f), 0.045f);

        static float FastArrows(Vector2 p)
        {
            float d = 9f;
            foreach (float ox in new[] { 0.14f, 0.40f })
            {
                var a = new Vector2(ox + 0.04f, 0.28f); var m = new Vector2(ox + 0.28f, 0.5f); var b = new Vector2(ox + 0.04f, 0.72f);
                d = Mathf.Min(d, Mathf.Min(Seg(p, a, m, 0.04f), Seg(p, m, b, 0.04f)));
            }
            return d;
        }

        static float Poly(Vector2 p, params Vector2[] v)
        {
            float d = float.MaxValue; bool inside = false;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
            {
                d = Mathf.Min(d, Seg(p, v[j], v[i], 0f));
                if (((v[i].y > p.y) != (v[j].y > p.y)) && (p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x)) inside = !inside;
            }
            return inside ? -d : d;
        }

        static float DownArrowShape(Vector2 p)
        {
            float head = Poly(p, new Vector2(0.14f, 0.52f), new Vector2(0.86f, 0.52f), new Vector2(0.5f, 0.06f));
            float shaft = Poly(p, new Vector2(0.37f, 0.5f), new Vector2(0.63f, 0.5f), new Vector2(0.63f, 0.95f), new Vector2(0.37f, 0.95f));
            return Mathf.Min(head, shaft);
        }

        // an ear: an open outer curve, a small inner curve and a short tail
        static float EarShape(Vector2 p)
        {
            Vector2 q = p - new Vector2(0.5f, 0.56f);
            float ang = Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg;
            float outer = (ang > -85f && ang < -25f) ? 9f : Mathf.Abs(q.magnitude - 0.30f) - 0.05f;
            float inner = Mathf.Abs((p - new Vector2(0.5f, 0.52f)).magnitude - 0.12f) - 0.04f;
            float tail = Seg(p, new Vector2(0.46f, 0.26f), new Vector2(0.54f, 0.10f), 0.045f);
            return Mathf.Min(outer, Mathf.Min(inner, tail));
        }

        static float PlusShape(Vector2 p) => Mathf.Min(Seg(p, new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.8f), 0.07f), Seg(p, new Vector2(0.2f, 0.5f), new Vector2(0.8f, 0.5f), 0.07f));
        static float RingShape(Vector2 p) => Mathf.Abs((p - new Vector2(0.5f, 0.5f)).magnitude - 0.42f) - 0.035f;
        static float DiscShape(Vector2 p) => (p - new Vector2(0.5f, 0.5f)).magnitude - 0.48f;
    }
}
