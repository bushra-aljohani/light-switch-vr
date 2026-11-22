using System;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// The channelrhodopsin-2 channel in its membrane patch (Nagel 2003). Blue light on it opens the two halves; positive
    /// ions flow in and make an inward current; light off and it closes again.
    /// Simplified kinetics: the gate opens fast (about 0.12 s here, much slower than in a cell so you can watch it),
    /// closes more slowly, and under steady light the current first peaks and then settles lower (desensitisation).
    /// Simplified educational model.
    /// </summary>
    public class GateChannel : MonoBehaviour, ILightTarget
    {
        [Header("Parts (set by the scene builder)")]
        [SerializeField] Transform halfPosX;             // Channel_Half_PosX (sits at +X)
        [SerializeField] Transform halfNegX;             // Channel_Half_NegX (sits at -X)
        [SerializeField] Renderer[] halfRenderers;
        [SerializeField] IonStream ions;

        [Header("Kinetics (seconds)")]
        [SerializeField] float openTau = 0.12f;
        [SerializeField] float closeTau = 0.35f;
        [SerializeField] float desensitiseTau = 2.2f;
        [SerializeField] float recoverTau = 3.0f;
        [Range(0f, 1f)] [SerializeField] float steadyFraction = 0.7f;
        [SerializeField] float slideDistance = 0.17f;    // each half slides this far apart (patch units)
        [SerializeField] float seam = 0.012f;            // gap between the halves when closed

        static readonly int ActiveId = Shader.PropertyToID("_Active");

        float open;          // 0 closed .. 1 fully open (the gate)
        float desens = 1f;   // 1 = not desensitised
        bool lit, wasOpen;
        MaterialPropertyBlock block;

        /// <summary>Raised when the gate passes half open (up) or half closed (down).</summary>
        public event Action Opened, Closed;

        public bool IsLit => lit;
        /// <summary>0..1 how far the halves have slid apart.</summary>
        public float OpenFraction => open;
        /// <summary>0..1 size of the inward current (peaks, then settles lower under steady light).</summary>
        public float Current => open * desens;
        public bool IsOpen => open > 0.5f;
        public Vector3 CentrePosition => transform.position;

        void Awake()
        {
            block = new MaterialPropertyBlock();
        }

        public void SetIlluminated(bool value) => lit = value;

        /// <summary>Close at once and forget the history (Demo Mode reset).</summary>
        public void ResetInstantly()
        {
            lit = false; open = 0f; desens = 1f; wasOpen = false;
            Apply();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float target = lit ? 1f : 0f;
            float tau = lit ? openTau : closeTau;
            open += (target - open) * (1f - Mathf.Exp(-dt / tau));
            if (lit && open > 0.5f) desens += (steadyFraction - desens) * (1f - Mathf.Exp(-dt / desensitiseTau));
            else if (!lit) desens += (1f - desens) * (1f - Mathf.Exp(-dt / recoverTau));

            bool isOpen = open > 0.5f;
            if (isOpen && !wasOpen) Opened?.Invoke();
            else if (!isOpen && wasOpen) Closed?.Invoke();
            wasOpen = isOpen;

            Apply();
        }

        void Apply()
        {
            float gap = seam + slideDistance * Mathf.SmoothStep(0f, 1f, open);
            if (halfPosX != null) { var p = halfPosX.localPosition; p.x = gap; halfPosX.localPosition = p; }
            if (halfNegX != null) { var p = halfNegX.localPosition; p.x = -gap; halfNegX.localPosition = p; }
            if (ions != null) ions.SetFlow(Current);
            if (halfRenderers != null)
                foreach (var r in halfRenderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(block);
                    block.SetFloat(ActiveId, 0.55f * open);          // the channel only glows while light has it open
                    r.SetPropertyBlock(block);
                }
        }
    }
}
