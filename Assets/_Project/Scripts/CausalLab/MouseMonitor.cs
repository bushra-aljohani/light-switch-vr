using TMPro;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// The behaviour monitor: two glass boxes side by side in the circuit, one with the mouse that learned fear,
    /// one with the control mouse. The active mouse (the one the next test uses) has a brighter box.
    /// </summary>
    public class MouseMonitor : MonoBehaviour
    {
        [SerializeField] protected GameObject mousePrefab;
        [SerializeField] protected Material glassMaterial;
        [SerializeField] protected Material floorMaterial;
        [SerializeField] float mouseScale = 0.6f;

        static readonly int ActiveId = Shader.PropertyToID("_Active");

        public MouseActor Learned { get; private set; }
        public MouseActor Control { get; private set; }
        Renderer learnedGlass, controlGlass;
        TMP_Text learnedResult, controlResult;
        MaterialPropertyBlock block;

        /// <summary>Build both boxes. "center" is in this object's local space.</summary>
        public virtual void Build(Vector2 center, float boxWidth, float boxHeight, float boxDepth, float gap)
        {
            block = new MaterialPropertyBlock();
            float yTop = center.y + (boxHeight + gap) * 0.5f, yBottom = center.y - (boxHeight + gap) * 0.5f;
            Learned = MakeBox("Learned mouse box", new Vector3(center.x, yTop, 0f), boxWidth, boxHeight, boxDepth,
                              "Learned fear", out learnedGlass, out learnedResult);
            Control = MakeBox("Control mouse box", new Vector3(center.x, yBottom, 0f), boxWidth, boxHeight, boxDepth,
                              "Control mouse", out controlGlass, out controlResult);
            SetActiveMouse(false);
        }

        MouseActor MakeBox(string name, Vector3 pos, float w, float h, float d, string title, out Renderer glass, out TMP_Text result)
        {
            var box = new GameObject(name).transform;
            box.SetParent(transform, false); box.localPosition = pos;

            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.name = "Glass"; g.transform.SetParent(box, false);
            g.transform.localScale = new Vector3(w, h, d);
            glass = g.GetComponent<MeshRenderer>(); glass.sharedMaterial = glassMaterial;
            glass.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var f = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(f.GetComponent<Collider>());
            f.name = "Floor"; f.transform.SetParent(box, false);
            f.transform.localScale = new Vector3(w, 0.02f, d); f.transform.localPosition = new Vector3(0, -h * 0.5f, 0);
            f.GetComponent<MeshRenderer>().sharedMaterial = floorMaterial;

            var mouseRoot = new GameObject("Mouse");
            mouseRoot.transform.SetParent(box, false);
            mouseRoot.transform.localPosition = new Vector3(0, -h * 0.5f + 0.01f, 0);
            var m = Instantiate(mousePrefab, mouseRoot.transform);
            m.name = "Model"; m.transform.localScale = Vector3.one * mouseScale;
            var actor = mouseRoot.AddComponent<MouseActor>();
            var actionLabel = MakeText("Action", box, new Vector3(0, h * 0.5f - 0.12f, -d * 0.5f - 0.01f), 1.8f, new Color(0.7f, 1f, 1f));
            actor.Init(actionLabel);

            MakeText("Title", box, new Vector3(0, h * 0.5f + 0.14f, -d * 0.5f - 0.01f), 2.0f, new Color(0.8f, 0.92f, 1f)).text = title;
            result = MakeText("Result", box, new Vector3(0, -h * 0.5f - 0.24f, -d * 0.5f - 0.01f), 2.0f, new Color(0.65f, 0.8f, 0.9f));
            result.text = "not tested";
            return actor;
        }

        TMP_Text MakeText(string name, Transform parent, Vector3 localPos, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
            var t = go.AddComponent<TextMeshPro>();
            t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = color; t.fontStyle = FontStyles.Bold;
            t.rectTransform.sizeDelta = new Vector2(2.6f, 0.3f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        /// <summary>Brighten the box of the mouse that the next test will use.</summary>
        public virtual void SetActiveMouse(bool control)
        {
            Set(learnedGlass, control ? 0f : 0.35f);
            Set(controlGlass, control ? 0.35f : 0f);
        }

        void Set(Renderer r, float active)
        {
            if (r == null) return;
            r.GetPropertyBlock(block); block.SetFloat(ActiveId, active); r.SetPropertyBlock(block);
        }

        /// <summary>Show the outcome of a test: the mouse in question reacts and its result line is updated.</summary>
        public virtual void React(TestResult r, CausalLabModel model, float seconds = 3.5f)
        {
            var actor = r.mouseLearnedFear ? Learned : Control;
            var result = r.mouseLearnedFear ? learnedResult : controlResult;
            // strongest reaction first: freezing beats everything
            MouseAction a = MouseAction.Idle; string text = "nothing happened";
            if (r.behaviours.Contains("beh_freezing")) { a = MouseAction.Freeze; text = "froze"; }
            else if (r.behaviours.Contains("beh_walking")) { a = MouseAction.Fast; text = "walked faster"; }
            else if (r.behaviours.Contains("beh_approach")) { a = MouseAction.Approach; text = "approached"; }
            else if (r.behaviours.Contains("beh_alert")) { a = MouseAction.Alert; text = "was alert"; }
            if (a != MouseAction.Idle) actor.Do(a, seconds);
            string what = r.groupId == null ? "Tone" : model.Letter(r.groupId) + (r.light == LightMode.Amber ? " amber" : " blue") + (r.tone ? " + tone" : "");
            result.text = $"{what}: {text}";
        }

        public virtual void ResetMice()
        {
            if (Learned != null) Learned.ResetPose();
            if (Control != null) Control.ResetPose();
            if (learnedResult != null) learnedResult.text = "not tested";
            if (controlResult != null) controlResult.text = "not tested";
        }
    }
}
