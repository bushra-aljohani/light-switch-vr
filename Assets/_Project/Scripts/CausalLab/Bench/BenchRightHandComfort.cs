using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

namespace LightSwitch
{
    /// <summary>Right-hand-only Link controls. Tool grip and trigger bindings remain with XRI.</summary>
    [DefaultExecutionOrder(-8000)]
    public sealed class BenchRightHandComfort : MonoBehaviour
    {
        public GameObject vignettePrefab;
        BenchQuestLinkSupport support;
        ContinuousMoveProvider move;
        SnapTurnProvider snap;
        XRRayInteractor teleport;
        XRInputValueReader<Vector2> moveInput, turnInput, oldMoveL,oldMoveR,oldTurnL,oldTurnR;
        XRInputButtonReader teleportInput,oldTeleportInput;
        readonly Dictionary<Behaviour,bool> disabled=new Dictionary<Behaviour,bool>();
        GameObject vignette;
        bool configured,previousA,aiming;
        int closeTeleportFrame;
        public bool TeleportAiming => aiming;
        static XRInputValueReader<Vector2> Manual()=>new XRInputValueReader<Vector2>{inputSourceMode=XRInputValueReader.InputSourceMode.ManualValue};

        void Update()
        {
            support=support==null?GetComponent<BenchQuestLinkSupport>():support;
            if(support==null || !support.HeadsetActive){if(configured)Restore();return;}
            if(!configured)Configure();
            if(!configured)return;
            var right=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis,out Vector2 stick);
            right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick,out bool click);
            right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton,out bool b);
            right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton,out bool a);
            foreach(var device in InputSystem.devices)
            {
                if(!device.enabled || !device.usages.Contains(UnityEngine.InputSystem.CommonUsages.RightHand))continue;
                var axis=device.TryGetChildControl<Vector2Control>("thumbstick")??device.TryGetChildControl<Vector2Control>("primary2DAxis");
                if(axis!=null)stick=axis.ReadValue();
                click|=device.TryGetChildControl<ButtonControl>("thumbstickClicked")?.isPressed==true || device.TryGetChildControl<ButtonControl>("primary2DAxisClick")?.isPressed==true;
                b|=device.TryGetChildControl<ButtonControl>("secondaryButton")?.isPressed==true;
                a|=device.TryGetChildControl<ButtonControl>("primaryButton")?.isPressed==true;
            }
            if(a && !previousA)support.Recenter();
            previousA=a;
            bool nextAim=click && !b;
            if(nextAim && !aiming && teleport!=null){teleport.gameObject.SetActive(true);closeTeleportFrame=0;}
            if(!nextAim && aiming)closeTeleportFrame=Time.frameCount+2;
            aiming=nextAim;
            if(teleport!=null)
            {
                teleportInput.QueueManualState(aiming,aiming?1f:0f);
                if(closeTeleportFrame>0 && Time.frameCount>=closeTeleportFrame){teleport.gameObject.SetActive(false);closeTeleportFrame=0;}
                foreach(var line in teleport.GetComponentsInChildren<LineRenderer>(true))line.enabled=aiming;
            }
            // A modifier prevents sideways walking and snap turning from sharing a gesture.
            moveInput.manualValue=aiming || b || stick.magnitude<0.18f?Vector2.zero:Vector2.ClampMagnitude(stick,1f);
            turnInput.manualValue=b && !aiming?new Vector2(stick.x,0):Vector2.zero;
        }

        void Configure()
        {
            foreach(var p in FindObjectsByType<LocomotionProvider>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(p.gameObject.scene!=gameObject.scene)continue;
                if(p is ContinuousMoveProvider m)move=m;
                else if(p is SnapTurnProvider s)snap=s;
                else if(p is ContinuousTurnProvider || p.GetType().Name.Contains("GrabMove") || p.GetType().Name=="JumpProvider")Disable(p);
            }
            if(move==null || snap==null)return;
            foreach(var b in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(b.gameObject.scene==gameObject.scene && b.GetType().Name=="ControllerInputActionManager")Disable(b);
            oldMoveL=move.leftHandMoveInput;oldMoveR=move.rightHandMoveInput;
            oldTurnL=snap.leftHandTurnInput;oldTurnR=snap.rightHandTurnInput;
            move.leftHandMoveInput=Manual();move.rightHandMoveInput=moveInput=Manual();
            snap.leftHandTurnInput=Manual();snap.rightHandTurnInput=turnInput=Manual();
            move.moveSpeed=1.5f;move.enableFly=false;move.enableStrafe=true;move.forwardSource=Camera.main.transform;move.enabled=true;
            snap.turnAmount=30f;snap.enableTurnAround=false;snap.debounceTime=0.35f;snap.enabled=true;
            foreach(var ray in FindObjectsByType<XRRayInteractor>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(ray.gameObject.scene==gameObject.scene && ray.name.Contains("Teleport"))
                {
                    ray.gameObject.SetActive(false);
                    if(ray.transform.parent.name=="Right Controller")teleport=ray;
                }
            if(teleport!=null)
            {
                oldTeleportInput=teleport.selectInput;
                teleportInput=new XRInputButtonReader{inputSourceMode=XRInputButtonReader.InputSourceMode.ManualValue};
                teleport.selectInput=teleportInput;
            }
            if(vignettePrefab!=null)
            {
                vignette=Instantiate(vignettePrefab,Camera.main.transform,false);
                var controller=vignette.GetComponent<TunnelingVignetteController>();
                controller.defaultParameters.apertureSize=0.65f;controller.defaultParameters.featheringEffect=0.35f;
                controller.locomotionVignetteProviders=new List<LocomotionVignetteProvider>{new LocomotionVignetteProvider{locomotionProvider=move,enabled=true},new LocomotionVignetteProvider{locomotionProvider=snap,enabled=true}};
            }
            configured=true;
        }
        void Disable(Behaviour b){if(!disabled.ContainsKey(b))disabled.Add(b,b.enabled);b.enabled=false;}
        void Restore()
        {
            if(move!=null){move.leftHandMoveInput=oldMoveL;move.rightHandMoveInput=oldMoveR;}
            if(snap!=null){snap.leftHandTurnInput=oldTurnL;snap.rightHandTurnInput=oldTurnR;}
            if(teleport!=null){teleport.selectInput=oldTeleportInput;teleport.gameObject.SetActive(false);}
            foreach(var p in disabled)if(p.Key!=null)p.Key.enabled=p.Value;
            disabled.Clear();if(vignette!=null)Destroy(vignette);configured=false;
        }
        void OnDestroy(){if(configured)Restore();}
    }
}
