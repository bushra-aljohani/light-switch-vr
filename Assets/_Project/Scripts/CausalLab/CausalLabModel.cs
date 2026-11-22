using System.Collections.Generic;
using UnityEngine;

namespace LightSwitch
{
    public enum LabPhase { Testing, FinalDecision, Success, Failure }
    public enum SubmitOutcome { NotAllowed, NeedControl, Correct, Wrong }

    /// <summary>What happened in one light test. Edges are the ones the signal travelled along.</summary>
    public class TestResult
    {
        public string groupId;
        public bool mouseLearnedFear;
        public int testNumber;
        public readonly List<string> litGroups = new List<string>();      // groups that fired (the start group first)
        public readonly List<KgEdge> strongEdges = new List<KgEdge>();    // signal reaches the end
        public readonly List<KgEdge> weakEdges = new List<KgEdge>();      // signal fades before the end
        public readonly List<KgEdge> closedEdges = new List<KgEdge>();    // closed for this mouse: stops half way
        public readonly List<KgEdge> outputEdges = new List<KgEdge>();    // group -> behaviour (drawn to the monitor)
        public readonly List<string> behaviours = new List<string>();     // behaviour node ids
        public bool Froze => behaviours.Contains("beh_freezing");
    }

    /// <summary>A snapshot of the experiment that the lab partner reads (never contains the hidden answer).</summary>
    public class ExperimentState
    {
        public CausalLabModel Model;
        public bool HasTest;
        public string LitGroupId, LitLabel;
        public bool MouseLearnedFear, Froze;
        public List<string> BehaviourIds = new List<string>();
        public bool ControlDoneForLit;
        public bool LastControlFroze;
        public int TestsUsed, TestsLeft, ControlRuns;
        public bool ShowControlHint;
        public LabPhase Phase;
        public TestResult Last;
    }

    /// <summary>
    /// The rules of the Causal Lab. Everything the mouse does comes from walking kg.json,
    /// so the lab partner's explanations always match what the player saw.
    /// Budget: 5 light tests. The answer needs a control run on the chosen group.
    /// </summary>
    public class CausalLabModel
    {
        public const int Budget = 5;
        public const string AnswerFlagGroup = "grp_memory";   // the group whose node has attrs.stores_fear_memory

        public static readonly string[] GroupIds = { "grp_sound", "grp_place", "grp_memory", "grp_freeze", "grp_reward", "grp_walk" };

        public readonly KnowledgeGraph Kg;
        public LabPhase Phase { get; private set; }
        public int TestsUsed { get; private set; }
        public int ControlRuns { get; private set; }
        public int CorrectDecisions { get; private set; }
        public int IncorrectDecisions { get; private set; }
        public int AiQuestions { get; set; }
        public string SelectedGroup { get; private set; }
        public bool ControlMouseSelected { get; private set; }
        public TestResult Last { get; private set; }
        public string FinalMessage { get; private set; }

        readonly Dictionary<string, string> letters = new Dictionary<string, string>();
        readonly Dictionary<string, bool> controlFroze = new Dictionary<string, bool>();   // group id -> did the control mouse freeze
        readonly HashSet<string> observedEdges = new HashSet<string>();

        public CausalLabModel(KnowledgeGraph kg)
        {
            Kg = kg;
            Restart(System.Environment.TickCount);
        }

        public int TestsLeft => Budget - TestsUsed;
        public bool Finished => Phase == LabPhase.Success || Phase == LabPhase.Failure;
        public bool ShowControlHint => ControlRuns == 0 && TestsUsed >= 3;
        public bool CanFire => Phase == LabPhase.Testing && TestsLeft > 0 && SelectedGroup != null;

        /// <summary>New game: counters to zero and the letters A to F shuffled over the six groups.</summary>
        public void Restart(int seed)
        {
            var rng = new System.Random(seed);
            var pool = new List<string> { "A", "B", "C", "D", "E", "F" };
            letters.Clear();
            foreach (var id in GroupIds)
            {
                int i = rng.Next(pool.Count);
                letters[id] = pool[i]; pool.RemoveAt(i);
            }
            Phase = LabPhase.Testing;
            TestsUsed = ControlRuns = CorrectDecisions = IncorrectDecisions = AiQuestions = 0;
            SelectedGroup = null; ControlMouseSelected = false; Last = null; FinalMessage = "";
            controlFroze.Clear(); observedEdges.Clear();
        }

