using UnityEngine;

namespace LightSwitch
{

    /// <summary>
    /// Presentation and interaction layer of the lab bench. It does not decide anything: input from the physical tools goes to the same public
    /// methods that the classic panels use (SetLight, ToggleTone, SetPrediction, SetControlMouse, wand and ray selection of a group), and
    /// every tool shows what the CausalLabModel says (so keys, autoplay and Restart also move the dial, the cards and the chambers).
    /// </summary>
    public class BenchController : MonoBehaviour
    {
        [SerializeField] CausalLabController lab;
        [SerializeField] BenchDial dial;
        [SerializeField] BenchBell bell;
        [SerializeField] BenchSlot slot;
        [SerializeField] BenchMouseMonitor monitor;
        [SerializeField] BenchBoard board;
        [SerializeField] BenchPartner partner;
        [SerializeField] BenchGuide guide;
        [SerializeField] CircuitView circuit;
        [SerializeField] LightWand wand;
        [SerializeField] BenchIntro intro;
        [SerializeField] Palette palette;
        Vector3 wandPos; Quaternion wandRot; float wandReturnAt = -1f;

        /// <summary>Desktop only: the simulated controller models cover the bench, so they are hidden by default (the ray stays). F3 toggles.</summary>
        public bool ModelsVisible;
        float nextModelCheck;

        void Start()
        {
            BenchBatching.MergeScene(GameObject.Find("Lab Bench") != null ? GameObject.Find("Lab Bench").transform : null,
                                     new[] { monitor.LearnedChamber, monitor.ControlChamber });
            board.Build(lab);
            partner.Build(lab);
            guide.Init(lab, board);
            // The rig's gaze interactor clicks any UI button that is looked at for one second (hover to select). On the bench that would press
            // Start, Make a claim or a role note by accident, so it is switched off here.
            var gaze = FindFirstObjectByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRGazeInteractor>();
            if (gaze != null) gaze.hoverToSelect = false;
            intro.Build(lab, partner, guide, monitor, circuit, bell, palette);
            intro.Board = board;
            board.ReplayRequested += intro.Play;
            HoldPoseForDesktop();
            SetupWandGuard();

            dial.Chosen += mode => lab.SetLight(mode);
            bell.Pressed += () => { if (lab.Model.InStageB) lab.ToggleTone(); };
            slot.Placed += freeze => lab.SetPrediction(freeze);
            monitor.LearnedChamber.Chosen += control => lab.SetControlMouse(control);
            monitor.ControlChamber.Chosen += control => lab.SetControlMouse(control);

            if (wand != null) { wandPos = wand.transform.position; wandRot = wand.transform.rotation; }
            lab.TestFinished += _ => wandReturnAt = Time.time + 0.8f;      // the wand goes back to its stand after a keyboard/autoplay test (never while a hand holds it)
            lab.Changed += Sync;
            lab.TestStarted += r => monitor.ClearMouse(r.mouseLearnedFear);

            foreach (var id in CausalLabModel.GroupIds)
            {
                var node = circuit.Node(id);
                if (node != null && node.GetComponent<BenchHalo>() == null) node.gameObject.AddComponent<BenchHalo>();
            }
            Sync();
            StartCoroutine(FontPass());
            if (intro.AutoStart) intro.Play();          // the story, once, at the start
        }

        // One font for all text (Inter): everything that still uses the default font (3D labels, the Demo Mode hint) is switched once the scene is up.
        System.Collections.IEnumerator FontPass()
        {
            yield return null;
            ApplyInter();
            yield return new WaitForSeconds(1f);
            ApplyInter();
        }

        static void ApplyInter()
        {
            foreach (var t in FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include))
                if (t.font != null && t.font.name.StartsWith("Liberation")) BenchUi.ApplyFont(t);
        }

        // On the desktop (simulator) the held wand sits lower right in the view, angled towards the middle, so it never covers the chambers.
        // In a headset the wand stays exactly in the hand.
        void HoldPoseForDesktop()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (wand == null || UnityEngine.XR.XRSettings.isDeviceActive) return;
            var grab = wand.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            if (grab == null) return;
            var at = new GameObject("Desktop hold pose").transform;
            at.SetParent(wand.transform, false);
            at.localPosition = new Vector3(-0.22f, 0.02f, -0.10f);                       // the wand ends up 0.22 m right of the hand and a little forward: at the right side of the picture, above the chambers
            at.localRotation = Quaternion.Inverse(Quaternion.Euler(-16f, -22f, 0f));        // pointing a little up and towards the middle
            grab.attachTransform = at;
            gameObject.AddComponent<BenchViewLock>();
#endif
        }

        void SetupWandGuard()
        {
            if (wand == null) return;
            var g = wand.gameObject.AddComponent<BenchWandGuard>();
            g.chambers = new[] { monitor.LearnedChamber.GetComponent<BoxCollider>(), monitor.ControlChamber.GetComponent<BoxCollider>() };
            foreach (var t in wand.GetComponentsInChildren<Transform>()) { if (t.name == "Handle") g.handle = t; else if (t.name == "Tip") g.tip = t; }
            g.restPosition = wand.transform.position; g.restRotation = wand.transform.rotation;
            var bt = GameObject.Find("Bench top"); if (bt != null) g.benchTop = bt.GetComponent<Collider>();
            g.grab = wand.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        }

        void OnDestroy() { if (lab != null) lab.Changed -= Sync; }

        void LateUpdate()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (ModelsVisible || UnityEngine.XR.XRSettings.isDeviceActive || Time.time < nextModelCheck) return;
            nextModelCheck = Time.time + 0.2f;
            foreach (var n in new[] { "Left Controller Visual", "Right Controller Visual" })
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                foreach (var r in go.GetComponentsInChildren<Renderer>(false)) if (!(r is LineRenderer)) r.enabled = false;
            }
#endif
        }

        void Update()
        {
            if (wand == null || wandReturnAt < 0f || Time.time < wandReturnAt) return;
            wandReturnAt = -1f;
            var grab = wand.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            if (grab != null && grab.isSelected) return;
            var rb = wand.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            wand.transform.SetPositionAndRotation(wandPos, wandRot);
        }

        void Sync()
        {
            var m = lab.Model;
            dial.AmberUnlocked = m.InStageB;
            dial.ShowMode(m.SelectedLight);
            bell.SetLocked(!m.InStageB);
            bell.SetOn(m.ToneOn);
            slot.Show(m.Prediction);
            monitor.SetActiveMouse(m.ControlMouseSelected);
        }
    }
}
