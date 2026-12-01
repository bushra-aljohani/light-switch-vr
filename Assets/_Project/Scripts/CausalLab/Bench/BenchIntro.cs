using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LightSwitch
{
    /// <summary>
    /// The story intro of the lab bench (about 60 seconds, plays once at the start, can be skipped with the Skip button or Space, replayed from the
    /// board). Six beats: the lab and the partner; the mouse that learned fear; the four groups in its brain; the four possible jobs (role cards);
    /// the tools; the mission and a big Start button. It never says which letter has which job.
    /// Cinematic letterbox bars with one subtitle line at a time (white on the dark bar), soft music, a chime, smooth moves, nothing flashes.
    /// No voice yet: every line has a slot for a recorded clip (Voice), the subtitle system stays as it is.
    /// The camera glides only on the desktop (Demo Mode views); in a headset the player's head is never moved.
    /// While it plays the lab cannot be changed (CausalLabController.SetInputLocked).
    /// </summary>
    public class BenchIntro : MonoBehaviour
    {
        [SerializeField] bool autoStart = true;
        [Tooltip("Optional recorded voice for each line, in the order of the lines in Story(). Empty = subtitles only.")]
        public AudioClip[] Voice;

        public bool AutoStart => autoStart;
        public bool Playing => routine != null;

        CausalLabController lab;
        BenchPartner partner;
        BenchGuide guide;
        BenchMouseMonitor monitor;
        CircuitView circuit;
        BenchBell bell;
        Palette palette;
        public BenchBoard Board { get; set; }

        GameObject uiRoot, startPanel, cardsRoot, subBand;
        RectTransform rootRt, bottomBar, topBar, dimRt;
        Image dim;
        TMP_Text subtitle;
        Button skipBtn, startBtn;
        AudioSource music;
        Coroutine routine;
        bool startPressed;
        int lineIndex;
        float bars;                       // 0 = hidden, 1 = fully in
        float dimAlpha, dimTarget;
        const float UiH = 1000f, UiDist = 0.55f, BarH = 80f /* 8 % of the screen height */, BandH = 150f;

        public void Build(CausalLabController controller, BenchPartner benchPartner, BenchGuide benchGuide, BenchMouseMonitor benchMonitor,
                          CircuitView benchCircuit, BenchBell benchBell, Palette pal)
        {
            lab = controller; partner = benchPartner; guide = benchGuide; monitor = benchMonitor; circuit = benchCircuit; bell = benchBell; palette = pal;
        }

        // ------------------------------------------------------------------ control
        public void Play()
        {
            if (routine != null || lab == null || lab.Busy) return;
            lab.SetInputLocked(true);
            if (!lab.InputLocked) return;
            routine = StartCoroutine(Story());
        }

        /// <summary>Skip button, Space: leave the story at once. On the last beat Space/Enter presses Start.</summary>
        public void Skip()
        {
            if (routine == null) return;
            StopCoroutine(routine); routine = null;
            Finish();
        }

        /// <summary>Space or Enter: start the lab if the Start button is showing, otherwise skip.</summary>
        public void SkipOrStart() { if (startPanel != null && startPanel.activeSelf) startPressed = true; else Skip(); }

        // ------------------------------------------------------------------ the story
        IEnumerator Story()
        {
            BuildUi();
            guide.Suspend(true, null);                 // no guide line or arrow while the story plays
            lineIndex = 0;
            EnterCinema();                             // hands, hint, board, partner buttons and the circuit are hidden, the room lights go down
            StartMusic();
            yield return Bars(true);

            // Beat 1: the lab (only the room and the partner orb)
            View(7, 1.4f);
            partner.OrbOffset = new Vector3(-1.9f, 0.9f, -1.6f);
            Focus(partner.transform.position + Vector3.up * 0.4f);
            yield return Wait(0.8f);
            StartCoroutine(FlyOrbIn(4.0f));
            yield return Wait(2.4f);
            AudioSource.PlayClipAtPoint(BenchPartner.Chime, partner.transform.position + Vector3.up * 0.4f, 0.6f);
            yield return Line("Hi! I'm your lab partner. Welcome to the lab.", 5.0f);

            // Beat 2: the story of the mouse (only the learned chamber and the bell)
            Show(partner.OrbRoot, false);
            WandSet(false);                                  // the wand and its stand sit at the edge of this view: shown again in the wand beat
            View(5, 1.6f);
            Focus(monitor.LearnedChamber.transform.position + new Vector3(0.1f, 0.1f, 0f));
            yield return Wait(1.2f);
            if (bell != null) bell.SetOn(true);
            AudioSource.PlayClipAtPoint(ProceduralAudio.WarningTone(), bell != null ? bell.transform.position : transform.position, 0.7f);
            yield return Wait(0.9f);
            var learned = monitor.LearnedChamber;
            if (learned.Mouse != null) learned.Mouse.Hold(MouseAction.Freeze);
            if (learned.ResultIcon != null) { learned.ResultIcon.sprite = BenchIcons.Freeze; learned.ResultIcon.enabled = true; }
            yield return Line("This mouse learned that this tone means danger.", 5.5f);
            if (bell != null) bell.SetOn(false);
            if (learned.Mouse != null) learned.Mouse.Clear();
            if (learned.ResultIcon != null) learned.ResultIcon.enabled = false;

            // Beat 3: the mystery (only the circuit)
            View(0, 1.6f);
            roomGoal = 0.75f;                          // the circuit labels are dark text: keep the room light enough to read them
            Show(circuit.gameObject, true);
            Focus(circuit.transform.position);
            yield return Wait(0.8f);
            StartCoroutine(LightGroupsOneByOne());
            yield return Line("Inside its brain, four groups of cells.", 3.6f);
            yield return Line("One of them stores the fear memory.", 4.2f);

            // Beat 4: the suspects (only the four role cards)
            roomGoal = 0.7f;
            Show(circuit.gameObject, false);
            SetSubtitleShown(false);
            Focus(new Vector3(0f, 1.62f, 1.0f));
            StartCoroutine(RoleCards());
            yield return Wait(3.0f);
            yield return Line("Each group has one job.", 3.0f);
            yield return Line("But we don't know which letter does which.", 4.5f);
            yield return Line(BenchPartner.WiringLine, 4.5f);
            yield return DismissCards();

            // Beat 5: the tools (one tool at a time)
            SetSubtitleShown(false);
            View(5, 1.6f);
            yield return Wait(0.8f);
            guide.Suspend(true, guide.DialAnchor); Focus(guide.DialAnchor);
            yield return Line("Blue turns a group on. Amber turns it off.", 4.0f);
            guide.Suspend(true, guide.ControlAnchor); Focus(guide.ControlAnchor);
            yield return Line("This mouse never learned fear. Compare with it.", 4.2f);
            guide.Suspend(true, guide.SlotAnchor); Focus(guide.SlotAnchor);
            yield return Line("Predict before each test.", 3.0f);
            WandSet(true);
            View(0, 1.2f);                                   // the wand stands at the back right: the wide view shows all of it
            yield return Wait(1.0f);
            guide.Suspend(true, guide.WandAnchor); Focus(guide.WandAnchor);
            yield return Line("Aim and fire.", 2.8f);
            guide.Suspend(true, null);

            // Beat 6: the mission: the whole scene goes dark, one centred card
            View(0, 1.6f);
            SetSubtitleShown(false);
            Focus((Transform)null);
            yield return Wait(0.6f);
            dimTarget = 0.62f;
            yield return Wait(0.9f);
            ShowStart(true);
            startPressed = false;
            while (!startPressed) yield return null;
            routine = null;
            Finish();
        }

        IEnumerator FlyOrbIn(float seconds)
        {
            Vector3 from = partner.OrbOffset;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                partner.OrbOffset = Vector3.Lerp(from, Vector3.zero, k) + new Vector3(0f, Mathf.Sin(k * Mathf.PI) * 0.35f, 0f);
                yield return null;
            }
            partner.OrbOffset = Vector3.zero;
        }

        IEnumerator LightGroupsOneByOne()
        {
            foreach (var letter in BenchRoles.Letters)
            {
                var node = circuit.Node(lab.Model.IdOfLetter(letter));
                if (node != null) node.Glow(palette.cyan * 1.5f, 1f);
                yield return new WaitForSeconds(1.3f);
                if (node != null) node.FadeOut();
            }
        }

        IEnumerator RoleCards()
        {
            if (cardsRoot != null) Destroy(cardsRoot);
            cardsRoot = new GameObject("Role cards");
            cardsRoot.transform.SetParent(transform, false);
            Vector3 from = partner.transform.position + new Vector3(0f, 0.4f, -0.2f);
            float[] xs = { -0.66f, -0.22f, 0.22f, 0.66f };
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("Role card " + BenchRoles.Names[i], typeof(RectTransform));
                go.transform.SetParent(cardsRoot.transform, false);
                go.transform.position = from;
                var rt = BenchUi.World(go, 380f, 230f, 0.0010f);
                BenchUi.Card(rt, "Card", Color.white, 0f, 0f, 380f, 230f, 14f);
                BenchUi.Panel(rt, "Accent", BenchUi.ButtonBlue, 0f, 24f, 8f, 182f, false);
                BenchUi.Text(rt, "Name", BenchRoles.Names[i], 50f, BenchUi.Ink, 28f, 20f, 336f, 70f, TextAlignmentOptions.TopLeft, FontStyles.Bold, true);
                BenchUi.Text(rt, "Job", BenchRoles.Jobs[i], 40f, BenchUi.InkMuted, 28f, 98f, 336f, 110f, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
                go.AddComponent<BenchBillboard>();
                go.transform.localScale = Vector3.one * 0.001f;
                StartCoroutine(FlyCard(go.transform, from, new Vector3(xs[i], 1.62f, 1.0f), 1.4f, i * 0.45f));
            }
            yield break;
        }

        IEnumerator FlyCard(Transform card, Vector3 from, Vector3 to, float seconds, float delay)
        {
            card.localScale = Vector3.zero;
            yield return new WaitForSeconds(delay);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (card == null) yield break;
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                card.position = Vector3.Lerp(from, to, k) + new Vector3(0f, Mathf.Sin(k * Mathf.PI) * 0.2f, 0f);
                card.localScale = Vector3.one * Mathf.Lerp(0.0003f, 0.0010f, k);
                yield return null;
            }
            if (card != null) { card.position = to; card.localScale = Vector3.one * 0.001f; }
        }

        IEnumerator DismissCards()
        {
            if (cardsRoot == null) yield break;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = 1f - t / 0.7f;
                foreach (Transform c in cardsRoot.transform) c.localScale = Vector3.one * 0.001f * k;
                yield return null;
            }
            Destroy(cardsRoot); cardsRoot = null;
        }

        // ------------------------------------------------------------------ finishing (also after a skip)
        void Finish()
        {
            StopAllCoroutines();
            routine = null;
            ShowStart(false);
            dimTarget = 0f; dimAlpha = 0f; ApplyDim();
            if (cardsRoot != null) { Destroy(cardsRoot); cardsRoot = null; }
            partner.OrbOffset = Vector3.zero;
            foreach (var l in BenchRoles.Letters) { var n = circuit.Node(lab.Model.IdOfLetter(l)); if (n != null) n.FadeOut(); }
            if (bell != null) bell.SetOn(lab.Model.ToneOn);
            monitor.ResetMice();
            guide.Suspend(false);
            ExitCinema();                              // hands, hint, board, partner buttons and circuit come back, lights up
            StartCoroutine(Leave());
        }

        IEnumerator Leave()
        {
            lab.SetInputLocked(false);
            View(0, 1.0f);
            yield return Bars(false);
            if (uiRoot != null) uiRoot.SetActive(false);
            StopMusic();
            ResetViewSpeed();
        }

        void Update()
        {
            if (dimAlpha != dimTarget) { dimAlpha = Mathf.MoveTowards(dimAlpha, dimTarget, Time.deltaTime / 0.8f); ApplyDim(); }
            if (cinema) { UpdateLights(); KeepHandsHidden(); }
        }

        float nextHandCheck;
        void KeepHandsHidden()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Time.time < nextHandCheck) return;
            nextHandCheck = Time.time + 0.3f;
            var d = FindFirstObjectByType<DemoMode>();
            if (d == null) return;
            if (d.ControllersHidden) d.SetControllersHidden(false);     // takes in controller parts that appeared since
            d.SetControllersHidden(true);
