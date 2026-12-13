using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace LightSwitch
{
    [Serializable] public class PresetAnswerData { public string key, text; }
    [Serializable] public class PresetTailData { public string done, not_done; }
    [Serializable] public class PresetQuestionData { public string id, text; public PresetAnswerData[] answers; public PresetTailData control_tail; }
    [Serializable] public class PresetsData { public string method_hint, teaching_model_note; public PresetQuestionData[] questions; }

    /// <summary>
    /// Offline lab partner (deterministic): every answer comes from walking kg.json (BFS) and filling the sentence
    /// templates in qa_presets.json. Never names the answer. After 3 tests without a control run it adds the method hint only.
    /// </summary>
    public class OfflineLabPartner : ILabPartner
    {
        readonly CausalLabModel model;
        readonly KnowledgeGraph kg;
        readonly PresetsData presets;
        readonly List<PresetQuestion> questions = new List<PresetQuestion>();
        readonly Dictionary<string,int> hintLevels=new Dictionary<string,int>();

        public OfflineLabPartner(CausalLabModel model, TextAsset presetsJson)
        {
            this.model = model;
            kg = model.Kg;
            presets = JsonUtility.FromJson<PresetsData>(presetsJson.text);
            foreach (var q in presets.questions) questions.Add(new PresetQuestion { id = q.id, text = q.text });
            questions.Add(new PresetQuestion{id="q_next",text="What should I do next?"});
        }

        public string Name => "Lab partner (offline)";
        public bool SupportsFreeText => false;
        public IReadOnlyList<PresetQuestion> PresetQuestions => questions;

        public Task<PartnerAnswer> AskAsync(PartnerQuery query, ExperimentState state, CancellationToken ct)
        {
            string id = query.presetId;
            string words=(query.freeText??"").ToLowerInvariant();
            if(id==null && (words.Contains("next") || words.Contains("hint")))id="q_next";
            if(id==null && words.Contains("sufficient"))id="q_sufficient";
            if(id==null && words.Contains("necessary"))id="q_necessary";
            if (id == null && !string.IsNullOrWhiteSpace(query.freeText)) id = MatchPreset(query.freeText);
            PartnerAnswer a;
            if (id == null)
            {
                a = new PartnerAnswer { text = "Offline, I can answer the questions on the panel. Please choose one of them.", grounded = true };
            }
            else a = Answer(id, state);
            a.note = presets.teaching_model_note;
            if (state.ShowControlHint)
            {
                a.hint = presets.method_hint;
                a.text = System.Text.RegularExpressions.Regex.Split(a.text,@"(?<=[.!?])\s+")[0]+" "+presets.method_hint;
            }
            a.text=OpenRouterLabPartner.Clean(a.text);
            return Task.FromResult(a);
        }

        // ------------------------------------------------------------------ answers
        PartnerAnswer Answer(string id, ExperimentState s)
        {
            switch (id)
            {
                case "q_next":
                    string progress=model.TestsUsed+"|"+model.InStageB+"|"+model.ControlDoneFor(model.SelectedGroup??"");
                    hintLevels.TryGetValue(progress,out int level);hintLevels[progress]=level+1;
                    return new PartnerAnswer{text=PlainPartnerText.NextStep(model,level),grounded=true};
                case "q_sufficient":return new PartnerAnswer{text="Sufficient means that turning the group ON is enough to make the mouse freeze. Can you compare the same blue test in both mice?",grounded=true};
                case "q_necessary":return new PartnerAnswer{text="Necessary means the mouse needs that group to freeze to the tone. Does turning the group OFF stop freezing compared with the tone alone?",grounded=true};
                case "q_freeze": return Freeze(s);
                case "q_control": return Control(s);
                case "q_light": return Light();
                case "q_chr2": return Chr2();
                case "q_where": return Where(s);
                case "q_2005": return Experiment2005();
                case "q_amber": return StageBHelp(s, "q_amber");
                case "q_tone": return StageBHelp(s, "q_tone");
                default: return new PartnerAnswer { text = "I do not know that question.", grounded = false };
            }
        }

        string T(string qid, string key)
        {
            string plain=PlainPartnerText.Template(qid,key);
            if(plain!=null)return plain;
            foreach (var q in presets.questions)
                if (q.id == qid) foreach (var a in q.answers) if (a.key == key) return a.text;
            return "";
        }

        string PathText(List<string> path)
        {
            var parts = new List<string>();
            foreach (var n in path) parts.Add(model.LabelOf(n));
            return string.Join(" -> ", parts);
        }

        void FillHighlight(PartnerAnswer a, List<string> path)
        {
            if (path == null) return;
            a.pathText = PathText(path);
            for (int i = 0; i < path.Count; i++)
            {
                if (kg.Node(path[i])?.type == "cell_group") a.nodeIds.Add(path[i]);
                if (i + 1 < path.Count) { var e = kg.EdgeBetween(path[i], path[i + 1]); if (e != null) a.edges.Add(e); }
            }
            a.usedFacts.Add("path: " + a.pathText);
        }

        PartnerAnswer Freeze(ExperimentState s)
        {
            var a = new PartnerAnswer();
            if (!s.HasTest) { a.text = T("q_freeze", "no_test"); return a; }
            if (s.Light != LightMode.Blue || s.Tone) return FreezeStageB(s);
            var path = kg.ShortestPath(s.LitGroupId, "beh_freezing", s.MouseLearnedFear, false, "projects_to", "causes");
            string text;
            if (s.Froze && path != null)
            {
                string tail = path.Count == 2
                    ? (s.ControlDoneForLit ? Tail("done") : Tail("not_done"))
                    : "";
                text = T("q_freeze", path.Count == 2 ? "froze_direct" : "froze_chain");
                text = text.Replace("{control_tail}", tail);
                FillHighlight(a, path);
            }
            else
            {
                var pathLearned = kg.ShortestPath(s.LitGroupId, "beh_freezing", true, false, "projects_to", "causes");
                if (!s.MouseLearnedFear && pathLearned != null)
                {
                    text = T("q_freeze", "blocked_control").Replace("{path_if_learned}", PathText(pathLearned));
                    FillHighlight(a, pathLearned);
                }
                else text = T("q_freeze", "no_route");
            }
            a.text = text.Replace("{lit}", s.LitLabel).Replace("{path}", a.pathText ?? "").Replace("{behaviour}", BehaviourText(s)).Trim();
            return a;
        }

        PartnerAnswer StageBHelp(ExperimentState s, string qid)
        {
            var a = new PartnerAnswer { text = s.Stage == LabStage.A ? T(qid, "locked") : T(qid, "base") };
            a.usedFacts.Add(kg.Node(qid == "q_amber" ? "amber_light" : "stim_tone").summary);
            return a;
        }

        // tests that use the tone or the amber light: explain from what the test showed (the edges that were travelled)
        PartnerAnswer FreezeStageB(ExperimentState s)
        {
            var a = new PartnerAnswer();
            var r = s.Last;
            string key;
            if (r.light == LightMode.Amber) key = (r.blockedEdges.Count > 0 || r.toneBlocked) ? "amber_blocked" : "amber_nothing";
            else if (r.light == LightMode.Blue) key = "mixed";
            else key = r.Froze ? "tone_froze" : "tone_control";
            a.nodeIds.AddRange(r.litGroups);
            a.edges.AddRange(r.strongEdges); a.edges.AddRange(r.blockedEdges); a.edges.AddRange(r.outputEdges);
            var names = new List<string>();
            foreach (var g in r.litGroups) names.Add(model.LabelOf(g));
            foreach (var b in r.behaviours) names.Add(kg.Label(b));
            a.pathText = (r.groupId != null ? s.LitLabel + " -> " : "Tone -> ") + string.Join(" -> ", names);
            a.usedFacts.Add("signal spread in the latest test");
            a.text = T("q_freeze", key).Replace("{lit}", s.LitLabel).Replace("{path}", a.pathText).Replace("{behaviour}", BehaviourText(s)).Trim();
            return a;
        }

        string Tail(string which)
        {
            foreach (var q in presets.questions)
                if (q.id == "q_freeze" && q.control_tail != null) return which == "done" ? q.control_tail.done : q.control_tail.not_done;
            return "";
        }

        string BehaviourText(ExperimentState s)
        {
            if (s.BehaviourIds.Count == 0) return "nothing";
            var names = new List<string>();
            foreach (var b in s.BehaviourIds) names.Add(kg.Label(b).ToLower());
            return string.Join(" and ", names);
        }

        PartnerAnswer Control(ExperimentState s)
        {
            var a = new PartnerAnswer { text = T("q_control", "base") };
            a.usedFacts.Add(kg.Node("control_condition").summary);
            if (s.HasTest)
            {
                string extra = s.ControlDoneForLit
                    ? T("q_control", "control_done").Replace("{control_result}", s.LastControlFroze ? "froze" : "did not freeze")
                    : T("q_control", "control_missing");
                a.text += " " + extra.Replace("{lit}", s.LitLabel);
            }
            return a;
        }

        PartnerAnswer Light()
        {
            var a = new PartnerAnswer();
            var path = kg.ShortestPath("blue_light", "spike", true, true, "activates", "causes");
            a.text = T("q_light", "base").Replace("{path}", path != null ? PathText(path) : "Blue light -> ChR2 -> spike");
            a.pathText = path != null ? PathText(path) : null;
            a.usedFacts.Add("blue light activates ChR2; ChR2 causes a spike");
            return a;
        }

        PartnerAnswer Chr2()
        {
            var a = new PartnerAnswer();
            string organism = "a green alga", discoverers = "Georg Nagel and Peter Hegemann";
            foreach (var e in kg.Out("chr2", "expressed_in"))
                if (kg.Node(e.to)?.type == "organism") { organism = kg.Label(e.to); break; }
            var names = new List<string>();
            foreach (var e in kg.In("chr2", "discovered")) names.Add(kg.Label(e.from));
            if (names.Count > 0) discoverers = string.Join(" and ", names);
            a.text = T("q_chr2", "base").Replace("{organism}", organism).Replace("{discoverers}", discoverers);
            a.pathText = organism + " -> ChR2 <- " + discoverers;
            a.usedFacts.Add("ChR2 expressed in " + organism + "; discovered by " + discoverers);
            return a;
        }

        PartnerAnswer Where(ExperimentState s)
        {
            var a = new PartnerAnswer();
            if (!s.HasTest) { a.text = T("q_where", "no_test"); return a; }
            var r = s.Last;
            var reach = new List<string>();
            for (int i = 1; i < r.litGroups.Count; i++) reach.Add(model.LabelOf(r.litGroups[i]));
            foreach (var b in r.behaviours) reach.Add(kg.Label(b));
            var sb = new System.Text.StringBuilder();
            sb.Append(reach.Count > 0 ? T("q_where", "reach").Replace("{reach}", string.Join(", ", reach)) : T("q_where", "reach_none"));
            if (!s.MouseLearnedFear && r.closedEdges.Count > 0) sb.Append(' ').Append(T("q_where", "closed_route"));
            if (r.weakEdges.Count > 0)
            {
                var weak = new List<string>();
                foreach (var e in r.weakEdges) weak.Add(model.LabelOf(e.to));
                sb.Append(' ').Append(T("q_where", "weak_route").Replace("{weak_reach}", string.Join(", ", weak)));
            }
            a.text = sb.ToString().Replace("{lit}", s.LitLabel);
            a.nodeIds.AddRange(r.litGroups);
            a.edges.AddRange(r.strongEdges); a.edges.AddRange(r.outputEdges);
            a.pathText = s.LitLabel + (reach.Count > 0 ? " -> " + string.Join(", ", reach) : "");
            a.usedFacts.Add("signal spread from " + s.LitLabel);
            return a;
        }

        PartnerAnswer Experiment2005()
        {
            var a = new PartnerAnswer();
            string name = kg.Label("karl_deisseroth");
            a.text = T("q_2005", "base").Replace("{scientist}", name);
            a.pathText = name + " -> " + kg.Label("exp_deisseroth_2005");
            a.usedFacts.Add(kg.Node("exp_deisseroth_2005").summary);
            return a;
        }

        // ------------------------------------------------------------------ free text (offline: simple keyword match only)
        string MatchPreset(string text)
        {
            var words = new HashSet<string>(text.ToLowerInvariant().Split(new[] { ' ', '?', '.', ',', '!', '\'' }, StringSplitOptions.RemoveEmptyEntries));
            string best = null; int bestScore = 1;                 // need at least 2 shared words
            foreach (var q in questions)
            {
                int score = 0;
                foreach (var w in q.text.ToLowerInvariant().Split(new[] { ' ', '?', '.', ',', '\'' }, StringSplitOptions.RemoveEmptyEntries))
                    if (w.Length > 3 && words.Contains(w)) score++;
                if (score > bestScore) { bestScore = score; best = q.id; }
            }
            return best;
        }
    }
}
