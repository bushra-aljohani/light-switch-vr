using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using Unity.XR.CoreUtils;

namespace LightSwitch
{
    /// <summary>Bench input ownership for PC VR. It only disables simulated input while an XR display is running.</summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class BenchQuestLinkSupport : MonoBehaviour
    {
        readonly Dictionary<Behaviour, bool> simulated = new Dictionary<Behaviour, bool>();
        readonly Dictionary<GameObject,bool> simulationRoots=new Dictionary<GameObject,bool>();
        readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        readonly Dictionary<DemoMode, bool> demos = new Dictionary<DemoMode, bool>();
        readonly Dictionary<Canvas,bool> desktopHints=new Dictionary<Canvas,bool>();
        float nextCheck;
        bool owned;
        bool originPlaced;
        bool floorRequested;
        BenchNativeXRInput native;
        GameObject comfort;
        float seatedLift;
        float calibratedLift;
        public float ViewLift => seatedLift+calibratedLift;
        public bool OriginReady => originPlaced;

        public bool HeadsetActive
        {
            get
            {
                displays.Clear();
                SubsystemManager.GetSubsystems(displays);
                foreach (var display in displays) if (display.running) return true;
                var manager = UnityEngine.XR.Management.XRGeneralSettings.Instance == null ? null : UnityEngine.XR.Management.XRGeneralSettings.Instance.Manager;
                if (manager != null && manager.isInitializationComplete && manager.activeLoader != null)
                    foreach (var device in InputSystem.devices)
                        if (device is XRHMD hmd && hmd.enabled && !hmd.layout.Contains("Simulat")) return true;
                return XRSettings.isDeviceActive;
            }
        }

        void Awake() { Remember(); Apply(); }
        void Update()
        {
            if(owned && Keyboard.current!=null)
            {
                if(Keyboard.current.f5Key.wasPressedThisFrame)Recenter();
                if(Keyboard.current.f6Key.wasPressedThisFrame)Seated();
                if(Keyboard.current.f7Key.wasPressedThisFrame)Standing();
            }
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.25f;
            Remember(); Apply();
        }

        void Remember()
        {
            foreach (var component in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (component == null) continue;
                if ((component is XRInteractionSimulator || component is XRDeviceSimulator) && !simulated.ContainsKey(component))
                {
                    simulated.Add(component, component.enabled);
                    if(!simulationRoots.ContainsKey(component.gameObject))simulationRoots.Add(component.gameObject,component.gameObject.activeSelf);
                }
            }
            foreach (var demo in FindObjectsByType<DemoMode>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!demos.ContainsKey(demo)) demos.Add(demo, demo.enabled);
        }

        void Apply()
        {
            bool active = HeadsetActive;
            if (active)
            {
                foreach (var pair in simulated) if (pair.Key != null) pair.Key.enabled = false;
                foreach(var pair in simulationRoots)if(pair.Key!=null && pair.Key.activeSelf)pair.Key.SetActive(false);
                // No desktop camera movement or keyboard autoplay is sent to a real headset.
                foreach (var pair in demos) if (pair.Key != null) {pair.Key.StopAllCoroutines();pair.Key.SetControllersHidden(false);pair.Key.enabled = false;}
                foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                    if(canvas.name=="Demo Mode Hint")
                    {
                        if(!desktopHints.ContainsKey(canvas))desktopHints.Add(canvas,canvas.enabled);
                        canvas.enabled=false;
                    }
                if(native==null)native=GetComponent<BenchNativeXRInput>()??gameObject.AddComponent<BenchNativeXRInput>();
                native.UseNative();
                PlaceOriginOnce();
                if(comfort!=null)
                {
                    bool show=Camera.main!=null && Camera.main.transform.position.z>-0.25f && GetComponent<BenchIntro>()?.Playing!=true;
                    if(show && !comfort.activeSelf)PositionComfort();comfort.SetActive(show);
                }
                owned = true;
            }
            else if (owned)
            {
                Restore();
                owned = false;
            }
        }

        void PlaceOriginOnce()
        {
            if (originPlaced) return;
            var origin = FindAnyObjectByType<XROrigin>();
            if (origin == null || origin.Camera == null) return;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            origin.CameraYOffset = 0f;
            var input = new List<XRInputSubsystem>(); SubsystemManager.GetSubsystems(input);
            bool floor = false;
            foreach (var subsystem in input)
                if (subsystem.running) floor |= subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
            if (!floor) return; // Wait for valid floor tracking; never invent a headset height.
            if (!floorRequested) { floorRequested = true; return; } // Let the tracked pose update in floor coordinates.
            if(native==null || !native.HeadTracked)return;
            BuildComfort();
            origin.transform.localScale = Vector3.one;
            if (origin.CameraFloorOffsetObject != null)
            {
                origin.CameraFloorOffsetObject.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                origin.CameraFloorOffsetObject.transform.localScale=Vector3.one;
            }
            float height = native.HeadPosition.y;
            if (height < 0.45f) return;
            // One initial recenter, after real floor tracking arrives. No movement is applied afterward.
            var position=origin.transform.position;position.y=0f;origin.transform.position=position;
            bool crystal=GetComponent<BenchCrystalBall>()!=null;
            origin.MatchOriginUpCameraForward(Vector3.up, crystal?BenchCrystalBall.Facing:Vector3.forward);
            var start=crystal?BenchCrystalBall.Entrance:new Vector3(0f,height,-0.04f);start.y=height;
            origin.MoveCameraToWorldLocation(start);
            originPlaced = true;
            BuildComfort();
            PositionComfort();
        }

        public void Recenter()
        {
            if(!HeadsetActive || native==null || !native.HeadTracked)return;
            calibratedLift=1.6f-native.HeadPosition.y;seatedLift=0f;
            var origin=FindAnyObjectByType<XROrigin>();
            if(origin!=null)origin.CameraFloorOffsetObject.transform.localPosition=Vector3.up*ViewLift;
        }
        void PlaceAtBench()
        {
            if(!HeadsetActive || native==null || !native.HeadTracked)return;
            var origin=FindAnyObjectByType<XROrigin>();if(origin==null)return;
            var position=origin.transform.position;position.y=0f;origin.transform.position=position;
            origin.CameraFloorOffsetObject.transform.localPosition=Vector3.up*ViewLift;
            originPlaced=true;PositionComfort();
            var intro=GetComponent<BenchIntro>();if(intro!=null)intro.RecenterVRPanels();
        }
        public void Seated(){calibratedLift=0f;seatedLift=0.4f;PlaceAtBench();}
        public void Standing(){calibratedLift=0f;seatedLift=0f;PlaceAtBench();}
        void BuildComfort()
        {
            if(comfort!=null)return;
            comfort=new GameObject("Quest Link comfort controls",typeof(RectTransform));
            var rt=BenchUi.World(comfort,660f,240f,0.0008f);
            rt.pivot=new Vector2(0.5f,0.5f);
            BenchUi.Card(rt,"Panel",BenchUi.Paper,0,0,660,240,16f);
            BenchUi.Text(rt,"Calibration prompt","Stand or sit comfortably, press A",30f,BenchUi.Ink,12,8,636,58,TMPro.TextAlignmentOptions.Center);
            BenchUi.Button(rt,"Recenter","Calibrate height (A / F5)",28f,12,72,636,68,Recenter,BenchIcons.Lucide("target"));
            BenchUi.Button(rt,"Seated","Seated +0.4 m",25f,12,154,312,68,Seated);
            BenchUi.Button(rt,"Standing","Native floor height",25f,336,154,312,68,Standing);
            PositionComfort();
        }
        void PositionComfort()
        {
            if(comfort==null || Camera.main==null)return;
            var forward=Vector3.ProjectOnPlane(Camera.main.transform.forward,Vector3.up).normalized;
            var right=Vector3.Cross(Vector3.up,forward);
            float down=Camera.main.transform.position.y<0.45f?0.18f:-0.18f;
            comfort.transform.SetPositionAndRotation(Camera.main.transform.position+forward*1.35f-right*0.72f+Vector3.up*down,Quaternion.LookRotation(forward));
        }

        void Restore()
        {
            if(native!=null)native.Release();
            if(comfort!=null)comfort.SetActive(false);
            foreach (var pair in simulated) if (pair.Key != null) pair.Key.enabled = pair.Value;
            foreach(var pair in simulationRoots)if(pair.Key!=null)pair.Key.SetActive(pair.Value);
            foreach (var pair in demos) if (pair.Key != null) pair.Key.enabled = pair.Value;
            foreach(var pair in desktopHints)if(pair.Key!=null)pair.Key.enabled=pair.Value;
        }
        void OnDestroy() { if (owned) Restore();if(comfort!=null)Destroy(comfort); }
    }
}
