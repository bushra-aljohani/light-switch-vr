using System.Collections.Generic;

namespace LightSwitch
{
    /// <summary>
    /// The only facts a partner may use: what the player may know, written as short sentences.
    /// Built from kg.json and the current experiment state. Never includes the hidden roles of the cell groups
    /// or which group stores the memory. An LLM backend gets exactly this list as its grounding.
    /// </summary>
    public static class GroundingFacts
    {
        public static List<string> Build(CausalLabModel m, ExperimentState s)
        {
            var kg = m.Kg;
            var facts = new List<string>();
            facts.Add("Glossary - control: the mouse that never learned fear; use the same light test in both mice to check whether learning matters.");
            facts.Add("Glossary - sufficient: turning a group ON is enough to produce an outcome in the tested conditions.");
            facts.Add("Glossary - necessary: the outcome needs that group in the tested conditions; turning it OFF stops the outcome.");
            facts.Add("Glossary - blue light / ChR2: blue opens ChR2, a tiny gate in nerve cells; positive ions (tiny charged particles) enter and start a nerve signal.");
            facts.Add("Glossary - amber silencing: amber keeps the targeted cells quiet in this simplified model; compare tone alone with tone plus amber.");
            facts.Add("Glossary - freezing: the mouse keeps its body still; this is the behavior measured by this experiment.");
            facts.Add("Glossary - fear memory: a learned link between the tone and danger that can be recalled later.");
            facts.Add("Teaching guidance: explain concepts freely in simple words, suggest an experiment or comparison, but never identify the answer group or claim the learner has evidence they did not collect.");
            facts.Add("Bench controls: after placing a prediction card, point the right controller's normal UI ray at a group and press the trigger to select it and run the test. The wand only shows the test's light beam.");
            facts.Add("Current progress: " + (m.InStageB?"Stage B is open.":m.StageAComplete?"Blue/control comparison done; Stage B is available.":"Stage A: compare a blue-light test with its control."));
            facts.Add("Current method suggestion: " + PlainPartnerText.NextStep(m,0));

            foreach (var n in kg.Nodes)
            {
                if (n.type == "cell_group") { facts.Add($"{m.LabelOf(n.id)} is a group of nerve cells that carry ChR2."); continue; }
                string src = string.IsNullOrEmpty(n.source) ? "" : $" (source: {n.source})";
                facts.Add($"{n.label}: {n.summary}{src}");
            }

            foreach (var e in kg.Edges)
            {
                string a = m.LabelOf(e.from), b = m.LabelOf(e.to);
                bool groupLink = kg.Node(e.from)?.type == "cell_group" || kg.Node(e.to)?.type == "cell_group";
                if (e.type == "sufficient_for" || e.type == "necessary_for") continue;      // ground truth for the diagnosis only: would give the answer away
                if (e.type == "expressed_in" && kg.Node(e.to)?.type == "cell_group") continue;   // "all groups carry ChR2" already said
                if (!groupLink) { facts.Add($"{a} {e.type.Replace('_', ' ')} {b}."); continue; }

                // a group's effect on a behaviour: only for groups the player has already lit (otherwise it would name the roles)
                if (e.type == "causes" && kg.Node(e.from)?.type == "cell_group" && !m.History.Exists(t => t.groupId == e.from)) continue;
                // links between groups: only the ones the player has seen in a test
                if (!m.WasObserved(e) && e.type == "projects_to") continue;
                string flag = e.weak ? " (the signal was too weak to make the next group fire)" :
                              e.when == KnowledgeGraph.LearnedFear ? " (it only passes the signal in a mouse that learned fear)" : "";
                facts.Add($"{a} {e.type.Replace('_', ' ')} {b}{flag}.");
            }

            facts.Add($"Light tests used: {s.TestsUsed} of {CausalLabModel.Budget}. Control runs: {s.ControlRuns}.");
            if (s.HasTest)
            {
                var names = new List<string>();
                foreach (var b in s.BehaviourIds) names.Add(kg.Label(b));
                facts.Add($"Latest test: {s.LitLabel} in the {(s.MouseLearnedFear ? "mouse that learned fear" : "control mouse")}; the mouse " +
                          (s.Froze ? "froze" : "did not freeze") + (names.Count > 0 ? "; behaviour seen: " + string.Join(", ", names) : "; no behaviour seen") + ".");
            }
            facts.Add(kg.Data.teaching_model_note);
            return facts;
        }

        /// <summary>Phrases an answer must never contain (they would give the solution away).</summary>
        public static List<string> ForbiddenPhrases(CausalLabModel m)
        {
            var list = new List<string>();
            foreach (var n in m.Kg.Nodes)
                if (n.type == "cell_group" && !string.IsNullOrEmpty(n.hidden_role)) list.Add(n.hidden_role);
            list.Add("stores the fear memory");
            list.Add("holds the fear memory");
            list.Add("is the fear-memory group");
            list.Add("is the answer");
            return list;
        }
    }
}
