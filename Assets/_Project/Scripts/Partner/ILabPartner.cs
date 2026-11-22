using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LightSwitch
{
    /// <summary>One of the preset questions shown on the partner panel.</summary>
    public class PresetQuestion
    {
        public string id;
        public string text;
    }

    /// <summary>A question: either one of the presets (presetId) or free text (freeText). Exactly one is set.</summary>
    public class PartnerQuery
    {
        public string presetId;
        public string freeText;
        public static PartnerQuery Preset(string id) => new PartnerQuery { presetId = id };
        public static PartnerQuery Free(string text) => new PartnerQuery { freeText = text };
    }

    /// <summary>
    /// What a partner returns. "edges" and "nodeIds" tell the scene what to highlight (the reasoning path);
    /// "pathText" is the same path as text. "usedFacts" lists the kg.json facts the answer is based on.
    /// </summary>
    public class PartnerAnswer
    {
        public string text;
        public string pathText;
        public List<string> nodeIds = new List<string>();
        public List<KgEdge> edges = new List<KgEdge>();
        public List<string> usedFacts = new List<string>();
        public bool grounded = true;       // false if the answer could not be tied to kg.json facts
        public string hint;                // method hint only, never the answer
        public string note;                // teaching-model note
    }

    /// <summary>
    /// The lab partner. Today: OfflineLabPartner (knowledge-graph walks plus sentence templates).
    /// Later: an LLM backend implements the same interface. Rules for any backend:
    ///   - answer ONLY from the facts in GroundingFacts.Build(...) and the ExperimentState you are given;
    ///   - never reveal the answer (check the result against GroundingFacts.ForbiddenPhrases(...));
    ///   - if the facts do not cover the question, say so (grounded = false) instead of guessing;
    ///   - no API keys in the project or in a build: a backend must get its credentials at run time from outside the project.
    /// </summary>
    public interface ILabPartner
    {
        string Name { get; }
        /// <summary>True if the partner can answer free text. The offline partner answers presets (and simple keyword matches) only.</summary>
        bool SupportsFreeText { get; }
        IReadOnlyList<PresetQuestion> PresetQuestions { get; }
        Task<PartnerAnswer> AskAsync(PartnerQuery query, ExperimentState state, CancellationToken ct);
    }
}
