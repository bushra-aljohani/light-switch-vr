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
        Rigidbody rb;
        Vector3 homePos; Quaternion homeRot;

        void Awake()
        {
            Grab = GetComponent<XRGrabInteractable>();
            rb = GetComponent<Rigidbody>();
            homePos = transform.position; homeRot = transform.rotation;
            Grab.activated.AddListener(_ => Activated?.Invoke(this));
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
