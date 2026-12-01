#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace LightSwitch
{
    /// <summary>
    /// Editor test helper (never in a build): drives the XR Interaction Simulator the way a person does, with virtual keyboard and mouse devices
    /// (key presses, mouse position, mouse button). Nothing here calls a lab method: every action goes through the simulator, its simulated hands,
    /// the XR Interaction Toolkit (ray, grab, socket, UI) and the Demo Mode keys. Used by the walk-through test (T-179).
    /// </summary>
    public class BenchSimDriver : MonoBehaviour
    {
        public static BenchSimDriver Instance;
        public readonly List<string> Log = new List<string>();
        public bool Running;
        Keyboard kb; Mouse mouse;

        public static BenchSimDriver Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Bench Sim Driver");
            Instance = go.AddComponent<BenchSimDriver>();
            return Instance;
        }

        void OnEnable()
        {
            kb = InputSystem.GetDevice<Keyboard>("SimKeyboard") ?? InputSystem.AddDevice<Keyboard>("SimKeyboard");
            mouse = InputSystem.GetDevice<Mouse>("SimMouse") ?? InputSystem.AddDevice<Mouse>("SimMouse");
            // the Game view may not have the focus while a script drives the test: let all input reach the game (restored in OnDisable)
            // an action that reads two mice takes the one with the larger position value: the real mouse is switched off while the script drives
            foreach (var m in InputSystem.devices) if (m != mouse && m.enabled) { InputSystem.DisableDevice(m); disabledMice.Add(m); }
            // the Editor may not have the focus while a script drives the test (the Input System would then switch the simulated hands off): ignore the focus
            savedBehavior = InputSystem.settings.editorInputBehaviorInPlayMode; savedBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach (var d in InputSystem.devices) if (!d.enabled) InputSystem.EnableDevice(d);
        }

        InputSettings.EditorInputBehaviorInPlayMode savedBehavior; InputSettings.BackgroundBehavior savedBackground;
        readonly List<InputDevice> disabledMice = new List<InputDevice>();

        void OnDisable()
        {
            InputSystem.settings.editorInputBehaviorInPlayMode = savedBehavior; InputSystem.settings.backgroundBehavior = savedBackground;
            foreach (var m in disabledMice) if (m != null) InputSystem.EnableDevice(m);
            disabledMice.Clear();
            if (kb != null) InputSystem.RemoveDevice(kb);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
        }

        // when the Editor loses the focus the Input System switches devices off: keep the two test devices on
        void Update()
        {
            if (kb != null && !kb.enabled) InputSystem.EnableDevice(kb);
            if (mouse != null && !mouse.enabled) InputSystem.EnableDevice(mouse);
        }

        /// <summary>Reads a value at the end of the next frame (after LateUpdate and the pre-render hooks) and logs it.</summary>
        public void ProbeLater(System.Func<string> f) { StartCoroutine(ProbeRoutine(f)); }
        IEnumerator ProbeRoutine(System.Func<string> f) { yield return new WaitForEndOfFrame(); Say(f()); }

        public void Say(string s) { Log.Add(Time.frameCount + " " + s); }
        public string Dump() { var sb = new StringBuilder(); foreach (var l in Log) sb.AppendLine(l); return sb.ToString(); }

        // ------------------------------------------------------------------ devices
        readonly HashSet<Key> down = new HashSet<Key>();
        void Apply() { var arr = new Key[down.Count]; down.CopyTo(arr); InputSystem.QueueStateEvent(kb, new KeyboardState(arr)); }
        public void KeyDown(Key key) { down.Add(key); Apply(); }
        public void KeyUp(Key key) { down.Remove(key); Apply(); }

        public IEnumerator Press(Key key, float hold = 0.1f)
        {
            KeyDown(key);
            yield return new WaitForSecondsRealtime(hold);
            KeyUp(key);
            yield return new WaitForSecondsRealtime(0.1f);
        }

        public IEnumerator TypeChars(string text)
        {
            foreach (char ch in text)
            {
                var ev = TextEvent.Create(kb.deviceId, ch);
                InputSystem.QueueEvent(ref ev);
                yield return new WaitForSecondsRealtime(0.03f);
            }
        }

        // The simulator's "mouse point" and "mouse click" inputs are switched to manual values (the XRI input readers allow that), so the mouse is
        // simulated without a second mouse device. The simulator then aims its right controller at the point, and a click is a grip press
        // (an object) or a trigger press (a UI button), exactly as with a real mouse.
        UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputValueReader<Vector2> pointReader;
        UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader clickReader;
        Vector2 mousePos;
        public void UseManualMouse()
        {
            var sim = FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator>();
            pointReader = new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputValueReader<Vector2>();
            pointReader.inputSourceMode = UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputValueReader.InputSourceMode.ManualValue;
            clickReader = new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader();
            clickReader.inputSourceMode = UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue;
            sim.mousePointInput = pointReader; sim.mouseClickInput = clickReader;
            MouseAt(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
        }
        public void MouseAt(Vector2 screen) { mousePos = screen; if (pointReader != null) pointReader.manualValue = screen; }
        public IEnumerator MouseMove(Vector2 to, float seconds = 0.4f)
        {
            Vector2 from = mousePos;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                MouseAt(Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            MouseAt(to);
            yield return new WaitForSecondsRealtime(0.1f);
        }
        public void MouseButton(bool down)
        {
            if (clickReader == null) return;
            clickReader.manualPerformed = down; clickReader.manualValue = down ? 1f : 0f;
            if (down) clickReader.manualFramePerformed = Time.frameCount + 1; else clickReader.manualFrameCompleted = Time.frameCount + 1;
        }
        public IEnumerator Click(float hold = 0.15f)
        {
            MouseButton(true); yield return new WaitForSecondsRealtime(hold); MouseButton(false); yield return new WaitForSecondsRealtime(0.2f);
        }

        // The trigger of the simulated right hand (the "activate" input of its ray interactor) is a manual reader too: the simulator's own Space toggle
        // did not reach the controller in this setup. Used for the wand (grip held by the mouse button, trigger here).
        UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader triggerReader;
        public void UseManualTrigger()
        {
            foreach (var n in FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor>(FindObjectsSortMode.None))
            {
                if (n.transform.parent == null || n.transform.parent.name != "Right Controller") continue;
                triggerReader = new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader();
                triggerReader.inputSourceMode = UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue;
                n.activateInput = triggerReader;
            }
        }
        public void TriggerHand(bool down)
        {
            if (triggerReader == null) return;
            triggerReader.manualPerformed = down; triggerReader.manualValue = down ? 1f : 0f;
            if (down) triggerReader.manualFramePerformed = Time.frameCount + 1; else triggerReader.manualFrameCompleted = Time.frameCount + 1;
        }

        public Vector2 ScreenOf(Vector3 world)
        {
            var cam = Camera.main; var p = cam.WorldToScreenPoint(world);
            return new Vector2(p.x, p.y);
        }

        public bool InView(Vector3 world)
        {
            var cam = Camera.main; var p = cam.WorldToViewportPoint(world);
            return p.z > 0f && p.x > 0.02f && p.x < 0.98f && p.y > 0.02f && p.y < 0.98f;
        }

        // ------------------------------------------------------------------ simulated hands (the simulator's own controller devices)
        // The XR Interaction Simulator is paused and its simulated right controller is driven directly: position, rotation, grip (select) and
        // trigger (activate / UI press). From there everything is the normal XR Interaction Toolkit path: ray, hover, grab, socket, UI.
        UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRSimulatedController rightDev, leftDev;
        Transform offset;
        public bool Direct { get; private set; }
        public Vector3 HandPos = new Vector3(0.14f, 1.22f, 0.30f); public Quaternion HandRot = Quaternion.identity;
        public float Grip, Trigger;

        UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRSimulatedController Find(string usage)
        {
            foreach (var d in InputSystem.devices)
                if (d is UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRSimulatedController c && d.usages.Count > 0 && d.usages[0] == usage) return c;
            return null;
        }

        public void UseDirect(bool on)
        {
            var sim = FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator>();
            if (sim != null) sim.enabled = !on;
            Direct = on;
            if (on)
            {
                rightDev = Find("RightHand"); leftDev = Find("LeftHand");
                var rc = FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>();
                offset = Camera.main.transform.parent;
                SendHands();
            }
        }

        UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRSimulatedControllerState StateOf(Vector3 world, Quaternion rot, float grip, float trigger)
        {
            var st = new UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRSimulatedControllerState
            {
                isTracked = true, trackingState = 3, grip = grip, trigger = trigger,
                devicePosition = offset.InverseTransformPoint(world), deviceRotation = Quaternion.Inverse(offset.rotation) * rot
            };
            if (grip > 0.5f) st = st.WithButton(UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.ControllerButton.GripButton);
            if (trigger > 0.5f) st = st.WithButton(UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.ControllerButton.TriggerButton);
            return st;
        }

        void SendHands()
        {
            if (!Direct || offset == null) return;
            if (rightDev != null) InputSystem.QueueStateEvent(rightDev, StateOf(HandPos, HandRot, Grip, Trigger));
            if (leftDev != null) InputSystem.QueueStateEvent(leftDev, StateOf(new Vector3(-0.14f, 1.22f, 0.30f), Quaternion.identity, 0f, 0f));
        }

        void LateUpdate() { SendHands(); }

        /// <summary>Points the right hand at a world point (the hand stays where it is, or moves to "from" if given).</summary>
        public IEnumerator Aim(Vector3 target, float seconds = 0.5f, Vector3? from = null)
        {
            Vector3 p0 = HandPos, p1 = from ?? HandPos; Quaternion r0 = HandRot, r1 = Quaternion.LookRotation((target - p1).normalized, Vector3.up);
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                HandPos = Vector3.Lerp(p0, p1, k); HandRot = Quaternion.Slerp(r0, r1, k);
                yield return null;
            }
            HandPos = p1; HandRot = r1;
            yield return new WaitForSecondsRealtime(0.15f);
        }

        /// <summary>The ray comes from the hand; to carry something to "target" the hand turns so that its ray ends there. One call = move the held thing.</summary>
        public IEnumerator Carry(Vector3 target, float seconds = 0.8f) { return Aim(target, seconds); }

        public IEnumerator Squeeze(bool on) { Grip = on ? 1f : 0f; yield return new WaitForSecondsRealtime(0.25f); }
        public IEnumerator Pull(bool on) { Trigger = on ? 1f : 0f; yield return new WaitForSecondsRealtime(0.25f); }
        public IEnumerator PullTap() { Trigger = 1f; yield return new WaitForSecondsRealtime(0.2f); Trigger = 0f; yield return new WaitForSecondsRealtime(0.25f); }

        public Keyboard Keys => kb;
        public Mouse Mouse => mouse;
    }
}
#endif
