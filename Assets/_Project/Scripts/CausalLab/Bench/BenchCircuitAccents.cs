using UnityEngine;
using UnityEngine.Rendering;

namespace LightSwitch
{
    /// <summary>Reads existing visual state/events only. It never changes a test, group selection or reasoning result.</summary>
    public sealed class BenchCircuitAccents : MonoBehaviour
    {
        CircuitView circuit;
        CausalLabController lab;
        GroupNode[] nodes;
        MaterialPropertyBlock block;
        Mesh iconMesh;
        MeshRenderer iconRenderer;
        Transform icon;
        Material iconMaterial;
        GroupNode target;
        float started = -10f;
        bool closing;
        readonly Vector3[] vertices = new Vector3[28];
        readonly int[] indices = new int[42];

        void Start()
        {
            block = new MaterialPropertyBlock();
            circuit = GetComponent<CircuitView>();
            nodes = GetComponentsInChildren<GroupNode>();
            lab = FindAnyObjectByType<CausalLabController>();
            if (lab != null) lab.TestStarted += OnTest;
            var root = new GameObject("Light gate and spike cue");
            root.transform.SetParent(transform, false); icon = root.transform;
            iconMesh = new Mesh { name = "Gate and spike icon (visual only)" }; iconMesh.MarkDynamic();
            for (int i = 0; i < 7; i++)
            {
                int v = i * 4, t = i * 6;
                indices[t] = v; indices[t+1] = v+2; indices[t+2] = v+1;
                indices[t+3] = v; indices[t+4] = v+3; indices[t+5] = v+2;
            }
            root.AddComponent<MeshFilter>().sharedMesh = iconMesh;
            iconRenderer = root.AddComponent<MeshRenderer>();
            iconMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            iconMaterial.SetFloat("_Surface", 1f); iconMaterial.SetFloat("_ZWrite", 0f);
            iconMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); iconMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            iconMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); iconMaterial.SetFloat("_Cull", 0f); iconMaterial.renderQueue = 3001;
            iconRenderer.sharedMaterial = iconMaterial; iconRenderer.shadowCastingMode = ShadowCastingMode.Off;
            icon.gameObject.SetActive(false);
        }

        void OnTest(TestResult result)
        {
            if (result.light == LightMode.None) return;
            target = circuit.Node(result.groupId);
            if (target == null) return;
            closing = result.light == LightMode.Amber; started = Time.time;
            icon.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (block != null && nodes != null) foreach (var node in nodes)
            {
                if (node == null || node.GlowAmount < 0.01f) continue; // no resting emission
                float breath = 0.96f + 0.04f * Mathf.Sin(Time.time * 1.5f);
                foreach (var renderer in node.GetComponentsInChildren<MeshRenderer>())
                {
                    if (renderer.sharedMaterial == null || !renderer.sharedMaterial.HasProperty("_Active")) continue;
                    renderer.GetPropertyBlock(block);
                    block.SetFloat("_Active", block.GetFloat("_Active") * breath); renderer.SetPropertyBlock(block);
                }
            }
            float age = Time.time - started;
            if (icon == null || !icon.gameObject.activeSelf) return;
            if (age > 1.25f || target == null) { icon.gameObject.SetActive(false); return; }
            icon.position = target.transform.position + Vector3.up * 0.15f;
            if (Camera.main != null) icon.rotation = Camera.main.transform.rotation;
            icon.localScale = Vector3.one * (0.18f / Mathf.Max(0.01f, transform.lossyScale.x));
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.7f));
            float gap = Mathf.Lerp(0.05f, 0.18f, closing ? 1f-k : k);
            Rect(0, -gap-0.13f, -0.24f, 0.13f, 0.48f);
            Rect(1, gap, -0.24f, 0.13f, 0.48f);
            // One smooth spike silhouette beside the open gate; amber has no activation spike.
            float h = closing ? 0f : 0.8f;
            Segment(2, new Vector2(0.32f, 0), new Vector2(0.45f, 0), 0.035f);
            Segment(3, new Vector2(0.45f, 0), new Vector2(0.51f, h*0.34f), 0.035f);
            Segment(4, new Vector2(0.51f, h*0.34f), new Vector2(0.57f, -h*0.15f), 0.035f);
            Segment(5, new Vector2(0.57f, -h*0.15f), new Vector2(0.63f, 0), 0.035f);
            Segment(6, new Vector2(0.63f, 0), new Vector2(0.77f, 0), 0.035f);
            iconMesh.vertices = vertices; iconMesh.triangles = indices; iconMesh.RecalculateBounds();
            float alpha = Mathf.SmoothStep(0f,1f,age/0.18f) * (1f-Mathf.SmoothStep(0f,1f,(age-0.8f)/0.45f));
            var color = closing ? new Color(1.6f,0.66f,0.12f,alpha) : new Color(0.1f,0.65f,1.8f,alpha);
            iconMaterial.SetColor("_BaseColor", color);
        }
        void Rect(int i, float x, float y, float w, float h)
        {
            int p=i*4; vertices[p]=new Vector3(x,y,0); vertices[p+1]=new Vector3(x+w,y,0); vertices[p+2]=new Vector3(x+w,y+h,0); vertices[p+3]=new Vector3(x,y+h,0);
        }
        void Segment(int i, Vector2 a, Vector2 b, float width)
        {
            var n = new Vector2(-(b-a).y,(b-a).x).normalized * width*0.5f; int p=i*4;
            vertices[p]=a-n; vertices[p+1]=a+n; vertices[p+2]=b+n; vertices[p+3]=b-n;
        }
        void OnDestroy()
        {
            if (lab != null) lab.TestStarted -= OnTest;
            if (iconMesh != null) Destroy(iconMesh);
            if (iconMaterial != null) Destroy(iconMaterial);
        }
    }
}
