using System.Text;

namespace LightSwitch
{
    /// <summary>Feedback on one claim. Rule-based and deterministic: the same claim and evidence always give the same text.</summary>
    public class Diagnosis
    {
        public string ruleId;
        public string text;                 // scaffold question (never the answer) or the confirmation
        public bool correct;                // the claim, control and role are right for this group
        public bool solvesLab;              // correct AND this is the fear-memory group
        public bool countsAsWrong;          // counts towards the 3 wrong claims
        public string walkthrough;          // set after the third wrong claim
        /// <summary>Which claim-form screen this feedback belongs to: 1 conclusion, 2 control, 3 role. Display only; it never changes a rule.</summary>
        public int Screen => ruleId == "R1b" ? 2 : (ruleId == "R4" || ruleId == "R5" || ruleId == "R6" || ruleId == "R14") ? 3 : 1;
    }

    /// <summary>
    /// Reasoning diagnosis. Rules are checked in this order; the first that applies is shown (one question at a time).
    /// "Missing evidence" rules (R1, R2, R2b, R3, R12, R13, R11) are nudges: they only count as a wrong claim when no tests are left.
    /// Necessity is always worded as "necessary for freezing to the tone" (context-specific); it never means necessary for all freezing.
    /// Evidence counts only from tests that isolate the question: sufficiency = blue light, learned mouse, no tone; control = the same
    /// with the control mouse; necessity = amber on the group during the tone, learned mouse, compared with the tone alone.
    /// </summary>
    public static class ReasoningDiagnosis
    {
        // ---- exact feedback texts (also listed in docs/DECISIONS.md D-057)
        public const string R1_NoControl = "You have not compared this with the mouse that never learned fear. What could that comparison show that this test cannot?";
        public const string R1b_ControlNotNeeded = "You said no control was needed. If the control mouse froze too, what would that tell you about where the freezing comes from?";
        public const string R2_NecessityFromActivation = "Switching these cells on shows what they can do. Does it show they are needed for freezing to the tone? What could you do to find out?";
        public const string R2b_NoBaseline = "You silenced these cells, but did the mouse freeze to the tone with no light at all? What do you need to compare the amber test against?";
        public const string R3_SufficiencyFromSilencing = "Silencing these cells stopped the freezing to the tone. Does stopping a behaviour show these cells can start it on their own? What would you try?";
        public const string R4_Overgeneralise = "These cells made the control mouse freeze too, and it never learned fear. Can a memory that was never learned explain that? What else could these cells be doing?";
        public const string R5_HearingVsRemembering = "Silencing these cells stopped the freezing to the tone. It also stops the mouse hearing the tone. How could you separate 'needed to hear' from 'needed to remember'?";
        public const string R6_NoEvidence = "Look at what lighting and silencing these cells changed. Did either change freezing? What does that say about their role?";
        public const string R7_UnderClaim = "Your other test also showed an effect on freezing. What does that add to what you can say about these cells?";
        public const string R8_GaveUpTooEarly = "You have run activation, silencing and the control on these cells. Is there anything left that these results cannot tell you?";
        public const string R9_HoldBackOk = "Good to hold back. Which test is still missing before you could say more?";
        public const string R10_Fallback = "Compare your claim with your own results for these cells: what did blue do, and what did amber do?";
        public const string R11_Incomplete = "What you claim is supported so far. Is there another kind of test that could add to it?";
        public const string R12_NeitherNeedsBoth = "To say neither, what two kinds of test would you need on these cells?";
        public const string R13_NotEnoughAlone = "You say these cells are needed but not enough on their own. Which test shows whether switching them on is enough?";
        public const string R14_RoleMemoryMissed = "Compare the two mice: which one froze when these cells were lit, and what does that suggest about where the fear came from?";
        public const string R14_RoleNotInvolved = "Silencing these cells changed the freezing to the tone. Can cells be 'not involved' if taking them away changes the behaviour?";
        public const string R14_RoleNoChange = "What changed when these cells were lit or silenced? If nothing changed, what does that suggest about their role?";

        public const string Success_Memory =
            "Correct. These cells are sufficient to make a mouse that learned fear freeze (the control mouse did not), and they are necessary for freezing to the tone. " +
            "This says nothing about other kinds of freezing.";
        public const string Correct_Relay =
            "Correct for these cells: they are needed for freezing to the tone and make both mice freeze when lit, so they pass the command on. They do not hold what was learned. Keep investigating.";
        public const string Correct_Sound =
            "Correct for these cells: they are needed for freezing to the tone because the mouse has to hear it, but lighting them is not enough. Keep investigating.";
        public const string Correct_Neither =
            "Correct for these cells: lighting them did not make the mouse freeze, and silencing them did not change freezing to the tone. Keep investigating.";

        static Diagnosis Nudge(CausalLabModel m, string id, string text) =>
            new Diagnosis { ruleId = id, text = text, countsAsWrong = m.TestsLeft == 0 };
        static Diagnosis Wrong(string id, string text) => new Diagnosis { ruleId = id, text = text, countsAsWrong = true };

