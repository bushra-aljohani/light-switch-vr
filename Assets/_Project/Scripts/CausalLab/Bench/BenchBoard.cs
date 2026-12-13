using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LightSwitch
{
    /// <summary>
    /// The evidence board on the back wall. A fixed mission band on top, then one of three views:
    ///   Evidence  left: one row per test ("group · light · mouse" and a result icon: snowflake froze, ears-up alert, arrows faster, dash nothing);
    ///             right: one small case file per group (letter, icons of the tests done, and the learner's own note about the group's job).
    ///             Poke buttons: open Stage B, make a claim, replay the intro.
    ///   Claim     one question at a time with large buttons, about the last tested group (switch only among tested groups), keys 1-5, Enter, Backspace.
    ///   Results   the final message, the counts and Restart.
    /// Everything it shows is read from the CausalLabModel; the notes about roles are only notes (R1-R14 judge the claim).
    /// </summary>
    public class BenchBoard : MonoBehaviour
    {
        const float W = 1300f, H = 740f;
        const int Rows = CausalLabModel.Budget;
        static readonly string[] Questions = { "What happened?", "Did you need the control mouse to reach your answer?", "What does this group do?" };
        static readonly ClaimKind[] Claims = { ClaimKind.Sufficient, ClaimKind.Necessary, ClaimKind.Both, ClaimKind.Neither, ClaimKind.CannotConclude };

        CausalLabController lab;
        RectTransform root, evidence, claim, results;
        TMP_Text status, claimTitle, claimStatus, claimQuestion, claimFeedback, resultTitle, resultBody;
        TMP_Text amberNotice;
        readonly TMP_Text[] rowText = new TMP_Text[Rows];
        readonly Image[] rowIcon = new Image[Rows];
        Button stageBBtn, claimBtn, replayBtn, restartBtn, backBtn, nextBtn;
        readonly Button[] opt = new Button[3];
        readonly Button[] extra = new Button[2];
        readonly Button[] chips = new Button[4];
        // case files
        readonly TMP_Text[] tileLetter = new TMP_Text[4];
        readonly Image[][] tileIcons = new Image[4][];
        readonly Button[] roleBtn = new Button[4];
        readonly int[] roleNote = new int[4];            // 0 = no idea yet, 1..4 = BenchRoles index + 1
        bool roleWasChosenBefore;
        bool vrClaimPlaced;
        bool actionReview,wasClaimOpen;
        Vector3 wallPosition,wallScale;
        Quaternion wallRotation;

        /// <summary>The learner asked to see the story again.</summary>
        public event Action ReplayRequested, ClassicRequested;
        /// <summary>Where the guide arrow points for "open Stage B" and "make a claim".</summary>
        public Transform StageBAnchor { get; private set; }
        public Transform ClaimAnchor { get; private set; }

        // A RectTransform on a root object keeps its position as an anchored position, and a saved scene loaded later puts the board at x = 0, y = 0
        // (out of sight). The position is therefore stored here as plain data and applied when the board is built.
        [SerializeField] Vector3 poseLocal; [SerializeField] bool hasPose;
        public void SetPose(Vector3 localPosition) { poseLocal = localPosition; hasPose = true; }

        public void Build(CausalLabController controller)
        {
            lab = controller;
            root = BenchUi.World(gameObject, W, H, 0.00115f);
            if (hasPose) transform.localPosition = poseLocal;
            wallPosition=transform.position;wallRotation=transform.rotation;wallScale=transform.localScale;
            BenchUi.Card(root, "Board", BenchUi.Paper, 0f, 0f, W, H, 22f);
            BenchUi.Panel(root, "Mission band", BenchUi.Ink, 0f, 0f, W, 70f);
            BenchUi.Panel(root, "Mission band fill", BenchUi.Ink, 0f, 30f, W, 40f, false);      // square lower edge
            BenchUi.Icon(root, "Mission icon", BenchIcons.Lucide("target"), 28f, 12f, 46f).color = Color.white;
            BenchUi.Text(root, "Mission", "Mission: which group stores the fear memory?", 42f, Color.white, 86f, 6f, W - 120f, 58f, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, true);
            BuildEvidence(); BuildClaim(); BuildResults();
            lab.Changed += Refresh;
            Refresh();
        }

        void OnDestroy() { if (lab != null) lab.Changed -= Refresh; }

        RectTransform Group(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            BenchUi.Place(rt, 0f, 0f, W, H);
            return rt;
        }

        // ------------------------------------------------------------------ building
        void BuildEvidence()
        {
            evidence = Group("Evidence");
            BenchUi.Text(evidence, "Title", "Your results so far", 40f, BenchUi.Ink, 36f, 76f, 460f, 56f, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            status = BenchUi.Text(evidence, "Status", "", 32f, BenchUi.InkMuted, 504f, 82f, 252f, 46f, TextAlignmentOptions.TopRight);
            BenchUi.Panel(evidence, "Divider", BenchUi.Line, 36f, 134f, 720f, 3f, false);
            for (int i = 0; i < Rows; i++)
            {
                float y = 142f + i * 58f;
                rowText[i] = BenchUi.Text(evidence, "Row " + i, "", 32f, BenchUi.Ink, 40f, y, 708f, 54f, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, true);
                rowText[i].textWrappingMode=TextWrappingModes.NoWrap;
                rowIcon[i] = BenchUi.Icon(evidence, "Icon " + i, BenchIcons.Dash, 690f, y + 2f, 50f);
                rowIcon[i].enabled = false;
            }
            amberNotice=BenchUi.Text(evidence,"Amber available","",28f,BenchUi.ButtonBlue,36f,604f,720f,34f,TextAlignmentOptions.MidlineLeft);
            stageBBtn = BenchUi.Button(evidence, "Stage B", "Stage B", 28f, 36f, 642f, 150f, 84f, () => lab.EnterStageB(), BenchIcons.Lucide("flask-conical"));
            claimBtn = BenchUi.Button(evidence, "Claim", "Make a claim", 28f, 196f, 642f, 224f, 84f, OpenClaimForLastTested, BenchIcons.Lucide("pencil"));
            replayBtn = BenchUi.Button(evidence, "Replay", "Replay", 28f, 430f, 642f, 150f, 84f, () => ReplayRequested?.Invoke(), BenchIcons.Lucide("rotate-ccw"));
            BenchUi.SetColor(replayBtn, new Color(0.36f, 0.43f, 0.54f));
            var classicBtn = BenchUi.Button(evidence, "Classic", "Panel", 28f, 590f, 642f, 150f, 84f, () => ClassicRequested?.Invoke(), BenchIcons.Lucide("sparkles"));
            BenchUi.SetColor(classicBtn, new Color(0.36f, 0.43f, 0.54f));
            StageBAnchor = Anchor("Stage B anchor", stageBBtn.transform);
            ClaimAnchor = Anchor("Claim anchor", claimBtn.transform);

            // right column: one case file per group
            BenchUi.Panel(evidence, "Divider 2", BenchUi.Line, 776f, 90f, 3f, 636f, false);
            BenchUi.Text(evidence, "Case title", "Case files (your notes)", 36f, BenchUi.Ink, 800f, 76f, 460f, 48f, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                float y = 130f + i * 150f;
                BenchUi.Panel(evidence, "Tile " + i, BenchUi.Tint, 800f, y, 462f, 140f);
                tileLetter[i] = BenchUi.Text(evidence, "Letter " + i, BenchRoles.Letters[i], 84f, BenchUi.Ink, 812f, y + 20f, 90f, 100f, TextAlignmentOptions.Center, FontStyles.Bold);
                tileIcons[i] = new Image[6];
                for (int j = 0; j < 6; j++) { tileIcons[i][j] = BenchUi.Icon(evidence, $"Tile {i} icon {j}", BenchIcons.Dash, 912f + j * 56f, y + 10f, 46f); tileIcons[i][j].enabled = false; }
                roleBtn[i] = BenchUi.Button(evidence, "Role " + i, "Job: ?", 32f, 912f, y + 66f, 336f, 60f, () => CycleRole(k));
            }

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
            claimTitle = BenchUi.Text(claim, "Title", "Claim", 48f, BenchUi.Ink, 36f, 74f, 700f, 62f, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            claimStatus = BenchUi.Text(claim, "Status", "", 32f, BenchUi.InkMuted, 780f, 84f, 484f, 46f, TextAlignmentOptions.TopRight);
            BenchUi.Panel(claim, "Divider", BenchUi.Line, 36f, 138f, W - 72f, 3f, false);
            BenchUi.Text(claim, "Chips label", "Tested groups:", 30f, BenchUi.InkMuted, 36f, 154f, 260f, 50f, TextAlignmentOptions.MidlineLeft);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                chips[i] = BenchUi.Button(claim, "Chip " + i, BenchRoles.Letters[i], 34f, 290f + i * 100f, 154f, 88f, 50f, () => lab.SelectClaimTarget(lab.Model.IdOfLetter(BenchRoles.Letters[k])));
            }
            claimQuestion = BenchUi.Text(claim, "Question", "", 54f, BenchUi.Ink, 36f, 214f, W - 72f, 76f, TextAlignmentOptions.TopLeft, FontStyles.Bold, true);
            claimFeedback = BenchUi.Text(claim, "Feedback", "", 36f, BenchUi.Ink, 36f, 292f, W - 72f, 108f, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                opt[i] = BenchUi.Button(claim, "Option " + i, "", 42f, 36f + i * 420f, 410f, 396f, 150f, () => PickOption(k));
            }
            extra[0] = BenchUi.Button(claim, "Extra 0", "4 · Neither", 34f, 36f, 574f, 396f, 70f, () => PickOption(3));
            extra[1] = BenchUi.Button(claim, "Extra 1", "5 · Cannot conclude yet", 34f, 456f, 574f, 520f, 70f, () => PickOption(4));
            backBtn = BenchUi.Button(claim, "Back", "Back", 36f, 36f, 650f, 300f, 76f, () => Back(), BenchIcons.Lucide("chevron-left"));
            nextBtn = BenchUi.Button(claim, "Next", "Next", 36f, 964f, 650f, 300f, 76f, () => Next(), BenchIcons.Lucide("arrow-right"));
            claim.gameObject.SetActive(false);
        }

        void BuildResults()
        {
            results = Group("Results");
            resultTitle = BenchUi.Text(results, "Title", "Success", 76f, BenchUi.Ink, 40f, 90f, W - 80f, 100f, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            resultBody = BenchUi.Text(results, "Body", "", 42f, BenchUi.Ink, 40f, 210f, W - 80f, 380f, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            restartBtn = BenchUi.Button(results, "Restart", "Restart", 48f, 420f, 610f, 460f, 100f, () => lab.Restart(), BenchIcons.Lucide("rotate-ccw"));
            results.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ claim target and clicks (also used by the keys)
        string LastTestedGroup()
        {
            var h = lab.Model.History;
            for (int i = h.Count - 1; i >= 0; i--) if (h[i].groupId != null) return h[i].groupId;
            return null;
        }

        /// <summary>Open the claim form about the group that was tested last.</summary>
        public void OpenClaimForLastTested()
        {
            string g = LastTestedGroup();
            if (g != null) lab.SelectGroup(g);
            lab.OpenClaim();
        }

        /// <summary>Pick answer number i (0-based) on the current claim screen (buttons and the keys 1-5).</summary>
        public void PickOption(int i)
        {
            if(actionReview)return;
            switch (lab.ClaimScreen)
            {
                case 1: if (i >= 0 && i < 5) lab.ChooseClaim(Claims[i]); break;
                case 2: if (i == 0 || i == 1) lab.ChooseControl(i == 0); break;
                case 3:
                    if (i < 0 || i > 2) break;
                    roleWasChosenBefore = lab.ClaimRoleChosen;
                    lab.ChooseRole(i == 0 ? RoleKind.Memory : i == 1 ? RoleKind.PassesOn : RoleKind.NotInvolved);
                    if (!roleWasChosenBefore) lab.SubmitChosenClaim();          // the third answer sends the claim; Next/Submit sends a changed one
                    break;
            }
        }

        public void Next()
        {
            if(!lab.ClaimIsOpen)return;
            if(actionReview){actionReview=false;RefreshClaim(lab.Model);return;}
            lab.ClaimNextPublic();
        }
        public void Back()
        {
            if(!lab.ClaimIsOpen)return;
            if(actionReview){lab.CloseClaim();return;}
            if(lab.ClaimScreen==1){actionReview=true;RefreshClaim(lab.Model);return;}
            lab.ClaimBackPublic();
        }

        void CycleRole(int tile)
        {
            roleNote[tile] = (roleNote[tile] + 1) % 5;
            string name = roleNote[tile] == 0 ? "?" : BenchRoles.Names[roleNote[tile] - 1];
            lab.Model.Log.Add("note_role:" + lab.Model.IdOfLetter(BenchRoles.Letters[tile]) + "=" + name);
            Refresh();
        }

        // ------------------------------------------------------------------ showing the model
        public void Refresh()
        {
            if (lab == null || root == null) return;
            var m = lab.Model;
            bool showResults = m.Finished;
            bool showClaim = !showResults && lab.ClaimIsOpen;
            if(showClaim && !wasClaimOpen)actionReview=true;
            if(actionReview && lab.ClaimScreen>1)actionReview=false;
            wasClaimOpen=showClaim;
            bool vr=FindAnyObjectByType<BenchQuestLinkSupport>()?.HeadsetActive==true;
            if(vr && showClaim && !vrClaimPlaced && Camera.main!=null)
            {
                var cam=Camera.main.transform;var forward=Vector3.ProjectOnPlane(cam.forward,Vector3.up).normalized;
                // World canvas keeps its centre pivot; place it once, rather than following the head.
                transform.localScale=Vector3.one*0.00048f;
                transform.rotation=Quaternion.LookRotation(forward);
                var centre=cam.position+forward*0.6f-Vector3.up*0.28f;
                transform.position=centre;
                vrClaimPlaced=true;
            }
            else if(vrClaimPlaced && (!showClaim || !vr))
            {transform.SetPositionAndRotation(wallPosition,wallRotation);transform.localScale=wallScale;vrClaimPlaced=false;}
            evidence.gameObject.SetActive(!showResults && !showClaim);
            claim.gameObject.SetActive(showClaim);
            results.gameObject.SetActive(showResults);
            if (showResults) RefreshResults(m);
            else if (showClaim) RefreshClaim(m);
            else RefreshEvidence(m);
        }

        void RefreshEvidence(CausalLabModel m)
        {
            int step=m.TestsUsed==0?1:!m.StageAComplete?2:3;
            if(m.InStageB && m.History.Exists(r=>r.light==LightMode.None && r.tone) && m.History.Exists(r=>r.light==LightMode.Amber && r.tone))step=4;
            status.text = $"Step <b>{step}</b> of 4";
            amberNotice.text=m.InStageB?"Stage B: amber is now available.":"";
            for (int i = 0; i < Rows; i++)
            {
                if (i < m.History.Count)
                {
                    var r = m.History[i];
                    rowText[i].text = Describe(m, r); rowText[i].color = BenchUi.Ink;
                    rowIcon[i].enabled = false;
                }
                else
                {
                    rowText[i].text = i==0 && m.History.Count==0 ? "Try blue light on a group." : ""; rowText[i].color = BenchUi.InkMuted;
                    rowIcon[i].enabled = false;
                }
            }
            for (int t = 0; t < 4; t++)
            {
                string id = m.IdOfLetter(BenchRoles.Letters[t]);
                int n = 0;
                foreach (var r in m.History)
                    if (r.groupId == id && n < 6) { tileIcons[t][n].sprite = IconFor(r); tileIcons[t][n].enabled = true; n++; }
                for (int j = n; j < 6; j++) tileIcons[t][j].enabled = false;
                BenchUi.SetLabel(roleBtn[t], roleNote[t] == 0 ? "Job: ? (touch to choose)" : "Job: " + BenchRoles.Names[roleNote[t] - 1]);
                BenchUi.SetColor(roleBtn[t], roleNote[t] == 0 ? BenchUi.ButtonBlue : BenchUi.ButtonChosen);
            }
            stageBBtn.gameObject.SetActive(!m.InStageB && m.StageAComplete);
            claimBtn.gameObject.SetActive(m.TestsUsed > 0);
            claimBtn.interactable = !lab.Busy;
            replayBtn.interactable = !lab.Busy;
        }

        static string Describe(CausalLabModel m, TestResult r)
        {
            string mouse = r.mouseLearnedFear ? "mouse" : "control mouse";
            string action=r.groupId==null?"Tone only":$"{(r.light==LightMode.Amber?"Amber":"Blue")} on group {m.Letter(r.groupId)}{(r.tone?" + tone":"")}";
            string outcome=r.Froze?"froze":r.behaviours.Contains("beh_walking")?"walked faster":r.behaviours.Contains("beh_alert")?"was alert":"did not freeze";
            return $"{action} -> {mouse} {outcome}";
        }

        static string Actions(CausalLabModel m)
        {
            var text=new System.Text.StringBuilder();
            foreach(var r in m.History)if(r.groupId==m.SelectedGroup || r.groupId==null)text.AppendLine(Describe(m,r));
            return text.Length==0?"No test recorded for this group yet.":text.ToString().TrimEnd();
        }
        static string ControlResult(CausalLabModel m)
        {
            TestResult result=null;
            foreach(var r in m.History)if(r.groupId==m.SelectedGroup && !r.mouseLearnedFear && r.light==LightMode.Blue && !r.tone)result=r;
            return "The control mouse never learned to fear the tone.\n"+(result==null?"You have not tested this group in the control mouse.":"With the same blue light, the control mouse "+(result.Froze?"froze too.":"did not freeze."));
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
            claimTitle.text = $"Claim about <b>{sel}</b>";
            claimStatus.text = $"Step {(actionReview?1:screen+1)} of 4";
            BenchUi.Place(claimFeedback.rectTransform,36f,292f,W-72f,actionReview?310f:108f);
            for (int i = 0; i < 4; i++)
            {
                string id = m.IdOfLetter(BenchRoles.Letters[i]);
                bool tested = m.History.Exists(r=>r.groupId==id);
                chips[i].gameObject.SetActive(tested);
                BenchUi.SetColor(chips[i], id == m.SelectedGroup ? BenchUi.ButtonChosen : BenchUi.ButtonBlue);
            }
            if(actionReview)
            {
                claimQuestion.text="What did you do?";claimFeedback.text=Actions(m);
                foreach(var button in opt)button.gameObject.SetActive(false);
                foreach(var button in extra)button.gameObject.SetActive(false);
                BenchUi.SetLabel(backBtn,"Back to tests");BenchUi.SetLabel(nextBtn,"Continue");nextBtn.interactable=true;
                return;
            }
            claimQuestion.text = Questions[screen - 1];
            // the scaffold question is shown in one place only: the partner bubble
            claimFeedback.text = screen==2?ControlResult(m):!string.IsNullOrEmpty(lab.LastFeedback) && lab.FeedbackScreen == screen ? "Read your lab partner's hint." : "";
            string[][] labels =
            {
                new[] { "Blue light made the mouse freeze, even without the tone", "Amber light stopped the freezing when the tone played", "Both" },
                new[] { "Yes", "No", "" },
                new[] { "It stores the fear memory", "It passes the freeze signal", "It is not part of the fear response" },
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
            if (screen == 2) { BenchUi.Place((RectTransform)opt[0].transform, 36f, 410f, 600f, 150f); BenchUi.Place((RectTransform)opt[1].transform, 664f, 410f, 600f, 150f); }
            else for (int i = 0; i < 3; i++) BenchUi.Place((RectTransform)opt[i].transform, 36f + i * 420f, 410f, 396f, 150f);
            extra[0].gameObject.SetActive(screen == 1); extra[1].gameObject.SetActive(screen == 1);
            BenchUi.SetColor(extra[0], screen == 1 && lab.ClaimKindChosen && lab.ChosenClaimKind == ClaimKind.Neither ? BenchUi.ButtonChosen : BenchUi.ButtonBlue);
            BenchUi.SetColor(extra[1], screen == 1 && lab.ClaimKindChosen && lab.ChosenClaimKind == ClaimKind.CannotConclude ? BenchUi.ButtonChosen : BenchUi.ButtonBlue);
            BenchUi.SetLabel(extra[0],"Neither");BenchUi.SetLabel(extra[1],"Not enough evidence yet");
            BenchUi.SetLabel(backBtn, "Back");
            BenchUi.SetLabel(nextBtn, screen == 3 ? "Submit" : "Next");
            bool answered = screen == 1 ? lab.ClaimKindChosen : screen == 2 ? lab.ClaimControlChosen : lab.ClaimRoleChosen;
            nextBtn.interactable = answered && !m.Finished;
        }

        void RefreshResults(CausalLabModel m)
        {
            bool ok = m.Phase == LabPhase.Success;
            resultTitle.text = ok ? "Success" : "Guided walkthrough";
            resultTitle.color = ok ? BenchUi.ButtonBlue : BenchUi.Ink;
            resultBody.text = $"{m.FinalMessage}\n\n<b>Correct {m.CorrectDecisions}   Wrong {m.IncorrectDecisions}   Tests run {m.TestsUsed}   Questions {m.AiQuestions}</b>";
        }
    }
}
