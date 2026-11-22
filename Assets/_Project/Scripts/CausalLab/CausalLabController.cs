using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LightSwitch
{
    /// <summary>
    /// Scene "Causal Lab": which group of cells holds the fear memory?
    /// Pick a group, fire the blue light (5 tests), watch the signal travel and the mouse react. Run the control
    /// (same group, mouse that never learned fear) before you answer. Ask the lab partner questions at any time.
    /// This circuit is a simplified teaching model, inspired by real research; it is not a map of a real brain.
    /// </summary>
    public class CausalLabController : MonoBehaviour
    {
        [SerializeField] TextAsset kgJson;
        [SerializeField] TextAsset presetsJson;
        [SerializeField] Palette palette;
        [SerializeField] CircuitView circuit;

        public const string TeachingNote = "Simplified teaching model inspired by real research, not a map of a real brain";

        public CausalLabModel Model { get; private set; }
        public ILabPartner Partner { get; private set; }
        public bool Busy { get; private set; }
        public string LastAnswerText { get; private set; }

        InfoPanel controlPanel, partnerPanel, resultsPanel;
        Button fireBtn, switchBtn, submitBtn;
        string message = "Point at a group and press select to choose it.";
        PartnerAnswer lastAnswer;

        void Awake()
        {
            Model = new CausalLabModel(KnowledgeGraph.Load(kgJson));
            Partner = new OfflineLabPartner(Model, presetsJson);     // later: an LLM partner can replace this line
            circuit.Build(Model);
            circuit.GroupClicked += SelectGroup;
            BuildPanels();
            Refresh();
        }

        // ------------------------------------------------------------------ panels
        void BuildPanels()
        {
            controlPanel = InfoPanel.Build(palette, "Control Panel", "Causal Lab", "");
            // Two layouts: in the Editor the simulator's controllers cover the lower corners of the view, so the panels sit in the free areas.
            // In a headset the hands move freely, so the panels are larger and flank the circuit at eye level (large, readable text).
            bool headset = UnityEngine.XR.XRSettings.isDeviceActive;
            Place(controlPanel, headset ? new Vector3(-1.45f, 1.25f, 1.9f) : new Vector3(1.5f, 1.9f, 2.1f), headset ? -32f : 32f, headset ? 0.001f : 0.00064f);
            controlPanel.SetFooter(TeachingNote);
            controlPanel.Footer.fontSize = 22;
            var row = controlPanel.AddRow(100f, "Buttons");
            UiKit.HorizontalRow(row);
            fireBtn = UiKit.Button(row, "Fire blue light", palette, FireNow);
            switchBtn = UiKit.Button(row, "Use control mouse", palette, ToggleMouse);
            submitBtn = UiKit.Button(row, "This is the group", palette, SubmitSelected);
            var restart = UiKit.Button(row, "Restart", palette, () => Restart());
            restart.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.55f;

            partnerPanel = InfoPanel.Build(palette, "Partner Panel", Partner.Name, "Ask me a question. I only use the facts in the knowledge graph and what you have tested.");
            Place(partnerPanel, headset ? new Vector3(1.45f, 1.25f, 1.9f) : new Vector3(0.15f, 0.85f, 1.6f), headset ? 32f : 0f, headset ? 0.001f : 0.0008f);
            partnerPanel.SetFooter(TeachingNote);
            partnerPanel.Footer.fontSize = 22;
            var grid = partnerPanel.AddRow(200f, "Questions");
            UiKit.Grid(grid, 3, new Vector2(352f, 94f));
            foreach (var q in Partner.PresetQuestions)
            {
                string id = q.id;
                UiKit.Button(grid, q.text, palette, () => AskPreset(id), 28f);
            }

            resultsPanel = InfoPanel.Build(palette, "Results Panel", "Results", "");
            Place(resultsPanel, new Vector3(0f, 1.5f, 1.8f), 0f, 0.0011f);
            var rrow = resultsPanel.AddRow(100f, "Buttons");
            UiKit.HorizontalRow(rrow);
            UiKit.Button(rrow, "Restart", palette, () => Restart());
            resultsPanel.gameObject.SetActive(false);
        }

        static void Place(InfoPanel p, Vector3 pos, float yaw, float scale)
        {
            p.transform.position = pos;
            p.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            p.transform.localScale = Vector3.one * scale;
        }

        // ------------------------------------------------------------------ actions (also used by Demo Mode and tests)
        public void SelectGroup(string id)
        {
            if (Busy || Model.Finished) return;
            Model.Select(id);
            circuit.SetSelected(id);
            message = $"Selected {Model.LabelOf(id)}. Fire the blue light when you are ready.";
            Refresh();
        }

        public void ToggleMouse() => SetControlMouse(!Model.ControlMouseSelected);

        public void SetControlMouse(bool control)
        {
            if (Busy || Model.Finished) return;
            Model.SetControlMouse(control);
            circuit.Monitor.SetActiveMouse(control);
            message = control ? "Control mouse: it never learned fear. Same group, fire again." : "Mouse that learned fear.";
            Refresh();
        }

        public void FireNow()
        {
            if (Busy) return;
            if (Model.SelectedGroup == null) { message = "Choose a group first: point at it and press select."; Refresh(); return; }
            if (!Model.CanFire) { message = Model.TestsLeft == 0 ? "No light tests left. Make your final decision." : message; Refresh(); return; }
            StartCoroutine(FireRoutine());
        }

        IEnumerator FireRoutine()
        {
            Busy = true;
            var r = Model.Fire();
            message = $"Test {r.testNumber} of {CausalLabModel.Budget}: blue light on {Model.LabelOf(r.groupId)}...";
            Refresh();
            yield return circuit.PlayRun(r, () => circuit.Monitor.React(r, Model));
            string mouse = r.mouseLearnedFear ? "mouse that learned fear" : "control mouse";
            message = $"Test {r.testNumber} of {CausalLabModel.Budget}: {Model.LabelOf(r.groupId)}, {mouse}: " + (r.Froze ? "it froze." : DescribeBehaviour(r));
            if (Model.Phase == LabPhase.FinalDecision) message += " No light tests left: make your final decision.";
            Busy = false;
            Refresh();
        }

        string DescribeBehaviour(TestResult r)
        {
            if (r.behaviours.Count == 0) return "nothing happened.";
            var names = new System.Collections.Generic.List<string>();
            foreach (var b in r.behaviours) names.Add(Model.Kg.Label(b).ToLower());
            return "it did not freeze (" + string.Join(", ", names) + ").";
        }

        public void SubmitSelected()
        {
            if (Busy || Model.Finished) return;
            if (Model.SelectedGroup == null) { message = "Choose the group you think holds the fear memory first."; Refresh(); return; }
            string label = Model.LabelOf(Model.SelectedGroup);
            switch (Model.Submit(Model.SelectedGroup))
            {
                case SubmitOutcome.NeedControl:
                    if (Model.Finished) ShowResults();
                    else message = $"Run the control first: fire {label} on the control mouse, then answer.";
                    break;
                case SubmitOutcome.Wrong:
                    if (Model.Finished) ShowResults(); else message = $"{label} is not the one. Keep testing.";
                    break;
                case SubmitOutcome.Correct:
                    ShowResults();
                    break;
            }
            Refresh();
        }

        public void Restart(int? seed = null)
        {
            StopAllCoroutines();
            Busy = false;
            SetPlayAreaVisible(true);
            Model.Restart(seed ?? System.Environment.TickCount);
            circuit.ResetVisuals();
            circuit.Monitor.ResetMice();
            circuit.Monitor.SetActiveMouse(false);
            resultsPanel.gameObject.SetActive(false);
            lastAnswer = null; LastAnswerText = null;
            partnerPanel.SetContent(Partner.Name, "Ask me a question. I only use the facts in the knowledge graph and what you have tested.");
            message = "New game: the letters are shuffled. Point at a group and press select.";
            Refresh();
        }

        void ShowResults()
        {
            bool ok = Model.Phase == LabPhase.Success;
            resultsPanel.SetContent(ok ? "Success" : "Out of tests",
                $"{Model.FinalMessage}\n\n" +
                $"Correct decisions: <b>{Model.CorrectDecisions}</b>\n" +
                $"Incorrect decisions: <b>{Model.IncorrectDecisions}</b>\n" +
                $"Light tests used: <b>{Model.TestsUsed}</b> of {CausalLabModel.Budget}\n" +
                $"Questions to the lab partner: <b>{Model.AiQuestions}</b>");
            resultsPanel.SetFooter(TeachingNote);
            resultsPanel.Footer.fontSize = 22;
            var bg = resultsPanel.transform.Find("Background");
            if (bg != null) { var img = bg.GetComponent<Image>(); var c = img.color; c.a = 0.97f; img.color = c; }   // opaque: the circuit must not show through
            // Results get a clear space: hide the circuit, the mouse boxes and the other panels while they are shown (Restart brings them back).
            SetPlayAreaVisible(false);
            resultsPanel.gameObject.SetActive(true);
        }

        void SetPlayAreaVisible(bool visible)
        {
            circuit.gameObject.SetActive(visible);
            controlPanel.gameObject.SetActive(visible);
            partnerPanel.gameObject.SetActive(visible);
        }

        // ------------------------------------------------------------------ lab partner
        public void AskPreset(string id)
        {
            StartCoroutine(AskRoutine(PartnerQuery.Preset(id)));
        }

        IEnumerator AskRoutine(PartnerQuery q)
        {
            Model.AiQuestions++;
            Task<PartnerAnswer> task = Partner.AskAsync(q, Model.Snapshot(), CancellationToken.None);
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted) { partnerPanel.SetContent(Partner.Name, "Sorry, I could not answer that."); yield break; }
            lastAnswer = task.Result;
            LastAnswerText = lastAnswer.text;
            string path = string.IsNullOrEmpty(lastAnswer.pathText) ? "" : $"\n<size=70%><color=#7fe>Reasoning path: {lastAnswer.pathText}</color></size>";
            partnerPanel.SetContent(Partner.Name, lastAnswer.text + path);
            circuit.Highlight(lastAnswer);
            Refresh();
        }

        // ------------------------------------------------------------------ text and buttons
        void Refresh()
        {
            string sel = Model.SelectedGroup == null ? "none" : Model.LabelOf(Model.SelectedGroup);
            string mouse = Model.ControlMouseSelected ? "control mouse (never learned fear)" : "mouse that learned fear";
            string hint = Model.ShowControlHint ? "\n<color=#ffd24a>Hint: Have you tried the control mouse?</color>" : "";
            controlPanel.SetContent("Causal Lab: who holds the fear memory?",
                "Shine blue light on one group of cells and watch the mouse. Run the control before you answer.\n" +
                $"Light tests left: <b>{Model.TestsLeft}</b> of {CausalLabModel.Budget}    Selected: <b>{sel}</b>\n" +
                $"Next test uses: <b>{mouse}</b>\n" +
                $"<color=#9fe>{message}</color>{hint}");
            bool playing = !Model.Finished;
            if (fireBtn != null) fireBtn.interactable = playing && !Busy && Model.CanFire;
            if (switchBtn != null) { switchBtn.interactable = playing && !Busy; UiKit.SetText(switchBtn, Model.ControlMouseSelected ? "Use learned mouse" : "Use control mouse"); }
            if (submitBtn != null) submitBtn.interactable = playing && !Busy;
        }
    }
}