#endif
        }

        void ApplyDim()
        {
            if (dim == null) return;
            dim.color = new Color(0.01f, 0.02f, 0.06f, dimAlpha);
            dim.gameObject.SetActive(dimAlpha > 0.001f);
        }

        void LateUpdate()
        {
            // follow the camera if it changes (the canvas is attached to the main camera)
            if (uiRoot == null || !uiRoot.activeSelf) return;
            var canvas = uiRoot.GetComponent<Canvas>();
            if (canvas.worldCamera != Camera.main) canvas.worldCamera = Camera.main;
        }

        // ------------------------------------------------------------------ cinematic mode: show only what the current beat is about
        bool cinema;
        readonly System.Collections.Generic.Dictionary<GameObject, Hidden> hidden = new System.Collections.Generic.Dictionary<GameObject, Hidden>();
        class Hidden { public Renderer[] renderers; public bool[] rOn; public Canvas[] canvases; public bool[] cOn; }
        readonly System.Collections.Generic.List<Canvas> hiddenOverlays = new System.Collections.Generic.List<Canvas>();
        readonly System.Collections.Generic.Dictionary<Light, float> lightBase = new System.Collections.Generic.Dictionary<Light, float>();
        float reflectBase, roomDim = 1f, roomGoal = 0.7f; Color ambientBase;
        bool handsWereHidden;
        Light spot; Vector3 spotTarget; bool spotOn;

        /// <summary>Hide (or bring back) a part of the scene: its renderers and canvases are switched off and later restored to their previous state.</summary>
        void WandSet(bool on)
        {
            var w = FindFirstObjectByType<LightWand>();
            if (w != null) Show(w.gameObject, on);
            foreach (var n in new[] { "Wand stand post", "Wand stand foot", "Wand holder cradle" }) { var g = GameObject.Find(n); if (g != null) Show(g, on); }
        }

        void Show(GameObject root, bool on)
        {
            if (root == null) return;
            if (!on)
            {
                if (hidden.ContainsKey(root)) return;
                var h = new Hidden { renderers = root.GetComponentsInChildren<Renderer>(false), canvases = root.GetComponentsInChildren<Canvas>(false) };
                h.rOn = new bool[h.renderers.Length]; h.cOn = new bool[h.canvases.Length];
                for (int i = 0; i < h.renderers.Length; i++) { h.rOn[i] = h.renderers[i].enabled; h.renderers[i].enabled = false; }
                for (int i = 0; i < h.canvases.Length; i++) { h.cOn[i] = h.canvases[i].enabled; h.canvases[i].enabled = false; }
                hidden[root] = h;
            }
            else
            {
                if (!hidden.TryGetValue(root, out var h)) return;
                for (int i = 0; i < h.renderers.Length; i++) if (h.renderers[i] != null) h.renderers[i].enabled = h.rOn[i];
                for (int i = 0; i < h.canvases.Length; i++) if (h.canvases[i] != null) h.canvases[i].enabled = h.cOn[i];
                hidden.Remove(root);
            }
        }

        void EnterCinema()
        {
            WandSet(false);                                  // the wand and its stand are shown again in the wand beat (they sit at the edge of most story views)
            cinema = true;
            Show(circuit.gameObject, false);
            if (Board != null) Show(Board.gameObject, false);
            if (partner.BubbleRoot != null) Show(partner.BubbleRoot, false);
#if UNITY_EDITOR || UNITY_STANDALONE
            var d = FindFirstObjectByType<DemoMode>();
            if (d != null) { handsWereHidden = d.ControllersHidden; d.SetControllersHidden(true); }
            // the Demo Mode hint and the simulator's own overlay are screen-space canvases: off while the story plays
            hiddenOverlays.Clear();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                if (c.renderMode == RenderMode.ScreenSpaceOverlay && c.enabled && c.gameObject != uiRoot) { c.enabled = false; hiddenOverlays.Add(c); }
#endif
            lightBase.Clear();
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l != spot) lightBase[l] = l.intensity;
            ambientBase = RenderSettings.ambientLight; reflectBase = RenderSettings.reflectionIntensity;
            roomDim = 1f; roomGoal = 0.7f;
            if (spot == null)
            {
                var go = new GameObject("Intro spotlight");
                go.transform.SetParent(transform, false);
                spot = go.AddComponent<Light>();
                spot.type = LightType.Point; spot.range = 2.2f; spot.intensity = 0f; spot.color = new Color(1f, 0.97f, 0.92f); spot.shadows = LightShadows.None;
            }
            spot.enabled = true;
        }

        void ExitCinema()
        {
            cinema = false;
            foreach (var kv in new System.Collections.Generic.List<GameObject>(hidden.Keys)) Show(kv, true);
#if UNITY_EDITOR || UNITY_STANDALONE
            var d = FindFirstObjectByType<DemoMode>();
            if (d != null && !handsWereHidden) d.SetControllersHidden(false);
            foreach (var c in hiddenOverlays) if (c != null) c.enabled = true;
            hiddenOverlays.Clear();
#endif
            foreach (var kv in lightBase) if (kv.Key != null) kv.Key.intensity = kv.Value;
            RenderSettings.ambientLight = ambientBase; RenderSettings.reflectionIntensity = reflectBase;
            if (spot != null) { spot.intensity = 0f; spot.enabled = false; }
        }

        /// <summary>A soft light on whatever the beat is about (null = none).</summary>
        void Focus(Vector3 target) { spotOn = true; spotTarget = target; }
        void Focus(Transform t) { if (t != null) Focus(t.position); else spotOn = false; }

        void UpdateLights()
        {
            float dimGoal = dimTarget > 0.01f ? 0.45f : roomGoal;
            roomDim = Mathf.MoveTowards(roomDim, dimGoal, Time.deltaTime / 1.2f);
            foreach (var kv in lightBase) if (kv.Key != null) kv.Key.intensity = kv.Value * roomDim;
            RenderSettings.ambientLight = ambientBase * Mathf.Lerp(1f, 0.6f, (1f - roomDim) / 0.55f);
            RenderSettings.reflectionIntensity = reflectBase * Mathf.Lerp(1f, 0.6f, (1f - roomDim) / 0.55f);
            if (spot != null)
            {
                var cam = Camera.main;
                Vector3 toCam = cam != null ? (cam.transform.position - spotTarget).normalized : Vector3.back;
                Vector3 want = spotTarget + toCam * 0.45f + Vector3.up * 0.45f;
                spot.transform.position = Vector3.Lerp(spot.transform.position, want, 1f - Mathf.Exp(-5f * Time.deltaTime));
                spot.intensity = Mathf.MoveTowards(spot.intensity, spotOn ? 7f : 0f, Time.deltaTime * 8f);
            }
        }

        // ------------------------------------------------------------------ subtitles, mission card and the head-locked UI
        void BuildUi()
        {
            var cam = Camera.main;
            if (uiRoot == null)
            {
                // A screen-space camera canvas: it is drawn on top of everything (controllers and chambers can never cover the subtitles) and
                // always fills the picture, whatever the aspect ratio. The canvas is 1000 units high.
                uiRoot = new GameObject("Intro UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = uiRoot.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 0.3f; canvas.sortingOrder = 100;
                var scaler = uiRoot.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1778f, 1000f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = 1f;
                uiRoot.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();
                rootRt = (RectTransform)uiRoot.transform;
                var rt = rootRt;
                // full-screen dim (mission beat), drawn under the bars, band and card
                dim = BenchUi.Panel(rt, "Dim", Color.black, 0f, 0f, 10f, 10f, false);
                dimRt = dim.rectTransform; Stretch(dimRt, 0f, UiH, true);
                dim.gameObject.SetActive(false);
                // letterbox: 8 % of the height each, never covering content
                topBar = BenchUi.Panel(rt, "Top bar", Color.black, 0f, 0f, 10f, 0f, false).rectTransform;
                bottomBar = BenchUi.Panel(rt, "Bottom bar", Color.black, 0f, UiH, 10f, 0f, false).rectTransform;
                // subtitle: one line on a solid dark band just above the lower bar, nothing is drawn over it
                subBand = new GameObject("Subtitle band", typeof(RectTransform), typeof(Image));
                subBand.transform.SetParent(rt, false);
                subBand.GetComponent<Image>().color = new Color(0.04f, 0.07f, 0.16f, 1f); subBand.GetComponent<Image>().raycastTarget = false;
                Stretch((RectTransform)subBand.transform, UiH - BarH - BandH, BandH, false);
                subtitle = BenchUi.Text((RectTransform)subBand.transform, "Subtitle", "", 56f, Color.white, 0f, 0f, 10f, BandH, TextAlignmentOptions.Center, FontStyles.Normal, true);
                BenchUi.ApplyFont(subtitle, true);
                var srt = subtitle.rectTransform; srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = new Vector2(120f, 10f); srt.offsetMax = new Vector2(-120f, -10f);
                subtitle.textWrappingMode = TextWrappingModes.NoWrap; subtitle.enableAutoSizing = true; subtitle.fontSizeMax = 56f; subtitle.fontSizeMin = 34f;
                subBand.SetActive(false);
                // everything that is not a full-width bar lives in a 16:9 safe area, so nothing is cut off on a wider or narrower screen
                var safeGo = new GameObject("Safe area", typeof(RectTransform), typeof(AspectRatioFitter));
                safeGo.transform.SetParent(rt, false);
                var safe = (RectTransform)safeGo.transform;
                safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one; safe.offsetMin = safe.offsetMax = Vector2.zero;
                var fit = safeGo.GetComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 1778f / 1000f;
                // skip button: small, top right, below the bar
                skipBtn = BenchUi.Button(safe, "Skip", "Skip", 34f, 0f, BarH + 24f, 230f, 72f, Skip, BenchIcons.Lucide("skip-forward"));
                BenchUi.SetColor(skipBtn, new Color(0.10f, 0.14f, 0.26f, 0.92f));
                var skr = (RectTransform)skipBtn.transform; skr.anchorMin = skr.anchorMax = new Vector2(1f, 1f); skr.pivot = new Vector2(1f, 1f); skr.anchoredPosition = new Vector2(-40f, -(BarH + 24f));
                // the one mission card, centred
                startPanel = new GameObject("Mission card", typeof(RectTransform));
                startPanel.transform.SetParent(safe, false);
                var prt = (RectTransform)startPanel.transform;
                prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f); prt.sizeDelta = new Vector2(1100f, 560f); prt.anchoredPosition = Vector2.zero;
                BenchUi.Card(prt, "Card", Color.white, 0f, 0f, 1100f, 560f, 24f);
                BenchUi.Panel(prt, "Accent bar", BenchUi.ButtonBlue, 0f, 0f, 1100f, 14f, false);
                BenchUi.Icon(prt, "Target", BenchIcons.Lucide("target"), 60f, 64f, 76f).color = BenchUi.ButtonBlue;
                BenchUi.Text(prt, "Title", "Your mission", 52f, BenchUi.ButtonBlue, 156f, 70f, 880f, 70f, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                BenchUi.Text(prt, "Question", "Which group stores the fear memory?", 78f, BenchUi.Ink, 60f, 180f, 980f, 190f, TextAlignmentOptions.TopLeft, FontStyles.Bold, true);
                startBtn = BenchUi.Button(prt, "Start", "Start", 44f, 60f, 400f, 300f, 96f, () => startPressed = true, BenchIcons.Lucide("play"));
                BenchUi.Text(prt, "Key", "or press Space", 32f, BenchUi.InkMuted, 390f, 420f, 500f, 56f, TextAlignmentOptions.MidlineLeft);
                startPanel.SetActive(false);
            }
            uiRoot.SetActive(true);
            subtitle.text = "";
            dimAlpha = dimTarget = 0f; ApplyDim();
            SetBars(0f);
        }

        // anchors a panel across the full width at a given y (top-left origin) and height
        static void Stretch(RectTransform rt, float y, float h, bool full)
        {
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(0f, -(y + h)); rt.offsetMax = new Vector2(0f, -y);
            if (full) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
        }

        void ShowStart(bool on) { if (startPanel != null) startPanel.SetActive(on); }

        void SetSubtitleShown(bool on) { if (subBand != null) subBand.SetActive(on); }

        void SetBars(float k)
        {
            bars = k;
            if (topBar == null) return;
            Stretch(topBar, 0f, BarH * k, false);
            Stretch(bottomBar, UiH - BarH * k, BarH * k, false);
            if (skipBtn != null) skipBtn.gameObject.SetActive(k > 0.9f);
        }

        IEnumerator Bars(bool show)
        {
            float from = bars, to = show ? 1f : 0f;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime) { SetBars(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / 0.9f))); yield return null; }
            SetBars(to);
            if (!show) SetSubtitleShown(false);
        }

        /// <summary>One subtitle line. If a recorded voice clip exists for it, the line lasts as long as the clip.</summary>
        IEnumerator Line(string text, float seconds)
        {
            SetSubtitleShown(true);
            FitSubtitle(text);
            AudioClip v = Voice != null && lineIndex < Voice.Length ? Voice[lineIndex] : null;
            lineIndex++;
            if (v != null) { AudioSource.PlayClipAtPoint(v, partner.transform.position, 1f); seconds = Mathf.Max(seconds, v.length + 0.3f); }
            // fade in
            var c = subtitle.color;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { subtitle.color = new Color(1f, 1f, 1f, t / 0.4f); yield return null; }
            subtitle.color = Color.white;
            yield return new WaitForSeconds(Mathf.Max(0f, seconds - 0.4f));
        }

        // one line, as large as possible: the size shrinks (down to 30) when the line would be wider than the picture
        void FitSubtitle(string text)
        {
            subtitle.enableAutoSizing = false; subtitle.fontSize = 56f; subtitle.text = text;
            float avail = Mathf.Max(800f, UiH * (Camera.main != null ? Camera.main.aspect : 1.78f) - 260f);
            float w = subtitle.GetPreferredValues(text, 100000f, 200f).x;
            if (w > avail) subtitle.fontSize = Mathf.Max(30f, 56f * avail / w);
        }

        IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        // ------------------------------------------------------------------ camera (desktop only) and music
        void View(int index, float smooth)
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            var d = FindFirstObjectByType<DemoMode>();
            if (d != null && !UnityEngine.XR.XRSettings.isDeviceActive) { d.ViewSmoothTime = smooth; d.SetView(index); }
