using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LightSwitch
{
    /// <summary>
    /// The lab partner on the back wall: a small light-blue orb with two eyes and a soft ring, a white speech bubble (two sentences at most) and three
    /// suggested-question buttons that change with the step. It speaks after each test (one short question, fixed templates), after a wrong claim
    /// (the R1-R14 scaffold question, in simpler words when the AI is on) and when a button is pressed (the partner's answer). It glows and plays a
    /// soft chime when it has something new. No voice. The partner itself (offline or AI) is not changed: this only shows what it says.
    /// </summary>
    public class BenchPartner : MonoBehaviour
    {
        [SerializeField] Material orbMaterial, eyeMaterial;

        const float BW = 780f, BH = 420f;
        CausalLabController lab;
        Transform orb, eyeL, eyeR;
        Renderer orbRenderer;
        SpriteRenderer ring;
        TMP_Text title, said;
        readonly Button[] suggest = new Button[3];
        readonly string[] suggestIds = new string[3];
        AudioClip chime;
        static AudioClip sharedChime;
        /// <summary>The soft two-note chime (also used by the story intro).</summary>
        public static AudioClip Chime => sharedChime != null ? sharedChime : (sharedChime = MakeChime());
        /// <summary>Moves the orb away from its place (the intro flies it in).</summary>
        public Vector3 OrbOffset;
        /// <summary>The speech bubble with the question buttons (the intro hides it so only the current beat shows).</summary>
        public GameObject BubbleRoot { get; private set; }
        public GameObject OrbRoot { get; private set; }
        public void Speak(string text) { if (said != null) Say(text); }
        float glow, nextBlink = 2f, blink;
        static readonly int BaseId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock block;
        static readonly Color OrbColor = new Color(0.5f, 0.82f, 0.98f);

        public void Build(CausalLabController controller)
        {
            lab = controller;
            block = new MaterialPropertyBlock();
            chime = Chime;

            // the orb (faces the player, yaw only)
            var orbRoot = new GameObject("Orb"); orbRoot.transform.SetParent(transform, false);
            orbRoot.transform.localPosition = new Vector3(0f, 0.40f, 0f);
            orbRoot.AddComponent<BenchBillboard>();
            orb = orbRoot.transform; OrbRoot = orbRoot;
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>());
            body.name = "Body"; body.transform.SetParent(orb, false); body.transform.localScale = Vector3.one * 0.17f;
            orbRenderer = body.GetComponent<MeshRenderer>(); orbRenderer.sharedMaterial = orbMaterial;
            orbRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            eyeL = Eye("Eye L", -0.034f); eyeR = Eye("Eye R", 0.034f);
            var ringGo = new GameObject("Ring"); ringGo.transform.SetParent(orb, false);
            ringGo.transform.localPosition = new Vector3(0f, 0f, 0.02f); ringGo.transform.localScale = Vector3.one * 0.30f;
            ring = ringGo.AddComponent<SpriteRenderer>(); ring.sprite = BenchIcons.Ring; ring.color = new Color(0.5f, 0.82f, 0.98f, 0.6f);

            // the speech bubble
            var bubbleGo = new GameObject("Bubble", typeof(RectTransform));
            BubbleRoot = bubbleGo;
            bubbleGo.transform.SetParent(transform, false);
            bubbleGo.transform.localPosition = new Vector3(0f, 0.22f - 0.5f * BH * 0.0013f, 0f);     // top of the bubble 0.22 m under the orb's centre line
            var root = BenchUi.World(bubbleGo, BW, BH, 0.0013f);
            BenchUi.Card(root, "Paper", Color.white, 0f, 0f, BW, 262f);
            BenchUi.Panel(root, "Accent", BenchUi.ButtonBlue, 0f, 24f, 8f, 214f, false);
            title = BenchUi.Text(root, "Title", lab.Partner.Name, 26f, BenchUi.ButtonBlue, 28f, 12f, BW - 56f, 34f, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            said = BenchUi.Text(root, "Said", "", 34f, BenchUi.Ink, 28f, 46f, BW - 56f, 200f, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                suggest[i] = BenchUi.Button(root, "Suggest " + i, "", 34f, i * 270f, 290f, 240f, 100f, () => Ask(k));
            }
            Say("Ask me a question. I only use the lab facts and your tests.", false);

            lab.TestFinished += OnTest;
            lab.FeedbackGiven += OnFeedback;
            lab.PartnerAnswered += OnAnswer;
            lab.Changed += OnChanged;
            OnChanged();
        }

        Transform Eye(string name, float x)
        {
            var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(e.GetComponent<Collider>());
            e.name = name; e.transform.SetParent(orb, false);
            e.transform.localPosition = new Vector3(x, 0.012f, -0.079f); e.transform.localScale = new Vector3(0.024f, 0.032f, 0.02f);
            var r = e.GetComponent<MeshRenderer>(); r.sharedMaterial = eyeMaterial; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return e.transform;
        }

        void OnDestroy()
        {
            if (lab == null) return;
            lab.TestFinished -= OnTest; lab.FeedbackGiven -= OnFeedback; lab.PartnerAnswered -= OnAnswer; lab.Changed -= OnChanged;
        }

        // ------------------------------------------------------------------ what it says
        public const string WiringLine = "The wiring gives you a guess. Only an experiment can prove it.";
        void OnTest(TestResult r)
        {
            // D-085: on the very first test the partner adds one fixed teaching sentence (the layout hints, only an experiment proves).
            bool first = lab.Model != null && lab.Model.TestsUsed == 1;
            Say(first ? WiringLine + " " + AfterTest(r) : AfterTest(r));
        }
        void OnFeedback(string text) { Say(TwoSentences(text)); }
        void OnAnswer(PartnerAnswer a) { Say(TwoSentences(a.text)); }

        public static string AfterTest(TestResult r)
        {
            if (r.light == LightMode.Amber)
                return r.Froze ? "It still froze under amber. Was this group needed?" : "Freezing stopped under amber. What does silencing show?";
            if (r.light == LightMode.None && r.tone)
                return r.Froze ? "The tone alone made it freeze. What does that suggest?" : "The tone alone did nothing. What does that suggest?";
            if (r.behaviours.Contains("beh_walking")) return "It walked faster, not frozen. Is that the same thing?";
            if (r.behaviours.Contains("beh_alert")) return "It was alert, not frozen. How is that different?";
            if (!r.mouseLearnedFear)
                return r.Froze ? "The control froze too. Is the light the cause?" : "The control did not freeze. What does that tell you?";
            return r.Froze ? "It froze. Would a mouse that never learned fear freeze too?" : "No freeze this time. Try another group, or the control?";
        }

        public static string TwoSentences(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            string t = Regex.Replace(text.Trim(), @"\s+", " ");
            var parts = Regex.Split(t, @"(?<=[.!?])\s+");
            return parts.Length > 2 ? parts[0] + " " + parts[1] : t;
        }

        void Say(string text, bool announce = true)
        {
            said.text = text;
            title.text = lab.Partner.Name;
            if (!announce) return;
            glow = 1f;
            if (chime != null) AudioSource.PlayClipAtPoint(chime, orb.position, 0.5f);
        }

        // ------------------------------------------------------------------ suggested questions
        void OnChanged()
        {
            title.text = lab.Partner.Name;
            var m = lab.Model;
            string[] ids;
            if (lab.ClaimIsOpen) ids = new[] { "q_control", "q_freeze", "q_light" };
            else if (m.InStageB) ids = new[] { "q_tone", "q_amber", "q_where" };
            else if (m.Last == null) ids = new[] { "q_light", "q_chr2", "q_where" };
            else if (!m.Last.mouseLearnedFear) ids = new[] { "q_control", "q_freeze", "q_where" };
            else ids = new[] { "q_freeze", "q_control", "q_where" };
            for (int i = 0; i < 3; i++)
            {
                suggestIds[i] = ids[i];
                BenchUi.SetLabel(suggest[i], ShortLabel(ids[i]));
                suggest[i].interactable = !m.Finished && !lab.InputLocked;
            }
        }

        static string ShortLabel(string id)
        {
            switch (id)
            {
                case "q_freeze": return "Why did it freeze?";
                case "q_control": return "Why a control?";
                case "q_light": return "What does blue do?";
                case "q_chr2": return "What is ChR2?";
                case "q_where": return "Where does it go?";
                case "q_2005": return "What was shown in 2005?";
                case "q_amber": return "What does amber do?";
                case "q_tone": return "What does the tone do?";
                default: return id;
            }
        }

        void Ask(int i) { if (!string.IsNullOrEmpty(suggestIds[i])) lab.AskPreset(suggestIds[i]); }

        // ------------------------------------------------------------------ the orb
        void Update()
        {
            if (orb == null) return;
            glow = Mathf.MoveTowards(glow, 0f, Time.deltaTime * 0.45f);
            orb.localPosition = new Vector3(0f, 0.40f + Mathf.Sin(Time.time * 1.4f) * 0.012f, 0f) + OrbOffset;
            float pulse = 1f + glow * (1.2f + 0.4f * Mathf.Sin(Time.time * 8f));
            orbRenderer.GetPropertyBlock(block); block.SetColor(BaseId, OrbColor * pulse); orbRenderer.SetPropertyBlock(block);
            var c = ring.color; c.a = 0.45f + 0.55f * glow; ring.color = c;
            ring.transform.localScale = Vector3.one * (0.30f + 0.04f * glow);
            nextBlink -= Time.deltaTime;
            if (nextBlink < 0f) { blink = 0.12f; nextBlink = Random.Range(2.5f, 5f); }
            blink = Mathf.MoveTowards(blink, 0f, Time.deltaTime);
            float h = blink > 0f ? 0.004f : 0.032f;
            if (eyeL != null) { eyeL.localScale = new Vector3(0.024f, h, 0.02f); eyeR.localScale = new Vector3(0.024f, h, 0.02f); }
        }

        static AudioClip MakeChime()
        {
            const int rate = 44100; int n = (int)(rate * 0.7f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float a = Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Exp(-t * 7f);
                float b = t > 0.12f ? Mathf.Sin(2f * Mathf.PI * 1320f * (t - 0.12f)) * Mathf.Exp(-(t - 0.12f) * 6f) : 0f;
                d[i] = (a + b) * 0.22f * Mathf.Clamp01(t / 0.01f);
            }
            var clip = AudioClip.Create("Partner chime (procedural)", n, 1, rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
