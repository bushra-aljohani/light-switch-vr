using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightSwitch
{
    /// <summary>A prediction card ("Freeze" / "No freeze"): a grabbable card that falls onto the bench when dropped and goes back home after a test.</summary>
    public class BenchCard : MonoBehaviour
    {
        public bool freeze;
        public XRGrabInteractable Grab { get; private set; }
        public event Action<BenchCard> Activated;       // trigger while holding: drop it into the slot (also for the simulator)
        /// <summary>The hand that held the card last (for the haptic pulse when it snaps into the slot).</summary>
        public Component LastHand { get; private set; }
        public float LastHandTime { get; private set; } = -99f;
        Rigidbody rb;
        Vector3 homePos; Quaternion homeRot;

        void Awake()
        {
            Grab = GetComponent<XRGrabInteractable>();
            rb = GetComponent<Rigidbody>();
            homePos = transform.position; homeRot = transform.rotation;
            Grab.activated.AddListener(_ => Activated?.Invoke(this));
            Grab.selectEntered.AddListener(a => { if (a.interactorObject is Component c && !(c is XRSocketInteractor)) { LastHand = c; LastHandTime = Time.time; } });
            Grab.selectExited.AddListener(a => { if (a.interactorObject is Component c && !(c is XRSocketInteractor)) { LastHand = c; LastHandTime = Time.time; } });
        }

        void OnEnable() { Application.onBeforeRender += KeepAboveBench; }
        void OnDisable() { Application.onBeforeRender -= KeepAboveBench; }
        void LateUpdate() { KeepAboveBench(); }

        // A held card (hand or ray) can never go into the bench, the chambers or a wall: it is pushed out to the surface.
        void KeepAboveBench()
        {
            if (Grab == null || !Grab.isSelected || Grab.firstInteractorSelecting is XRSocketInteractor) return;
            var p = transform.position; var q = BenchSolids.PushOut(p, 0.045f);
            if ((q - p).sqrMagnitude > 1e-8f) { transform.position = q; if (rb != null) rb.position = q; }
        }

        void Update()
        {
            if (transform.position.y < 0.5f) ReturnHome();     // fell off the bench
        }

        public void ReturnHome()
        {
            if (Grab.isSelected) return;
            if (rb != null) { if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; } rb.position = homePos; rb.rotation = homeRot; }
            transform.SetPositionAndRotation(homePos, homeRot);
        }
    }
}
