using System.Collections.Generic;
using UnityEngine;

namespace LightSwitch
{
    public enum LabPhase { Testing, FinalDecision, Success, Failure }
    public enum LabStage { A, B }                       // A = sufficiency (blue + control mouse), B = necessity (tone + amber light)
    public enum LightMode { None, Blue, Amber }
    public enum ClaimKind { Sufficient, Necessary, Both, Neither, CannotConclude }
    public enum RoleKind { Memory, PassesOn, NotInvolved }

    /// <summary>What happened in one test. Edges are the ones the signal travelled along.</summary>
    public class TestResult
    {
        public string groupId;                 // the group the light was aimed at (null for a tone-only test)
        public LightMode light;
        public bool tone;
        public bool mouseLearnedFear;
        public int testNumber;                 // 0 for simulated (not counted) tests
        public bool? predictedFreeze;          // the learner's prediction before the test (null = none)
        public readonly List<string> litGroups = new List<string>();      // groups that fired (starting groups first)
        public readonly List<KgEdge> strongEdges = new List<KgEdge>();    // signal reaches the end
        public readonly List<KgEdge> weakEdges = new List<KgEdge>();      // signal fades before the end
        public readonly List<KgEdge> closedEdges = new List<KgEdge>();    // closed for this mouse: stops half way
        public readonly List<KgEdge> blockedEdges = new List<KgEdge>();   // reaches a group that the amber light keeps silent: stops there
        public readonly List<KgEdge> outputEdges = new List<KgEdge>();    // group -> behaviour (drawn to the monitor)
        public readonly List<string> behaviours = new List<string>();     // behaviour node ids
        public bool toneBlocked;               // the tone's own target group was silenced
        public bool Froze => behaviours.Contains("beh_freezing");
    }

    /// <summary>A snapshot of the experiment that the lab partner reads (never contains the hidden answer).</summary>
    public class ExperimentState
    {
        public CausalLabModel Model;
        public bool HasTest;
        public string LitGroupId, LitLabel;
        public LightMode Light;
        public bool Tone;
        public LabStage Stage;
        public bool MouseLearnedFear, Froze;
        public List<string> BehaviourIds = new List<string>();
        public bool ControlDoneForLit;
        public bool LastControlFroze;
        public int TestsUsed, TestsLeft, ControlRuns;
        public bool ShowControlHint;
        public LabPhase Phase;
        public TestResult Last;
    }

    /// <summary>What the learner submits at the end: a claim about one group, whether a control was needed, and the group's role.</summary>
    public class ClaimSubmission
    {
        public string group;
        public ClaimKind claim;
        public bool controlNeeded;
        public RoleKind role;
    }

    /// <summary>
    /// The rules of the Causal Lab. Everything the mouse does comes from walking kg.json, so the lab partner's
    /// explanations always match what the learner saw.
    ///   Stage A (sufficiency): blue light, learned mouse and control mouse.
    ///   Stage B (necessity, unlocked after a blue test and its control): adds the warning tone and the amber silencing light.
    ///   Budget: 8 tests. At the end the learner submits a claim (see ReasoningDiagnosis for the feedback).
    /// Tone rule: the tone drives the sound-sensing group. The edge marked recall:tone is strong only if the tone is on and the
    /// mouse learned fear. Amber rule: the lit group cannot fire, so a signal that reaches it stops there.
    /// </summary>
    public class CausalLabModel
    {
        public const int Budget = 8;
        public const int MaxWrongClaims = 3;
        public const int MaxClaims = 6;
        public const string MemoryGroup = "grp_memory";     // the group whose node has attrs.stores_fear_memory
        public const string ToneNode = "stim_tone";

        public static readonly string[] GroupIds = { "grp_sound", "grp_place", "grp_memory", "grp_freeze", "grp_reward", "grp_walk" };

