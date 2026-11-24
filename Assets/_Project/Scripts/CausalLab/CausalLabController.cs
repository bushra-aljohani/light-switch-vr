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
        // one short instruction line per stage
        const string StageALine = "Blue light, then the control mouse.";
        const string StageBLine = "Play the tone. Silence a group with amber.";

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
        string message = "Click a group to choose it.";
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
        static void Size(InfoPanel p, float h, float w = InfoPanel.CanvasWidth) { ((RectTransform)p.transform).sizeDelta = new Vector2(w, h); }

        /// <summary>A point on the viewing arc: yaw (degrees, right is positive), distance from the player (m), height (m).</summary>
        static Vector3 Arc(float yawDeg, float dist, float y)
        {
            float r = yawDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r) * dist, y, Mathf.Cos(r) * dist);
        }

        const string PartnerIntro = "Ask me a question. I only use the knowledge graph and your tests.";
        Vector3 controlPos; float controlYaw, controlScale;

        void BuildPanels()
        {
            // Everything sits on one arc 1.5-1.9 m in front of the player: the circuit and mouse boxes in the middle, the controls on the
            // right, the lab partner on the left, the results in the middle. Big text, few words per panel.
            // In a headset the panels are a little larger and sit at standing eye height; on the desktop they sit lower so the circuit stays above them.
            bool headset = UnityEngine.XR.XRSettings.isDeviceActive;
            float side = headset ? 36f : 27f, dist = 1.5f, py = headset ? 1.25f : 1.0f;
            float scale = headset ? 0.0009f : 0.00066f;
            controlYaw = side; controlPos = Arc(side, dist, py); controlScale = scale;

            controlPanel = InfoPanel.Build(palette, "Control Panel", "Stage A", "");
            Size(controlPanel, 820f);
            Place(controlPanel, controlPos, controlYaw, controlScale);
            controlPanel.SetFontSizes(60f, 46f, 32f, 24f);
            controlPanel.SetFooter(TeachingNote);

            var r1 = controlPanel.AddRow(96f, "Predict"); UiKit.HorizontalRow(r1);
            predictFreezeBtn = UiKit.Button(r1, "Predict: freeze", palette, () => SetPrediction(true), 50f);
            predictNoBtn = UiKit.Button(r1, "Predict: no freeze", palette, () => SetPrediction(false), 50f);

            var r2 = controlPanel.AddRow(96f, "Light"); UiKit.HorizontalRow(r2, 10f);
            blueBtn = UiKit.Button(r2, "Blue", palette, () => SetLight(LightMode.Blue), 52f);
            amberBtn = UiKit.Button(r2, "Amber", palette, () => SetLight(LightMode.Amber), 52f);
            noLightBtn = UiKit.Button(r2, "No light", palette, () => SetLight(LightMode.None), 52f);
            toneBtn = UiKit.Button(r2, "Tone", palette, ToggleTone, 52f);

            var r3 = controlPanel.AddRow(96f, "Actions"); UiKit.HorizontalRow(r3, 10f);
            switchBtn = UiKit.Button(r3, "Control mouse", palette, ToggleMouse, 50f);
            fireBtn = UiKit.Button(r3, "FIRE", palette, FireNow, 60f);

            var r4 = controlPanel.AddRow(96f, "Stage"); UiKit.HorizontalRow(r4, 10f);
            stageBBtn = UiKit.Button(r4, "Stage B", palette, () => EnterStageB(), 50f);
            claimBtn = UiKit.Button(r4, "Claim", palette, OpenClaim, 50f);
            UiKit.Button(r4, "Restart", palette, () => Restart(), 50f);

            partnerPanel = InfoPanel.Build(palette, "Partner Panel", Partner.Name, PartnerIntro);
            Size(partnerPanel, 820f);
            Place(partnerPanel, Arc(-side, dist, py), -side, scale);
            partnerPanel.SetFontSizes(64f, 46f, 28f, 24f);
            partnerPanel.SetFooter(TeachingNote);
            var grid = partnerPanel.AddRow(4 * 76f + 3 * 10f, "Questions");
            UiKit.Grid(grid, 2, new Vector2(528f, 76f), 10f);
            foreach (var q in Partner.PresetQuestions)
            {
                string id = q.id;
                UiKit.Button(grid, q.text, palette, () => AskPreset(id), 32f);
            }

            BuildClaimPanel();

            resultsPanel = InfoPanel.Build(palette, "Results Panel", "Results", "");
            Size(resultsPanel, 960f);
            Place(resultsPanel, Arc(0f, 1.6f, headset ? 1.5f : 1.4f), 0f, headset ? 0.0010f : 0.00092f);   // centre, clear of the simulated controllers
            resultsPanel.SetFontSizes(80f, 46f, 30f, 24f);
            var rrow = resultsPanel.AddRow(110f, "Buttons");
            UiKit.HorizontalRow(rrow);
            UiKit.Button(rrow, "Restart", palette, () => Restart(), 54f);
            resultsPanel.gameObject.SetActive(false);
        }

        void BuildClaimPanel()
        {
            // The claim form is wider than the control panel (more words per line for the feedback) and sits lower and nearer the centre,
            // so the circuit and the two mouse boxes stay visible while the learner decides. The control panel is hidden while it is open.
            claimPanel = InfoPanel.Build(palette, "Claim Panel", "Your claim", "");
            Size(claimPanel, 980f, 1500f);
            bool headset = UnityEngine.XR.XRSettings.isDeviceActive;
            Place(claimPanel, Arc(headset ? 30f : 25f, 1.5f, headset ? 1.15f : 0.93f), headset ? 30f : 25f, controlScale);
            claimPanel.SetFontSizes(60f, 40f, 26f, 24f);
            claimPanel.SetFooter(TeachingNote);
            const float h = 84f;

            claimBtns = new Button[5];
            var a = claimPanel.AddRow(h, "Claim 1"); UiKit.HorizontalRow(a, 10f);
            claimBtns[0] = UiKit.Button(a, "Sufficient for freezing", palette, () => ChooseClaim(ClaimKind.Sufficient), 40f);
            claimBtns[1] = UiKit.Button(a, "Necessary for freezing to the tone", palette, () => ChooseClaim(ClaimKind.Necessary), 40f);
            var c = claimPanel.AddRow(h, "Claim 2"); UiKit.HorizontalRow(c, 10f);
            claimBtns[2] = UiKit.Button(c, "Both", palette, () => ChooseClaim(ClaimKind.Both), 40f);
            claimBtns[3] = UiKit.Button(c, "Neither", palette, () => ChooseClaim(ClaimKind.Neither), 40f);
            claimBtns[4] = UiKit.Button(c, "Cannot conclude yet", palette, () => ChooseClaim(ClaimKind.CannotConclude), 40f);

            ctlBtns = new Button[2];
            var d = claimPanel.AddRow(h, "Control"); UiKit.HorizontalRow(d, 10f);
            ctlBtns[0] = UiKit.Button(d, "Control needed", palette, () => ChooseControl(true), 40f);
            ctlBtns[1] = UiKit.Button(d, "No control needed", palette, () => ChooseControl(false), 40f);

            roleBtns = new Button[3];
            var e = claimPanel.AddRow(h, "Role"); UiKit.HorizontalRow(e, 10f);
            roleBtns[0] = UiKit.Button(e, "Holds the memory", palette, () => ChooseRole(RoleKind.Memory), 40f);
            roleBtns[1] = UiKit.Button(e, "Passes it on", palette, () => ChooseRole(RoleKind.PassesOn), 40f);
            roleBtns[2] = UiKit.Button(e, "Not involved", palette, () => ChooseRole(RoleKind.NotInvolved), 40f);

            var f = claimPanel.AddRow(h, "Submit"); UiKit.HorizontalRow(f, 10f);
            submitClaimBtn = UiKit.Button(f, "Submit claim", palette, () => SubmitChosenClaim(), 44f);
            UiKit.Button(f, "Back to tests", palette, CloseClaim, 44f);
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
                ? $"{Model.LabelOf(id)}. No light: use the tone."
                : $"{Model.LabelOf(id)} selected. Predict, then fire.";
            if (claimOpen) RefreshClaim();
            Refresh();
        }

        public void ToggleMouse() => SetControlMouse(!Model.ControlMouseSelected);

        public void SetControlMouse(bool control)
        {
            if (Busy || Model.Finished) return;
            Model.SetControlMouse(control);
            circuit.Monitor.SetActiveMouse(control);
            message = control ? "Control mouse: it never learned fear." : "Mouse that learned fear.";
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
            message = ok ? "Stage B open: tone and amber light." : "First: blue light, then the control mouse.";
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
            message = $"Test {r.testNumber}: {what}...";
            Refresh();
            if (r.tone && AudioManager.Instance != null)
            {
                var n = circuit.Node("grp_sound");
                AudioManager.Instance.PlayAt(toneClip, n != null ? n.transform.position : transform.position, 0.8f, 1f);
            }
            yield return circuit.PlayRun(r, () => circuit.Monitor.React(r, Model));
            string mouse = r.mouseLearnedFear ? "learned mouse" : "control mouse";
            string outcome = r.Froze ? "froze." : "did not freeze.";
            string pred = r.predictedFreeze.HasValue ? (r.predictedFreeze.Value == r.Froze ? " You predicted right." : " You predicted wrong.") : "";
            message = $"Test {r.testNumber}: {mouse} {outcome}{pred}";
            if (r.blockedEdges.Count > 0) message += " Amber stopped the signal.";
            if (Model.Phase == LabPhase.FinalDecision) message += " No tests left: make a claim.";
            Busy = false;
            Refresh();
        }

        string DescribeTest(TestResult r)
        {
            string light = r.light == LightMode.Blue ? $"blue on {Model.LabelOf(r.groupId)}"
                         : r.light == LightMode.Amber ? $"amber on {Model.LabelOf(r.groupId)}"
                         : "no light";
            return r.tone ? light + " + tone" : light;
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
            if (Model.SelectedGroup == null) { message = "Choose a group first."; Refresh(); return; }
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
            if (!claimChosen || !controlChosen || !roleChosen) { LastFeedback = "Choose a claim, a control answer and a role."; RefreshClaim(); return null; }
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
            string fb = string.IsNullOrEmpty(LastFeedback) ? "" : $"\n<color=#ffd24a>{LastFeedback}</color>";
            claimPanel.SetContent("Claim: " + sel,
                $"Wrong <b>{Model.WrongClaims}</b> of {CausalLabModel.MaxWrongClaims}   Tests left <b>{Model.TestsLeft}</b>\n" +
                "Point with the mouse and click to choose.\nPick a claim, a control answer and a role." + fb);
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
            partnerPanel.SetContent(Partner.Name, PartnerIntro);
            message = "New game: letters shuffled. Click a group.";
            Refresh();
        }

        void ShowResults()
        {
            bool ok = Model.Phase == LabPhase.Success;
            string counts = $"Correct <b>{Model.CorrectDecisions}</b>   Wrong <b>{Model.IncorrectDecisions}</b>   Tests <b>{Model.TestsUsed}</b> of {CausalLabModel.Budget}   Questions <b>{Model.AiQuestions}</b>";
            resultsPanel.SetContent(ok ? "Success" : "Guided walkthrough", $"{Model.FinalMessage}\n\n{counts}");
            resultsPanel.SetFooter(TeachingNote);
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
            string path = string.IsNullOrEmpty(lastAnswer.pathText) ? "" : $"\n<size=65%><color=#7fe>Path: {lastAnswer.pathText}</color></size>";
            partnerPanel.SetContent(Partner.Name, lastAnswer.text + path);
            circuit.Highlight(lastAnswer);
            Refresh();
        }

        // ------------------------------------------------------------------ text and buttons
        void Refresh()
        {
            string sel = Model.SelectedGroup == null ? "none" : Model.LabelOf(Model.SelectedGroup);
            string hint = Model.ShowControlHint ? "\n<color=#ffd24a>Try the control mouse.</color>" : "";
            controlPanel.SetContent(Model.InStageB ? "Stage B" : "Stage A",
                $"{(Model.InStageB ? StageBLine : StageALine)}\n" +
                $"Tests left <b>{Model.TestsLeft}</b> of {CausalLabModel.Budget}   Group <b>{sel}</b>\n" +
                $"<color=#9fe>{message}</color>{hint}");
            bool playing = !Model.Finished && !Busy;
            bool b = Model.InStageB;
            fireBtn.interactable = playing && Model.CanFire;
            switchBtn.interactable = playing;
            UiKit.SetText(switchBtn, Model.ControlMouseSelected ? "Learned mouse" : "Control mouse");
            predictFreezeBtn.interactable = predictNoBtn.interactable = playing;
            Mark(new[] { predictFreezeBtn, predictNoBtn }, Model.Prediction.HasValue ? (Model.Prediction.Value ? 0 : 1) : -1);
            blueBtn.interactable = playing;
            amberBtn.interactable = noLightBtn.interactable = toneBtn.interactable = playing && b;      // Stage B only
            UiKit.SetText(toneBtn, Model.ToneOn ? "Tone: ON" : "Tone");
            int li = Model.SelectedLight == LightMode.Blue ? 0 : Model.SelectedLight == LightMode.Amber ? 1 : 2;
            Mark(new[] { blueBtn, amberBtn, noLightBtn }, li);
            toneBtn.GetComponent<Image>().color = Model.ToneOn ? Chosen : Normal;
            stageBBtn.interactable = playing && !b && Model.StageAComplete;
            UiKit.SetText(stageBBtn, b ? "Stage B on" : "Stage B");
            claimBtn.interactable = playing;
        }
    }
}
