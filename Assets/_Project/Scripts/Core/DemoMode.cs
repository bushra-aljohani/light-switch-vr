// Demo Mode: keyboard shortcuts, an on-screen key hint, a 60-second autoplay for recording the demo video,
// and a slow camera move. For the Editor and desktop builds only. In headset (Android/Quest) builds the code is
// compiled out, and on a desktop build with a headset attached it switches itself off.
//
// Pattern for every scene: make a small subclass (see Neuron/NeuronDemoMode.cs), put it on one object in the scene,
// and add the scene's own keys in OnKey() and its timeline in Autoplay().
//   P  = start / stop the 60-second autoplay      F1 = hide / show the key hint
//   Keys must not clash with the XR Interaction Simulator (it uses W A S D Q E, Z X C V, H, R, Y, 0, 9, [ ], Tab, Space, Shift, arrows, `).
//   Safe keys: B F G J K L M N O P T U I, digits 1-8, Enter, F1-F12. F4 = reset / restart in every scene.
//   F2 = next camera view (wide / close views, see Views)      F3 = hide / show the simulator's controllers (autoplay hides them)
#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LightSwitch
{
    public abstract class DemoMode : MonoBehaviour
    {
        [Tooltip("The XR rig root. Moved very slowly during autoplay (desktop recording only), then put back.")]
        [SerializeField] protected Transform cameraRig;

        protected const float AutoplaySeconds = 60f;

        /// <summary>Text of the on-screen hint (keep it to one or two short lines).</summary>
        protected abstract string HintText { get; }
        /// <summary>The standard keys appended to every hint. A scene can change it (the lab bench says F2 resets the view).</summary>
        protected virtual string HintSuffix => "   F1 hide hint   F2 camera view   F3 hide hands";
        /// <summary>True: F2 always goes back to the first (wide) view instead of stepping through the views.</summary>
        protected virtual bool F2Resets => false;
        /// <summary>Seconds the camera takes to move to a view (the story intro makes it slower).</summary>
        public float ViewSmoothTime = 0.35f;
        TMP_Text hintLabel;
        /// <summary>The 60-second timeline. Use yield return Wait(seconds). Called by P.</summary>
        protected abstract IEnumerator Autoplay();
        /// <summary>Scene keys, called every frame while autoplay is NOT running.</summary>
        protected abstract void OnKey(Keyboard kb);
        /// <summary>Put the scene back (lights off, counters as before) when autoplay stops or ends.</summary>
        protected virtual void OnAutoplayEnd() { }

        /// <summary>Seconds since autoplay started (0 when not running). Handy for tests.</summary>
        public float AutoplayTime { get; private set; }
        public bool IsAutoplaying => autoplay != null;

        // ---- camera views (desktop only). F2 cycles through them. View 0 is always the normal wide view.
        public struct CamView
        {
            public string name; public float yaw, pitch, fov;     // yaw right / pitch down in degrees; fov 0 = keep the normal field of view
            public CamView(string name, float yaw, float pitch, float fov) { this.name = name; this.yaw = yaw; this.pitch = pitch; this.fov = fov; }
        }

        /// <summary>Camera views for this scene. The first must be the wide view (0, 0, 0). Close views make panel text readable in a small Game view.</summary>
        protected virtual CamView[] Views => new[] { new CamView("Wide", 0f, 0f, 0f), new CamView("Close", 0f, 0f, 40f) };
        public int ViewIndex { get; private set; }
        public string ViewName => Views[Mathf.Clamp(ViewIndex, 0, Views.Length - 1)].name;

        Coroutine autoplay;
        GameObject hintRoot;
        bool hintVisible = true;

        // camera control state: the base pose is the rig as it was when a close view (or autoplay) took over
        bool haveBase;
        Vector3 basePos, baseCamWorld, baseCamLocal; Quaternion baseRot; float baseFov;
        float curYaw, curPitch, curFov, vYaw, vPitch, vFov, tgtYaw, tgtPitch, tgtFov;

        // simulated controllers (hidden while recording, F3 toggles)
        readonly System.Collections.Generic.List<Renderer> hiddenRenderers = new System.Collections.Generic.List<Renderer>();
        readonly System.Collections.Generic.List<Behaviour> hiddenBehaviours = new System.Collections.Generic.List<Behaviour>();
        readonly System.Collections.Generic.List<GameObject> hiddenObjects = new System.Collections.Generic.List<GameObject>();
        public bool ControllersHidden { get; private set; }

        protected virtual void Awake()
        {
            if (UnityEngine.XR.XRSettings.isDeviceActive) { enabled = false; return; }   // real headset: Demo Mode off
            BuildHint();
        }

        protected virtual void OnDestroy()
        {
            if (hintRoot != null) Destroy(hintRoot);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (KeysBlocked) return;                                  // a text box has the keyboard (the bench question box)
            if (kb.f1Key.wasPressedThisFrame || AltKey(kb, 1)) { hintVisible = !hintVisible; RefreshHint(); }
            if ((kb.f2Key.wasPressedThisFrame || AltKey(kb, 2)) && autoplay == null) SetView(F2Resets ? 0 : (ViewIndex + 1) % Views.Length);
            if (hintLabel != null) { string want = HintText + HintSuffix; if (hintLabel.text != want) hintLabel.text = want; }
            if ((kb.f3Key.wasPressedThisFrame || AltKey(kb, 3)) && autoplay == null) ToggleHands();
            if (kb.pKey.wasPressedThisFrame) { if (autoplay != null) StopAutoplay(); else StartAutoplay(); }
            if (autoplay == null) OnKey(kb);
        }

        /// <summary>True while a text box has the keyboard: no Demo Mode key is read.</summary>
        protected virtual bool KeysBlocked => false;
        /// <summary>A second key for F1 (1), F2 (2) and F3 (3), for keyboards where the F row needs the Fn key. Default: none.</summary>
        protected virtual bool AltKey(Keyboard kb, int n) => false;

        /// <summary>F3. Default: hide / show the simulated controllers. A scene can change what F3 does (the lab bench hides only the models).</summary>
        protected virtual void ToggleHands() { SetControllersHidden(!ControllersHidden); }

        void StartAutoplay()
        {
            AutoplayTime = 0f;
            RefreshHint();
            SetControllersHidden(true);                       // the recording shows the scene, not the simulated hands
            SetView(Views.Length > 1 ? 1 : 0, true);          // recordings start in the first close view
            autoplay = StartCoroutine(RunAutoplay());
        }

        void StopAutoplay()
        {
            if (autoplay != null) StopCoroutine(autoplay);
            autoplay = null;
            SetControllersHidden(false);
            SetView(0, true);
            OnAutoplayEnd();
            AutoplayTime = 0f;
            RefreshHint();
        }

        IEnumerator RunAutoplay()
        {
            yield return Autoplay();
            StopAutoplay();
        }

        // ------------------------------------------------------------------ camera views
        /// <summary>Let an explicit navigation action take ownership of the desktop rig.</summary>
        public void ReleaseCameraView() { haveBase = false; }

        /// <summary>Move the desktop camera to a view (smoothly, or at once). Safe to call from Autoplay.</summary>
        public void SetView(int index, bool immediate = false)
        {
            if (!Application.isPlaying) return;               // never move the rig or hide objects in Edit mode (it would change the scene)
            var views = Views;
            ViewIndex = Mathf.Clamp(index, 0, views.Length - 1);
            var cam = Camera.main;
            if (cameraRig == null || cam == null) return;
            if (!haveBase)
            {
                haveBase = true;
                basePos = cameraRig.position; baseRot = cameraRig.rotation;
                baseCamWorld = cam.transform.position;
                baseCamLocal = Quaternion.Inverse(baseRot) * (baseCamWorld - basePos);
                baseFov = cam.fieldOfView;
                curYaw = curPitch = 0f; curFov = baseFov;
            }
            var v = views[ViewIndex];
            tgtYaw = v.yaw; tgtPitch = v.pitch; tgtFov = v.fov > 0f ? v.fov : baseFov;
            if (immediate) { curYaw = tgtYaw; curPitch = tgtPitch; curFov = tgtFov; vYaw = vPitch = vFov = 0f; }
            ApplyView();
        }

        void LateUpdate()
        {
            if (!haveBase) return;
            float t = Mathf.Max(0.02f, ViewSmoothTime);
            curYaw = Mathf.SmoothDampAngle(curYaw, tgtYaw, ref vYaw, t);
            curPitch = Mathf.SmoothDampAngle(curPitch, tgtPitch, ref vPitch, t);
            curFov = Mathf.SmoothDamp(curFov, tgtFov, ref vFov, t);
            ApplyView();
        }

        void ApplyView()
        {
            var cam = Camera.main;
            if (!haveBase || cameraRig == null || cam == null) return;
            // very slow drift while recording, so the shot is never completely still
            float k = autoplay != null ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(AutoplayTime / AutoplaySeconds)) : 0f;
            var rot = baseRot * Quaternion.Euler(curPitch, curYaw - 3f * k, 0f);
            var pos = baseCamWorld - rot * baseCamLocal + baseRot * new Vector3(0.10f, 0f, 0.15f) * k;   // turn about the head, not the floor
            cameraRig.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = curFov;
            bool wide = ViewIndex == 0 && autoplay == null;
            if (wide && Mathf.Abs(curYaw) < 0.05f && Mathf.Abs(curPitch) < 0.05f && Mathf.Abs(curFov - baseFov) < 0.05f)
            {
                cameraRig.SetPositionAndRotation(basePos, baseRot);      // back to normal: let go of the rig so teleporting works again
                cam.fieldOfView = baseFov;
                haveBase = false;
            }
        }

        // ------------------------------------------------------------------ simulated controllers
        /// <summary>
        /// Hide or show the simulator's controller models, rays and reticles. They sit about 0.3 m from the camera and can cover
        /// the scene (a big grey shape in a screenshot). Interaction still works while hidden.
        /// </summary>
        public void SetControllersHidden(bool hide)
        {
            if (!Application.isPlaying || hide == ControllersHidden) return;
            ControllersHidden = hide;
            if (hide)
            {
                foreach (var n in new[] { "Left Controller", "Right Controller" })
                {
                    var go = GameObject.Find(n);
                    if (go == null) continue;
                    // the rays are LineRenderers that the interactors switch back on every frame, so their objects are switched off instead
                    foreach (var lr in go.GetComponentsInChildren<LineRenderer>(false)) { hiddenObjects.Add(lr.gameObject); lr.gameObject.SetActive(false); }
                    foreach (var r in go.GetComponentsInChildren<Renderer>(false)) if (r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
                    foreach (var b in go.GetComponentsInChildren<Behaviour>(false))
                        if (b.enabled && (b.GetType().Name.Contains("LineVisual") || b.GetType().Name.Contains("Reticle"))) { b.enabled = false; hiddenBehaviours.Add(b); }
                }
            }
            else
            {
                foreach (var r in hiddenRenderers) if (r != null) r.enabled = true;
                foreach (var b in hiddenBehaviours) if (b != null) b.enabled = true;
                foreach (var o in hiddenObjects) if (o != null) o.SetActive(true);
                hiddenRenderers.Clear(); hiddenBehaviours.Clear(); hiddenObjects.Clear();
            }
        }

        /// <summary>Wait that also keeps AutoplayTime up to date.</summary>
        protected IEnumerator Wait(float seconds)
        {
            float end = AutoplayTime + seconds;
            while (AutoplayTime < end) { AutoplayTime += Time.deltaTime; yield return null; }
        }

        // ---- on-screen hint (screen-space overlay: shows in the Game view, not in a headset)
        void BuildHint()
        {
            hintRoot = new GameObject("Demo Mode Hint", typeof(RectTransform));
            var canvas = hintRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = hintRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(hintRoot.transform, false);
            var img = panel.GetComponent<Image>();
            img.color = new Color(0.01f, 0.03f, 0.07f, 0.72f);
            img.raycastTarget = false;
            var prt = (RectTransform)panel.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0f, 0f);
            prt.pivot = new Vector2(0f, 0f);
            prt.anchoredPosition = new Vector2(16f, 16f);
            prt.sizeDelta = new Vector2(1500f, 76f);

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(panel.transform, false);
            var t = textGo.AddComponent<TextMeshProUGUI>();
            t.text = HintText + HintSuffix; hintLabel = t;
            t.fontSize = 22;
            t.color = new Color(0.75f, 0.92f, 1f);
            t.alignment = TextAlignmentOptions.Left;
            t.raycastTarget = false;
            var trt = (RectTransform)textGo.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16f, 4f); trt.offsetMax = new Vector2(-16f, -4f);
            RefreshHint();
        }

        void RefreshHint()
        {
            if (hintRoot != null) hintRoot.SetActive(hintVisible && autoplay == null);   // hidden while recording
        }
    }
}
#else
namespace LightSwitch
{
    // Headset builds: Demo Mode does not exist. Empty stand-in so scenes that reference it still load.
    public abstract class DemoMode : UnityEngine.MonoBehaviour { }
}
#endif
