using TMPro;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// Guidance on the bench: a glowing yellow arrow above the next tool and one short line (8 words at most). The step is worked out from the model
    /// state, so it can never disagree with what the learner did (same idea as the classic guided mode). Hidden when guided mode is off.
    /// </summary>
    public class BenchGuide : MonoBehaviour
    {
        [Header("Where the arrow tip points (just above each tool)")]
        [SerializeField] Transform dialAnchor, bellAnchor, slotAnchor, learnedAnchor, controlAnchor, hologramAnchor;
        [SerializeField] Transform linePosition;
        [SerializeField] Transform wandAnchor;
        public Transform DialAnchor => dialAnchor;
        public Transform SlotAnchor => slotAnchor;
        public Transform ControlAnchor => controlAnchor;
        public Transform WandAnchor => wandAnchor;
        Transform suspendedTarget;
        bool suspended;
        /// <summary>The story intro takes over: no line, and the arrow points where the intro says (or nowhere).</summary>
        public void Suspend(bool on, Transform target = null) { suspended = on; suspendedTarget = target; Refresh(); }

        CausalLabController lab;
        BenchBoard board;
        Transform arrow;
        SpriteRenderer arrowSprite, arrowHalo;
        TMP_Text lineText;
        GameObject lineRoot;
        Vector3 smooth;
        bool haveTarget;

        public string Line { get; private set; } = "";
        public Transform Target { get; private set; }

        public void Init(CausalLabController controller, BenchBoard benchBoard)
        {
            lab = controller; board = benchBoard;
            var a = new GameObject("Guide arrow"); a.transform.SetParent(transform, false);
            a.AddComponent<BenchBillboard>();
            arrow = a.transform;
            var halo = new GameObject("Halo"); halo.transform.SetParent(arrow, false);
            halo.transform.localScale = Vector3.one * 1.35f; halo.transform.localPosition = new Vector3(0f, 0f, 0.002f);
            arrowHalo = halo.AddComponent<SpriteRenderer>(); arrowHalo.sprite = BenchIcons.Disc; arrowHalo.color = new Color(0.8f, 0.9f, 1f, 0.22f);
            var outline = new GameObject("Outline"); outline.transform.SetParent(arrow, false);
            outline.transform.localScale = Vector3.one * 1.28f; outline.transform.localPosition = new Vector3(0f, -0.02f, 0.001f);
            var osr = outline.AddComponent<SpriteRenderer>(); osr.sprite = BenchIcons.DownArrow; osr.color = BenchUi.Ink; osr.sortingOrder = -1;     // a navy edge keeps the white arrow readable on the light bench
            var body = new GameObject("Sprite"); body.transform.SetParent(arrow, false);
            arrowSprite = body.AddComponent<SpriteRenderer>(); arrowSprite.sprite = BenchIcons.DownArrow; arrowSprite.color = new Color(0.97f, 0.99f, 1f);
            arrow.localScale = Vector3.one * 0.085f;

            lineRoot = new GameObject("Guide line", typeof(RectTransform));
            lineRoot.transform.SetParent(transform, false);
            lineRoot.transform.position = linePosition != null ? linePosition.position : new Vector3(0f, 1.1f, 0.95f);
            lineRoot.AddComponent<BenchBillboard>();
            var rt = BenchUi.World(lineRoot, 820f, 96f, 0.0006f);
            BenchUi.Panel(rt, "Pill", new Color(0.1f, 0.14f, 0.2f, 0.9f), 0f, 0f, 820f, 96f);
            lineText = BenchUi.Text(rt, "Text", "", 50f, Color.white, 20f, 6f, 780f, 84f, TextAlignmentOptions.Center, FontStyles.Bold, true);
            lab.Changed += Refresh;
            Refresh();
        }

        void OnDestroy() { if (lab != null) lab.Changed -= Refresh; }

        void Refresh()
        {
            if (lab == null) return;
            Next(out var target, out var line);
            if (!lab.Guided) { target = null; line = ""; }
            if (suspended) { target = suspendedTarget; line = ""; }
            Target = target; Line = line;
            lineRoot.SetActive(!string.IsNullOrEmpty(line));
            lineText.text = line;
            arrow.gameObject.SetActive(target != null);
            if (target != null && !haveTarget) smooth = target.position;
            haveTarget = target != null;
        }

        void Update()
        {
            if (Target == null || arrow == null) return;
            smooth = Vector3.Lerp(smooth, Target.position, Time.deltaTime * 8f);
            arrow.position = smooth + Vector3.up * (0.07f + Mathf.Abs(Mathf.Sin(Time.time * 3.2f)) * 0.03f);
            float glow = 0.85f + 0.15f * Mathf.Sin(Time.time * 5f);
            arrowSprite.color = new Color(0.9f + 0.1f * glow, 0.95f + 0.04f * glow, 1f);
        }

        /// <summary>The next tool and the line to show. Stage A: card, dial, chamber, wand. Stage B: chamber, bell, dial, card, wand.</summary>
        public void Next(out Transform target, out string line)
        {
            target = null; line = "";
            var m = lab.Model;
            if (m.Finished) return;
            if (lab.Busy) { line = "Watch the mouse."; return; }
            if (lab.ClaimIsOpen) return;                                        // the board has the question; no arrow, no line
            if (!m.InStageB)
            {
                if (m.StageAComplete) { target = board.ClaimAnchor; line = "Make a claim, or try Stage B."; return; }
                string pending = null;                                          // a blue test on the learned mouse that still needs its control run
                for (int i = m.History.Count - 1; i >= 0 && pending == null; i--)
                {
                    var r = m.History[i];
                    if (r.light == LightMode.Blue && !r.tone && r.mouseLearnedFear && r.groupId != null && m.Find(r.groupId, LightMode.Blue, false, false) == null) pending = r.groupId;
                }
                bool needControl = pending != null;
                if (!m.Prediction.HasValue) { target = slotAnchor; line = "Pick a card: freeze or no freeze."; return; }
                if (m.SelectedLight != LightMode.Blue) { target = dialAnchor; line = "Turn the dial to blue."; return; }
                if (needControl && !m.ControlMouseSelected) { target = controlAnchor; line = "Touch the control chamber."; return; }
                if (!needControl && m.ControlMouseSelected) { target = learnedAnchor; line = "Touch the learned chamber."; return; }
                target = hologramAnchor; line = needControl ? "Point at the same group and press the trigger." : "Point at a group and press the trigger.";
                return;
            }
            bool amberDone = false;
            foreach (var t in m.History) if (t.light == LightMode.Amber && t.tone && t.mouseLearnedFear) amberDone = true;
            if (amberDone || m.TestsLeft == 0) { target = board.ClaimAnchor; line = "Make a claim."; return; }
            if (m.ControlMouseSelected) { target = learnedAnchor; line = "Touch the learned chamber."; return; }
            if (!m.ToneOn) { target = bellAnchor; line = "Press the bell for the tone."; return; }
            if (m.SelectedLight != LightMode.Amber) { target = dialAnchor; line = "Turn the dial to amber."; return; }
            if (!m.Prediction.HasValue) { target = slotAnchor; line = "Pick a card: freeze or no freeze."; return; }
            target = hologramAnchor; line = "Point at a group and press the trigger.";
        }
    }
}
