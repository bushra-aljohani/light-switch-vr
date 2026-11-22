using System.Collections.Generic;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>Small procedural meshes for the Causal Lab (generated at start, nothing to import).</summary>
    public static class MeshFactory
    {
        static Mesh ico;

        /// <summary>Low-poly sphere (80 triangles, radius 1). Cached.</summary>
        public static Mesh IcoSphere()
        {
            if (ico != null) return ico;
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1,  t, 0), new Vector3( 1,  t, 0), new Vector3(-1, -t, 0), new Vector3( 1, -t, 0),
                new Vector3( 0, -1,  t), new Vector3( 0,  1,  t), new Vector3( 0, -1, -t), new Vector3( 0,  1, -t),
                new Vector3( t, 0, -1), new Vector3( t, 0,  1), new Vector3(-t, 0, -1), new Vector3(-t, 0,  1)
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                        3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var tris = new List<int>();
            var cache = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                if (cache.TryGetValue(key, out int m)) return m;
                v.Add(((v[a] + v[b]) * 0.5f).normalized);
                return cache[key] = v.Count - 1;
            }
            for (int i = 0; i < f.Length; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2];
                int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                tris.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            ico = new Mesh { name = "IcoSphere80" };
            ico.SetVertices(v);
            ico.SetNormals(v);                         // unit sphere: normal = position
            ico.SetTriangles(tris, 0);
            var uv = new Vector2[v.Count];
            ico.uv = uv;
            ico.RecalculateBounds();
            return ico;
        }

        /// <summary>Tube along a path. UV.x runs 0..1 along the length (so the shader can send a pulse along it).</summary>
        public static Mesh Tube(IList<Vector3> pts, float radius, int sides = 8)
        {
            int n = pts.Count;
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            float total = 0f; var dist = new float[n];
            for (int i = 1; i < n; i++) { total += Vector3.Distance(pts[i], pts[i - 1]); dist[i] = total; }
            Vector3 refUp = Vector3.forward;
            for (int i = 0; i < n; i++)
            {
                Vector3 tan = (pts[Mathf.Min(i + 1, n - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 side = Vector3.Cross(tan, refUp).normalized;
                if (side.sqrMagnitude < 0.01f) side = Vector3.Cross(tan, Vector3.up).normalized;
                Vector3 up = Vector3.Cross(side, tan).normalized;
                float u = total > 0f ? dist[i] / total : 0f;
                for (int j = 0; j < sides; j++)
                {
                    float a = j / (float)sides * Mathf.PI * 2f;
                    Vector3 dir = Mathf.Cos(a) * side + Mathf.Sin(a) * up;
                    verts.Add(pts[i] + dir * radius); norms.Add(dir); uvs.Add(new Vector2(u, j / (float)sides));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = i * sides + j, b = i * sides + (j + 1) % sides, c = (i + 1) * sides + (j + 1) % sides, d = (i + 1) * sides + j;
                    tris.AddRange(new[] { a, c, b, a, d, c });
                }
            var m = new Mesh { name = "Tube" };
            m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Points of a quadratic curve from a to b, bent by "arc" (metres, in the board's y direction).</summary>
        public static Vector3[] Curve(Vector3 a, Vector3 b, float arc, int steps = 16)
        {
            var pts = new Vector3[steps + 1];
            Vector3 c = (a + b) * 0.5f + Vector3.up * arc * 2f;     // control point; the curve reaches half of this offset
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                pts[i] = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * c + t * t * b;
            }
            return pts;
        }
    }
}