#endif
        }

        void ResetViewSpeed()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            var d = FindFirstObjectByType<DemoMode>();
            if (d != null) d.ViewSmoothTime = 0.35f;
#endif
        }

        void StartMusic()
        {
            if (music == null)
            {
                music = gameObject.AddComponent<AudioSource>();
                music.clip = MakePad(); music.loop = true; music.spatialBlend = 0f; music.volume = 0f;
            }
            music.Play();
            StartCoroutine(FadeMusic(0.16f, 2.5f));
        }

        void StopMusic() { if (music != null) StartCoroutine(FadeMusic(0f, 1.5f, true)); }

        IEnumerator FadeMusic(float to, float seconds, bool stopAfter = false)
        {
            float from = music.volume;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { music.volume = Mathf.Lerp(from, to, t / seconds); yield return null; }
            music.volume = to;
            if (stopAfter) music.Stop();
        }

        // a soft, slow pad: three sine notes with a slow swell, 16 seconds, loops without a click (procedurally generated)
        static AudioClip MakePad()
        {
            const int rate = 22050; int n = rate * 16;
            var d = new float[n];
            float[] notes = { 220f, 277.18f, 329.63f, 164.81f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float swell = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 16f * 2f);
                float v = 0f;
                for (int k = 0; k < notes.Length; k++) v += Mathf.Sin(2f * Mathf.PI * notes[k] * t + k) * (k == 3 ? 0.5f : 0.33f);
                d[i] = v * swell * 0.18f;
            }
            var clip = AudioClip.Create("Intro pad (procedural)", n, 1, rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
