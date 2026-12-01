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

        /// <summary>Desktop only: the simulated controller models are shown small and see-through; F3 (or key 8) switches them off completely.</summary>
        public bool ModelsVisible { get => hands == null || hands.Visible; set { if (hands != null) hands.Visible = value; } }
        BenchHands hands;

        void Start()
        {
            BenchBatching.MergeScene(GameObject.Find("Lab Bench") != null ? GameObject.Find("Lab Bench").transform : null,
                                     new[] { monitor.LearnedChamber, monitor.ControlChamber });
            SetupSolids();
            hands = gameObject.AddComponent<BenchHands>();
            board.Build(lab);
            partner.Build(lab);
            partner.CanFly = () => !intro.Playing;
            guide.Init(lab, board);
            // The rig's gaze interactor clicks any UI button that is looked at for one second (hover to select). On the bench that would press
            // Start, Make a claim or a role note by accident, so it is switched off here.
            var gaze = FindFirstObjectByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRGazeInteractor>();
            if (gaze != null) gaze.hoverToSelect = false;
            intro.Build(lab, partner, guide, monitor, circuit, bell, palette);
            intro.Board = board;
            board.ReplayRequested += intro.Play;
            var classic = BenchClassicPanel.Create(GameObject.Find("Lab Bench") != null ? GameObject.Find("Lab Bench").transform : null, lab, board, dial);
            board.ClassicRequested += classic.Toggle;
            var demo = GetComponent<BenchDemoMode>(); if (demo != null) demo.SetClassic(classic);
            HoldPoseForDesktop();
            SetupWandGuard();
            AddHover();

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
            wand.gameObject.AddComponent<BenchWandTransformer>();       // the wand is held like a tool in the hand (desktop only), see BenchWandTransformer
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

        // the volumes the hands and the wand must not enter (bench, chambers, walls)
        void SetupSolids()
        {
            BenchSolids.Clear();
            var bt = GameObject.Find("Bench top"); if (bt != null) BenchSolids.AddBench(bt.GetComponent<Collider>());
            BenchSolids.AddCollider(monitor.LearnedChamber.GetComponent<Collider>());
            BenchSolids.AddCollider(monitor.ControlChamber.GetComponent<Collider>());
            var inner = new Bounds(); inner.SetMinMax(new Vector3(-3f, 0f, -2.55f), new Vector3(3f, 3f, 2.14f));
            BenchSolids.SetRoom(inner);
        }

        // Hover feedback: tools that can be touched or grabbed grow a little and glow softly while pointed at.
        void AddHover()
        {
            BenchHover.Add(dial.gameObject, 1.06f, "Knob", "Plate");
            BenchHover.Add(bell.gameObject, 1.08f, "Base");
            foreach (var c in FindObjectsByType<BenchCard>(FindObjectsSortMode.None)) { BenchHover.Add(c.gameObject, 1.10f, "Card"); c.gameObject.AddComponent<BenchSolidTransformer>(); }
            if (wand != null) BenchHover.Add(wand.gameObject, 1.04f);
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
