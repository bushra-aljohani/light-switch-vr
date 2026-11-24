using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LightSwitch
{
    [Serializable]
    public class LogEvent
    {
        public float t;                 // seconds since the lab started (no clock time)
        public string kind;             // stage_b, test, claim, ai_question
        public int test;                // test number
        public string group, mouse, light, prediction, outcome;
        public bool tone;
        public string claim, role, rule, text;
        public bool controlNeeded, correct;
        public string note;
    }

    [Serializable]
    public class LogFile
    {
        public int version = 1;
        public string session;          // random id, not linked to a person
        public int seed;                // reconstructs the shuffled letters
        public string note = "Anonymous reasoning trace. Simplified educational model. Any use with real students needs ethics approval and consent first.";
        public List<LogEvent> events = new List<LogEvent>();
    }

    /// <summary>
    /// Local, anonymous log of the learner's reasoning (predictions, tests, claim, diagnosis) as one JSON file per run in
    /// persistentDataPath/LightSwitchLogs. No name, device name or clock time is stored. Nothing is sent anywhere.
    /// Using it with real students needs ethics approval and consent first.
    /// </summary>
    public class ReasoningLog
    {
        public static string DirectoryOverride;        // tests can point this somewhere else

        LogFile file = new LogFile();
        float start;

        public string Directory => DirectoryOverride ?? Path.Combine(Application.persistentDataPath, "LightSwitchLogs");
        public string FilePath { get; private set; }
        public IReadOnlyList<LogEvent> Events => file.events;

        public void Start(int seed)
        {
            file = new LogFile { session = Guid.NewGuid().ToString("N"), seed = seed };
            start = Time.realtimeSinceStartup;
            FilePath = null;
            Write();
        }

        public void Add(string kind, Action<LogEvent> fill = null)
        {
            var e = new LogEvent { t = Mathf.Round((Time.realtimeSinceStartup - start) * 10f) / 10f, kind = kind };
            fill?.Invoke(e);
            file.events.Add(e);
            Write();
        }

        public void AddTest(CausalLabModel m, TestResult r)
        {
            Add("test", e =>
            {
                e.test = r.testNumber; e.group = r.groupId; e.mouse = r.mouseLearnedFear ? "learned" : "control";
                e.light = r.light.ToString().ToLowerInvariant(); e.tone = r.tone;
                e.prediction = r.predictedFreeze.HasValue ? (r.predictedFreeze.Value ? "freeze" : "no_freeze") : "none";
                e.outcome = r.Froze ? "freeze" : "no_freeze";
                e.note = "behaviours: " + string.Join(",", r.behaviours);
            });
        }

        public void AddQuestion(string id) => Add("ai_question", e => e.note = id);

        public void AddClaim(CausalLabModel m, ClaimSubmission c, Diagnosis d)
        {
            Add("claim", e =>
            {
                e.group = c.group; e.claim = c.claim.ToString(); e.controlNeeded = c.controlNeeded; e.role = c.role.ToString();
                e.rule = d.ruleId; e.text = d.text; e.correct = d.correct;
            });
        }

        public void Finish(CausalLabModel m)
        {
            Add("phase", e => e.note = m.Phase.ToString());
        }

        void Write()
        {
            try
            {
                System.IO.Directory.CreateDirectory(Directory);
                if (FilePath == null) FilePath = Path.Combine(Directory, "lab_" + file.session + ".json");
                File.WriteAllText(FilePath, JsonUtility.ToJson(file, true));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Light Switch] Could not write the reasoning log: " + ex.Message);
            }
        }
    }
}