        public readonly KnowledgeGraph Kg;
        public LabPhase Phase { get; private set; }
        public LabStage Stage { get; private set; }
        public int TestsUsed { get; private set; }
        public int ControlRuns { get; private set; }
        public int CorrectDecisions { get; private set; }
        public int IncorrectDecisions { get; private set; }
        public int WrongClaims { get; private set; }
        public int ClaimsMade { get; private set; }
        public int AiQuestions { get; set; }
        public string SelectedGroup { get; private set; }
        public bool ControlMouseSelected { get; private set; }
        public LightMode SelectedLight { get; private set; }
        public bool ToneOn { get; private set; }
        public bool? Prediction { get; private set; }
        public TestResult Last { get; private set; }
        public string FinalMessage { get; private set; }
        public int Seed { get; private set; }
        public readonly List<TestResult> History = new List<TestResult>();
        public readonly ReasoningLog Log = new ReasoningLog();

        readonly Dictionary<string, string> letters = new Dictionary<string, string>();
        readonly Dictionary<string, bool> controlFroze = new Dictionary<string, bool>();   // group id -> did the control mouse freeze (blue light)
        readonly HashSet<string> observedEdges = new HashSet<string>();

        public CausalLabModel(KnowledgeGraph kg)
        {
            Kg = kg;
            Restart(System.Environment.TickCount);
        }

        public int TestsLeft => Budget - TestsUsed;
        public bool Finished => Phase == LabPhase.Success || Phase == LabPhase.Failure;
        public bool ShowControlHint => ControlRuns == 0 && TestsUsed >= 3;
        public bool StageAComplete => HasBlueControlPair();
        public bool InStageB => Stage == LabStage.B;

        /// <summary>A test can be fired when a prediction was made and the selection is complete for the chosen light.</summary>
        public bool CanFire =>
            Phase == LabPhase.Testing && TestsLeft > 0 && Prediction.HasValue &&
            (SelectedLight == LightMode.None ? ToneOn : SelectedGroup != null);

        public string CannotFireReason
        {
            get
            {
                if (Finished) return "The lab is finished.";
                if (TestsLeft == 0) return "No tests left. Make your claim.";
                if (SelectedLight != LightMode.None && SelectedGroup == null) return "Choose a group first: point at it and press select.";
                if (SelectedLight == LightMode.None && !ToneOn) return "Switch the tone on, or choose a light.";
                if (!Prediction.HasValue) return "Predict first: will the mouse freeze?";
                return null;
            }
        }

        /// <summary>New game: counters to zero and the letters A to F shuffled over the six groups.</summary>
        public void Restart(int seed)
        {
            Seed = seed;
            var rng = new System.Random(seed);
            var pool = new List<string> { "A", "B", "C", "D", "E", "F" };
            letters.Clear();
            foreach (var id in GroupIds)
            {
                int i = rng.Next(pool.Count);
                letters[id] = pool[i]; pool.RemoveAt(i);
            }
            Phase = LabPhase.Testing; Stage = LabStage.A;
            TestsUsed = ControlRuns = CorrectDecisions = IncorrectDecisions = WrongClaims = ClaimsMade = AiQuestions = 0;
            SelectedGroup = null; ControlMouseSelected = false; SelectedLight = LightMode.Blue; ToneOn = false; Prediction = null;
            Last = null; FinalMessage = "";
            History.Clear(); controlFroze.Clear(); observedEdges.Clear();
            Log.Start(seed);
        }

        public string Letter(string groupId) => letters.TryGetValue(groupId, out var l) ? l : "?";
        public string LabelOf(string nodeId) => nodeId != null && letters.ContainsKey(nodeId) ? "Group " + letters[nodeId] : Kg.Label(nodeId);
        public string IdOfLetter(string letter)
        {
            foreach (var kv in letters) if (kv.Value == letter) return kv.Key;
            return null;
        }

        // ------------------------------------------------------------------ choices
        public void Select(string groupId) { if (!Finished) SelectedGroup = groupId; }
        public void SetControlMouse(bool control) { if (!Finished) ControlMouseSelected = control; }
        public void SetPrediction(bool freeze) { if (!Finished) Prediction = freeze; }

