using TMPro;
using UnityEngine;

namespace LightSwitch
{
    public enum MouseAction { Idle, Freeze, Alert, Fast, Approach }

    /// <summary>
    /// Animates the stylised mouse without a skeleton: it paces back and forth in its box (feet swing, body bobs, tail sways)
    /// and reacts to light tests: freeze (stops dead), alert (stops, ears up), walk faster, approach (heads to the light side).
    /// Parts are found by the names set in Blender (Mouse_Foot_Front_L, Mouse_Ear_R, ...).
    /// </summary>
    public class MouseActor : MonoBehaviour
    {
        [SerializeField] float halfWidth = 0.25f;

        Transform model, tail, earL, earR;
        readonly Transform[] feet = new Transform[4];
        readonly Vector3[] footHome = new Vector3[4];
        TMP_Text label;
        float x, dir = 1f, speed = 0.3f, phase, actionTimer, bobHome;
        MouseAction action = MouseAction.Idle;

        public MouseAction Current => action;
        public bool IsFrozen => action == MouseAction.Freeze;

        public void Init(TMP_Text actionLabel)
        {
            label = actionLabel;
            model = transform.GetChild(0);
            bobHome = model.localPosition.y;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Mouse_Tail": tail = t; break;
                    case "Mouse_Ear_L": earL = t; break;
                    case "Mouse_Ear_R": earR = t; break;
                    case "Mouse_Foot_Front_L": feet[0] = t; break;
                    case "Mouse_Foot_Back_R": feet[1] = t; break;    // diagonal pair with front-left
                    case "Mouse_Foot_Front_R": feet[2] = t; break;
                    case "Mouse_Foot_Back_L": feet[3] = t; break;
                }
            }
            for (int i = 0; i < 4; i++) if (feet[i] != null) footHome[i] = feet[i].localPosition;
            SetLabel("");
        }

        /// <summary>Start a reaction for a number of seconds, then go back to pacing.</summary>
        public void Do(MouseAction a, float seconds)
        {
            action = a; actionTimer = seconds;
            SetLabel(a switch { MouseAction.Freeze => "FROZEN", MouseAction.Alert => "alert", MouseAction.Fast => "walking faster", MouseAction.Approach => "approaching", _ => "" });
            if (a == MouseAction.Approach) dir = 1f;
        }

        public void ResetPose()
        {
            action = MouseAction.Idle; actionTimer = 0f; x = 0f; dir = 1f; SetLabel("");
        }

        void SetLabel(string t)
        {
            if (label != null) label.text = t;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (actionTimer > 0f)
            {
                actionTimer -= dt;
                if (actionTimer <= 0f) { action = MouseAction.Idle; SetLabel(""); }
            }

            float target = action switch { MouseAction.Freeze => 0f, MouseAction.Alert => 0f, MouseAction.Fast => 1.0f, MouseAction.Approach => 0.7f, _ => 0.3f };
            if (action == MouseAction.Approach && x >= halfWidth - 0.02f) target = 0f;         // arrived at the light side
            speed = Mathf.MoveTowards(speed, target, dt * 5f);

            x += dir * speed * dt;
            if (action != MouseAction.Approach)
            {
                if (x > halfWidth) { x = halfWidth; dir = -1f; }
                else if (x < -halfWidth) { x = -halfWidth; dir = 1f; }
            }
            else x = Mathf.Min(x, halfWidth);

            var pos = transform.localPosition; pos.x = x; transform.localPosition = pos;
            var want = Quaternion.Euler(0f, dir > 0f ? 90f : -90f, 0f);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, want, dt * 8f);

            phase += dt * speed * 22f;
            float gait = Mathf.Clamp01(speed / 0.3f);
            for (int i = 0; i < 4; i++)
            {
                if (feet[i] == null) continue;
                float p = phase + (i % 2 == 0 ? 0f : Mathf.PI);
                feet[i].localPosition = footHome[i] + new Vector3(0f, Mathf.Max(0f, Mathf.Cos(p)) * 0.02f * gait, Mathf.Sin(p) * 0.06f * gait);
            }
            if (model != null)
            {
                float hop = action == MouseAction.Alert ? Mathf.Abs(Mathf.Sin(Time.time * 18f)) * 0.012f * Mathf.Clamp01(actionTimer) : 0f;
                model.localPosition = new Vector3(model.localPosition.x, bobHome + Mathf.Abs(Mathf.Sin(phase)) * 0.012f * gait + hop, model.localPosition.z);
            }
            if (tail != null) tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 3f + phase * 0.3f) * 14f, 0f);
            float earScale = Mathf.Lerp(earL != null ? earL.localScale.y : 1f, action == MouseAction.Alert ? 1.5f : 1f, dt * 10f);
            if (earL != null) earL.localScale = new Vector3(1f, earScale, 1f);
            if (earR != null) earR.localScale = new Vector3(1f, earScale, 1f);
        }
    }
}