        public string Letter(string groupId) => letters.TryGetValue(groupId, out var l) ? l : "?";
        public string LabelOf(string nodeId) => letters.ContainsKey(nodeId) ? "Group " + letters[nodeId] : Kg.Label(nodeId);
        public string IdOfLetter(string letter)
        {
            foreach (var kv in letters) if (kv.Value == letter) return kv.Key;
            return null;
        }

        public void Select(string groupId) { if (!Finished) SelectedGroup = groupId; }
        public void SetControlMouse(bool control) { if (!Finished) ControlMouseSelected = control; }
        public bool ControlDoneFor(string groupId) => controlFroze.ContainsKey(groupId);
        public bool WasObserved(KgEdge e) => observedEdges.Contains(e.from + ">" + e.to);

        /// <summary>Fire blue light on the selected group, in the selected mouse. Costs one test.</summary>
        public TestResult Fire()
        {
            if (!CanFire) return null;
            bool learned = !ControlMouseSelected;
            var r = new TestResult { groupId = SelectedGroup, mouseLearnedFear = learned, testNumber = ++TestsUsed };
            r.litGroups.Add(SelectedGroup);

            // spread the signal group to group (breadth first), following the graph
            var queue = new Queue<string>(); queue.Enqueue(SelectedGroup);
            var seen = new HashSet<string> { SelectedGroup };
            while (queue.Count > 0)
            {
                string cur = queue.Dequeue();
                foreach (var e in Kg.Out(cur))
                {
                    if (e.type == "projects_to")
                    {
                        if (!KnowledgeGraph.Passes(e, learned)) { r.closedEdges.Add(e); continue; }
                        if (e.weak) { r.weakEdges.Add(e); continue; }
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
            foreach (var e in r.strongEdges) observedEdges.Add(e.from + ">" + e.to);
            foreach (var e in r.weakEdges) observedEdges.Add(e.from + ">" + e.to);
            foreach (var e in r.closedEdges) observedEdges.Add(e.from + ">" + e.to);

            if (!learned) { ControlRuns++; controlFroze[SelectedGroup] = r.Froze; }
            Last = r;
            if (TestsLeft == 0) Phase = LabPhase.FinalDecision;
            return r;
        }

        /// <summary>The player says "this is the fear-memory group".</summary>
        public SubmitOutcome Submit(string groupId)
        {
            if (Finished || groupId == null) return SubmitOutcome.NotAllowed;
            bool correct = Kg.Node(groupId)?.attrs != null && Kg.Node(groupId).attrs.stores_fear_memory;
            bool control = ControlDoneFor(groupId);

            if (Phase == LabPhase.Testing)
            {
                if (!control) return SubmitOutcome.NeedControl;           // no penalty: run the control first
                if (correct) { CorrectDecisions++; Phase = LabPhase.Success; FinalMessage = "Correct, and you ran the control."; return SubmitOutcome.Correct; }
                IncorrectDecisions++;
                if (TestsLeft == 0) { Phase = LabPhase.Failure; FinalMessage = "Not that group, and the light tests are used up."; }
                return SubmitOutcome.Wrong;
            }

            // final decision after the last test
            if (correct && control) { CorrectDecisions++; Phase = LabPhase.Success; FinalMessage = "Correct, and you ran the control."; return SubmitOutcome.Correct; }
            IncorrectDecisions++;
            Phase = LabPhase.Failure;
            FinalMessage = correct ? "Right group, but you never ran the control on it." : "Not the group that holds the fear memory.";
            return correct ? SubmitOutcome.NeedControl : SubmitOutcome.Wrong;
        }

        public ExperimentState Snapshot()
        {
            var s = new ExperimentState
            {
                Model = this, HasTest = Last != null, TestsUsed = TestsUsed, TestsLeft = TestsLeft,
                ControlRuns = ControlRuns, ShowControlHint = ShowControlHint, Phase = Phase, Last = Last
            };
            if (Last != null)
            {
                s.LitGroupId = Last.groupId; s.LitLabel = LabelOf(Last.groupId);
                s.MouseLearnedFear = Last.mouseLearnedFear; s.Froze = Last.Froze;
                s.BehaviourIds.AddRange(Last.behaviours);
                s.ControlDoneForLit = ControlDoneFor(Last.groupId);
                s.LastControlFroze = controlFroze.TryGetValue(Last.groupId, out var f) && f;
            }
            return s;
        }
    }
}
