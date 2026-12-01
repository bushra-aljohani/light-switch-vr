using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// The mouse in a bench chamber. Same stylised model as the classic lab (our own work), with bench materials and poses that stay until the next test:
    ///   idle   paces slowly
    ///   freeze stops dead, crouches low, ears flat, tail straight, a cold blue-white tint
    ///   alert  stops, rises on its hind legs, ears up, looks around (clearly different from freezing)
    ///   fast   runs along the chamber, stretched out, quick legs
    /// </summary>
    public class BenchMouseActor : MonoBehaviour
    {
        [SerializeField] float halfWidth = 0.035f;      // the mouse (body, nose and curled tail) always stays inside the chamber

        Transform model, tail, earL, earR;
        readonly Transform[] feet = new Transform[4];
        readonly Vector3[] footHome = new Vector3[4];
        readonly System.Collections.Generic.List<Renderer> furRenderers = new System.Collections.Generic.List<Renderer>();
        float x, dir = 1f, speed = 0.06f, phase, pitch, crouch = 1f, stretch = 1f, earScale = 1f, tint, look;
        MouseAction action = MouseAction.Idle;
        MaterialPropertyBlock block;
        Color furColor = Color.white;

        public MouseAction Pose => action;

        public void Init(GameObject mousePrefab, float scale, Material fur, Material pink, Material eye)
        {
            var go = Instantiate(mousePrefab, transform);
            go.name = "Model"; go.transform.localScale = Vector3.one * scale;
            model = go.transform;
            block = new MaterialPropertyBlock();
            if (fur != null && fur.HasProperty("_BaseColor")) furColor = fur.GetColor("_BaseColor");
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name;
                if (n.Contains("Body") || n.Contains("Head")) { if (fur != null) r.sharedMaterial = fur; furRenderers.Add(r); }
                else if (n.Contains("Eye")) { if (eye != null) r.sharedMaterial = eye; }
                else if (pink != null) r.sharedMaterial = pink;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                switch (t.name)
                {
                    case "Mouse_Tail": tail = t; break;
                    case "Mouse_Ear_L": earL = t; break;
                    case "Mouse_Ear_R": earR = t; break;
                    case "Mouse_Foot_Front_L": feet[0] = t; break;
                    case "Mouse_Foot_Back_R": feet[1] = t; break;
                    case "Mouse_Foot_Front_R": feet[2] = t; break;
                    case "Mouse_Foot_Back_L": feet[3] = t; break;
                }
            for (int i = 0; i < 4; i++) if (feet[i] != null) footHome[i] = feet[i].localPosition;
            if (tail != null) tail.localScale = new Vector3(1f, 1f, 0.5f);       // a shorter tail that curls up, so it never pokes through the glass
        }

        /// <summary>Show a pose until Clear() is called (until the next test).</summary>
        public void Hold(MouseAction a) { action = a; }
        public void Clear() { action = MouseAction.Idle; }
        public void ResetPose() { action = MouseAction.Idle; x = 0f; dir = 1f; }

        void Update()
        {
            if (model == null) return;
            float dt = Time.deltaTime;
            float targetSpeed = action switch { MouseAction.Freeze => 0f, MouseAction.Alert => 0f, MouseAction.Fast => 0.40f, MouseAction.Approach => 0.40f, _ => 0.06f };
            speed = Mathf.MoveTowards(speed, targetSpeed, dt * 2.5f);
            x += dir * speed * dt;
            if (x > halfWidth) { x = halfWidth; dir = -1f; } else if (x < -halfWidth) { x = -halfWidth; dir = 1f; }
            var pos = transform.localPosition; pos.x = x; transform.localPosition = pos;
            look = action == MouseAction.Alert ? Mathf.Sin(Time.time * 2.2f) * 28f : 0f;
            var want = Quaternion.Euler(0f, (dir > 0f ? 90f : -90f) + look, 0f);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, want, dt * 6f);

            phase += dt * speed * 60f;
            float gait = Mathf.Clamp01(speed / 0.06f);
            for (int i = 0; i < 4; i++)
            {
                if (feet[i] == null) continue;
                float p = phase + (i % 2 == 0 ? 0f : Mathf.PI);
                feet[i].localPosition = footHome[i] + new Vector3(0f, Mathf.Max(0f, Mathf.Cos(p)) * 0.02f * gait, Mathf.Sin(p) * 0.07f * gait);
            }

            // pose targets (smoothed so the change is visible but not jumpy)
            float tPitch = action == MouseAction.Alert ? -14f : action == MouseAction.Freeze ? 7f : action == MouseAction.Fast ? 4f : 0f;
            float tCrouch = action == MouseAction.Freeze ? 0.85f : 1f;
            float tStretch = action == MouseAction.Fast ? 1.15f : 1f;
            float tEar = action == MouseAction.Alert ? 1.6f : action == MouseAction.Freeze ? 0.65f : 1f;
            float tTint = action == MouseAction.Freeze ? 1f : 0f;
            float k = dt * 9f;
            pitch = Mathf.Lerp(pitch, tPitch, k); crouch = Mathf.Lerp(crouch, tCrouch, k); stretch = Mathf.Lerp(stretch, tStretch, k);
            earScale = Mathf.Lerp(earScale, tEar, k); tint = Mathf.Lerp(tint, tTint, k);
            model.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            float s = Mathf.Abs(model.localScale.x);
            model.localScale = new Vector3(s, s * crouch, s * stretch);
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.006f * gait;
            model.localPosition = new Vector3(0f, bob, 0f);
            if (tail != null)
            {
                bool still = action == MouseAction.Freeze;
                tail.localRotation = Quaternion.Euler(-30f, still ? 0f : Mathf.Sin(Time.time * 3f + phase * 0.3f) * 10f, 0f);
            }
            if (earL != null) earL.localScale = new Vector3(1f, earScale, 1f);
            if (earR != null) earR.localScale = new Vector3(1f, earScale, 1f);
            Color c = Color.Lerp(furColor, new Color(0.72f, 0.86f, 1f), tint);
            foreach (var r in furRenderers) BenchGlow.Tint(r, c);
        }
    }
}
