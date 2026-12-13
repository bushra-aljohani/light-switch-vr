using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEngine.InputSystem;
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

        const float BW = 780f, BH = 620f, Scale = 0.0013f;
        CausalLabController lab;
        Transform orb, eyeL, eyeR;
        Renderer orbRenderer;
        SpriteRenderer ring;
        TMP_Text title, said;
        TMP_Text queueLabel;
        readonly Queue<string> messages=new Queue<string>();
        bool awaitingAcknowledgement,vrPinned;
        bool questionPending,usingVrKeyboard;
        Keyboard typingKeyboard;
        Quaternion vrPanelRotation;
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
        // ---- reading position: after it speaks the partner flies in front of the player (about 0.85 m, a little to the right) and stays until dismissed
        /// <summary>Set by the controller: false during the story (the partner then stays at the wall).</summary>
        public System.Func<bool> CanFly;
        public bool Reading { get; private set; }
        public bool Typing { get; private set; }
        int typingClosedFrame=-1;
        public bool BlocksShortcuts => Typing || typingClosedFrame==Time.frameCount;
        string typed = "";
        string stateAtSay;
        float fly;                         // 0 = at the wall, 1 = in front of the player
        Vector3 lazy; bool lazyInit;
        Vector3 lazyVel;
        Vector3 bubbleHomeLocal;
        TMP_Text typedLabel;
        Button dismissBtn, typeBtn,nextStepBtn;
        const float ReadDistance = 0.80f, ReadSide = 0.22f, ReadScale = 0.6f;
        float glow, nextBlink = 2f, blink;
        static readonly int BaseId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock block;
        static readonly Color OrbColor = new Color(0.5f, 0.82f, 0.98f);

        public void Build(CausalLabController controller)
        {
            lab = controller;
            transform.SetPositionAndRotation(new Vector3(-1.62f,1.32f,0.72f),Quaternion.Euler(0,-42f,0));
            block = new MaterialPropertyBlock();
            chime = Chime;

            // the orb (faces the player, yaw only)
            var orbRoot = new GameObject("Orb"); orbRoot.transform.SetParent(transform, false);
            orbRoot.transform.localPosition = new Vector3(-0.39f, 0.10f, 0f);
            var stand=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stand.name="Partner fixed stand";stand.transform.SetParent(transform,false);
            stand.transform.localPosition=new Vector3(-0.39f,-0.65f,0);stand.transform.localScale=new Vector3(0.055f,0.65f,0.055f);
            stand.GetComponent<Renderer>().sharedMaterial=eyeMaterial;
            Destroy(stand.GetComponent<Collider>());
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
            bubbleHomeLocal = Vector3.zero;                          // top of the bubble 0.22 m under the orb's centre line
            bubbleGo.transform.localPosition = bubbleHomeLocal;
            var root = BenchUi.World(bubbleGo, BW, BH, 0.00082f);
            BenchUi.Card(root, "Paper", Color.white, 0f, 0f, BW, 262f);
            BenchUi.Panel(root, "Accent", BenchUi.ButtonBlue, 0f, 24f, 8f, 214f, false);
            title = BenchUi.Text(root, "Title", lab.Partner.Name, 26f, BenchUi.ButtonBlue, 28f, 12f, BW - 56f, 34f, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            said = BenchUi.Text(root, "Said", "", 34f, BenchUi.Ink, 28f, 46f, BW - 56f, 200f, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                suggest[i] = BenchUi.Button(root, "Suggest " + i, "", 34f, i * 270f, 290f, 240f, 100f, () => Ask(k));
            }
            // second row: type your own question (desktop: keyboard + Enter) and dismiss the bubble
            typeBtn = BenchUi.Button(root, "Type", "Type a question", 30f, 0f, 400f, 520f, 76f, () => { if(typingClosedFrame==Time.frameCount)return;if(Typing)EndTyping(true);else BeginTyping(); }, BenchIcons.Lucide("message-circle"));
            dismissBtn = BenchUi.Button(root, "Dismiss", "Got it", 30f, 540f, 400f, 240f, 76f, Dismiss, BenchIcons.Lucide("check"));
            BenchUi.SetColor(dismissBtn, BenchUi.ButtonChosen);
            typedLabel = BenchUi.Text(root, "Typed", "", 32f, BenchUi.Ink, 28f, 290f, BW - 56f, 100f, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, true);
            typedLabel.gameObject.SetActive(false);
            queueLabel=BenchUi.Text(root,"Queued messages","",24f,BenchUi.ButtonBlue,540f,478f,240f,30f,TextAlignmentOptions.Center);
            nextStepBtn=BenchUi.Button(root,"Next step","What should I do next?",30f,0f,515f,780f,76f,()=>lab.AskPreset("q_next"));
            Say("Ask me a question. I only use the lab facts and your tests.", false);

            lab.TestFinished += OnTest;
            lab.FeedbackGiven += OnFeedback;
            lab.PartnerAnswered += OnAnswer;
            lab.PartnerQuestionStarted += OnQuestionStarted;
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
            lab.TestFinished -= OnTest; lab.FeedbackGiven -= OnFeedback; lab.PartnerAnswered -= OnAnswer; lab.PartnerQuestionStarted -= OnQuestionStarted; lab.Changed -= OnChanged;
            EndTyping(false);
        }

        // ------------------------------------------------------------------ what it says
        public const string WiringLine = "The wiring gives you a guess. Only an experiment can prove it.";
        void OnTest(TestResult r)
        {
            // D-085: on the very first test the partner adds one fixed teaching sentence (the layout hints, only an experiment proves).
            bool first = lab.Model != null && lab.Model.TestsUsed == 1;
            Say(first ? "The wiring gives you a guess; a test checks it. " + Regex.Split(AfterTest(r),@"(?<=[.!?])\s+")[0] : AfterTest(r));
        }
        void OnFeedback(string text) { Say(TwoSentences(text)); }
        void OnQuestionStarted()
        {
            // Sending a question explicitly acknowledges the current reply. Other queued messages stay queued.
            questionPending=true;awaitingAcknowledgement=false;Reading=true;
            Say("Thinking...",false);OnChanged();
        }
        void OnAnswer(PartnerAnswer a)
        {
            if(questionPending){questionPending=false;awaitingAcknowledgement=false;}
            Say(TwoSentences(a.text));OnChanged();
        }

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
            t=t.Replace("sufficient","enough on its own").Replace("Sufficient","Enough on its own").Replace("necessary","needed").Replace("Necessary","Needed").Replace("silencing","turning off").Replace("control condition","control-mouse test");
            var parts = Regex.Split(t, @"(?<=[.!?])\s+");
            return parts.Length > 3 ? parts[0] + " " + parts[1]+" "+parts[2] : t;
        }

        void Say(string text, bool announce = true)
        {
            text=TwoSentences(text);
            if(announce && (awaitingAcknowledgement || questionPending))
            {
                if(messages.Count==0 || !messages.Contains(text))messages.Enqueue(text);
                RefreshQueue();return;
            }
            said.text = text;
            title.text = lab.Partner.Name;
            if (!announce) return;
            awaitingAcknowledgement=true;vrPinned=false;
            glow = 1f;
            if (chime != null) AudioSource.PlayClipAtPoint(chime, orb.position, 0.5f);
            if (CanFly != null && CanFly() && Camera.main != null) { Reading = true; stateAtSay = StateKey(); }
        }

        // ------------------------------------------------------------------ reading position
        string StateKey()
        {
            var m = lab.Model;
            // only what the player chooses counts (the cards going home after a test is not a new action)
            return m == null ? "" : $"{m.SelectedLight}|{m.ToneOn}|{m.SelectedGroup}|{m.ControlMouseSelected}|{m.InStageB}|{lab.ClaimIsOpen}";
        }

        /// <summary>The player starts the next action (another tool, a test, the claim): the partner goes back to the wall.</summary>
        void CheckNextAction()
        {
            if (Reading && !Typing && stateAtSay != null && StateKey() != stateAtSay) Dismiss();
        }

        /// <summary>"Got it" (or Escape): the partner returns to the wall. The text stays in the bubble there.</summary>
        public void Dismiss()
        {
            if(Typing){EndTyping(false);return;}
            if(questionPending)return;
            awaitingAcknowledgement=false;Reading=false;
            if(messages.Count>0)Say(messages.Dequeue());
            RefreshQueue();
        }
        void RefreshQueue(){if(queueLabel!=null)queueLabel.text=messages.Count==0?"":messages.Count+" more";}

        // ------------------------------------------------------------------ typing a question (desktop: keyboard + Enter)
        public void BeginTyping()
        {
            if (Typing || lab == null || lab.Model.Finished || lab.PartnerThinking) return;
            if ((GetComponent<BenchQuestLinkSupport>()?.HeadsetActive==true || UnityEngine.XR.XRSettings.isDeviceActive) && BeginVrKeyboard()) return;
            Typing = true; typed = ""; Reading = CanFly == null || CanFly();
            stateAtSay = StateKey();
            ShowTypingControls();
            RefreshTyped();
            SetSimulator(false);
            typingKeyboard=Keyboard.current;
            if (typingKeyboard != null) typingKeyboard.onTextInput += OnChar;
        }

        void ShowTypingControls()
        {
            if(typedLabel!=null)typedLabel.gameObject.SetActive(Typing);
            if(typeBtn!=null)BenchUi.SetLabel(typeBtn,Typing?"Send":"Type a question");
            if(dismissBtn!=null)BenchUi.SetLabel(dismissBtn,Typing?"Cancel":"Got it");
            foreach(var button in suggest)if(button!=null)button.gameObject.SetActive(!Typing);
            if(nextStepBtn!=null)nextStepBtn.interactable=!Typing && !questionPending;
        }

        public void EndTyping(bool send)
        {
            if (!Typing) return;
            var vr=UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard.GlobalNonNativeKeyboard.instance;
            if(usingVrKeyboard && vr!=null && vr.keyboard!=null)typed=vr.keyboard.text;
            string q = typed.Trim();
            Typing = false;
            typingClosedFrame=Time.frameCount;
            if (typingKeyboard != null) typingKeyboard.onTextInput -= OnChar;
            typingKeyboard=null;
            if(usingVrKeyboard)
            {
                usingVrKeyboard=false;
                if(vr!=null && vr.keyboard!=null)
                {
                    vr.keyboard.onTextSubmitted.RemoveListener(OnVrSubmitted);
                    vr.keyboard.onTextUpdated.RemoveListener(OnVrUpdated);
                    vr.keyboard.onClosed.RemoveListener(OnVrClosed);
                    vr.HideKeyboard();
                }
            }
            else SetSimulator(true);
            ShowTypingControls();typed = "";
            if (send && q.Length > 0) lab.AskFree(q);
        }

        // In a headset the official XRI Spatial Keyboard sample (Assets/Samples, imported from the XR Interaction Toolkit package) is used.
        // It is not testable on the desktop: the keyboard manager prefab is in the scene, but it is only opened when a headset is active.
        bool BeginVrKeyboard()
        {
            var vr = UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard.GlobalNonNativeKeyboard.instance;
            if (vr == null || vr.keyboard == null) return false;
            Typing=true;usingVrKeyboard=true;typed="";Reading=true;stateAtSay=StateKey();
            vr.keyboard.onTextSubmitted.RemoveListener(OnVrSubmitted);
            vr.keyboard.onTextSubmitted.AddListener(OnVrSubmitted);
            vr.keyboard.onTextUpdated.RemoveListener(OnVrUpdated);
            vr.keyboard.onTextUpdated.AddListener(OnVrUpdated);
            vr.keyboard.onClosed.RemoveListener(OnVrClosed);
            vr.keyboard.onClosed.AddListener(OnVrClosed);
            vr.keyboard.submitOnEnter=true;
            ShowTypingControls();RefreshTyped();
            vr.ShowKeyboard(string.Empty);
            return true;
        }

        void OnVrSubmitted(UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard.KeyboardTextEventArgs args)
        {
            if(!Typing)return;
            typed=args.keyboardText;EndTyping(true);
        }
        void OnVrUpdated(UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard.KeyboardTextEventArgs args)
        {if(Typing && usingVrKeyboard){typed=args.keyboardText;RefreshTyped();}}
        void OnVrClosed(UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard.KeyboardTextEventArgs args)
        {if(Typing && usingVrKeyboard)EndTyping(false);}

        /// <summary>Types text as if from the keyboard (used by tests and the on-screen path). Desktop and VR keyboards both end here.</summary>
        public void TypeText(string text) { foreach (var c in text) OnChar(c); }
        public string TypedText => typed;

        void OnChar(char c)
        {
            if (!Typing || c < 32 || c == 127 || typed.Length >= 140) return;
            typed += c; RefreshTyped();
        }

        void RefreshTyped()
        {
            if (typedLabel != null) typedLabel.text = typed + (Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0 ? "|" : " ") + (typed.Length == 0 ? "<color=#8896ab>  Type your question, then press Enter</color>" : "");
        }

        // The simulator reads W A S D, H, R and more: while the player types, its key bindings are switched off (the action asset), not the simulator
        // itself (switching that off resets the head pose).
        static void SetSimulator(bool on)
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            var sim = FindFirstObjectByType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator>(FindObjectsInactive.Include);
            var asset = sim != null && sim.toggleManipulateHeadInput != null && sim.toggleManipulateHeadInput.inputActionReferenceValue != null
                        ? sim.toggleManipulateHeadInput.inputActionReferenceValue.asset : null;
            if (asset != null) { if (on) asset.Enable(); else asset.Disable(); }
#endif
        }

        void LateUpdate()
        {
            if(Typing)
            {
                var kb=Keyboard.current;
                if(kb!=null)
                {
                    if(kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)EndTyping(true);
                    else if(kb.escapeKey.wasPressedThisFrame)EndTyping(false);
                    else if(kb.backspaceKey.wasPressedThisFrame && typed.Length>0)typed=typed.Substring(0,typed.Length-1);
                }
                if(Typing)RefreshTyped();
            }
            else if(Reading && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)Dismiss();
            // The partner and panel are furniture. Neither follows or flies towards the learner.
            if(dismissBtn!=null)dismissBtn.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------------ suggested questions
        void OnChanged()
        {
            title.text = lab.Partner.Name;
            var m = lab.Model;
            if(questionPending && !lab.PartnerThinking)
            {questionPending=false;awaitingAcknowledgement=false;messages.Clear();Say("Ask me a question. I only use the lab facts and your tests.",false);RefreshQueue();}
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
                suggest[i].interactable = !m.Finished && !lab.InputLocked && !questionPending;
            }
            typeBtn.interactable=!m.Finished && !questionPending;
            dismissBtn.interactable=!questionPending;
            nextStepBtn.interactable=!Typing && !questionPending && !m.Finished;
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
