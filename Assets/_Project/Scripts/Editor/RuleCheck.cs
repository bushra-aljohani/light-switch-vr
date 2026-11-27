using System.Text;
using UnityEditor;
using UnityEngine;

namespace LightSwitch.EditorTools
{
    /// <summary>
    /// Re-runs every diagnosis rule (R1 to R14) on the model without a scene: builds a situation, submits a claim, compares the rule id,
    /// the "counts as wrong" flag and the claim-form screen. Menu: Tools / Light Switch / Check Diagnosis Rules. Result goes to the Console.
    /// </summary>
    public static class RuleCheck
    {
        const string Mem = "grp_memory", Fre = "grp_freeze", Snd = "grp_sound", Wlk = "grp_walk";

        static CausalLabModel NewModel()
        {
            var kg = KnowledgeGraph.Load(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/kg.json"));
            var m = new CausalLabModel(kg);
            m.Restart(12345);
            return m;
        }

        static void T(CausalLabModel m, string g, LightMode light, bool tone, bool learned)
        {
            m.SetControlMouse(!learned); m.SetLight(light); m.SetTone(tone);
            if (g != null) m.Select(g);
            m.SetPrediction(true);
            m.Fire();
        }
        static void BlueL(CausalLabModel m, string g) => T(m, g, LightMode.Blue, false, true);
        static void BlueC(CausalLabModel m, string g) => T(m, g, LightMode.Blue, false, false);
        static void Base(CausalLabModel m) => T(m, null, LightMode.None, true, true);
        static void Amber(CausalLabModel m, string g) => T(m, g, LightMode.Amber, true, true);
        static void Pair(CausalLabModel m, string g) { BlueL(m, g); BlueC(m, g); }

        static int pass, fail;
        static StringBuilder log;

        static void Case(string name, string expectRule, int expectScreen, bool expectCountsWrong, System.Action<CausalLabModel> setup, string group, ClaimKind claim, bool control, RoleKind role)
        {
            var m = NewModel();
            setup(m);
            var d = m.SubmitClaim(new ClaimSubmission { group = group, claim = claim, controlNeeded = control, role = role });
            bool ok = d != null && d.ruleId == expectRule && d.countsAsWrong == expectCountsWrong && d.Screen == expectScreen;
            if (ok) pass++; else fail++;
            log.AppendLine($"{(ok ? "PASS" : "FAIL")}  {name}: expected {expectRule}/screen {expectScreen}/wrong={expectCountsWrong}, got " +
                           (d == null ? "null" : $"{d.ruleId}/screen {d.Screen}/wrong={d.countsAsWrong}"));
        }

        [MenuItem("Tools/Light Switch/Check Diagnosis Rules")]
        public static string Run()
        {
            pass = fail = 0; log = new StringBuilder();
            var NC = ClaimKind.Necessary; var SU = ClaimKind.Sufficient; var BO = ClaimKind.Both; var NE = ClaimKind.Neither; var CC = ClaimKind.CannotConclude;
            var RM = RoleKind.Memory; var RP = RoleKind.PassesOn; var RN = RoleKind.NotInvolved;

            Case("R1  no control run", "R1", 1, false, m => BlueL(m, Mem), Mem, BO, true, RM);
            Case("R1  nudge counts as wrong when no tests are left", "R1", 1, true, m => { for (int i = 0; i < 8; i++) BlueL(m, Mem); }, Mem, BO, true, RM);
            Case("R1b control not needed", "R1b", 2, true, m => Pair(m, Mem), Mem, BO, false, RM);
            Case("R2  necessity from activation", "R2", 1, false, m => Pair(m, Mem), Mem, NC, true, RM);
            Case("R2b no baseline", "R2b", 1, false, m => { Pair(m, Mem); m.EnterStageB(); Amber(m, Mem); }, Mem, NC, true, RM);
            Case("R3  sufficiency from silencing", "R3", 1, false, m => { BlueC(m, Mem); }, Mem, SU, true, RM);
            Case("R4  overgeneralise (relay)", "R4", 3, true, m => Pair(m, Fre), Fre, SU, true, RM);
            Case("R5  hearing vs remembering", "R5", 3, true, m => Pair(m, Snd), Snd, SU, true, RM);
            Case("R6  no evidence (walking)", "R6", 3, true, m => Pair(m, Wlk), Wlk, SU, true, RM);
            Case("R7  under-claim (sufficient only)", "R7", 1, true, m => { Pair(m, Mem); m.EnterStageB(); Base(m); Amber(m, Mem); }, Mem, SU, true, RM);
            Case("R7  under-claim (necessary only)", "R7", 1, true, m => { Pair(m, Mem); m.EnterStageB(); Base(m); Amber(m, Mem); }, Mem, NC, true, RM);
            Case("R8  gave up too early", "R8", 1, true, m => { Pair(m, Mem); m.EnterStageB(); Base(m); Amber(m, Mem); }, Mem, CC, true, RM);
            Case("R9  holding back is fine", "R9", 1, false, m => { }, Mem, CC, true, RM);
            Case("R10 fallback", "R10", 1, true, m => { Pair(m, Wlk); m.EnterStageB(); Base(m); Amber(m, Wlk); }, Wlk, BO, true, RN);
            Case("R11 incomplete (true so far)", "R11", 1, false, m => Pair(m, Mem), Mem, SU, true, RM);
            Case("R12 neither needs both", "R12", 1, false, m => Pair(m, Wlk), Wlk, NE, true, RN);
            Case("R13 not enough alone", "R13", 1, false, m => { Pair(m, Wlk); m.EnterStageB(); Base(m); Amber(m, Fre); }, Fre, NC, true, RP);
            Case("R14 role wrong (walking)", "R14", 3, true, m => { Pair(m, Wlk); m.EnterStageB(); Base(m); Amber(m, Wlk); }, Wlk, NE, true, RP);
            Case("R14 role wrong (memory)", "R14", 3, true, m => { Pair(m, Mem); m.EnterStageB(); Base(m); Amber(m, Mem); }, Mem, BO, true, RP);

            // the correct claims
            var mm = NewModel(); Pair(mm, Mem); mm.EnterStageB(); Base(mm); Amber(mm, Mem);
            var ok = mm.SubmitClaim(new ClaimSubmission { group = Mem, claim = BO, controlNeeded = true, role = RM });
            bool okPass = ok != null && ok.correct && ok.solvesLab && ok.ruleId == "OK";
            if (okPass) pass++; else fail++;
            log.AppendLine($"{(okPass ? "PASS" : "FAIL")}  OK  memory group, Both, control, holds the memory: solves the lab");

            // the four groups and their letters
            var m4 = NewModel();
            string letters = m4.Letter(Mem) + m4.Letter(Fre) + m4.Letter(Snd) + m4.Letter(Wlk);
            var seen = new System.Collections.Generic.HashSet<char>(letters.ToCharArray());
            bool lettersOk = letters.Length == 4 && seen.Count == 4 && letters.IndexOfAny(new[] { 'E', 'F', '?' }) < 0 && CausalLabModel.GroupIds.Length == 4;
            if (lettersOk) pass++; else fail++;
            log.AppendLine($"{(lettersOk ? "PASS" : "FAIL")}  4 groups, letters A-D once each (seed 12345 gives memory/freeze/sound/walk = {letters})");

            log.Insert(0, $"Diagnosis rules: {pass} pass, {fail} fail\n");
            string s = log.ToString();
            Debug.Log("[Light Switch] " + s);
            return s;
        }
    }
}
