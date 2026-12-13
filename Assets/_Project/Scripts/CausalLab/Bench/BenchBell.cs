using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightSwitch
{
    /// <summary>
    /// The tone bell (a poke button): touch it with a fingertip or controller, or click it with the ray. Rings the tone and toggles the tone on or off.
    /// Every press gives sound and a short ring cue; experiment tone state remains controlled by the existing stage rules.
    /// </summary>
    public class BenchBell : MonoBehaviour
    {
        [SerializeField] Transform dome;
        [SerializeField] Renderer domeRenderer;
        [SerializeField] Renderer ringRenderer;
        [SerializeField] Color domeColor = new Color(0.86f, 0.64f, 0.18f);
        [SerializeField] Color toneGlow = new Color(0.85f, 0.8f, 1f);

        public event Action Pressed;
        public bool Locked { get; private set; }
        XRSimpleInteractable interactable;
        float press, lastPress = -9f, domeY;
        bool on, hovered;
        AudioSource toneSource;
        float cue;
        NearFarInteractor right;
        bool triggerHeldBefore;

        void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            if (dome != null) domeY = dome.localPosition.y;
            interactable.selectEntered.AddListener(_ => Press());
            interactable.hoverEntered.AddListener(_ => hovered = true);
            interactable.hoverExited.AddListener(_ => hovered = false);
            foreach(var ray in FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include))
                if(ray.transform.parent!=null && ray.transform.parent.name=="Right Controller")right=ray;
            toneSource=gameObject.AddComponent<AudioSource>();toneSource.playOnAwake=false;
            toneSource.clip=ProceduralAudio.WarningTone();toneSource.volume=0.8f;toneSource.spatialBlend=1f;
            toneSource.minDistance=0.5f;toneSource.maxDistance=8f;toneSource.dopplerLevel=0f;
            var label=new GameObject("Tone explanation",typeof(RectTransform));label.transform.SetParent(transform,false);
            var panel=BenchUi.World(label,440,120,0.0007f);panel.localPosition=new Vector3(0.08f,0.20f,-0.06f);
            BenchUi.Card(panel,"Tone label",BenchUi.Ink,0,0,440,120,5);
            BenchUi.Text(panel,"Meaning","Tone\n(the sound the mouse learned to fear)",27,Color.white,10,6,420,108,TMPro.TextAlignmentOptions.Center,TMPro.FontStyles.Normal,true);
        }

        // a fingertip or controller (a hand interactor) entering the trigger volume counts as a poke
        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<XRBaseInteractor>() != null) Press();
        }

        public void Press()
        {
            if (Time.unscaledTime - lastPress < 0.18f) return;
            lastPress = Time.unscaledTime; press = 1f;cue=0.8f;
            toneSource.Stop();toneSource.Play();Apply();
            Pressed?.Invoke();
        }

        public void SetLocked(bool locked) { Locked = locked; Apply(); }
        public void SetOn(bool value) { on = value; Apply(); }

        void Apply()
        {
            BenchGlow.Tint(domeRenderer, Locked ? Color.Lerp(domeColor, new Color(0.55f, 0.55f, 0.58f), 0.8f) : domeColor);
            BenchGlow.Emit(ringRenderer, toneGlow * (2.2f*Mathf.Max(on?1f:0f,Mathf.Clamp01(cue/0.8f))));
        }

        void Update()
        {
            bool triggerHeld=right!=null && (right.activateInput.ReadIsPerformed() || right.uiPressInput.ReadIsPerformed());
            if(triggerHeld && !triggerHeldBefore)
                foreach(var hand in interactable.interactorsHovering)if(ReferenceEquals(hand,right)){Press();break;}
            triggerHeldBefore=triggerHeld;
            press = Mathf.MoveTowards(press, 0f, Time.deltaTime * 5f);
            cue=Mathf.MoveTowards(cue,0f,Time.deltaTime);Apply();
            if (dome != null)
            {
                var p = dome.localPosition; p.y = domeY - 0.012f * Mathf.Clamp01(press * 2f) + (hovered ? 0.004f : 0f);
                dome.localPosition = p;
            }
        }
    }
}
