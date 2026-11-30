using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightSwitch
{
    /// <summary>
    /// A glass chamber with a mouse. Touch it or aim the wand at it to make it the mouse for the next test. The frame glows when it is the active one.
    /// </summary>
    public class BenchChamber : MonoBehaviour, ILightTarget
    {
        public bool isControl;
        [SerializeField] Renderer frame;
        public Transform mouseRoot, iconAnchor;
        [Tooltip("The frame edges that glow while this chamber is the selected one")]
        public Renderer[] rim;
        public GameObject selectedLabel;
        [SerializeField] Color activeGlow = new Color(0.3f, 0.7f, 1f);
        public BenchMouseActor Mouse { get; set; }
        public SpriteRenderer ResultIcon { get; set; }
        public event Action<bool> Chosen;

        XRSimpleInteractable interactable;
        bool hovered;

        void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            if (interactable != null)
            {
                interactable.selectEntered.AddListener(_ => Chosen?.Invoke(isControl));
                interactable.hoverEntered.AddListener(_ => hovered = true);
                interactable.hoverExited.AddListener(_ => hovered = false);
            }
        }

        public void SetIlluminated(bool lit) { if (lit) Chosen?.Invoke(isControl); }

        bool active;
        public void SetActive(bool value) { active = value; }

        void Update()
        {
            BenchGlow.Emit(frame, active ? activeGlow * 1.6f : hovered ? activeGlow * 0.5f : Color.black);
            if (rim != null) foreach (var r in rim) BenchGlow.Emit(r, active ? activeGlow * 2.2f : hovered ? activeGlow * 0.6f : Color.black);
            if (selectedLabel != null && selectedLabel.activeSelf != active) selectedLabel.SetActive(active);
        }
    }
}