        public void SetLight(LightMode mode)
        {
            if (Finished) return;
            if (Stage == LabStage.A && mode != LightMode.Blue) return;      // Stage A: blue only
            SelectedLight = mode;
        }

        public void SetTone(bool on)
        {
            if (Finished) return;
            if (Stage == LabStage.A && on) return;                           // Stage A: no tone
            ToneOn = on;
        }

        /// <summary>Unlock Stage B (needs one blue test and its control). Returns false if Stage A is not complete yet.</summary>
        public bool EnterStageB()
        {
            if (Finished || Stage == LabStage.B || !StageAComplete) return false;
            Stage = LabStage.B;
            Log.Add("stage_b");
            return true;
        }

        public bool ControlDoneFor(string groupId) => controlFroze.ContainsKey(groupId);
        public bool WasObserved(KgEdge e) => observedEdges.Contains(e.from + ">" + e.to);

        bool HasBlueControlPair()
        {
            foreach (var a in History)
            {
                if (a.light != LightMode.Blue || a.tone || !a.mouseLearnedFear) continue;
                foreach (var b in History)
                    if (b.light == LightMode.Blue && !b.tone && !b.mouseLearnedFear && b.groupId == a.groupId) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ the rules
        /// <summary>Work out what a test would show. Pure: changes nothing (also used for ground truth and the walkthrough).</summary>
        public TestResult Simulate(string group, LightMode light, bool tone, bool learned)
        {
            var r = new TestResult { groupId = light == LightMode.None ? null : group, light = light, tone = tone, mouseLearnedFear = learned };
            string silenced = light == LightMode.Amber ? group : null;
            var queue = new Queue<string>();
            var seen = new HashSet<string>();
            void Start(string g)
            {
                if (g == silenced) return;                                   // silenced cells cannot fire
                if (seen.Add(g)) { r.litGroups.Add(g); queue.Enqueue(g); }
            }
            if (light == LightMode.Blue && group != null) Start(group);
            if (tone)
                foreach (var e in Kg.Out(ToneNode, "drives"))
                {
                    if (e.to == silenced) r.toneBlocked = true;
                    Start(e.to);
                }

            while (queue.Count > 0)
            {
                string cur = queue.Dequeue();
                foreach (var e in Kg.Out(cur))
                {
                    if (e.type == "projects_to")
                    {
                        bool recall = e.recall == "tone" && tone && learned;
                        if (!KnowledgeGraph.Passes(e, learned)) { r.closedEdges.Add(e); continue; }
                        if (e.weak && !recall) { r.weakEdges.Add(e); continue; }
                        if (e.to == silenced) { r.blockedEdges.Add(e); continue; }
                        r.strongEdges.Add(e);
                        if (seen.Add(e.to)) { r.litGroups.Add(e.to); queue.Enqueue(e.to); }
                    }
                    else if (e.type == "causes" && Kg.Node(e.to)?.type == "behaviour" && KnowledgeGraph.Passes(e, learned))
                    {
                        r.outputEdges.Add(e);
                        if (!r.behaviours.Contains(e.to)) r.behaviours.Add(e.to);
                    }
                }
            }
            return r;
        }

        /// <summary>Run the selected test in the selected mouse. Costs one test. Needs a prediction first.</summary>
        public TestResult Fire()
        {
            if (!CanFire) return null;
            bool learned = !ControlMouseSelected;
            var r = Simulate(SelectedGroup, SelectedLight, ToneOn, learned);
            r.testNumber = ++TestsUsed;
            r.predictedFreeze = Prediction;
            foreach (var e in r.strongEdges) observedEdges.Add(e.from + ">" + e.to);
            foreach (var e in r.weakEdges) observedEdges.Add(e.from + ">" + e.to);
            foreach (var e in r.closedEdges) observedEdges.Add(e.from + ">" + e.to);
            foreach (var e in r.blockedEdges) observedEdges.Add(e.from + ">" + e.to);

            if (!learned)
            {
                ControlRuns++;
                if (r.light == LightMode.Blue && !r.tone) controlFroze[r.groupId] = r.Froze;
            }
            History.Add(r);
            Last = r;
            Log.AddTest(this, r);
            Prediction = null;                                                // a new prediction for the next test
            if (TestsLeft == 0) Phase = LabPhase.FinalDecision;
            return r;
        }

        // ------------------------------------------------------------------ evidence and the claim
        /// <summary>The first test in the history that matches, or null.</summary>
        public TestResult Find(string group, LightMode light, bool tone, bool learned)
        {
            foreach (var t in History)
                if (t.light == light && t.tone == tone && t.mouseLearnedFear == learned && (light == LightMode.None || t.groupId == group)) return t;
            return null;
        }

        /// <summary>Ground truth for one group, from the rules (not from a table): is it sufficient, and necessary for freezing to the tone?</summary>
        public void Truth(string group, out bool sufficient, out bool necessary)
        {
            sufficient = Simulate(group, LightMode.Blue, false, true).Froze;
            bool baseline = Simulate(null, LightMode.None, true, true).Froze;
            necessary = baseline && !Simulate(group, LightMode.Amber, true, true).Froze;
        }

        public ClaimKind TruthClaim(string group)
        {
            Truth(group, out bool s, out bool n);
            return s && n ? ClaimKind.Both : s ? ClaimKind.Sufficient : n ? ClaimKind.Necessary : ClaimKind.Neither;
        }

        public RoleKind TruthRole(string group)
        {
            if (Kg.Node(group)?.attrs != null && Kg.Node(group).attrs.stores_fear_memory) return RoleKind.Memory;
            Truth(group, out bool s, out bool n);
            return s || n ? RoleKind.PassesOn : RoleKind.NotInvolved;
        }

        /// <summary>Submit a claim. Returns the diagnosis (feedback). Updates counters and the phase.</summary>
        public Diagnosis SubmitClaim(ClaimSubmission sub)
        {
            if (Finished || sub == null || sub.group == null) return null;
            ClaimsMade++;
            var d = ReasoningDiagnosis.Diagnose(this, sub);
            if (d.correct)
            {
                CorrectDecisions++;
                if (d.solvesLab) { Phase = LabPhase.Success; FinalMessage = d.text; }
            }
            else if (d.countsAsWrong)
            {
                IncorrectDecisions++; WrongClaims++;
                if (WrongClaims >= MaxWrongClaims)
                {
                    Phase = LabPhase.Failure;
                    FinalMessage = ReasoningDiagnosis.Walkthrough(this, sub.group);
                    d.walkthrough = FinalMessage;
                }
            }
            if (!Finished && ClaimsMade >= MaxClaims)
            {
                Phase = LabPhase.Failure;
                FinalMessage = ReasoningDiagnosis.Walkthrough(this, sub.group);
                d.walkthrough = FinalMessage;
            }
            Log.AddClaim(this, sub, d);
            Log.Finish(this);
            return d;
        }

        public ExperimentState Snapshot()
        {
            var s = new ExperimentState
            {
                Model = this, HasTest = Last != null, TestsUsed = TestsUsed, TestsLeft = TestsLeft, Stage = Stage,
                ControlRuns = ControlRuns, ShowControlHint = ShowControlHint, Phase = Phase, Last = Last
            };
            if (Last != null)
            {
                s.LitGroupId = Last.groupId; s.LitLabel = Last.groupId != null ? LabelOf(Last.groupId) : "the tone";
                s.Light = Last.light; s.Tone = Last.tone;
                s.MouseLearnedFear = Last.mouseLearnedFear; s.Froze = Last.Froze;
                s.BehaviourIds.AddRange(Last.behaviours);
                s.ControlDoneForLit = Last.groupId != null && ControlDoneFor(Last.groupId);
                s.LastControlFroze = Last.groupId != null && controlFroze.TryGetValue(Last.groupId, out var f) && f;
            }
            return s;
        }
    }
}
