using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using Unity.XR.CoreUtils;

namespace LightSwitch
{
    /// <summary>Owns the hand-off from simulated input to the real OpenXR devices, without editing shared action assets.</summary>
    [DefaultExecutionOrder(-9000)]
    public sealed class BenchNativeXRInput : MonoBehaviour
    {
        readonly List<UnityEngine.InputSystem.InputDevice> suppressed = new List<UnityEngine.InputSystem.InputDevice>();
        readonly Dictionary<Behaviour,bool> modalities = new Dictionary<Behaviour,bool>();
        TrackedPoseDriver cameraDriver;
        bool driverWasEnabled, active;
        public bool HeadTracked { get; private set; }
        public Vector3 HeadPosition { get; private set; }
        public Quaternion HeadRotation { get; private set; } = Quaternion.identity;

        public void UseNative()
        {
#if UNITY_EDITOR
            var test=FindAnyObjectByType<BenchSimDriver>();
            if(test!=null && test.enabled){test.StopAllCoroutines();test.enabled=false;}
#endif
            foreach(var device in InputSystem.devices)
            {
                bool simulation=device.layout.Contains("Simulat") || device.name.Contains("Simulat");
                if(simulation && device.enabled){InputSystem.DisableDevice(device);if(!suppressed.Contains(device))suppressed.Add(device);}
                else if(!simulation && device.description.interfaceName!=null && device.description.interfaceName.StartsWith("XRInput") && !device.enabled)
                    InputSystem.EnableDevice(device);
            }
            foreach(var manager in FindObjectsByType<InputActionManager>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(manager.gameObject.scene==gameObject.scene)
                    foreach(var asset in manager.actionAssets)
                    {
                        if(asset==null || asset.name!="XRI Default Input Actions")continue;
                        asset.devices=null;asset.bindingMask=null;
                        foreach(var map in asset.actionMaps){map.devices=null;map.bindingMask=null;}
                        asset.Enable();
                    }
            // Controllers take priority for this Link demo. Optional hand tracking remains installed/configured.
            foreach(var component in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(component.gameObject.scene==gameObject.scene && component.GetType().Name=="XRInputModalityManager")
                {
                    if(!modalities.ContainsKey(component))modalities.Add(component,component.enabled);
                    component.enabled=false;
                }
            var origin=FindAnyObjectByType<XROrigin>();
            if(origin!=null)
                foreach(var t in origin.GetComponentsInChildren<Transform>(true))
                {
                    if(t.name=="Left Controller" || t.name=="Right Controller")t.gameObject.SetActive(true);
                    else if(t.name=="Left Hand" || t.name=="Right Hand")t.gameObject.SetActive(false);
                }
            if(!active && Camera.main!=null)
            {
                cameraDriver=Camera.main.GetComponent<TrackedPoseDriver>();
                if(cameraDriver!=null){driverWasEnabled=cameraDriver.enabled;cameraDriver.enabled=false;}
                Application.onBeforeRender+=ApplyHeadPose;
                active=true;
            }
            ApplyHeadPose();
        }

        void Update(){if(active)ApplyHeadPose();}
        [BeforeRenderOrder(10000)]
        void ApplyHeadPose()
        {
            if(!active || Camera.main==null)return;
            var head=InputDevices.GetDeviceAtXRNode(XRNode.Head);
            HeadTracked=head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool tracked) && tracked;
            if(!HeadTracked)return;
            if(head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition,out Vector3 position))HeadPosition=position;
            if(head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation,out Quaternion rotation))HeadRotation=rotation;
            var origin=Camera.main.GetComponentInParent<XROrigin>();
            var support=GetComponent<BenchQuestLinkSupport>();
            if(origin!=null && origin.CameraFloorOffsetObject!=null && support!=null)
                origin.CameraFloorOffsetObject.transform.localPosition=Vector3.up*support.ViewLift;
            // Use the native floor-space pose directly; a stale XRSimulatedHMD action cannot win the camera binding.
            Camera.main.transform.SetLocalPositionAndRotation(HeadPosition,HeadRotation);
        }
        public void Release()
        {
            if(!active)return;
            Application.onBeforeRender-=ApplyHeadPose;
            if(cameraDriver!=null)cameraDriver.enabled=driverWasEnabled;
            foreach(var device in suppressed)if(device!=null && device.added)InputSystem.EnableDevice(device);
            suppressed.Clear();
            foreach(var pair in modalities)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            modalities.Clear();active=false;
        }
        void OnDestroy(){Release();}
    }
}
