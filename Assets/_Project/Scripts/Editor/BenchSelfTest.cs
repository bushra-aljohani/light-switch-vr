using System.Collections;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightSwitch.EditorTools
{
    /// <summary>
    /// Menu "Tools / Light Switch / Bench Self Test" (Play mode, scene CausalLabBench): drives the bench tools through the real XR Interaction Toolkit
    /// (a test hand selects the bell, dial, chamber, group and a card through the XRInteractionManager) and checks the lab model reacts.
    /// It does not replace a hand test in the headset or the simulator. The result goes to the Console.
    /// </summary>
    public static class BenchSelfTest
    {
        static IEnumerator routine;
        static StringBuilder log;
        static int pass, fail;

        [MenuItem("Tools/Light Switch/Bench Self Test")]
        public static void Run()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[Bench self test] Press Play in the scene CausalLabBench first."); return; }
            if (routine != null) return;
            pass = fail = 0; log = new StringBuilder("[Bench self test]\n");
            routine = Steps();
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            bool more = false;
            try { more = routine != null && routine.MoveNext(); }
            catch (System.Exception e) { log.AppendLine("EXCEPTION: " + e); fail++; }
            if (more) return;
            EditorApplication.update -= Tick; routine = null;
            log.AppendLine($"=> {pass} passed, {fail} failed");
            if (fail == 0) Debug.Log(log.ToString()); else Debug.LogError(log.ToString());
        }

        static void Check(string name, bool ok, string detail = "")
        {
            if (ok) pass++; else fail++;
            log.AppendLine($"{(ok ? "PASS" : "FAIL")}  {name} {detail}");
        }

        // waits for the time AND for enough game frames (the Editor may run fewer frames while it is in the background)
        static IEnumerator Wait(float s) { float end = Time.realtimeSinceStartup + s; int frames = Time.frameCount + Mathf.CeilToInt(s * 30f); while (Time.realtimeSinceStartup < end || Time.frameCount < frames) yield return null; }

        static IEnumerator Steps()
        {
            var lab = Object.FindFirstObjectByType<CausalLabController>();
            if (lab == null || !lab.BenchMode) { Check("scene is the lab bench", false); yield break; }
            var intro = Object.FindFirstObjectByType<BenchIntro>();
            if (intro != null && intro.Playing) { intro.Skip(); yield return Wait(1.5f); }
            Check("the story intro can be skipped and unlocks the lab", intro == null || (!intro.Playing && !lab.InputLocked));
            lab.Restart(12345);
            yield return Wait(0.3f);
            var m = lab.Model;
            var mgr = Object.FindFirstObjectByType<XRInteractionManager>();
            var handGo = new GameObject("Bench self test hand");
            var sc = handGo.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 0.02f;
            var hand = handGo.AddComponent<XRDirectInteractor>();
            yield return null;

            var bell = Object.FindFirstObjectByType<BenchBell>();
            var dial = Object.FindFirstObjectByType<BenchDial>();
            var slot = Object.FindFirstObjectByType<BenchSlot>();
            var mon = Object.FindFirstObjectByType<BenchMouseMonitor>();
            var board = Object.FindFirstObjectByType<BenchBoard>();

            void Select(Component target) { mgr.SelectEnter(hand, (IXRSelectInteractable)target.GetComponent<XRBaseInteractable>()); }
            void Release(Component target) { mgr.SelectExit(hand, (IXRSelectInteractable)target.GetComponent<XRBaseInteractable>()); }

            // 1. bell is locked in Stage A
            Select(bell); yield return Wait(0.1f); Release(bell); yield return Wait(0.6f);
            Check("bell does nothing in Stage A (locked)", !m.ToneOn);

            // 2. dial: blue is allowed, amber and off are locked in Stage A
            var face = dial.transform.Find("Face");
            void Aim(Vector3 localOnFace) { handGo.transform.position = face.TransformPoint(localOnFace) + face.up * 0.3f; handGo.transform.rotation = Quaternion.LookRotation(-face.up, face.forward); }
            Aim(new Vector3(0.06f, 0f, 0.02f)); Select(dial); Release(dial); yield return null;
            Check("dial: amber side refused in Stage A", m.SelectedLight == LightMode.Blue && dial.Mode == LightMode.Blue);
            Aim(new Vector3(-0.06f, 0f, 0.02f)); Select(dial); Release(dial); yield return null;
            Check("dial: blue side keeps blue", m.SelectedLight == LightMode.Blue);

            // 3. chamber: touching the control chamber makes it the active mouse
            var control = mon.ControlChamber; var learned = mon.LearnedChamber;
            Select(control); Release(control); yield return null;
            Check("touching the control chamber selects the control mouse", m.ControlMouseSelected);
            ((ILightTarget)learned).SetIlluminated(true); yield return null;
            Check("aiming the wand at the learned chamber selects the learned mouse", !m.ControlMouseSelected);

            // 4. a card: grab it, carry it to the slot, let go; the socket takes it and the model gets the prediction
            var card = Object.FindObjectsByType<BenchCard>(FindObjectsSortMode.None)[0];
            foreach (var c in Object.FindObjectsByType<BenchCard>(FindObjectsSortMode.None)) if (c.freeze) card = c;
            var sock = slot.GetComponentInChildren<XRSocketInteractor>();
            Object.Destroy(handGo);                        // a fresh hand for the card (the first one has been used for the dial and chambers)
            handGo = new GameObject("Bench self test hand 2");
            var sc2 = handGo.AddComponent<SphereCollider>(); sc2.isTrigger = true; sc2.radius = 0.02f;
            hand = handGo.AddComponent<XRDirectInteractor>();
            yield return null;
            handGo.transform.position = card.transform.position;
            Select(card); yield return Wait(0.5f);
            log.AppendLine("      after grab: card " + card.transform.position.ToString("F3") + " hand " + handGo.transform.position.ToString("F3") + " selected=" + card.Grab.isSelected);
            handGo.transform.position = sock.transform.position;
            yield return Wait(0.3f);
            log.AppendLine("      +0.3 s: card " + card.transform.position.ToString("F3") + " hand " + handGo.transform.position.ToString("F3") + " socket " + sock.transform.position.ToString("F3"));
            yield return Wait(1.0f);
            float dist = Vector3.Distance(card.transform.position, sock.transform.position);
            Release(card);
            { float until = Time.realtimeSinceStartup + 5f; while (slot.Current == null && Time.realtimeSinceStartup < until) yield return null; }
            yield return Wait(0.5f);
            log.AppendLine("      (card was " + dist.ToString("F3") + " m from the socket when let go)");
            Check("card dropped at the slot is taken by the socket", slot.Current == card, "(current=" + (slot.Current ? slot.Current.name : "none") + ")");
            Check("the 'Freeze' card sets the prediction to freeze", m.Prediction == true);

            // 5. touching a group in the hologram selects it (no test)
            var circuit = Object.FindFirstObjectByType<CircuitView>();
            var node = circuit.Node(m.IdOfLetter("B"));
            int before = m.TestsUsed;
            Select(node); Release(node); yield return null;
            Check("touching a group selects it without firing", m.SelectedGroup == m.IdOfLetter("B") && m.TestsUsed == before);

            // 6. the wand beam on a group fires a test (the beam is simulated by the wand's own light call)
            lab.WandFire(); yield return Wait(2f); while (lab.Busy) yield return null; yield return Wait(0.5f);
            Check("wand on a group fires one test", m.TestsUsed == before + 1);
            Check("the evidence board has a row", m.History.Count == 1);
            Check("slot is empty again after the test (cards go home)", slot.Current == null && !m.Prediction.HasValue,
                "(current=" + (slot.Current ? slot.Current.name : "none") + ", prediction=" + m.Prediction + ", freeze card at " + card.transform.position.ToString("F2") + ")");
            var pose = mon.LearnedChamber.Mouse.Pose;
            Check("the tested mouse keeps its pose (freeze) until the next test", pose == MouseAction.Freeze, "(" + pose + ")");

            // 7. Stage B: the control run unlocks it; then the bell rings the tone and the dial accepts amber
            lab.SetPrediction(false); lab.SetControlMouse(true); lab.FireNow();
            yield return Wait(1f); while (lab.Busy) yield return null; yield return Wait(0.5f);
            Check("a control run on the same group completes Stage A", m.StageAComplete);
            Check("the board shows two rows", m.History.Count == 2);
            Check("Stage B opens", lab.EnterStageB()); yield return null;
            Check("the dial now accepts amber", dial.AmberUnlocked);
            Aim(new Vector3(0.06f, 0f, 0.02f)); Select(dial); Release(dial); yield return null;
            Check("dial: amber side chosen in Stage B", m.SelectedLight == LightMode.Amber && dial.Mode == LightMode.Amber);
            Select(bell); yield return Wait(0.1f); Release(bell); yield return Wait(0.6f);
            Check("bell press turns the tone on in Stage B", m.ToneOn);
            yield return Wait(1.0f);                       // the bell ignores a second press for half a second
            Select(bell); yield return Wait(0.1f); Release(bell); yield return Wait(0.6f);
            Check("a second press turns it off", !m.ToneOn);

            // 8. the board
            string testedLast = m.History[m.History.Count - 1].groupId;
            string other = null; foreach (var gid in CausalLabModel.GroupIds) if (gid != testedLast) { other = gid; break; }
            m.Select(other);                                       // a number key or a touch changed the selection before the claim was opened
            board.OpenClaimForLastTested(); yield return null;
            Check("claim board opens", lab.ClaimIsOpen);
            Check("the claim is about the group tested last", m.SelectedGroup == testedLast);
            lab.SelectGroup(other); yield return null;
            Check("a number key / touch cannot change the claim group", m.SelectedGroup == testedLast);
            lab.SelectClaimTarget(other); yield return null;
            Check("an untested group cannot become the claim group", m.SelectedGroup == testedLast);
            board.PickOption(2); yield return null;
            Check("claim key 3 picks 'Both' and moves on", lab.ClaimKindChosen && lab.ChosenClaimKind == ClaimKind.Both && lab.ClaimScreen == 2);
            board.Back(); yield return null;
            Check("Backspace goes back one screen", lab.ClaimScreen == 1);
            lab.CloseClaim(); yield return null;

            Object.Destroy(handGo);
            lab.Restart(12345);
            yield return Wait(0.3f);
        }
    }
}
