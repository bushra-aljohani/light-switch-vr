using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LightSwitch
{
    /// <summary>
    /// The evidence board on the back wall. Three views on one white board:
    ///   Evidence  one row per test: "group · light · mouse" and a result icon (snowflake froze, ears-up alert, arrows faster, dash nothing);
    ///             the next empty row says "next test...". Two small poke buttons: open Stage B, make a claim.
    ///   Claim     one question at a time with three large buttons (the 3 claim screens of the classic lab; the model and R1-R14 are unchanged).
    ///   Results   the final message, the counts and Restart.
    /// Everything it shows is read from the CausalLabModel; it only presents and forwards clicks.
    /// </summary>
    public class BenchBoard : MonoBehaviour
    {
        const float W = 1000f, H = 790f;
        const int Rows = CausalLabModel.Budget;
        static readonly string[] Questions = { "What can you conclude?", "Was a control needed?", "What is this group's role?" };

        CausalLabController lab;
        RectTransform root, evidence, claim, results;
        TMP_Text status, claimTitle, claimStatus, claimQuestion, claimFeedback, resultTitle, resultBody;
        readonly TMP_Text[] rowText = new TMP_Text[Rows];
        readonly Image[] rowIcon = new Image[Rows];
        Button stageBBtn, claimBtn, restartBtn, backBtn, nextBtn;
        readonly Button[] opt = new Button[3];
        readonly Button[] extra = new Button[2];
        bool roleWasChosenBefore;

        /// <summary>Where the guide arrow points for "open Stage B" and "make a claim".</summary>
        public Transform StageBAnchor { get; private set; }
        public Transform ClaimAnchor { get; private set; }

        public void Build(CausalLabController controller)
        {
            lab = controller;
            root = BenchUi.World(gameObject, W, H, 0.0012f);
            BenchUi.Panel(root, "Board", BenchUi.Paper, 0f, 0f, W, H);
            BenchUi.Panel(root, "Frame", new Color(0.72f, 0.77f, 0.83f), 0f, 0f, W, 8f, false);
            BuildEvidence(); BuildClaim(); BuildResults();
            lab.Changed += Refresh;
            Refresh();
        }

        void OnDestroy() { if (lab != null) lab.Changed -= Refresh; }

        // ------------------------------------------------------------------ building
        RectTransform Group(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            BenchUi.Place(rt, 0f, 0f, W, H);
            return rt;
        }

        void BuildEvidence()
        {
            evidence = Group("Evidence");
            BenchUi.Text(evidence, "Title", "Evidence board", 54f, BenchUi.Ink, 44f, 22f, 600f, 70f, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            status = BenchUi.Text(evidence, "Status", "", 36f, BenchUi.InkMuted, 560f, 34f, 396f, 50f, TextAlignmentOptions.TopRight);
            BenchUi.Panel(evidence, "Divider", new Color(0.8f, 0.84f, 0.88f), 44f, 100f, W - 88f, 4f, false);
            for (int i = 0; i < Rows; i++)
            {
                float y = 116f + i * 62f;
                rowText[i] = BenchUi.Text(evidence, "Row " + i, "", 44f, BenchUi.Ink, 48f, y, 760f, 56f, TextAlignmentOptions.MidlineLeft);
                rowIcon[i] = BenchUi.Icon(evidence, "Icon " + i, BenchIcons.Dash, 874f, y + 2f, 54f);
                rowIcon[i].enabled = false;
            }
            stageBBtn = BenchUi.Button(evidence, "Stage B", "Open Stage B", 36f, 44f, 640f, 330f, 96f, () => lab.EnterStageB());
            claimBtn = BenchUi.Button(evidence, "Claim", "Make a claim", 36f, 626f, 640f, 330f, 96f, () => lab.OpenClaim());
            BenchUi.Text(evidence, "Note", CausalLabController.TeachingNote, 20f, BenchUi.InkMuted, 44f, 748f, W - 88f, 30f, TextAlignmentOptions.TopRight, FontStyles.Italic);
            StageBAnchor = Anchor("Stage B anchor", stageBBtn.transform);
            ClaimAnchor = Anchor("Claim anchor", claimBtn.transform);
        }

        Transform Anchor(string name, Transform parent)
        {
            var a = new GameObject(name).transform;
            a.SetParent(parent, false); a.localPosition = Vector3.zero;
            return a;
        }

        void BuildClaim()
        {
            claim = Group("Claim");
            claimTitle = BenchUi.Text(claim, "Title", "Claim", 52f, BenchUi.Ink, 44f, 22f, 640f, 70f, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            claimStatus = BenchUi.Text(claim, "Status", "", 34f, BenchUi.InkMuted, 560f, 34f, 396f, 50f, TextAlignmentOptions.TopRight);
            BenchUi.Panel(claim, "Divider", new Color(0.8f, 0.84f, 0.88f), 44f, 100f, W - 88f, 4f, false);
            claimQuestion = BenchUi.Text(claim, "Question", "", 54f, BenchUi.Ink, 44f, 120f, W - 88f, 80f, TextAlignmentOptions.TopLeft, FontStyles.Bold, true);
            claimFeedback = BenchUi.Text(claim, "Feedback", "", 36f, BenchUi.Warn, 44f, 206f, W - 88f, 130f, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                opt[i] = BenchUi.Button(claim, "Option " + i, "", 40f, 44f + i * 316f, 350f, 296f, 170f, () => OnOption(k));
            }
            extra[0] = BenchUi.Button(claim, "Extra 0", "Neither", 34f, 44f, 540f, 296f, 90f, () => OnExtra(0));
            extra[1] = BenchUi.Button(claim, "Extra 1", "Cannot conclude yet", 34f, 360f, 540f, 420f, 90f, () => OnExtra(1));
            backBtn = BenchUi.Button(claim, "Back", "Back", 36f, 44f, 670f, 260f, 90f, () => lab.ClaimBackPublic());
            nextBtn = BenchUi.Button(claim, "Next", "Next", 36f, 696f, 670f, 260f, 90f, () => lab.ClaimNextPublic());
            claim.gameObject.SetActive(false);
        }

        void BuildResults()
        {
            results = Group("Results");
            resultTitle = BenchUi.Text(results, "Title", "Success", 76f, BenchUi.Ink, 44f, 40f, W - 88f, 100f, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            resultBody = BenchUi.Text(results, "Body", "", 40f, BenchUi.Ink, 44f, 170f, W - 88f, 440f, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            restartBtn = BenchUi.Button(results, "Restart", "Restart", 48f, 300f, 650f, 400f, 110f, () => lab.Restart());
            results.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ clicks
        void OnOption(int i)
        {
            switch (lab.ClaimScreen)
            {
                case 1: lab.ChooseClaim(i == 0 ? ClaimKind.Sufficient : i == 1 ? ClaimKind.Necessary : ClaimKind.Both); break;
                case 2: lab.ChooseControl(i == 0); break;
                case 3:
                    roleWasChosenBefore = lab.ClaimRoleChosen;
                    lab.ChooseRole(i == 0 ? RoleKind.Memory : i == 1 ? RoleKind.PassesOn : RoleKind.NotInvolved);
                    if (!roleWasChosenBefore) lab.SubmitChosenClaim();          // the third answer sends the claim; Next/Submit sends a changed one
                    break;
            }
        }

        void OnExtra(int i) => lab.ChooseClaim(i == 0 ? ClaimKind.Neither : ClaimKind.CannotConclude);

        // ------------------------------------------------------------------ showing the model
        public void Refresh()
        {
            if (lab == null || root == null) return;
            var m = lab.Model;
            bool showResults = m.Finished;
            bool showClaim = !showResults && lab.ClaimIsOpen;
            evidence.gameObject.SetActive(!showResults && !showClaim);
            claim.gameObject.SetActive(showClaim);
            results.gameObject.SetActive(showResults);
            if (showResults) RefreshResults(m);
            else if (showClaim) RefreshClaim(m);
            else RefreshEvidence(m);
        }

        void RefreshEvidence(CausalLabModel m)
        {
            status.text = $"Tests left <b>{m.TestsLeft}</b> of {CausalLabModel.Budget}";
            for (int i = 0; i < Rows; i++)
            {
                if (i < m.History.Count)
                {
                    var r = m.History[i];
                    rowText[i].text = Describe(m, r); rowText[i].color = BenchUi.Ink;
                    rowIcon[i].sprite = IconFor(r); rowIcon[i].enabled = true;
                }
                else
                {
                    bool next = i == m.History.Count && m.TestsLeft > 0;
                    rowText[i].text = next ? "next test…" : ""; rowText[i].color = BenchUi.InkMuted;
                    rowIcon[i].enabled = false;
                }
            }
            stageBBtn.gameObject.SetActive(!m.InStageB && m.StageAComplete);
            claimBtn.gameObject.SetActive(m.TestsUsed > 0);
            claimBtn.interactable = !lab.Busy;
        }

        static string Describe(CausalLabModel m, TestResult r)
        {
            string mouse = r.mouseLearnedFear ? "learned" : "control";
            if (r.groupId == null) return "tone only · " + mouse;
            string light = r.light == LightMode.Amber ? "amber" : "blue";
            return $"{m.Letter(r.groupId)} · {light}{(r.tone ? " + tone" : "")} · {mouse}";
        }

        static Sprite IconFor(TestResult r)
        {
            if (r.Froze) return BenchIcons.Freeze;
            if (r.behaviours.Contains("beh_walking") || r.behaviours.Contains("beh_approach")) return BenchIcons.Fast;
            if (r.behaviours.Contains("beh_alert")) return BenchIcons.Alert;
            return BenchIcons.Dash;
        }

        void RefreshClaim(CausalLabModel m)
        {
            int screen = lab.ClaimScreen;
            string sel = m.SelectedGroup == null ? "no group" : m.LabelOf(m.SelectedGroup);
            claimTitle.text = $"Claim about {sel}";
            claimStatus.text = $"{screen} of 3 · wrong <b>{m.WrongClaims}</b>/{CausalLabModel.MaxWrongClaims}";
            claimQuestion.text = Questions[screen - 1];
            claimFeedback.text = !string.IsNullOrEmpty(lab.LastFeedback) && lab.FeedbackScreen == screen ? lab.LastFeedback : "";
            string[][] labels =
            {
                new[] { "Sufficient for freezing", "Necessary for freezing to the tone", "Both" },
                new[] { "Control needed", "No control needed", "" },
                new[] { "Holds the memory", "Passes it on", "Not involved" },
            };
            int chosen = screen == 1 ? (lab.ClaimKindChosen ? (int)lab.ChosenClaimKind : -1)
                       : screen == 2 ? (lab.ClaimControlChosen ? (lab.ChosenControlNeeded ? 0 : 1) : -1)
                       : (lab.ClaimRoleChosen ? (int)lab.ChosenRoleKind : -1);
            for (int i = 0; i < 3; i++)
            {
                bool used = !string.IsNullOrEmpty(labels[screen - 1][i]);
                opt[i].gameObject.SetActive(used);
                if (!used) continue;
                BenchUi.SetLabel(opt[i], labels[screen - 1][i]);
                BenchUi.SetColor(opt[i], i == chosen ? BenchUi.ButtonChosen : BenchUi.ButtonBlue);
            }
            if (screen == 2) { var r0 = (RectTransform)opt[0].transform; var r1 = (RectTransform)opt[1].transform; BenchUi.Place(r0, 44f, 350f, 460f, 170f); BenchUi.Place(r1, 524f, 350f, 432f, 170f); }
            else for (int i = 0; i < 3; i++) BenchUi.Place((RectTransform)opt[i].transform, 44f + i * 316f, 350f, 296f, 170f);
            extra[0].gameObject.SetActive(screen == 1); extra[1].gameObject.SetActive(screen == 1);
            BenchUi.SetColor(extra[0], screen == 1 && lab.ClaimKindChosen && lab.ChosenClaimKind == ClaimKind.Neither ? BenchUi.ButtonChosen : BenchUi.ButtonBlue);
            BenchUi.SetColor(extra[1], screen == 1 && lab.ClaimKindChosen && lab.ChosenClaimKind == ClaimKind.CannotConclude ? BenchUi.ButtonChosen : BenchUi.ButtonBlue);
            BenchUi.SetLabel(backBtn, screen == 1 ? "Back to tests" : "Back");
            BenchUi.SetLabel(nextBtn, screen == 3 ? "Submit" : "Next");
            bool answered = screen == 1 ? lab.ClaimKindChosen : screen == 2 ? lab.ClaimControlChosen : lab.ClaimRoleChosen;
            nextBtn.interactable = answered && !m.Finished;
        }

        void RefreshResults(CausalLabModel m)
        {
            bool ok = m.Phase == LabPhase.Success;
            resultTitle.text = ok ? "Success" : "Guided walkthrough";
            resultTitle.color = ok ? new Color(0.05f, 0.5f, 0.25f) : BenchUi.Ink;
            resultBody.text = $"{m.FinalMessage}\n\n<b>Correct {m.CorrectDecisions}   Wrong {m.IncorrectDecisions}   Tests {m.TestsUsed} of {CausalLabModel.Budget}   Questions {m.AiQuestions}</b>";
        }
    }
}
