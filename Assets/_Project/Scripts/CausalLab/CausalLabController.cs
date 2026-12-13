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
        [SerializeField] string llmModel = OpenRouterLabPartner.DefaultModel;     // OpenRouter model id (the environment variable OPENROUTER_MODEL overrides it)
        [SerializeField] LightWand wand;                 // optional: aim it at a group to choose and fire
        [Tooltip("Lab bench scene: the classic panels are built but kept hidden, the lab starts at once, and the bench shows everything.")]
        [SerializeField] bool benchMode;

        // ---- events for the bench presentation layer (nothing in the classic scene listens to these)
        /// <summary>Raised at the end of every Refresh (any change of state or message).</summary>
        public event System.Action Changed;
        public event System.Action<TestResult> TestStarted, TestFinished;
        /// <summary>The partner answered a question (the same answer that the classic partner panel shows).</summary>
        public event System.Action<PartnerAnswer> PartnerAnswered;
        public event System.Action PartnerQuestionStarted;
        public bool PartnerThinking { get; private set; }
        /// <summary>A wrong-claim scaffold question (R1-R14), also again when the AI has put it in simpler words.</summary>
        public event System.Action<string> FeedbackGiven;
        public string Message => message;
        bool inputLocked;
        /// <summary>Bench story intro: nothing can be changed or fired while it plays (it uses the same flag as a running test).</summary>
        public void SetInputLocked(bool locked)
        {
            if (locked) { if (Busy) return; Busy = true; inputLocked = true; }
            else if (inputLocked) { inputLocked = false; Busy = false; }
            Refresh();
        }
        public bool InputLocked => inputLocked;
        /// <summary>Bench claim form: change which tested group the claim is about (the only way to change it while the form is open).</summary>
        public void SelectClaimTarget(string id)
        {
            if (!claimOpen || Busy || Model.Finished || id == null) return;
            bool tested = false;
            foreach (var t in Model.History) if (t.groupId == id) tested = true;
            if (!tested) return;
            Model.Select(id); circuit.SetSelected(id);
            RefreshClaim();
        }
        public bool ClaimIsOpen => claimOpen;
        public bool BenchMode => benchMode;

        public const string TeachingNote = "Simplified teaching model inspired by real research, not a map of a real brain";
        // one short instruction line per stage
        const string StageALine = "Blue light, then the control mouse.";
        const string StageBLine = "Play the tone. Silence a group with amber.";
        static readonly string[] ClaimQuestions = { "What can you conclude?", "Was a control needed?", "What is this group's role?" };

        public CausalLabModel Model { get; private set; }
        public ILabPartner Partner { get; private set; }
        public bool Busy { get; private set; }
        public string LastAnswerText { get; private set; }
        public string LastFeedback { get; private set; }
        /// <summary>Guided mode: one short instruction at a time, the next button highlighted. ON at every start.</summary>
        public bool Guided => guided;
        /// <summary>The current guided instruction (empty when guided mode is off or the lab is finished).</summary>
        public string GuideText { get; private set; } = "";
        /// <summary>Claim form screen: 1 conclusion, 2 control, 3 role.</summary>
        public int ClaimScreen => claimScreen;
        public bool ClaimKindChosen => claimChosen;
        public bool ClaimControlChosen => controlChosen;
        public bool ClaimRoleChosen => roleChosen;
        public ClaimKind ChosenClaimKind => chosenClaim;
        public bool ChosenControlNeeded => chosenControl;
        public RoleKind ChosenRoleKind => chosenRole;
        /// <summary>Which claim-form screen the last feedback belongs to.</summary>
        public int FeedbackScreen => feedbackScreen;
        public void ClaimBackPublic() => ClaimBack();
        public void ClaimNextPublic() => ClaimNext();

        InfoPanel controlPanel, partnerPanel, resultsPanel, claimPanel;
        Button predictFreezeBtn, predictNoBtn, blueBtn, amberBtn, noLightBtn, toneBtn, switchBtn, fireBtn, stageBBtn, claimBtn;
        Button[] claimBtns, ctlBtns, roleBtns;
        Button submitClaimBtn, claimBackBtn, guidedBtn;
        RectTransform[] claimScreenRows;           // [0] screen 1 grid, [1] screen 2, [2] screen 3
        RectTransform claimExtraRow;               // fifth answer of screen 1
        Button[] guideButtons;
        readonly System.Collections.Generic.HashSet<Button> guideHi = new System.Collections.Generic.HashSet<Button>();
        bool guided = true;
        int claimScreen = 1, feedbackScreen = 1;
        ClaimKind chosenClaim = ClaimKind.Both; bool claimChosen;
        bool chosenControl = true; bool controlChosen;
        RoleKind chosenRole = RoleKind.Memory; bool roleChosen;
        string message = "";
        PartnerAnswer lastAnswer;
        OfflineLabPartner offlinePartner;
        AudioClip toneClip;
        bool claimOpen;

        static readonly Color Normal = new Color(0.08f, 0.2f, 0.32f, 1f);
        static readonly Color Chosen = new Color(0.1f, 0.5f, 0.6f, 1f);
        static readonly Color GuideA = new Color(1f, 0.82f, 0.29f, 1f), GuideB = new Color(1f, 0.62f, 0.15f, 1f);

        void Awake()
        {
            Model = new CausalLabModel(KnowledgeGraph.Load(kgJson));
            // The AI partner only works when OPENROUTER_API_KEY is set outside the project; otherwise (or on any error) the offline partner answers.
            offlinePartner = new OfflineLabPartner(Model, presetsJson);
            Partner = new OpenRouterLabPartner(Model, offlinePartner, llmModel);
            toneClip = ProceduralAudio.WarningTone();
            circuit.Build(Model);
            circuit.GroupClicked += SelectGroup;
            circuit.GroupBeamed += OnWandOnGroup;
            BuildPanels();
            BuildStartPanel();
            Refresh();
            SetPlayAreaVisible(false);                   // the start screen first
            startPanel.gameObject.SetActive(true);
            if (benchMode)
            {
                // the bench replaces every classic panel: keep them under an inactive object so they never show or take clicks
                var hidden = new GameObject("Hidden Classic Panels"); hidden.SetActive(false); hidden.transform.SetParent(transform, false);
                foreach (var pnl in new[] { controlPanel, partnerPanel, claimPanel, resultsPanel, startPanel }) pnl.transform.SetParent(hidden.transform, true);
                BeginLab();
            }
        }

        // ------------------------------------------------------------------ start screen
        InfoPanel startPanel;
        /// <summary>True while the start screen is showing (before the learner presses Start).</summary>
        public bool StartVisible => startPanel != null && startPanel.gameObject.activeSelf;

        void BuildStartPanel()
        {
            bool headset = UnityEngine.XR.XRSettings.isDeviceActive;
            startPanel = InfoPanel.Build(palette, "Start Panel", "Causal Lab",
                "Find the cell group that stores the fear memory." + "\n" + "You have 8 light tests.");
            Size(startPanel, 760f);
            Place(startPanel, Arc(0f, 1.6f, headset ? 1.45f : 1.35f), 0f, headset ? 0.0010f : 0.00092f);
            startPanel.SetFontSizes(90f, 46f, 30f, 24f);
            startPanel.SetFooter(TeachingNote);
            var r1 = startPanel.AddRow(130f, "Start"); UiKit.HorizontalRow(r1);
            UiKit.Button(r1, "Start", palette, BeginLab, 70f);
            var r2 = startPanel.AddRow(84f, "Warm-up"); UiKit.HorizontalRow(r2);
            UiKit.Button(r2, "Neuron warm-up (optional)", palette, () => UnityEngine.SceneManagement.SceneManager.LoadScene("Neuron"), 34f);
            startPanel.gameObject.SetActive(false);
        }

        /// <summary>Leave the start screen and begin (also used by Demo Mode).</summary>
        public void BeginLab()
        {
            if (!StartVisible) return;
            startPanel.gameObject.SetActive(false);
            SetPlayAreaVisible(true);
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
            guidedBtn = UiKit.Button(r4, "Guided: ON", palette, () => SetGuided(!guided), 40f);
            guideButtons = new[] { predictFreezeBtn, predictNoBtn, blueBtn, amberBtn, noLightBtn, toneBtn, switchBtn, fireBtn, stageBBtn, claimBtn };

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
            // Three screens, one question each. The panel sits low and near the centre so the circuit and the two mouse boxes stay visible.
            claimPanel = InfoPanel.Build(palette, "Claim Panel", "Your claim", "");
            Size(claimPanel, 900f, 1300f);
            bool headset = UnityEngine.XR.XRSettings.isDeviceActive;
            Place(claimPanel, Arc(headset ? 30f : 25f, 1.5f, headset ? 1.15f : 0.97f), headset ? 30f : 25f, controlScale);
            claimPanel.SetFontSizes(60f, 46f, 28f, 24f);
            claimPanel.SetFooter(TeachingNote);
            const float h = 110f;

            claimBtns = new Button[5];
            var s1 = claimPanel.AddRow(2 * h + 10f, "Screen 1"); UiKit.Grid(s1, 2, new Vector2(560f, h), 10f);
            claimBtns[0] = UiKit.Button(s1, "Sufficient for freezing", palette, () => ChooseClaim(ClaimKind.Sufficient), 44f);
            claimBtns[1] = UiKit.Button(s1, "Necessary for freezing to the tone", palette, () => ChooseClaim(ClaimKind.Necessary), 40f);
            claimBtns[2] = UiKit.Button(s1, "Both", palette, () => ChooseClaim(ClaimKind.Both), 44f);
            claimBtns[3] = UiKit.Button(s1, "Neither", palette, () => ChooseClaim(ClaimKind.Neither), 44f);
            var s1b = claimPanel.AddRow(h, "Screen 1 more"); UiKit.HorizontalRow(s1b, 10f);
            claimBtns[4] = UiKit.Button(s1b, "Cannot conclude yet", palette, () => ChooseClaim(ClaimKind.CannotConclude), 44f);

            ctlBtns = new Button[2];
            var s2 = claimPanel.AddRow(h, "Screen 2"); UiKit.HorizontalRow(s2, 10f);
            ctlBtns[0] = UiKit.Button(s2, "Control needed", palette, () => ChooseControl(true), 46f);
            ctlBtns[1] = UiKit.Button(s2, "No control needed", palette, () => ChooseControl(false), 46f);

            roleBtns = new Button[3];
            var s3 = claimPanel.AddRow(h, "Screen 3"); UiKit.HorizontalRow(s3, 10f);
            roleBtns[0] = UiKit.Button(s3, "Holds the memory", palette, () => ChooseRole(RoleKind.Memory), 42f);
            roleBtns[1] = UiKit.Button(s3, "Passes it on", palette, () => ChooseRole(RoleKind.PassesOn), 42f);
            roleBtns[2] = UiKit.Button(s3, "Not involved", palette, () => ChooseRole(RoleKind.NotInvolved), 42f);

            var nav = claimPanel.AddRow(96f, "Nav"); UiKit.HorizontalRow(nav, 10f);
            claimBackBtn = UiKit.Button(nav, "Back", palette, ClaimBack, 46f);
            submitClaimBtn = UiKit.Button(nav, "Next", palette, ClaimNext, 46f);
            claimScreenRows = new[] { s1, s2, s3 };
            claimExtraRow = s1b;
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
            if (benchMode && claimOpen) return;                  // bench: the claim target cannot change by accident (keys, touch, wand)
            Model.Select(id);
            circuit.SetSelected(id);
            message = Model.SelectedLight == LightMode.None
                ? $"{Model.LabelOf(id)}. No light: use the tone."
                : $"{Model.LabelOf(id)} selected.";
            if (claimOpen) RefreshClaim();
            Refresh();
        }

        /// <summary>The wand beam hit a group: choose it and fire. If something is missing (a prediction), say what, as the Fire button would.</summary>
        void OnWandOnGroup(string id)
        {
            if (Busy || Model.Finished) return;
            if (benchMode && claimOpen) return;                  // no test while the claim form is open (bench)
            SelectGroup(id);
            FireNow();
        }

        /// <summary>Demo Mode and tests: aim the wand at the selected group and shine it for a moment (a hand does this by grabbing the wand).</summary>
        public void WandFire()
        {
            if(benchMode && GetComponent<BenchQuestLinkSupport>()?.HeadsetActive==true)return; // U/autoplay cannot redirect a real hand-held wand.
            if(benchMode){FireNow();return;} // Bench input selects a group; the wand is now a visual effect only.
            if (wand == null || Busy || Model.Finished || Model.SelectedGroup == null) return;
            var node = circuit.Node(Model.SelectedGroup);
            if (node == null) return;
            if (benchMode)
            {
                // the wand sits in its holder at the side of the bench: shine it from straight in front of the node (pointing straight at it), so the beam cannot cross another group first
                wand.transform.rotation = Quaternion.LookRotation(Vector3.forward);
                wand.transform.position += node.transform.position + Vector3.back * 0.45f - wand.Tip.position;
            }
            else wand.transform.rotation = Quaternion.LookRotation(node.transform.position - wand.Tip.position);
            StartCoroutine(WandFlash());
        }

        IEnumerator WandFlash()
        {
            wand.SetLight(true);
            yield return new WaitForSeconds(0.5f);
            wand.SetLight(false);
        }

        public void ToggleMouse() => SetControlMouse(!Model.ControlMouseSelected);

        public void SetControlMouse(bool control)
        {
            if (Busy || Model.Finished) return;
            Model.SetControlMouse(control);
            circuit.Monitor.SetActiveMouse(control);
            message = control ? "Control mouse (never learned fear)." : "Mouse that learned fear.";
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
            message = ok ? "Stage B open." : "First: blue, then the control mouse.";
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
            TestStarted?.Invoke(r);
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
            string outcome = r.Froze ? "froze." : "no freeze.";
            string pred = r.predictedFreeze.HasValue ? (r.predictedFreeze.Value == r.Froze ? " Prediction right." : " Prediction wrong.") : "";
            message = $"Test {r.testNumber}: {mouse} {outcome}{pred}";
            if (r.blockedEdges.Count > 0) message += " Amber stopped the signal.";
            if (Model.Phase == LabPhase.FinalDecision) message += " No tests left: make a claim.";
            Busy = false;
            Refresh();
            TestFinished?.Invoke(r);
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
            claimScreen = feedbackScreen = 1;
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

        // Choosing an answer for the first time moves on to the next screen; changing an answer stays on the screen.
        public void ChooseClaim(ClaimKind k) { bool first = !claimChosen; chosenClaim = k; claimChosen = true; if (first && claimScreen == 1) claimScreen = 2; RefreshClaim(); }
        public void ChooseControl(bool needed) { bool first = !controlChosen; chosenControl = needed; controlChosen = true; if (first && claimScreen == 2) claimScreen = 3; RefreshClaim(); }
        public void ChooseRole(RoleKind r) { chosenRole = r; roleChosen = true; RefreshClaim(); }

        void ClaimBack()
        {
            if (claimScreen <= 1) CloseClaim();
            else { claimScreen--; RefreshClaim(); }
        }

        void ClaimNext()
        {
            if (claimScreen < 3) { claimScreen++; RefreshClaim(); }
            else SubmitChosenClaim();
        }

        /// <summary>Submit the claim with the current choices (or the given ones). Returns the diagnosis.</summary>
        public Diagnosis SubmitChosenClaim(ClaimKind? claim = null, bool? control = null, RoleKind? role = null)
        {
            if (Busy || Model.Finished || Model.SelectedGroup == null) return null;
            if (claim.HasValue) ChooseClaim(claim.Value);
            if (control.HasValue) ChooseControl(control.Value);
            if (role.HasValue) ChooseRole(role.Value);
            if (!claimChosen || !controlChosen || !roleChosen)
            {
                LastFeedback = "Answer all three questions first.";
                feedbackScreen = !claimChosen ? 1 : !controlChosen ? 2 : 3; claimScreen = feedbackScreen;
                RefreshClaim(); return null;
            }
            var d = Model.SubmitClaim(new ClaimSubmission { group = Model.SelectedGroup, claim = chosenClaim, controlNeeded = chosenControl, role = chosenRole });
            if (d == null) return null;
            LastFeedback = d.text;
            FeedbackGiven?.Invoke(d.text);
            if (Model.Finished) { ShowResults(); return d; }
            feedbackScreen = d.Screen; claimScreen = d.Screen;        // show the question on the screen it is about; the answers stay marked
            RefreshClaim();
            if (Partner is IQuestionRephraser rp) StartCoroutine(RephraseRoutine(rp, d.text));
            return d;
        }

        // The AI may say the same question in simpler words. The diagnosis (R1-R14) has already been made; this only changes the wording shown.
        IEnumerator RephraseRoutine(IQuestionRephraser rp, string original)
        {
            Task<string> task = rp.RephraseAsync(original, Model.Snapshot());
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted || string.IsNullOrEmpty(task.Result)) yield break;
            if (LastFeedback != original || Model.Finished) yield break;          // the learner has moved on
            LastFeedback = task.Result;
            Model.Log.Add("feedback_rephrased");
            FeedbackGiven?.Invoke(task.Result);
            if (claimOpen) RefreshClaim();
        }

        void RefreshClaim()
        {
            string sel = Model.SelectedGroup == null ? "none" : Model.LabelOf(Model.SelectedGroup);
            string fb = !string.IsNullOrEmpty(LastFeedback) && feedbackScreen == claimScreen ? $"\n<color=#ffd24a>{LastFeedback}</color>" : "";
            claimPanel.SetContent($"Claim: {sel}  ({claimScreen} of 3)",
                $"<b>{ClaimQuestions[claimScreen - 1]}</b>\nWrong <b>{Model.WrongClaims}</b>/{CausalLabModel.MaxWrongClaims} · Tests left <b>{Model.TestsLeft}</b>" + fb);
            claimScreenRows[0].gameObject.SetActive(claimScreen == 1);
            claimExtraRow.gameObject.SetActive(claimScreen == 1);
            claimScreenRows[1].gameObject.SetActive(claimScreen == 2);
            claimScreenRows[2].gameObject.SetActive(claimScreen == 3);
            Mark(claimBtns, claimChosen ? (int)chosenClaim : -1);
            Mark(ctlBtns, controlChosen ? (chosenControl ? 0 : 1) : -1);
            Mark(roleBtns, roleChosen ? (int)chosenRole : -1);
            UiKit.SetText(claimBackBtn, claimScreen == 1 ? "Back to tests" : "Back");
            UiKit.SetText(submitClaimBtn, claimScreen == 3 ? "Submit claim" : "Next");
            bool answered = claimScreen == 1 ? claimChosen : claimScreen == 2 ? controlChosen : roleChosen;
            submitClaimBtn.interactable = answered && !Model.Finished;
            Changed?.Invoke();
        }

        static void Mark(Button[] buttons, int chosen)
        {
            for (int i = 0; i < buttons.Length; i++) buttons[i].GetComponent<Image>().color = i == chosen ? Chosen : Normal;
        }

        public void Restart(int? seed = null)
        {
            StopAllCoroutines();
            PartnerThinking = false;
            Busy = false; claimOpen = false;
            startPanel.gameObject.SetActive(false);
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
            claimScreen = feedbackScreen = 1;
            guided = true;                                             // guided mode is ON at every start
            partnerPanel.SetContent(Partner.Name, PartnerIntro);
            message = "";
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
            if (!benchMode) SetPlayAreaVisible(false);       // the bench keeps the room and shows the results on the evidence board
            resultsPanel.gameObject.SetActive(true);
            Changed?.Invoke();
        }

        void SetPlayAreaVisible(bool visible)
        {
            circuit.gameObject.SetActive(visible);
            controlPanel.gameObject.SetActive(visible);
            partnerPanel.gameObject.SetActive(visible);
        }

        // ------------------------------------------------------------------ lab partner
        /// <summary>The learner typed a question. It goes to the same partner (offline or OpenRouter) with the same grounding and safety checks as the presets.</summary>
        public void AskFree(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            StartCoroutine(AskRoutine(PartnerQuery.Free(text.Trim())));
        }

        public void AskPreset(string id)
        {
            StartCoroutine(AskRoutine(PartnerQuery.Preset(id)));
        }

        IEnumerator AskRoutine(PartnerQuery q)
        {
            if (benchMode && PartnerThinking) yield break;
            PartnerThinking = true;
            PartnerQuestionStarted?.Invoke();
            Model.AiQuestions++;
            Model.Log.AddQuestion(q.presetId ?? "free_text");
            var state = Model.Snapshot();
            Task<PartnerAnswer> task = null;
            using (var cancellation = new CancellationTokenSource())
            {
                try { task = Partner.AskAsync(q, state, cancellation.Token); }
                catch (System.Exception) { }
                float deadline = benchMode ? Time.realtimeSinceStartup + 10f : float.PositiveInfinity;
                while (task != null && !task.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
                bool failed = task == null || !task.IsCompleted || task.IsFaulted || task.IsCanceled;
                if (!failed) lastAnswer = task.Result;
                else
                {
                    cancellation.Cancel();
                    if (task != null)
                    {
                        if (task.IsFaulted) _ = task.Exception;
                        else if (!task.IsCompleted) _ = task.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                    }
                    if (!benchMode)
                    {
                        PartnerThinking = false;
                        partnerPanel.SetContent(Partner.Name, "Sorry, I could not answer that."); yield break;
                    }
                    lastAnswer = offlinePartner.AskAsync(q, state, CancellationToken.None).GetAwaiter().GetResult();
                }
            }
            if (lastAnswer == null || string.IsNullOrWhiteSpace(lastAnswer.text))
                lastAnswer = offlinePartner.AskAsync(q, state, CancellationToken.None).GetAwaiter().GetResult();
            PartnerThinking = false;
            LastAnswerText = lastAnswer.text;
            string path = string.IsNullOrEmpty(lastAnswer.pathText) ? "" : $"\n<size=65%><color=#7fe>Path: {lastAnswer.pathText}</color></size>";
            partnerPanel.SetContent(Partner.Name, lastAnswer.text + path);
            circuit.Highlight(lastAnswer);
            PartnerAnswered?.Invoke(lastAnswer);
            Refresh();
        }

        // ------------------------------------------------------------------ text and buttons
        public void SetGuided(bool on)
        {
            if (guided == on) return;
            guided = on;
            Model.Log.Add(on ? "guided_on" : "guided_off");
            Refresh();
        }

        // The next step, worked out from the model state (so it can never disagree with what the learner did).
        string NextStep(out Button[] hi)
        {
            hi = new Button[0];
            var m = Model;
            if (m.Finished) return "";
            if (Busy) return "Watch the mouse.";
            string g = m.SelectedGroup;
            if (!m.InStageB)
            {
                if (m.StageAComplete) { hi = new[] { claimBtn }; return "Make a claim, or try Stage B."; }
                bool learnedDone = g != null && m.Find(g, LightMode.Blue, false, true) != null;
                if (g == null) return "Click a group in the circuit.";
                if (learnedDone && !m.ControlMouseSelected) { hi = new[] { switchBtn }; return "Now switch to the control mouse."; }
                if (!learnedDone && m.ControlMouseSelected) { hi = new[] { switchBtn }; return "Switch back to the learned mouse."; }
                if (!m.Prediction.HasValue) { hi = new[] { predictFreezeBtn, predictNoBtn }; return "Predict: will the mouse freeze?"; }
                if (m.SelectedLight != LightMode.Blue) { hi = new[] { blueBtn }; return "Choose Blue light."; }
                hi = new[] { fireBtn }; return benchMode?"Point at a group and press the trigger.":"Press FIRE, or aim the wand at it.";
            }
            bool amberDone = false;
            foreach (var t in m.History) if (t.light == LightMode.Amber && t.tone && t.mouseLearnedFear) amberDone = true;
            if (amberDone || m.TestsLeft == 0) { hi = new[] { claimBtn }; return "Make a claim."; }
            if (m.ControlMouseSelected) { hi = new[] { switchBtn }; return "Switch back to the learned mouse."; }
            if (!m.ToneOn) { hi = new[] { toneBtn }; return "Switch the tone on."; }
            if (m.SelectedLight != LightMode.Amber) { hi = new[] { amberBtn }; return "Choose Amber light."; }
            if (g == null) return "Click a group to silence.";
            if (!m.Prediction.HasValue) { hi = new[] { predictFreezeBtn, predictNoBtn }; return "Predict: will the mouse freeze?"; }
            hi = new[] { fireBtn }; return benchMode?"Point at a group and press the trigger.":"Press FIRE, or aim the wand at it.";
        }

        // Highlight the next button, dim the others (they stay clickable).
        void ApplyGuide(Button[] hi)
        {
            guideHi.Clear();
            foreach (var b in hi) guideHi.Add(b);
            foreach (var b in guideButtons)
            {
                var img = b.GetComponent<Image>();
                var label = b.GetComponentInChildren<TMPro.TMP_Text>();
                bool on = guided && guideHi.Contains(b);
                bool dim = guided && !on;
                if (dim) img.color = Color.Lerp(img.color, Color.black, 0.55f);
                if (on) img.color = GuideA;
                if (label != null) label.color = on ? new Color(0.05f, 0.08f, 0.12f) : dim ? new Color(0.62f, 0.68f, 0.74f) : palette.textPrimary;
            }
        }

        void Update()
        {
            if (!guided || guideHi.Count == 0) return;
            var c = Color.Lerp(GuideA, GuideB, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
            foreach (var b in guideHi) b.GetComponent<Image>().color = c;
        }

        void Refresh()
        {
            string sel = Model.SelectedGroup == null ? "none" : Model.LabelOf(Model.SelectedGroup);
            Button[] hi = new Button[0];
            string line1 = guided ? NextStep(out hi) : (Model.InStageB ? StageBLine : StageALine);
            GuideText = guided ? line1 : "";
            string hint = !guided && Model.ShowControlHint ? "\n<color=#ffd24a>Try the control mouse.</color>" : "";
            string stat = $"Tests left <b>{Model.TestsLeft}</b>/{CausalLabModel.Budget} · <b>{sel}</b>";
            string msg = string.IsNullOrEmpty(message) ? "" : $"\n<color=#9fe>{message}</color>";
            controlPanel.SetContent(Model.InStageB ? "Stage B" : "Stage A", $"<b>{line1}</b>\n{stat}{msg}{hint}");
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
            UiKit.SetText(guidedBtn, guided ? "Guided: ON" : "Guided: OFF");
            if (wand != null) wand.SetTint(Model.SelectedLight == LightMode.Amber ? palette.silenceAmber : (Color?)null);
            ApplyGuide(hi);
            Changed?.Invoke();
        }
    }
}