        public static Diagnosis Diagnose(CausalLabModel m, ClaimSubmission c)
        {
            string x = c.group;
            var blueL = m.Find(x, LightMode.Blue, false, true);
            var blueC = m.Find(x, LightMode.Blue, false, false);
            var amberT = m.Find(x, LightMode.Amber, true, true);
            var baseline = m.Find(null, LightMode.None, true, true);
            bool amberBlocked = amberT != null && baseline != null && baseline.Froze && !amberT.Froze;
            bool claimsSuf = c.claim == ClaimKind.Sufficient || c.claim == ClaimKind.Both;
            bool claimsNec = c.claim == ClaimKind.Necessary || c.claim == ClaimKind.Both;
            bool isMemoryNode = x == CausalLabModel.MemoryGroup;
            ClaimKind truthClaim = m.TruthClaim(x);
            RoleKind truthRole = m.TruthRole(x);
            bool evidenceComplete = blueL != null && blueC != null && amberT != null && baseline != null;

            if (c.claim == ClaimKind.CannotConclude)
            {
                if (evidenceComplete) return Wrong("R8", R8_GaveUpTooEarly);
                return new Diagnosis { ruleId = "R9", text = R9_HoldBackOk };           // never counts: holding back is fine
            }

            if ((claimsSuf || c.role == RoleKind.Memory) && blueC == null) return Nudge(m, "R1", R1_NoControl);
            if (!c.controlNeeded) return Wrong("R1b", R1b_ControlNotNeeded);
            if (claimsNec && amberT == null) return Nudge(m, "R2", R2_NecessityFromActivation);
            if (claimsNec && baseline == null) return Nudge(m, "R2b", R2b_NoBaseline);
            if (claimsSuf && blueL == null) return Nudge(m, "R3", R3_SufficiencyFromSilencing);
            if (c.claim == ClaimKind.Necessary && blueL == null) return Nudge(m, "R13", R13_NotEnoughAlone);
            if (c.claim == ClaimKind.Neither && (blueL == null || amberT == null || baseline == null)) return Nudge(m, "R12", R12_NeitherNeedsBoth);

            if (c.role == RoleKind.Memory && !isMemoryNode)
            {
                if (x == "grp_sound") return Wrong("R5", R5_HearingVsRemembering);
                if (blueC != null && blueC.Froze) return Wrong("R4", R4_Overgeneralise);
                return Wrong("R6", R6_NoEvidence);
            }

            if (c.claim == ClaimKind.Sufficient && truthClaim == ClaimKind.Both && amberBlocked) return Wrong("R7", R7_UnderClaim);
            if (c.claim == ClaimKind.Necessary && truthClaim == ClaimKind.Both && blueL != null && blueL.Froze) return Wrong("R7", R7_UnderClaim);

            if (c.claim == truthClaim && c.role == truthRole)
            {
                var d = new Diagnosis { ruleId = "OK", correct = true };
                if (isMemoryNode) { d.text = Success_Memory; d.solvesLab = true; }
                else if (truthRole == RoleKind.PassesOn && x == "grp_sound") d.text = Correct_Sound;
                else if (truthRole == RoleKind.PassesOn) d.text = Correct_Relay;
                else d.text = Correct_Neither;
                return d;
            }

            if (c.claim == truthClaim)                                                     // claim fine, role not
            {
                if (truthRole == RoleKind.Memory) return Wrong("R14", R14_RoleMemoryMissed);
                if (truthRole == RoleKind.PassesOn) return Wrong("R14", R14_RoleNotInvolved);
                return Wrong("R14", R14_RoleNoChange);
            }

            bool subset = (c.claim == ClaimKind.Sufficient || c.claim == ClaimKind.Necessary) && truthClaim == ClaimKind.Both;
            if (subset) return Nudge(m, "R11", R11_Incomplete);                             // true but not the whole story yet
            return Wrong("R10", R10_Fallback);
        }

        // ------------------------------------------------------------------ guided walkthrough (after the third wrong claim)
        static string Mouse(bool froze) => froze ? "froze" : "did not freeze";

        public static string Walkthrough(CausalLabModel m, string x)
        {
            string g = m.LabelOf(x);
            var blueL = m.Simulate(x, LightMode.Blue, false, true);
            var blueC = m.Simulate(x, LightMode.Blue, false, false);
            var toneL = m.Simulate(null, LightMode.None, true, true);
            var amberL = m.Simulate(x, LightMode.Amber, true, true);
            var amberC = m.Simulate(x, LightMode.Amber, true, false);
            string ran(bool b) => b ? "you ran this" : "you did not run this";
            bool a1 = m.Find(x, LightMode.Blue, false, true) != null, a2 = m.Find(x, LightMode.Blue, false, false) != null;
            bool a3 = m.Find(x, LightMode.Amber, true, true) != null, a4 = m.Find(null, LightMode.None, true, true) != null;
            m.Truth(x, out bool suf, out bool nec);

            var sb = new StringBuilder();
            sb.AppendLine($"Walkthrough of the evidence for {g}");
            sb.AppendLine($"- Blue light on {g}: the mouse that learned fear {Mouse(blueL.Froze)} ({ran(a1)}).");
            sb.AppendLine($"- Control for the blue light: the control mouse {Mouse(blueC.Froze)} ({ran(a2)}).");
            sb.AppendLine($"- Tone alone, no light: the mouse that learned fear {Mouse(toneL.Froze)} ({ran(a4)}).");
            sb.AppendLine($"- Amber on {g} during the tone: the mouse that learned fear {Mouse(amberL.Froze)}; the control mouse {Mouse(amberC.Froze)} ({ran(a3)}).");
            string meaning;
            if (suf && nec) meaning = blueC.Froze
                ? $"{g} is sufficient (lighting it freezes even the control mouse) and necessary for freezing to the tone. Because the control mouse froze too, it passes the command on rather than holding what was learned."
                : $"{g} is sufficient (lighting it freezes only the mouse that learned fear) and necessary for freezing to the tone. The control shows the freezing depends on the learned fear.";
            else if (nec) meaning = $"{g} is necessary for freezing to the tone, but lighting it is not enough. It passes a signal on.";
            else if (suf) meaning = $"{g} is sufficient to make the mouse freeze, but taking it away does not stop freezing to the tone.";
            else meaning = $"{g} is neither: lighting it did not make the mouse freeze, and silencing it did not change freezing to the tone.";
            sb.Append("So: ").Append(meaning);
            return sb.ToString();
        }
    }
}
