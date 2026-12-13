using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightSwitch
{
    /// <summary>
    /// The light dial: off / blue / amber. Grab or touch the knob and sweep it left or right, or point the ray at the left or right side and click.
    /// The angle comes from where the controller points (ray) or touches (hand) on the dial face, so it works in the simulator too.
    /// Amber and off are locked until Stage B (the dial snaps back). Only the marker of the active position glows.
    /// </summary>
    public class BenchDial : MonoBehaviour
    {
        [SerializeField] Transform face;               // the tilted face: local +Z is "up the face", angle 0
        [SerializeField] Transform pointer;            // turns about the face's local Y axis
        [SerializeField] Renderer blueMarker, amberMarker;
        [SerializeField] float stepDegrees = 42f;

        public event Action<LightMode> Chosen;
        bool amberUnlocked;
        public bool AmberUnlocked { get => amberUnlocked; set { amberUnlocked=value;ApplyMarkers(); } }
        public LightMode Mode { get; private set; } = LightMode.Blue;
        XRSimpleInteractable interactable;
        float shownAngle;
        bool hovered;
        TMPro.TMP_Text availability;
        NearFarInteractor right;
        bool triggerHeldBefore;
        bool gripHeldBefore,gripTracking;

        static float AngleOf(LightMode m, float step) => m == LightMode.Blue ? -step : m == LightMode.Amber ? step : 0f;

        void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            interactable.hoverEntered.AddListener(_ => hovered = true);
            interactable.hoverExited.AddListener(_ => hovered = false);
            interactable.selectEntered.AddListener(_ => Follow());
            foreach(var ray in FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include))
                if(ray.transform.parent!=null && ray.transform.parent.name=="Right Controller")right=ray;
            shownAngle = AngleOf(Mode, stepDegrees);
            var label=new GameObject("Dial availability",typeof(RectTransform));label.transform.SetParent(transform,false);
            var panel=BenchUi.World(label,400,120,0.0007f);panel.localPosition=new Vector3(-0.08f,0.21f,-0.06f);
            BenchUi.Card(panel,"Dial label",BenchUi.Ink,0,0,400,120,5);
            availability=BenchUi.Text(panel,"Availability","",27,Color.white,10,6,380,108,TMPro.TextAlignmentOptions.Center,TMPro.FontStyles.Normal,true);
            ApplyMarkers();
        }

        void Update()
        {
            if (interactable.isSelected) Follow();
            bool triggerHeld=right!=null && (right.activateInput.ReadIsPerformed() || right.uiPressInput.ReadIsPerformed());
            if(triggerHeld && !triggerHeldBefore)
                foreach(var hand in interactable.interactorsHovering)if(ReferenceEquals(hand,right)){Follow(right);break;}
            triggerHeldBefore=triggerHeld;
            bool gripHeld=right!=null && right.selectInput.ReadIsPerformed();
            if(gripHeld && !gripHeldBefore)
                foreach(var hand in interactable.interactorsHovering)if(ReferenceEquals(hand,right)){gripTracking=true;break;}
            if(!gripHeld)gripTracking=false;
            if(gripTracking && !interactable.isSelected)Follow(right);
            gripHeldBefore=gripHeld;
            shownAngle = Mathf.Lerp(shownAngle, AngleOf(Mode, stepDegrees), Time.deltaTime * 14f);
            if (pointer != null) pointer.localRotation = Quaternion.Euler(0f, shownAngle, 0f);
        }

        void Follow()
        {
            var inter = interactable.firstInteractorSelecting as Component;
            Follow(inter);
        }
        void Follow(Component inter)
        {
            if (inter == null || face == null) return;
            // where the controller points on the dial plane (ray), or where the hand is (touch)
            var plane = new Plane(face.up, face.position);
            Vector3 point = inter.transform.position;
            var aim=inter is NearFarInteractor near && near.curveOrigin!=null ? near.curveOrigin : inter.transform;
            var ray = new Ray(aim.position, aim.forward);
            if (plane.Raycast(ray, out float t) && t < 4f) point = ray.GetPoint(t);
            Vector3 local = face.InverseTransformPoint(point);
            if (new Vector2(local.x, local.z).magnitude < 0.015f) return;
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            LightMode want = angle < -stepDegrees * 0.5f ? LightMode.Blue : angle > stepDegrees * 0.5f ? LightMode.Amber : LightMode.None;
            Choose(want);
        }

        /// <summary>The player chose a position. Locked positions snap back and are not reported.</summary>
        void Choose(LightMode want)
        {
            if (want == Mode) return;
            if (!AmberUnlocked && want != LightMode.Blue) return;      // locked until Stage B
            Mode = want; ApplyMarkers();
            Chosen?.Invoke(want);
        }

        /// <summary>Show a mode that came from the model (keys, autoplay, restart) without reporting it.</summary>
        public void ShowMode(LightMode m) { Mode = m; ApplyMarkers(); }

        void ApplyMarkers()
        {
            BenchGlow.Emit(blueMarker, Mode == LightMode.Blue ? new Color(0.25f, 0.55f, 1f) * 3f : Color.black);
            BenchGlow.Emit(amberMarker, Mode == LightMode.Amber ? new Color(1f, 0.82f, 0.25f) * 2.4f : Color.black);
            BenchGlow.Tint(amberMarker, AmberUnlocked ? new Color(1f, 0.82f, 0.25f) : new Color(0.65f, 0.62f, 0.55f));
            if(availability!=null)availability.text=AmberUnlocked?"Amber is now available\nOff / Blue / Amber":"Amber unlocks in Stage B";
        }

        public void Refresh() => ApplyMarkers();
    }
}
