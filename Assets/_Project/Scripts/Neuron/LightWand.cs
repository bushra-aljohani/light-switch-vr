using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightSwitch
{
    /// <summary>
    /// The light wand. Grab it (grip), then hold the trigger to shine blue light. While the light is on it
    /// sends pulses at "pulsesPerSecond". A pulse only counts if the beam really hits the neuron: aim away
    /// and nothing happens (that is the causal test). The beam brightness only softly follows each pulse
    /// (no hard on/off strobe), which is kinder on the eyes at 20-30 pulses per second.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class LightWand : MonoBehaviour
    {
        [SerializeField] Transform tip;                 // beam starts here, points along tip.forward
        [SerializeField] Renderer tipRenderer;          // glows blue while the light is on
        [SerializeField] Renderer beamRenderer;         // translucent cone, stretched to the hit point
        [SerializeField] float range = 14f;
        [SerializeField] float beamRadius = 0.12f;

        public float pulsesPerSecond = 10f;

        /// <summary>Raised for every pulse. Argument: true if the beam is on the neuron.</summary>
        public event Action<bool> Pulse;

        static readonly int ActiveId = Shader.PropertyToID("_Active");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        XRGrabInteractable grab;
        MaterialPropertyBlock tipBlock, beamBlock;
        readonly RaycastHit[] hits = new RaycastHit[12];
        ILightTarget target;
        bool lightOn;
        float timer, flash, beamLength;

        public bool IsLightOn => lightOn;
        /// <summary>What the beam is on right now (the neuron, the channel, ...), or null.</summary>
        public ILightTarget Target => target;
        public Transform Tip => tip;

        bool tinted; Color tintTip, tintBeam;
        static readonly int ActiveColorId = Shader.PropertyToID("_ActiveColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int RimColorId = Shader.PropertyToID("_RimColor");

        /// <summary>Colour the light (the Causal Lab uses amber for the silencing light). Null goes back to the material's blue.</summary>
        public void SetTint(Color? colour)
        {
            tinted = colour.HasValue;
            if (!tinted) { if (tipRenderer != null) tipRenderer.SetPropertyBlock(null); if (beamRenderer != null) beamRenderer.SetPropertyBlock(null); return; }
            tintTip = colour.Value * 4f; tintBeam = colour.Value * 2.2f;
        }

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            tipBlock = new MaterialPropertyBlock();
            beamBlock = new MaterialPropertyBlock();
            if (beamRenderer != null) beamRenderer.enabled = false;
        }

        void OnEnable()
        {
            grab.activated.AddListener(OnActivated);
            grab.deactivated.AddListener(OnDeactivated);
            grab.selectExited.AddListener(OnReleased);
        }

        void OnDisable()
        {
            grab.activated.RemoveListener(OnActivated);
            grab.deactivated.RemoveListener(OnDeactivated);
            grab.selectExited.RemoveListener(OnReleased);
            SetLight(false);
        }

        void OnActivated(ActivateEventArgs _) => SetLight(true);
        void OnDeactivated(DeactivateEventArgs _) => SetLight(false);
        void OnReleased(SelectExitEventArgs _) => SetLight(false);

        /// <summary>Switch the light on or off (also callable from other scripts or tests).</summary>
        public void SetLight(bool on)
        {
            if (lightOn == on) return;
            lightOn = on;
            timer = 0f;
            if (!on) SetTarget(null);
            if (beamRenderer != null) beamRenderer.enabled = on;
            if (on)
            {
                FindTarget();           // know what the beam hits before the first pulse
                DoPulse();              // first pulse right away
            }
        }

        void Update()
        {
            if (lightOn)
            {
                FindTarget();
                float period = 1f / Mathf.Max(1f, pulsesPerSecond);
                timer += Time.deltaTime;
                while (timer >= period)
                {
                    timer -= period;
                    DoPulse();
                }
            }
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 8f);
            UpdateVisuals();
        }

        /// <summary>
        /// Vibrate the controller that is holding the wand. (A grabbed wand is not a child of the controller, so the
        /// hand is found through the grab interactor.) Returns false if nobody holds it or the device has no haptics.
        /// </summary>
        public bool Buzz(float amplitude, float duration)
        {
            if (grab == null || !grab.isSelected) return false;
            var holder = grab.firstInteractorSelecting as Component;
            return holder != null && HapticsHelper.Pulse(holder, amplitude, duration);
        }

        void DoPulse()
        {
            flash = 1f;
            Pulse?.Invoke(target != null);
        }

        // Nearest thing in front of the tip: if it is the neuron, the neuron is lit; anything else blocks the light.
        void FindTarget()
        {
            Vector3 origin = tip.position;
            Vector3 dir = tip.forward;
            int n = Physics.SphereCastNonAlloc(origin, beamRadius, dir, hits, range, ~0, QueryTriggerInteraction.Collide);
            float best = range;
            ILightTarget found = null;
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                if (h.collider.transform.IsChildOf(transform)) continue;        // the wand itself
                if (h.distance > best) continue;
                best = h.distance;
                found = h.collider.GetComponentInParent<ILightTarget>();
            }
            beamLength = Mathf.Max(0.2f, best);
            SetTarget(found);
        }

        void SetTarget(ILightTarget cell)
        {
            if (cell == target) return;
            if (target != null) target.SetIlluminated(false);
            target = cell;
            if (target != null) target.SetIlluminated(true);
        }

        void UpdateVisuals()
        {
            if (tipRenderer != null)
            {
                tipRenderer.GetPropertyBlock(tipBlock);
                tipBlock.SetFloat(ActiveId, lightOn ? 0.75f + 0.25f * flash : 0f);
                if (tinted) tipBlock.SetColor(ActiveColorId, tintTip);
                tipRenderer.SetPropertyBlock(tipBlock);
            }
            if (beamRenderer != null && lightOn)
            {
                beamRenderer.transform.localScale = new Vector3(1f, 1f, beamLength);
                beamRenderer.GetPropertyBlock(beamBlock);
                beamBlock.SetFloat(AlphaId, 0.10f + 0.12f * flash);              // soft modulation, never a hard strobe
                if (tinted) { beamBlock.SetColor(BaseColorId, tintBeam); beamBlock.SetColor(RimColorId, tintBeam); }
                beamRenderer.SetPropertyBlock(beamBlock);
            }
        }
    }
}
