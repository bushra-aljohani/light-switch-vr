// Demo Mode: keyboard shortcuts, an on-screen key hint, a 60-second autoplay for recording the demo video,
// and a slow camera move. For the Editor and desktop builds only. In headset (Android/Quest) builds the code is
// compiled out, and on a desktop build with a headset attached it switches itself off.
//
// Pattern for every scene: make a small subclass (see Neuron/NeuronDemoMode.cs), put it on one object in the scene,
// and add the scene's own keys in OnKey() and its timeline in Autoplay().
//   P  = start / stop the 60-second autoplay      F1 = hide / show the key hint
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
        /// <summary>The 60-second timeline. Use yield return Wait(seconds). Called by P.</summary>
        protected abstract IEnumerator Autoplay();
        /// <summary>Scene keys, called every frame while autoplay is NOT running.</summary>
        protected abstract void OnKey(Keyboard kb);
        /// <summary>Put the scene back (lights off, counters as before) when autoplay stops or ends.</summary>
        protected virtual void OnAutoplayEnd() { }

        /// <summary>Seconds since autoplay started (0 when not running). Handy for tests.</summary>
        public float AutoplayTime { get; private set; }
        public bool IsAutoplaying => autoplay != null;

        Coroutine autoplay, mover;
        GameObject hintRoot;
        bool hintVisible = true;
        Vector3 rigPos; Quaternion rigRot;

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
            if (kb.f1Key.wasPressedThisFrame) { hintVisible = !hintVisible; RefreshHint(); }
            if (kb.pKey.wasPressedThisFrame) { if (autoplay != null) StopAutoplay(); else StartAutoplay(); }
            if (autoplay == null) OnKey(kb);
        }

        void StartAutoplay()
        {
            if (cameraRig != null) { rigPos = cameraRig.position; rigRot = cameraRig.rotation; }
            AutoplayTime = 0f;
            RefreshHint();
            autoplay = StartCoroutine(RunAutoplay());
            if (cameraRig != null) mover = StartCoroutine(MoveCamera());
        }

        void StopAutoplay()
        {
            if (autoplay != null) StopCoroutine(autoplay);
            if (mover != null) StopCoroutine(mover);
            autoplay = null; mover = null;
            if (cameraRig != null) cameraRig.SetPositionAndRotation(rigPos, rigRot);
            OnAutoplayEnd();
            AutoplayTime = 0f;
            RefreshHint();
        }

        IEnumerator RunAutoplay()
        {
            yield return Autoplay();
            StopAutoplay();
        }

        /// <summary>A slow, gentle dolly: forward and a little to the right, with a slight turn, easing in and out.</summary>
        IEnumerator MoveCamera()
        {
            Vector3 delta = rigRot * new Vector3(0.30f, 0f, 0.45f);
            float yaw = -6f;
            float t = 0f;
            while (t < AutoplaySeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / AutoplaySeconds));
                cameraRig.SetPositionAndRotation(rigPos + delta * k, rigRot * Quaternion.Euler(0f, yaw * k, 0f));
                yield return null;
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
            prt.sizeDelta = new Vector2(980f, 64f);

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(panel.transform, false);
            var t = textGo.AddComponent<TextMeshProUGUI>();
            t.text = HintText;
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
