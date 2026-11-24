using System;
using System.Collections.Generic;
using UnityEngine;

namespace LightSwitch
{
    // ---- data classes that match Assets/_Project/Data/kg.json (JsonUtility ignores fields it does not know)
    [Serializable] public class KgNodeAttrs { public bool learned_fear; public bool stores_fear_memory; public bool nobel_2026; }

    [Serializable]
    public class KgNode
    {
        public string id, type, label, summary, hidden_role, source;
        public bool verify;
        public KgNodeAttrs attrs;
    }

    [Serializable]
    public class KgEdge
    {
        public string from, to, type, note, when, recall, source;
        public bool weak, verify;
    }

    [Serializable]
    public class KgData
    {
        public int version;
        public string title, note, teaching_model_note;
        public string[] edge_types;
        public KgNode[] nodes;
        public KgEdge[] edges;
    }

    /// <summary>
    /// The knowledge graph: source of truth for the lab (what the mouse does) and for the lab partner (what it explains).
    /// Edge flags: "when: learned_fear" = only passes the signal in a mouse that learned fear;
    /// "weak" = the signal travels but fades (behaviour paths skip weak edges).
    /// </summary>
    public class KnowledgeGraph
    {
        public const string LearnedFear = "learned_fear";

        public readonly KgData Data;
        readonly Dictionary<string, KgNode> nodes = new Dictionary<string, KgNode>();

        public KnowledgeGraph(KgData data)
        {
            Data = data;
            foreach (var n in data.nodes) nodes[n.id] = n;
        }

        public static KnowledgeGraph Load(TextAsset json) => new KnowledgeGraph(JsonUtility.FromJson<KgData>(json.text));

        public IEnumerable<KgNode> Nodes => Data.nodes;
        public IEnumerable<KgEdge> Edges => Data.edges;
        public KgNode Node(string id) => id != null && nodes.TryGetValue(id, out var n) ? n : null;
        public string Label(string id) => Node(id)?.label ?? id;

        public IEnumerable<KgEdge> Out(string id, string type = null)
        {
            foreach (var e in Data.edges) if (e.from == id && (type == null || e.type == type)) yield return e;
        }

        public IEnumerable<KgEdge> In(string id, string type = null)
        {
            foreach (var e in Data.edges) if (e.to == id && (type == null || e.type == type)) yield return e;
        }

        /// <summary>Does the edge pass the signal for this kind of mouse? (the "when" condition)</summary>
        public static bool Passes(KgEdge e, bool mouseLearnedFear) =>
            string.IsNullOrEmpty(e.when) || (e.when == LearnedFear && mouseLearnedFear);

        /// <summary>Shortest path (BFS) over the given edge types. Closed routes (when) and, unless allowWeak, weak edges are skipped.</summary>
        public List<string> ShortestPath(string src, string dst, bool mouseLearnedFear, bool allowWeak, params string[] edgeTypes)
        {
            var prev = new Dictionary<string, string> { [src] = null };
            var q = new Queue<string>(); q.Enqueue(src);
            while (q.Count > 0)
            {
                string cur = q.Dequeue();
                if (cur == dst)
                {
                    var path = new List<string>();
                    for (string n = dst; n != null; n = prev[n]) path.Insert(0, n);
                    return path;
                }
                foreach (var e in Data.edges)
                {
                    if (e.from != cur || prev.ContainsKey(e.to)) continue;
                    if (edgeTypes.Length > 0 && Array.IndexOf(edgeTypes, e.type) < 0) continue;
                    if (!Passes(e, mouseLearnedFear) || (e.weak && !allowWeak)) continue;
                    prev[e.to] = cur; q.Enqueue(e.to);
                }
            }
            return null;
        }

        /// <summary>The edge between two nodes, if any.</summary>
        public KgEdge EdgeBetween(string from, string to)
        {
            foreach (var e in Data.edges) if (e.from == from && e.to == to) return e;
            return null;
        }
    }
}
