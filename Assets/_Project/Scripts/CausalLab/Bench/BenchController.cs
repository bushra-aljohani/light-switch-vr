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
        Vector3 wandPos; Quaternion wandRot; float wandReturnAt = -1f;

        void Start()
        {
            board.Build(lab);
            partner.Build(lab);
            guide.Init(lab, board);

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
        }

        void OnDestroy() { if (lab != null) lab.Changed -= Sync; }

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
