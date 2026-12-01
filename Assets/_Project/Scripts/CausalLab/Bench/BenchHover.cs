using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightSwitch
{
    /// <summary>
    /// Hover feedback for a grabbable or pokeable bench object: while a ray or a hand hovers over it (or holds it) it grows a little and gets a soft
    /// blue glow on the listed parts. Interaction feedback only: it fades away again, so resting things never glow.
    /// </summary>
    public class BenchHover : MonoBehaviour
    {
        public float scaleUp = 1.07f;
        public Renderer[] glowParts;
        XRBaseInteractable it;
        Vector3 baseScale; float t;
        static readonly Color Glow = new Color(0.20f, 0.45f, 1f);

        void Awake()
        {
            it = GetComponent<XRBaseInteractable>();
            baseScale = transform.localScale;
        }

        void Update()
        {
            if (it == null) return;
            float goal = it.isHovered || it.isSelected ? 1f : 0f;
            float next = Mathf.MoveTowards(t, goal, Time.deltaTime * 9f);
            if (Mathf.Approximately(next, t) && (t == 0f || t == 1f)) return;
            t = next;
            transform.localScale = baseScale * Mathf.Lerp(1f, scaleUp, t);
            if (glowParts != null) foreach (var r in glowParts) BenchGlow.Emit(r, Glow * (t * 0.7f));
        }

        public static BenchHover Add(GameObject go, float scaleUp, params string[] partNames)
        {
            if (go == null || go.GetComponent<XRBaseInteractable>() == null) return null;
            var h = go.GetComponent<BenchHover>() ?? go.AddComponent<BenchHover>();
            h.scaleUp = scaleUp;
            var parts = new List<Renderer>();
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var n in partNames) if (r.name == n) parts.Add(r);
            h.glowParts = parts.ToArray();
            return h;
        }
    }

    /// <summary>A world-space UI button that grows a little when pointed at and presses in (smaller) while it is pressed.</summary>
    public class BenchButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        Vector3 baseScale = Vector3.one; bool over, down; float cur = 1f;
        Selectable sel;

        void Awake() { baseScale = transform.localScale; sel = GetComponent<Selectable>(); }
        public void OnPointerEnter(PointerEventData e) { over = true; }
        public void OnPointerExit(PointerEventData e) { over = false; down = false; }
        public void OnPointerDown(PointerEventData e) { down = true; }
        public void OnPointerUp(PointerEventData e) { down = false; }

        void Update()
        {
            bool live = sel == null || sel.interactable;
            float goal = !live ? 1f : down ? 0.93f : over ? 1.05f : 1f;
            cur = Mathf.MoveTowards(cur, goal, Time.unscaledDeltaTime * 6f);
            transform.localScale = baseScale * cur;
        }

        void OnDisable() { over = down = false; cur = 1f; transform.localScale = baseScale; }
    }

    /// <summary>Small procedural sounds for the bench (no audio files).</summary>
    public static class BenchSound
    {
        static AudioClip snap, tick;

        static AudioClip Make(string name, float seconds, System.Func<float, float> f)
        {
            const int rate = 44100; int n = (int)(rate * seconds);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = f(i / (float)rate);
            var c = AudioClip.Create(name, n, 1, rate, false); c.SetData(d, 0); return c;
        }

        /// <summary>A short wooden "click" when a card snaps into the slot.</summary>
        public static AudioClip Snap => snap != null ? snap : snap = Make("Snap (procedural)", 0.16f,
            t => (Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 1040f * t) * 0.3f) * Mathf.Exp(-t * 38f) * 0.5f * Mathf.Clamp01(t / 0.002f));

        /// <summary>A very soft tick (UI buttons, near the slot).</summary>
        public static AudioClip Tick => tick != null ? tick : tick = Make("Tick (procedural)", 0.06f,
            t => Mathf.Sin(2f * Mathf.PI * 1500f * t) * Mathf.Exp(-t * 80f) * 0.25f * Mathf.Clamp01(t / 0.001f));

        public static void PlayAt(AudioClip clip, Vector3 pos, float volume = 0.6f)
        {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, pos, volume);
        }
    }
}
