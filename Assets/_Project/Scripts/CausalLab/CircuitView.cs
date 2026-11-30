using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// Draws the circuit from kg.json: four cell groups joined by glowing pathways, and output pathways to the behaviour monitor.
    /// Plays a test: blue light on the chosen group, signals travelling along the pathways (weak ones fade, closed ones stop
    /// half way), then the mouse reacts. Also highlights the lab partner's reasoning path in the scene.
    /// Layout is in this object's local space (x right, y up, units = metres).
    /// </summary>
    public class CircuitView : MonoBehaviour
    {
        [SerializeField] Material nodeMaterial;
        [SerializeField] Material edgeMaterial;
        [SerializeField] MouseMonitor monitor;
        [SerializeField] Palette palette;
        [Tooltip("Lab bench: one sphere per group (no satellite cells) and no output pathways to a monitor.")]
        [SerializeField] bool simpleNodes;
        [SerializeField] bool showOutputs = true;
        [Tooltip("Lab bench: the unrelated (Walking) group sits well apart from the chain.")]
        [SerializeField] bool benchLayout;
        [Tooltip("Brightness of the blue light on a lit group (2.5 in the dark classic lab; the bright bench uses less so it stays blue).")]
        [SerializeField] float blueGlowScale = 2.5f;

        static readonly int PulsePosId = Shader.PropertyToID("_PulsePos");
        static readonly int PulseStrengthId = Shader.PropertyToID("_PulseStrength");
        static readonly int ActiveId = Shader.PropertyToID("_Active");
        static readonly int RimId = Shader.PropertyToID("_RimIntensity");

        // where each group sits (by role; the letters on them are shuffled)
        static readonly Dictionary<string, Vector2> Layout = new Dictionary<string, Vector2>
        {
            { "grp_sound",  new Vector2(-2.0f,  0.40f) },
            { "grp_memory", new Vector2(-0.65f, 0.40f) },
            { "grp_walk",   new Vector2(-0.65f, -0.85f) },
            { "grp_freeze", new Vector2( 0.75f, 0.40f) }
        };
        // output pathways end at ports on the left side of the monitor: (port y, arc of the curve)
        static readonly Dictionary<string, Vector2> Ports = new Dictionary<string, Vector2>
        {
            { "grp_sound",  new Vector2( 0.95f,  0.62f) },
            { "grp_freeze", new Vector2( 0.40f,  0.05f) },
            { "grp_walk",   new Vector2(-0.85f, -0.32f) }
        };
        const float NodeRadius = 0.25f, MonitorLeft = 1.55f;

        class EdgeView { public KgEdge edge; public Renderer renderer; public MaterialPropertyBlock block; public float rim = 1f; }

        readonly Dictionary<string, GroupNode> nodes = new Dictionary<string, GroupNode>();
        readonly Dictionary<string, EdgeView> edges = new Dictionary<string, EdgeView>();
        CausalLabModel model;
        Coroutine highlight;

        public event Action<string> GroupClicked;
        /// <summary>The wand beam hit a group (group id).</summary>
        public event Action<string> GroupBeamed;
        public MouseMonitor Monitor => monitor;
        public GroupNode Node(string id) => nodes.TryGetValue(id, out var n) ? n : null;
        static string Key(KgEdge e) => e.from + ">" + e.to;

        public void Build(CausalLabModel m)
        {
            model = m;
            if (palette == null) palette = ScriptableObject.CreateInstance<Palette>();

            foreach (var id in CausalLabModel.GroupIds) BuildNode(id);
            foreach (var e in model.Kg.Edges)
            {
                if (e.type == "projects_to" && nodes.ContainsKey(e.from) && nodes.ContainsKey(e.to)) BuildEdge(e, false);
                else if (showOutputs && e.type == "causes" && nodes.ContainsKey(e.from) && Ports.ContainsKey(e.from)) BuildEdge(e, true);
            }
            monitor.Build(new Vector2(2.5f, -0.05f), 1.8f, 0.6f, 0.5f, 0.8f);
            RefreshLabels();
        }

        void Update()
        {
            // keep the letters on the circles in step with the model (it may be restarted from anywhere)
            if (model == null) return;
            foreach (var kv in nodes) kv.Value.SetLetter(model.Letter(kv.Key));
        }

        public void RefreshLabels()
        {
            foreach (var kv in nodes) kv.Value.SetLetter(model.Letter(kv.Key));
        }

        // ------------------------------------------------------------------ building
        void BuildNode(string id)
        {
            var go = new GameObject("Group " + id);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = (benchLayout && id == "grp_walk") ? new Vector3(-0.65f, -1.05f, 0f) : (Vector3)Layout[id];
            var rng = new System.Random(id.GetHashCode());
            var cells = new List<Renderer>();
            cells.Add(MakeCell(go.transform, Vector3.zero, simpleNodes ? 0.24f : 0.17f));
            for (int i = 0; i < (simpleNodes ? 0 : 6); i++)           // small satellite cells
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2), z = (float)(rng.NextDouble() - 0.5) * 0.14f;
                float rr = 0.20f + (float)rng.NextDouble() * 0.06f;
                cells.Add(MakeCell(go.transform, new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, z), 0.055f + (float)rng.NextDouble() * 0.025f));
            }
            var col = go.AddComponent<SphereCollider>(); col.radius = NodeRadius + 0.03f;

            var labelGo = new GameObject("Letter");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 0f, simpleNodes ? -0.27f : -0.2f);
            var t = labelGo.AddComponent<TextMeshPro>();
            t.fontSize = 3.0f; t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Bold; t.color = Color.white;
            t.rectTransform.sizeDelta = new Vector2(0.6f, 0.5f);

            var node = go.AddComponent<GroupNode>();
            node.Init(id, cells.ToArray(), t);
            node.Clicked += n => GroupClicked?.Invoke(n.Id);
            node.BeamHit += n => GroupBeamed?.Invoke(n.Id);
            nodes[id] = node;
        }

        Renderer MakeCell(Transform parent, Vector3 pos, float radius)
        {
            var go = new GameObject("Cell", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = Vector3.one * radius;
            go.GetComponent<MeshFilter>().sharedMesh = MeshFactory.IcoSphere();
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = nodeMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        void BuildEdge(KgEdge e, bool output)
        {
            Vector3 a = (Vector3)Layout[e.from], b;
            float arc;
            if (output) { var p = Ports[e.from]; b = new Vector3(MonitorLeft, p.x, 0f); arc = p.y; }
            else { b = (Vector3)Layout[e.to]; arc = Mathf.Abs(a.y - b.y) < 0.01f ? 0.0f : 0.12f; }
            Vector3 dir = (b - a).normalized;
            a += dir * NodeRadius * 0.9f;
            if (!output) b -= dir * NodeRadius * 0.9f;
            a.z += 0.02f * edges.Count;                              // tiny depth offset so crossing pathways do not flicker
            b.z += 0.02f * edges.Count;

            float radius = output ? 0.017f : (e.weak ? 0.014f : 0.022f);
            var go = new GameObject("Edge " + e.from + ">" + e.to, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = MeshFactory.Tube(MeshFactory.Curve(a, b, arc), radius, 8);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = edgeMaterial; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ev = new EdgeView { edge = e, renderer = r, block = new MaterialPropertyBlock(), rim = e.weak ? 0.45f : 1f };
            Apply(ev, -1f, 1f, 0f);
            edges[Key(e)] = ev;
        }

        void Apply(EdgeView ev, float pulsePos, float strength, float active)
        {
            ev.renderer.GetPropertyBlock(ev.block);
            ev.block.SetFloat(PulsePosId, pulsePos);
            ev.block.SetFloat(PulseStrengthId, strength);
            ev.block.SetFloat(ActiveId, active);
            ev.block.SetFloat(RimId, ev.rim);
            ev.renderer.SetPropertyBlock(ev.block);
        }

        // ------------------------------------------------------------------ selection and highlight
        public void SetSelected(string id)
        {
            foreach (var kv in nodes) kv.Value.SetSelected(kv.Key == id);
        }

        /// <summary>Show the lab partner's reasoning path in the scene for a few seconds.</summary>
        public void Highlight(PartnerAnswer a, float seconds = 9f)
        {
            ClearHighlight();
            if (a == null || (a.edges.Count == 0 && a.nodeIds.Count == 0)) return;
            highlight = StartCoroutine(HighlightRoutine(a, seconds));
        }

        public void ClearHighlight()
        {
            if (highlight != null) StopCoroutine(highlight);
            highlight = null;
            foreach (var ev in edges.Values) Apply(ev, -1f, 1f, 0f);
        }

        IEnumerator HighlightRoutine(PartnerAnswer a, float seconds)
        {
            foreach (var e in a.edges) if (edges.TryGetValue(Key(e), out var ev)) Apply(ev, -1f, 1f, 0.9f);
            foreach (var id in a.nodeIds) if (nodes.TryGetValue(id, out var n)) n.Glow(palette.cyan * 1.2f, 0.7f);
            yield return new WaitForSeconds(seconds);
            foreach (var e in a.edges) if (edges.TryGetValue(Key(e), out var ev)) Apply(ev, -1f, 1f, 0f);
            foreach (var id in a.nodeIds) if (nodes.TryGetValue(id, out var n)) n.FadeOut();
            highlight = null;
        }

        // ------------------------------------------------------------------ playing a test
        enum PulseKind { Full, Fade, Stop }

        /// <summary>Play one test. onBehaviour is called when the signal reaches the monitor (the mouse should react).</summary>
        public IEnumerator PlayRun(TestResult r, Action onBehaviour)
        {
            ClearHighlight();
            // the light on the chosen group: blue = switch on, amber = keep silent (softer, steady glow, never a strobe)
            if (r.light == LightMode.Blue && r.groupId != null) nodes[r.groupId].Glow(palette.blueLight * blueGlowScale, 1f);
            if (r.light == LightMode.Amber && r.groupId != null) nodes[r.groupId].Glow(palette.silenceAmber * 1.1f, 1f);
            if (r.tone) foreach (var e in model.Kg.Out(CausalLabModel.ToneNode, "drives"))
                if (nodes.TryGetValue(e.to, out var toneNode) && !(r.light == LightMode.Amber && r.groupId == e.to)) toneNode.Glow(palette.tone * 1.1f, 1f);
            yield return new WaitForSeconds(0.9f);

            // depth = steps from a starting group (groups that nothing strong leads into)
            var depth = new Dictionary<string, int>();
            foreach (var g in r.litGroups) depth[g] = -1;
            foreach (var e in r.strongEdges) if (depth.ContainsKey(e.to)) depth[e.to] = -2;     // reached from another group
            var queue = new Queue<string>();
            foreach (var g in new List<string>(depth.Keys)) if (depth[g] == -1) { depth[g] = 0; queue.Enqueue(g); }
            while (queue.Count > 0)
            {
                string cur = queue.Dequeue();
                foreach (var e in r.strongEdges)
                    if (e.from == cur && depth.TryGetValue(e.to, out int dt) && dt == -2) { depth[e.to] = depth[cur] + 1; queue.Enqueue(e.to); }
            }
            int maxDepth = 0; foreach (var d in depth.Values) maxDepth = Mathf.Max(maxDepth, d);

            for (int d = 0; d <= maxDepth; d++)
            {
                foreach (var e in r.strongEdges) if (depth.TryGetValue(e.from, out int df) && df == d) StartCoroutine(Pulse(e, 0.9f, 1f, PulseKind.Full));
                foreach (var e in r.weakEdges) if (depth.TryGetValue(e.from, out int df) && df == d) StartCoroutine(Pulse(e, 0.9f, 0.75f, PulseKind.Fade));
                foreach (var e in r.closedEdges) if (depth.TryGetValue(e.from, out int df) && df == d) StartCoroutine(Pulse(e, 0.9f, 0.45f, PulseKind.Stop));
                foreach (var e in r.blockedEdges) if (depth.TryGetValue(e.from, out int df) && df == d) StartCoroutine(Pulse(e, 0.9f, 0.9f, PulseKind.Stop));
                yield return new WaitForSeconds(0.95f);
                foreach (var e in r.strongEdges)
                    if (depth.TryGetValue(e.from, out int df) && df == d) nodes[e.to].Glow(palette.cyan * 1.6f, 1f);
            }

            if (r.outputEdges.Count > 0)
            {
                foreach (var e in r.outputEdges) StartCoroutine(Pulse(e, 1.0f, 1f, PulseKind.Full));
                yield return new WaitForSeconds(1.05f);
            }
            onBehaviour?.Invoke();
            yield return new WaitForSeconds(2.2f);
            foreach (var n in nodes.Values) n.FadeOut();
        }

        IEnumerator Pulse(KgEdge e, float seconds, float maxU, PulseKind kind)
        {
            if (!edges.TryGetValue(Key(e), out var ev)) yield break;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / seconds);
                float strength = kind == PulseKind.Full ? 1f
                               : kind == PulseKind.Fade ? Mathf.Lerp(1f, 0.05f, k)
                               : (k < 0.8f ? 1f : Mathf.Lerp(1f, 0f, (k - 0.8f) / 0.2f));
                Apply(ev, k * maxU, strength, 0f);
                yield return null;
            }
            Apply(ev, -1f, 1f, 0f);
        }

        /// <summary>Back to rest (new game).</summary>
        public void ResetVisuals()
        {
            StopAllCoroutines();
            highlight = null;
            foreach (var ev in edges.Values) Apply(ev, -1f, 1f, 0f);
            foreach (var n in nodes.Values) { n.FadeOut(); n.SetSelected(false); }
            RefreshLabels();
        }
    }
}
