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
