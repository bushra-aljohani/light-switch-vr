using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace LightSwitch
{
    /// <summary>
    /// Scene "Causal Lab": which group of cells holds the fear memory, and what do the tests really show?
    ///   Stage A (sufficiency): predict, fire blue light on a group, then repeat on the control mouse.
    ///   Stage B (necessity, unlocked after a blue test and its control): warning tone + amber silencing light.
    ///   Then make a claim (sufficient / necessary for freezing to the tone / both / neither / cannot conclude), say whether a control
    ///   was needed and what role the group plays. Feedback is a scaffold question, not the answer. 8 tests, 3 wrong claims.
    /// Ask the lab partner questions at any time. This circuit is a simplified teaching model, inspired by real research.
    /// </summary>
    public class CausalLabController : MonoBehaviour
    {
        [SerializeField] TextAsset kgJson;
        [SerializeField] TextAsset presetsJson;
        [SerializeField] Palette palette;
        [SerializeField] CircuitView circuit;

        public const string TeachingNote = "Simplified teaching model inspired by real research, not a map of a real brain";
        const string StageALine = "Stage A: does lighting a group make the mouse freeze? Predict, fire blue light, then repeat on the control mouse.";
        const string StageBLine = "Stage B: play the tone. Does silencing a group with amber light stop the freezing to the tone?";

        public CausalLabModel Model { get; private set; }
        public ILabPartner Partner { get; private set; }
        public bool Busy { get; private set; }
        public string LastAnswerText { get; private set; }
        public string LastFeedback { get; private set; }

        InfoPanel controlPanel, partnerPanel, resultsPanel, claimPanel;
        Button predictFreezeBtn, predictNoBtn, blueBtn, amberBtn, noLightBtn, toneBtn, switchBtn, fireBtn, stageBBtn, claimBtn;
        Button[] claimBtns, ctlBtns, roleBtns;
        Button submitClaimBtn;
        ClaimKind chosenClaim = ClaimKind.Both; bool claimChosen;
        bool chosenControl = true; bool controlChosen;
        RoleKind chosenRole = RoleKind.Memory; bool roleChosen;
        string message = "Point at a group and press select to choose it.";
        PartnerAnswer lastAnswer;
        AudioClip toneClip;
        bool claimOpen;

        static readonly Color Normal = new Color(0.08f, 0.2f, 0.32f, 1f);
        static readonly Color Chosen = new Color(0.1f, 0.5f, 0.6f, 1f);

        void Awake()
        {
            Model = new CausalLabModel(KnowledgeGraph.Load(kgJson));
            Partner = new OfflineLabPartner(Model, presetsJson);     // later: an LLM partner can replace this line
            toneClip = ProceduralAudio.WarningTone();
            circuit.Build(Model);
            circuit.GroupClicked += SelectGroup;
            BuildPanels();
            Refresh();
        }

        // ------------------------------------------------------------------ panels
        static void Size(InfoPanel p, float h) { ((RectTransform)p.transform).sizeDelta = new Vector2(InfoPanel.CanvasWidth, h); }

        void BuildPanels()
        {
            // Two layouts: in the Editor the simulator's controllers cover the lower corners of the view, so the panels sit in the free areas.
            // In a headset the hands move freely, so the panels are larger and flank the circuit at eye level (large, readable text).
            bool headset = UnityEngine.XR.XRSettings.isDeviceActive;
            var controlPos = headset ? new Vector3(-1.45f, 1.25f, 1.9f) : new Vector3(1.5f, 1.9f, 2.1f);
            float controlYaw = headset ? -32f : 32f, controlScale = headset ? 0.001f : 0.00064f;

            controlPanel = InfoPanel.Build(palette, "Control Panel", "Causal Lab", "");
            Size(controlPanel, 900f);
            Place(controlPanel, controlPos, controlYaw, controlScale);
            controlPanel.SetFooter(TeachingNote);
            controlPanel.Footer.fontSize = 22;

            var r1 = controlPanel.AddRow(84f, "Predict"); UiKit.HorizontalRow(r1);
            predictFreezeBtn = UiKit.Button(r1, "I predict: freeze", palette, () => SetPrediction(true), 30f);
            predictNoBtn = UiKit.Button(r1, "I predict: no freeze", palette, () => SetPrediction(false), 30f);

            var r2 = controlPanel.AddRow(84f, "Light"); UiKit.HorizontalRow(r2, 10f);
            blueBtn = UiKit.Button(r2, "Blue light", palette, () => SetLight(LightMode.Blue), 30f);
            amberBtn = UiKit.Button(r2, "Amber (silencing)", palette, () => SetLight(LightMode.Amber), 28f);
            noLightBtn = UiKit.Button(r2, "No light", palette, () => SetLight(LightMode.None), 30f);
            toneBtn = UiKit.Button(r2, "Tone: off", palette, ToggleTone, 30f);

            var r3 = controlPanel.AddRow(84f, "Actions"); UiKit.HorizontalRow(r3, 10f);
            switchBtn = UiKit.Button(r3, "Use control mouse", palette, ToggleMouse, 28f);
            fireBtn = UiKit.Button(r3, "Fire", palette, FireNow, 34f);
            stageBBtn = UiKit.Button(r3, "Start Stage B", palette, () => EnterStageB(), 28f);
            claimBtn = UiKit.Button(r3, "Make a claim", palette, OpenClaim, 28f);
            var restart = UiKit.Button(r3, "Restart", palette, () => Restart(), 28f);
            restart.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.6f;

            partnerPanel = InfoPanel.Build(palette, "Partner Panel", Partner.Name, "Ask me a question. I only use the facts in the knowledge graph and what you have tested.");
            Place(partnerPanel, headset ? new Vector3(1.45f, 1.25f, 1.9f) : new Vector3(0.15f, 0.85f, 1.6f), headset ? 32f : 0f, headset ? 0.001f : 0.0008f);
            partnerPanel.SetFooter(TeachingNote);
            partnerPanel.Footer.fontSize = 22;
            var grid = partnerPanel.AddRow(200f, "Questions");
            UiKit.Grid(grid, 4, new Vector2(255f, 90f));
            foreach (var q in Partner.PresetQuestions)
            {
                string id = q.id;
                UiKit.Button(grid, q.text, palette, () => AskPreset(id), 24f);
            }

            BuildClaimPanel(controlPos, controlYaw, controlScale);

            resultsPanel = InfoPanel.Build(palette, "Results Panel", "Results", "");
            Size(resultsPanel, 900f);
            Place(resultsPanel, new Vector3(-0.35f, 1.85f, 1.8f), 0f, 0.0011f);       // clear of the simulated controllers
            var rrow = resultsPanel.AddRow(100f, "Buttons");
            UiKit.HorizontalRow(rrow);
            UiKit.Button(rrow, "Restart", palette, () => Restart());
            resultsPanel.gameObject.SetActive(false);
        }

        void BuildClaimPanel(Vector3 pos, float yaw, float scale)
        {
            claimPanel = InfoPanel.Build(palette, "Claim Panel", "Your claim", "");
            Size(claimPanel, 1060f);
            Place(claimPanel, pos + new Vector3(0f, 0.02f, 0f), yaw, scale);
            claimPanel.SetFooter(TeachingNote);
            claimPanel.Footer.fontSize = 22;

            var a = claimPanel.AddRow(84f, "Claim 1"); UiKit.HorizontalRow(a, 10f);
            var b = claimPanel.AddRow(84f, "Claim 2"); UiKit.HorizontalRow(b, 10f);
            claimBtns = new Button[5];
            claimBtns[0] = UiKit.Button(a, "Sufficient for freezing", palette, () => ChooseClaim(ClaimKind.Sufficient), 26f);
            claimBtns[1] = UiKit.Button(a, "Necessary for freezing to the tone", palette, () => ChooseClaim(ClaimKind.Necessary), 26f);
            claimBtns[2] = UiKit.Button(a, "Both", palette, () => ChooseClaim(ClaimKind.Both), 26f);
            claimBtns[3] = UiKit.Button(b, "Neither", palette, () => ChooseClaim(ClaimKind.Neither), 26f);
            claimBtns[4] = UiKit.Button(b, "Cannot conclude yet", palette, () => ChooseClaim(ClaimKind.CannotConclude), 26f);

            var c = claimPanel.AddRow(84f, "Control"); UiKit.HorizontalRow(c, 10f);
            ctlBtns = new Button[2];
            ctlBtns[0] = UiKit.Button(c, "A control was needed", palette, () => ChooseControl(true), 26f);
            ctlBtns[1] = UiKit.Button(c, "No control was needed", palette, () => ChooseControl(false), 26f);

            var d = claimPanel.AddRow(84f, "Role"); UiKit.HorizontalRow(d, 10f);
            roleBtns = new Button[3];
            roleBtns[0] = UiKit.Button(d, "Holds the fear memory", palette, () => ChooseRole(RoleKind.Memory), 26f);
            roleBtns[1] = UiKit.Button(d, "Passes the signal on", palette, () => ChooseRole(RoleKind.PassesOn), 26f);
            roleBtns[2] = UiKit.Button(d, "Not involved", palette, () => ChooseRole(RoleKind.NotInvolved), 26f);

            var e = claimPanel.AddRow(84f, "Submit"); UiKit.HorizontalRow(e, 10f);
            submitClaimBtn = UiKit.Button(e, "Submit claim", palette, () => SubmitChosenClaim(), 30f);
            UiKit.Button(e, "Back to tests", palette, CloseClaim, 30f);
            claimPanel.gameObject.SetActive(false);
        }

        static void Place(InfoPanel p, Vector3 pos, float yaw, float scale)
        {
            p.transform.position = pos;
            p.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            p.transform.localScale = Vector3.one * scale;
        }

        // ------------------------------------------------------------------ choices (also used by Demo Mode and tests)
        public void SelectGroup(string id)
        {
            if (Busy || Model.Finished || id == null) return;
            Model.Select(id);
            circuit.SetSelected(id);
            message = Model.SelectedLight == LightMode.None
                ? $"Selected {Model.LabelOf(id)}. With no light the group does not matter: switch the tone on."
                : $"Selected {Model.LabelOf(id)}. Predict, then fire.";
            if (claimOpen) RefreshClaim();
            Refresh();
        }

        public void ToggleMouse() => SetControlMouse(!Model.ControlMouseSelected);

        public void SetControlMouse(bool control)
        {
            if (Busy || Model.Finished) return;
            Model.SetControlMouse(control);
            circuit.Monitor.SetActiveMouse(control);
            message = control ? "Control mouse: it never learned fear. Same test, fire again." : "Mouse that learned fear.";
            Refresh();
        }

        public void SetPrediction(bool freeze)
        {
            if (Busy || Model.Finished) return;
            Model.SetPrediction(freeze);
            Refresh();
        }

        public void SetLight(LightMode mode)
        {
            if (Busy || Model.Finished) return;
            Model.SetLight(mode);
            Refresh();
        }

        public void ToggleTone()
        {
            if (Busy || Model.Finished) return;
            Model.SetTone(!Model.ToneOn);
            Refresh();
        }

        public bool EnterStageB()
        {
            if (Busy || Model.Finished) return false;
            bool ok = Model.EnterStageB();
            message = ok ? "Stage B unlocked: the tone and the amber silencing light are now available." : "Finish Stage A first: one blue test and its control.";
            Refresh();
            return ok;
        }

        // ------------------------------------------------------------------ firing a test
        public void FireNow()
        {
            if (Busy) return;
            string why = Model.CannotFireReason;
            if (why != null) { message = why; Refresh(); return; }
            StartCoroutine(FireRoutine());
        }

        IEnumerator FireRoutine()
        {
            Busy = true;
            var r = Model.Fire();
            string what = DescribeTest(r);
            message = $"Test {r.testNumber} of {CausalLabModel.Budget}: {what}...";
            Refresh();
            if (r.tone && AudioManager.Instance != null)
            {
                var n = circuit.Node("grp_sound");
                AudioManager.Instance.PlayAt(toneClip, n != null ? n.transform.position : transform.position, 0.8f, 1f);
            }
            yield return circuit.PlayRun(r, () => circuit.Monitor.React(r, Model));
            string mouse = r.mouseLearnedFear ? "mouse that learned fear" : "control mouse";
            string outcome = r.Froze ? "it froze." : DescribeBehaviour(r);
            string pred = r.predictedFreeze.HasValue ? $" You predicted: {(r.predictedFreeze.Value ? "freeze" : "no freeze")}." : "";
            message = $"Test {r.testNumber} of {CausalLabModel.Budget}: {what}, {mouse}: {outcome}{pred}";
            if (r.blockedEdges.Count > 0) message += " The amber light kept the cells silent, so the signal stopped there.";
            if (Model.Phase == LabPhase.FinalDecision) message += " No tests left: make your claim.";
            Busy = false;
            Refresh();
        }

        string DescribeTest(TestResult r)
        {
            string light = r.light == LightMode.Blue ? $"blue light on {Model.LabelOf(r.groupId)}"
                         : r.light == LightMode.Amber ? $"amber light on {Model.LabelOf(r.groupId)}"
                         : "no light";
            return r.tone ? light + " with the tone" : light;
        }

        string DescribeBehaviour(TestResult r)
        {
            if (r.behaviours.Count == 0) return "nothing happened.";
            var names = new System.Collections.Generic.List<string>();
            foreach (var b in r.behaviours) names.Add(Model.Kg.Label(b).ToLower());
            return "it did not freeze (" + string.Join(", ", names) + ").";
        }

        // ------------------------------------------------------------------ the claim
        public void OpenClaim()
        {
            if (Busy || Model.Finished) return;
            if (Model.SelectedGroup == null) { message = "Choose the group your claim is about first: point at it and press select."; Refresh(); return; }
            claimOpen = true;
            claimChosen = controlChosen = roleChosen = false;
            LastFeedback = null;
            controlPanel.gameObject.SetActive(false);
            claimPanel.gameObject.SetActive(true);
            RefreshClaim();
        }

        /// <summary>Kept for the Demo Mode keys: opens the claim form for the selected group.</summary>
        public void SubmitSelected() => OpenClaim();

        public void CloseClaim()
        {
            claimOpen = false;
            claimPanel.gameObject.SetActive(false);
            if (!Model.Finished) controlPanel.gameObject.SetActive(true);
            Refresh();
        }

        public void ChooseClaim(ClaimKind k) { chosenClaim = k; claimChosen = true; RefreshClaim(); }
        public void ChooseControl(bool needed) { chosenControl = needed; controlChosen = true; RefreshClaim(); }
        public void ChooseRole(RoleKind r) { chosenRole = r; roleChosen = true; RefreshClaim(); }

        /// <summary>Submit the claim with the current choices (or the given ones). Returns the diagnosis.</summary>
        public Diagnosis SubmitChosenClaim(ClaimKind? claim = null, bool? control = null, RoleKind? role = null)
        {
            if (Busy || Model.Finished || Model.SelectedGroup == null) return null;
            if (claim.HasValue) ChooseClaim(claim.Value);
            if (control.HasValue) ChooseControl(control.Value);
            if (role.HasValue) ChooseRole(role.Value);
            if (!claimChosen || !controlChosen || !roleChosen) { LastFeedback = "Choose a claim, whether a control was needed, and a role first."; RefreshClaim(); return null; }
            var d = Model.SubmitClaim(new ClaimSubmission { group = Model.SelectedGroup, claim = chosenClaim, controlNeeded = chosenControl, role = chosenRole });
            if (d == null) return null;
            LastFeedback = d.text;
            if (Model.Finished) { ShowResults(); return d; }
            claimChosen = controlChosen = roleChosen = false;
            RefreshClaim();
            return d;
        }

        void RefreshClaim()
        {
            string sel = Model.SelectedGroup == null ? "none" : Model.LabelOf(Model.SelectedGroup);
            string fb = string.IsNullOrEmpty(LastFeedback) ? "" : $"\n\n<color=#ffd24a>{LastFeedback}</color>";
            claimPanel.SetContent("Your claim about " + sel,
                $"Wrong claims: <b>{Model.WrongClaims}</b> of {CausalLabModel.MaxWrongClaims}    Tests left: <b>{Model.TestsLeft}</b>\n" +
                "Pick a claim, whether a control was needed, and the role of this group." + fb);
            Mark(claimBtns, claimChosen ? (int)chosenClaim : -1);
            Mark(ctlBtns, controlChosen ? (chosenControl ? 0 : 1) : -1);
            Mark(roleBtns, roleChosen ? (int)chosenRole : -1);
            submitClaimBtn.interactable = claimChosen && controlChosen && roleChosen && !Model.Finished;
        }

        static void Mark(Button[] buttons, int chosen)
        {
            for (int i = 0; i < buttons.Length; i++) buttons[i].GetComponent<Image>().color = i == chosen ? Chosen : Normal;
        }

        public void Restart(int? seed = null)
        {
            StopAllCoroutines();
            Busy = false; claimOpen = false;
            SetPlayAreaVisible(true);
            claimPanel.gameObject.SetActive(false);
            Model.Restart(seed ?? System.Environment.TickCount);
            circuit.ResetVisuals();
            circuit.Monitor.ResetMice();
            circuit.Monitor.SetActiveMouse(false);
            circuit.SetSelected(null);
            resultsPanel.gameObject.SetActive(false);
            lastAnswer = null; LastAnswerText = null; LastFeedback = null;
            claimChosen = controlChosen = roleChosen = false;
            partnerPanel.SetContent(Partner.Name, "Ask me a question. I only use the facts in the knowledge graph and what you have tested.");
            message = "New game: the letters are shuffled. Point at a group and press select.";
            Refresh();
        }

        void ShowResults()
        {
            bool ok = Model.Phase == LabPhase.Success;
            string counts = $"Correct claims: <b>{Model.CorrectDecisions}</b>   Wrong claims: <b>{Model.IncorrectDecisions}</b>   Tests used: <b>{Model.TestsUsed}</b> of {CausalLabModel.Budget}   Questions to the partner: <b>{Model.AiQuestions}</b>";
            resultsPanel.SetContent(ok ? "Success" : "Guided walkthrough", $"{Model.FinalMessage}\n\n{counts}");
            resultsPanel.SetFooter(TeachingNote);
            resultsPanel.Footer.fontSize = 22;
            var bg = resultsPanel.transform.Find("Background");
            if (bg != null) { var img = bg.GetComponent<Image>(); var c = img.color; c.a = 0.97f; img.color = c; }   // opaque: the circuit must not show through
            // Results get a clear space: hide the circuit, the mouse boxes and the other panels while they are shown (Restart brings them back).
            claimPanel.gameObject.SetActive(false);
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
            Model.Log.AddQuestion(q.presetId ?? "free_text");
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
            string light = Model.SelectedLight == LightMode.Blue ? "blue light" : Model.SelectedLight == LightMode.Amber ? "amber silencing light (simplified)" : "no light";
            string tone = Model.ToneOn ? " + tone" : "";
            string pred = Model.Prediction.HasValue ? (Model.Prediction.Value ? "freeze" : "no freeze") : "not chosen";
            string hint = Model.ShowControlHint ? "\n<color=#ffd24a>Hint: Have you tried the control mouse?</color>" : "";
            string stageLine = Model.InStageB ? StageBLine : StageALine;
            controlPanel.SetContent(Model.InStageB ? "Causal Lab: Stage B" : "Causal Lab: Stage A",
                $"{stageLine}\n" +
                $"Tests left: <b>{Model.TestsLeft}</b> of {CausalLabModel.Budget}   Group: <b>{sel}</b>   Prediction: <b>{pred}</b>\n" +
                $"Next test: <b>{light}{tone}</b> in the <b>{mouse}</b>\n" +
                $"<color=#9fe>{message}</color>{hint}");
            bool playing = !Model.Finished && !Busy;
            bool b = Model.InStageB;
            fireBtn.interactable = playing && Model.CanFire;
            switchBtn.interactable = playing;
            UiKit.SetText(switchBtn, Model.ControlMouseSelected ? "Use learned mouse" : "Use control mouse");
            predictFreezeBtn.interactable = predictNoBtn.interactable = playing;
            Mark(new[] { predictFreezeBtn, predictNoBtn }, Model.Prediction.HasValue ? (Model.Prediction.Value ? 0 : 1) : -1);
            blueBtn.interactable = playing;
            amberBtn.interactable = noLightBtn.interactable = toneBtn.interactable = playing && b;      // Stage B only
            UiKit.SetText(amberBtn, b ? "Amber (silencing)" : "Amber (Stage B)");
            UiKit.SetText(noLightBtn, b ? "No light" : "No light (B)");
            UiKit.SetText(toneBtn, Model.ToneOn ? "Tone: ON" : (b ? "Tone: off" : "Tone (Stage B)"));
            int li = Model.SelectedLight == LightMode.Blue ? 0 : Model.SelectedLight == LightMode.Amber ? 1 : 2;
            Mark(new[] { blueBtn, amberBtn, noLightBtn }, li);
            toneBtn.GetComponent<Image>().color = Model.ToneOn ? Chosen : Normal;
            stageBBtn.interactable = playing && !b && Model.StageAComplete;
            UiKit.SetText(stageBBtn, b ? "Stage B on" : (Model.StageAComplete ? "Start Stage B" : "Stage B (locked)"));
            claimBtn.interactable = playing;
        }
    }
}
