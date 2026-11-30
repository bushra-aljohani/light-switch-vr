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

        GameObject uiRoot, startPanel, cardsRoot;
        RectTransform bottomBar, topBar;
        TMP_Text subtitle;
        Button skipBtn, startBtn;
        AudioSource music;
        Coroutine routine;
        bool startPressed;
        int lineIndex;
        float bars;                       // 0 = hidden, 1 = fully in
        const float BarHeight = 170f, UiW = 2300f, UiH = 1300f, UiDist = 0.55f;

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
            StartMusic();
            yield return Bars(true);

            // Beat 1: the lab
            View(3, 2.2f);
            partner.OrbOffset = new Vector3(-1.9f, 0.9f, -1.6f);
            yield return Wait(0.8f);
            StartCoroutine(FlyOrbIn(4.0f));
            yield return Wait(2.4f);
            AudioSource.PlayClipAtPoint(BenchPartner.Chime, partner.transform.position + Vector3.up * 0.4f, 0.6f);
            yield return Line("Hi! I'm your lab partner. Welcome to the lab.", 5.0f, true);

            // Beat 2: the story of the mouse
            View(1, 1.6f);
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

            // Beat 3: the mystery
            View(0, 1.6f);
            yield return Wait(0.8f);
            StartCoroutine(LightGroupsOneByOne());
            yield return Line("Inside its brain, four groups of cells. One of them stores the fear memory.", 7.5f);

            // Beat 4: the suspects
            StartCoroutine(RoleCards());
            yield return Wait(4.2f);
            yield return Line("Each group has one job.", 3.0f);
            yield return Line("But we don't know which letter does which.", 4.5f);
            yield return Line(BenchPartner.WiringLine, 4.5f);
            yield return DismissCards();

            // Beat 5: the tools
            View(1, 1.6f);
            yield return Wait(0.8f);
            guide.Suspend(true, guide.DialAnchor);
            yield return Line("Blue turns a group on. Amber turns it off.", 4.0f);
            guide.Suspend(true, guide.ControlAnchor);
            yield return Line("This mouse never learned fear. Compare with it.", 4.2f);
            guide.Suspend(true, guide.SlotAnchor);
            yield return Line("Predict before each test.", 3.0f);
            guide.Suspend(true, guide.WandAnchor);
            yield return Line("Aim and fire.", 2.6f);
            guide.Suspend(true, null);

            // Beat 6: the mission
            View(0, 1.6f);
            yield return Wait(0.6f);
            ShowStart(true);
            startPressed = false;
            yield return Line("You are the scientist now. Find out: which group stores the fear memory?", 0.1f);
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
                BenchUi.Panel(rt, "Outline", new Color(0.5f, 0.82f, 0.98f), 0f, 0f, 380f, 230f);
                BenchUi.Panel(rt, "Card", Color.white, 5f, 5f, 370f, 220f);
                BenchUi.Text(rt, "Name", BenchRoles.Names[i], 50f, BenchUi.Ink, 18f, 18f, 344f, 70f, TextAlignmentOptions.TopLeft, FontStyles.Bold, true);
                BenchUi.Text(rt, "Job", BenchRoles.Jobs[i], 38f, BenchUi.InkMuted, 18f, 96f, 344f, 110f, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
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
            if (cardsRoot != null) { Destroy(cardsRoot); cardsRoot = null; }
            partner.OrbOffset = Vector3.zero;
            foreach (var l in BenchRoles.Letters) { var n = circuit.Node(lab.Model.IdOfLetter(l)); if (n != null) n.FadeOut(); }
            if (bell != null) bell.SetOn(lab.Model.ToneOn);
            monitor.ResetMice();
            guide.Suspend(false);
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

        // The head-locked UI always fills exactly the camera's field of view (the desktop views change it), so the bars sit at the screen edges.
        void LateUpdate()
        {
            if (uiRoot == null || !uiRoot.activeSelf) return;
            var cam = Camera.main;
            if (cam == null) return;
            float height = 2f * UiDist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float scale = height / UiH;
            uiRoot.transform.localScale = Vector3.one * scale;
        }

        // ------------------------------------------------------------------ subtitles and the head-locked UI
        void BuildUi()
        {
            var cam = Camera.main;
            if (uiRoot == null)
            {
                uiRoot = new GameObject("Intro UI", typeof(RectTransform));
                if (cam != null) uiRoot.transform.SetParent(cam.transform, false);
                uiRoot.transform.localPosition = new Vector3(0f, 0f, UiDist);
                uiRoot.transform.localRotation = Quaternion.identity;
                var rt = BenchUi.World(uiRoot, UiW, UiH, 0.00066f);
                topBar = BenchUi.Panel(rt, "Top bar", Color.black, 0f, 0f, UiW, 0f, false).rectTransform;
                bottomBar = BenchUi.Panel(rt, "Bottom bar", Color.black, 0f, UiH, UiW, 0f, false).rectTransform;
                subtitle = BenchUi.Text(rt, "Subtitle", "", 62f, Color.white, 120f, UiH - BarHeight + 10f, UiW - 240f, BarHeight - 20f,
                                        TextAlignmentOptions.Center, FontStyles.Bold, true);
                skipBtn = BenchUi.Button(rt, "Skip", "Skip (Space)", 36f, UiW - 380f, 40f, 340f, 84f, Skip);
                BenchUi.SetColor(skipBtn, new Color(0.25f, 0.3f, 0.38f, 0.95f));
                startPanel = new GameObject("Start", typeof(RectTransform));
                startPanel.transform.SetParent(rt, false);
                BenchUi.Place((RectTransform)startPanel.transform, 0f, 0f, UiW, UiH);
                startBtn = BenchUi.Button((RectTransform)startPanel.transform, "Start", "Start", 90f, UiW / 2f - 330f, UiH / 2f - 60f, 660f, 190f, () => startPressed = true);
                startPanel.SetActive(false);
            }
            uiRoot.SetActive(true);
            subtitle.text = "";
            SetBars(0f);
        }

        void ShowStart(bool on) { if (startPanel != null) startPanel.SetActive(on); }

        void SetBars(float k)
        {
            bars = k;
            if (topBar == null) return;
            BenchUi.Place(topBar, 0f, 0f, UiW, BarHeight * k);
            BenchUi.Place(bottomBar, 0f, UiH - BarHeight * k, UiW, BarHeight * k);
            if (skipBtn != null) skipBtn.gameObject.SetActive(k > 0.9f);
        }

        IEnumerator Bars(bool show)
        {
            float from = bars, to = show ? 1f : 0f;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime) { SetBars(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / 0.9f))); yield return null; }
            SetBars(to);
        }

        /// <summary>One subtitle line. If a recorded voice clip exists for it, the line lasts as long as the clip.</summary>
        IEnumerator Line(string text, float seconds, bool alsoInBubble = false)
        {
            subtitle.text = text;
            if (alsoInBubble) partner.Speak(text);
            AudioClip v = Voice != null && lineIndex < Voice.Length ? Voice[lineIndex] : null;
            lineIndex++;
            if (v != null) { AudioSource.PlayClipAtPoint(v, partner.transform.position, 1f); seconds = Mathf.Max(seconds, v.length + 0.3f); }
            // fade in
            var c = subtitle.color;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { subtitle.color = new Color(1f, 1f, 1f, t / 0.4f); yield return null; }
            subtitle.color = Color.white;
            yield return new WaitForSeconds(Mathf.Max(0f, seconds - 0.4f));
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
