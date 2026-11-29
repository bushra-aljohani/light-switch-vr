using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// The behaviour monitor for the lab bench: two chambers on the bench instead of the two boxes beside the circuit. Same calls as the classic
    /// MouseMonitor (so the controller does not change), but the pose of the tested mouse stays until the next test and a result icon floats above it.
    /// </summary>
    public class BenchMouseMonitor : MouseMonitor
    {
        [SerializeField] BenchChamber learnedChamber, controlChamber;
        [SerializeField] Material furMaterial, pinkMaterial, eyeMaterial;
        [SerializeField] float chamberMouseScale = 0.14f;

        public BenchChamber LearnedChamber => learnedChamber;
        public BenchChamber ControlChamber => controlChamber;
        bool built;

        public override void Build(Vector2 center, float boxWidth, float boxHeight, float boxDepth, float gap)
        {
            if (built) return;
            built = true;
            Init(learnedChamber); Init(controlChamber);
            SetActiveMouse(false);
        }

        void Init(BenchChamber ch)
        {
            var root = new GameObject("Mouse");
            root.transform.SetParent(ch.mouseRoot, false);
            var actor = root.AddComponent<BenchMouseActor>();
            actor.Init(mousePrefab, chamberMouseScale, furMaterial, pinkMaterial, eyeMaterial);
            ch.Mouse = actor;
            var icon = new GameObject("Result icon");
            icon.transform.SetParent(ch.iconAnchor, false);
            icon.AddComponent<BenchBillboard>();
            var sr = icon.AddComponent<SpriteRenderer>();
            sr.sprite = BenchIcons.Dash; sr.enabled = false;
            icon.transform.localScale = Vector3.one * 0.085f;
            ch.ResultIcon = sr;
        }

        public override void SetActiveMouse(bool control)
        {
            if (learnedChamber != null) learnedChamber.SetActive(!control);
            if (controlChamber != null) controlChamber.SetActive(control);
        }

        /// <summary>A new test starts on this mouse: the old pose and icon go away.</summary>
        public void ClearMouse(bool learned)
        {
            var ch = learned ? learnedChamber : controlChamber;
            if (ch == null) return;
            if (ch.Mouse != null) ch.Mouse.Clear();
            if (ch.ResultIcon != null) ch.ResultIcon.enabled = false;
        }

        public override void React(TestResult r, CausalLabModel model, float seconds = 3.5f)
        {
            var ch = r.mouseLearnedFear ? learnedChamber : controlChamber;
            MouseAction a = MouseAction.Idle;
            if (r.behaviours.Contains("beh_freezing")) a = MouseAction.Freeze;
            else if (r.behaviours.Contains("beh_walking")) a = MouseAction.Fast;
            else if (r.behaviours.Contains("beh_approach")) a = MouseAction.Approach;
            else if (r.behaviours.Contains("beh_alert")) a = MouseAction.Alert;
            if (ch.Mouse != null) ch.Mouse.Hold(a);
            if (ch.ResultIcon != null) { ch.ResultIcon.sprite = BenchIcons.For(a); ch.ResultIcon.enabled = true; }
        }

        public override void ResetMice()
        {
            foreach (var ch in new[] { learnedChamber, controlChamber })
            {
                if (ch == null) continue;
                if (ch.Mouse != null) ch.Mouse.ResetPose();
                if (ch.ResultIcon != null) ch.ResultIcon.enabled = false;
            }
        }
    }
}
