using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Video;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Unity.XR.CoreUtils;
namespace LightSwitch
{
    /// <summary>Entrance video exhibit. Only the ball, pedestal and small touch hint are visible while idle.</summary>
    public sealed class BenchCrystalBall : MonoBehaviour
    {
        public BenchPresentationSettings settings;
        public static readonly Vector3 PedestalPosition=new Vector3(0,0,-2.125f);
        public static readonly Vector3 Entrance=new Vector3(0,1.6f,-0.925f);
        public static readonly Vector3 Facing=Vector3.back;
        public bool Playing=>routine!=null;
        public string Stage {get;private set;}="Idle";
        public Transform Display {get;private set;}
        public double VideoTime=>player==null?0:player.time;
        public bool VideoPlaying=>player!=null && player.isPlaying;
        public bool VideoPrepared=>player!=null && player.isPrepared;
        public string VideoError {get;private set;}
        CausalLabController lab;
        Transform exhibit;
        GameObject storyRoot,hint,titleCard,videoQuad,path,exitGuide;
        TMP_Text title;
        VideoPlayer player;
        RenderTexture texture;
        Collider ballCollider;
        NearFarInteractor right;
        Coroutine routine;
        bool ready,nearBefore,previousB,closing,ended;
        readonly List<Material> materials=new List<Material>();
        readonly Dictionary<Canvas,bool> desktopOverlays=new Dictionary<Canvas,bool>();
        public void Bind(BenchIntro owner,CausalLabController controller,BenchPartner partner,BenchMouseMonitor monitor)
        {lab=controller;Build();StartCoroutine(PlaceDesktop());}
        IEnumerator PlaceDesktop()
        {
            yield return null;yield return null;
            if(GetComponent<BenchQuestLinkSupport>()?.HeadsetActive!=true)
            {var origin=FindAnyObjectByType<XROrigin>();if(origin!=null){origin.MatchOriginUpCameraForward(Vector3.up,Facing);origin.MoveCameraToWorldLocation(Entrance);}}
            ready=true;
        }
        Material Material(string name,Color color,bool glow=false)
        {
            var material=new Material(Shader.Find(glow?"Universal Render Pipeline/Lit":"Universal Render Pipeline/Unlit")){name=name,enableInstancing=true};
            material.SetColor("_BaseColor",color);if(glow){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*1.3f);}materials.Add(material);return material;
        }
        GameObject Shape(string name,PrimitiveType type,Transform parent,Vector3 position,Vector3 scale,Material material,bool collider=false)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=material;go.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            if(!collider)Destroy(go.GetComponent<Collider>());return go;
        }
        void Build()
        {
            if(exhibit!=null)return;
            exhibit=new GameObject("Crystal ball entrance exhibit").transform;exhibit.SetPositionAndRotation(PedestalPosition,Quaternion.Euler(0,180,0));
            var dark=Material("Crystal pedestal navy",new Color(0.035f,0.065f,0.12f));
            var crystal=Material("Crystal soft glow",new Color(0.12f,0.40f,0.57f),true);
            Shape("Crystal pedestal",PrimitiveType.Cylinder,exhibit,new Vector3(0,0.46f,0),new Vector3(0.42f,0.46f,0.42f),dark,true);
            var ball=Shape("Magic crystal ball",PrimitiveType.Sphere,exhibit,new Vector3(0,1.12f,0),Vector3.one*0.30f,crystal,true);ballCollider=ball.GetComponent<Collider>();
            var touch=ball.AddComponent<XRSimpleInteractable>();touch.selectEntered.AddListener(_=>Play());touch.activated.AddListener(_=>Play());
            hint=new GameObject("Touch the crystal ball hint",typeof(RectTransform));hint.transform.SetParent(exhibit,false);
            var h=BenchUi.World(hint,460,90,0.001f);h.localPosition=new Vector3(0,0.91f,-0.22f);
            BenchUi.Card(h,"Hint plate",BenchUi.Ink,0,0,460,90,8);BenchUi.Text(h,"Hint","Touch the crystal ball",32,Color.white,10,8,440,74,TextAlignmentOptions.Center);
            var controlsHint=new GameObject("Right controller travel hint",typeof(RectTransform));controlsHint.transform.SetParent(exhibit,false);
            var travel=BenchUi.World(controlsHint,660,160,0.001f);travel.localPosition=new Vector3(0.65f,1.22f,-0.10f);
            BenchUi.Card(travel,"Travel plate",BenchUi.Ink,0,0,660,160,8);
            BenchUi.Text(travel,"Travel controls","RIGHT STICK\nLeft / right: turn 30°\nForward: aim teleport; release: go",26,Color.white,12,8,636,144,TextAlignmentOptions.Center);
            storyRoot=new GameObject("Video screen growing from crystal");storyRoot.transform.SetParent(exhibit,false);storyRoot.transform.localPosition=new Vector3(0,1.12f,0);
            Display=new GameObject("Crystal hologram screen").transform;Display.SetParent(storyRoot.transform,false);Display.localPosition=new Vector3(0,0.63f,0.8f);
            Shape("Video frame",PrimitiveType.Cube,Display,new Vector3(0,0,0.025f),new Vector3(1.68f,0.98f,0.03f),dark);
            var clip=settings==null?null:settings.storyVideo;
            int width=1920,height=1080;
            texture=new RenderTexture(width,height,0,RenderTextureFormat.ARGB32);texture.Create();
            var videoMaterial=Material("Story video display",Color.white);videoMaterial.SetTexture("_BaseMap",texture);
            videoQuad=Shape("Story video",PrimitiveType.Quad,Display,Vector3.zero,new Vector3(1.6f,0.9f,1),videoMaterial);
            player=exhibit.gameObject.AddComponent<VideoPlayer>();player.source=VideoSource.VideoClip;player.clip=clip;
            player.renderMode=VideoRenderMode.RenderTexture;player.targetTexture=texture;player.playOnAwake=false;player.isLooping=false;player.skipOnDrop=true;player.waitForFirstFrame=true;player.audioOutputMode=VideoAudioOutputMode.None;
            player.aspectRatio=VideoAspectRatio.FitInside;
            player.loopPointReached+=_=>ended=true;player.errorReceived+=(_,message)=>{VideoError=message;Debug.LogWarning("[Story video] "+message);};
            titleCard=new GameObject("Video lab title card",typeof(RectTransform));titleCard.transform.SetParent(Display,false);
            var t=BenchUi.World(titleCard,1600,900,0.001f);t.localPosition=new Vector3(0,0,-0.01f);
            BenchUi.Card(t,"Card",BenchUi.Ink,0,0,1600,900);title=BenchUi.Text(t,"Title","",78,Color.white,80,120,1440,660,TextAlignmentOptions.Center,FontStyles.Bold,true);
            var controlsGo=new GameObject("Story Skip and Replay",typeof(RectTransform));controlsGo.transform.SetParent(Display,false);
            var controls=BenchUi.World(controlsGo,800,90,0.001f);controls.localPosition=new Vector3(0,-0.55f,-0.04f);
            BenchUi.Button(controls,"Skip","Skip (B / Space)",30,0,0,390,90,Skip);BenchUi.Button(controls,"Replay","Replay",32,410,0,390,90,Replay);
            titleCard.SetActive(false);storyRoot.transform.localScale=Vector3.zero;storyRoot.SetActive(false);
            foreach(var ray in FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(ray.transform.parent!=null && ray.transform.parent.name=="Right Controller")right=ray;
            BuildPath();if(clip!=null)player.Prepare();
        }
        void ShowExitGuide()
        {
            if(Camera.main==null || Camera.main.transform.position.z>-0.25f)return;
            if(exitGuide==null)
            {
                exitGuide=new GameObject("Story exit directions",typeof(RectTransform));
                var panel=BenchUi.World(exitGuide,1100,330,0.0008f);
                BenchUi.Card(panel,"Directions",BenchUi.Ink,0,0,1100,330,12);
                BenchUi.Text(panel,"Turn to bench","Your lab bench is behind you.\nTurn around.",44,Color.white,30,16,1040,150,TextAlignmentOptions.Center);
                BenchUi.Button(panel,"Go to bench","Go to bench",38,150,190,800,110,GoToBench);
            }
            var camera=Camera.main.transform;var forward=Vector3.ProjectOnPlane(camera.forward,Vector3.up).normalized;
            if(forward.sqrMagnitude<0.1f)forward=Facing;
            exitGuide.transform.SetPositionAndRotation(camera.position+forward*1.5f+Vector3.up*0.22f,Quaternion.LookRotation(forward));
            exitGuide.SetActive(true); // Placed once in the room; never follows the head.
        }
        public void GoToBench()
        {
            var origin=FindAnyObjectByType<XROrigin>();if(origin==null || Camera.main==null)return;
#if UNITY_EDITOR || UNITY_STANDALONE
            var demo=GetComponent<BenchDemoMode>();if(demo!=null)demo.ReleaseCameraView();
#endif
            float eyeHeight=Camera.main.transform.position.y;
            origin.MatchOriginUpCameraForward(Vector3.up,Vector3.forward);
            origin.MoveCameraToWorldLocation(new Vector3(0,eyeHeight,-0.26f));
            if(exitGuide!=null)exitGuide.SetActive(false);
        }
        void BuildPath()
        {
            path=new GameObject("Soft floor path around to bench");var material=Material("Floor path glow",new Color(0.10f,0.38f,0.43f),true);
            var points=new[]{new Vector3(-0.45f,0.009f,-1.8f),new Vector3(-1.50f,0.009f,-1.15f),new Vector3(-1.50f,0.009f,-0.10f),new Vector3(0,0.009f,-0.10f)};
            for(int i=0;i<points.Length-1;i++)
            {var delta=points[i+1]-points[i];var segment=Shape("Path segment",PrimitiveType.Cube,path.transform,(points[i]+points[i+1])*0.5f,new Vector3(0.045f,0.008f,delta.magnitude),material);segment.transform.rotation=Quaternion.LookRotation(delta);}
            path.SetActive(false);
        }
        void Update()
        {
            if(!ready || Camera.main==null || exhibit==null)return;
            if(exitGuide!=null && Camera.main.transform.position.z>-0.25f)exitGuide.SetActive(false);
            var link=GetComponent<BenchQuestLinkSupport>();if(link!=null && link.HeadsetActive && !link.OriginReady)return;
            bool showDesktopHints=link?.HeadsetActive!=true && !Playing && Camera.main.transform.position.z>-0.25f;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(canvas.gameObject.scene==gameObject.scene && canvas.renderMode==RenderMode.ScreenSpaceOverlay)
                {if(!desktopOverlays.ContainsKey(canvas))desktopOverlays.Add(canvas,canvas.enabled);canvas.enabled=showDesktopHints && desktopOverlays[canvas];}
            bool b=false;InputDevices.GetDeviceAtXRNode(XRNode.RightHand).TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton,out b);
            foreach(var device in InputSystem.devices)if(device.enabled && device.usages.Contains(UnityEngine.InputSystem.CommonUsages.RightHand))b|=device.TryGetChildControl<ButtonControl>("secondaryButton")?.isPressed==true;
            if(Playing && ((b && !previousB) || Keyboard.current?.spaceKey.wasPressedThisFrame==true))Skip();previousB=b;
            var p=Camera.main.transform.position;bool near=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(exhibit.position.x,exhibit.position.z))<1f;
            if(!near)nearBefore=false;else if(!nearBefore){nearBefore=true;if(!Playing)Play();}
            if(!Playing && right!=null && right.isActiveAndEnabled && (right.uiPressInput.ReadWasPerformedThisFrame() || right.activateInput.ReadWasPerformedThisFrame()))
            {var o=right.curveOrigin;if(o!=null && Physics.Raycast(o.position,o.forward,out var hit,4f) && hit.collider==ballCollider)Play();}
        }
        public void Play()
        {
            if(Playing || lab==null || lab.Busy)return;lab.SetInputLocked(true);if(!lab.InputLocked)return;
            closing=false;hint.SetActive(false);path.SetActive(false);if(exitGuide!=null)exitGuide.SetActive(false);storyRoot.SetActive(true);routine=StartCoroutine(Story());
        }
        IEnumerator Scale(float to,float seconds)
        {float from=storyRoot.transform.localScale.x;for(float t=0;t<seconds;t+=Time.deltaTime){storyRoot.transform.localScale=Vector3.one*Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,t/seconds));yield return null;}storyRoot.transform.localScale=Vector3.one*to;}
        IEnumerator Story()
        {
            Stage="Opening";titleCard.SetActive(false);videoQuad.SetActive(true);yield return Scale(1,0.65f);
            ended=false;VideoError=null;Stage="Preparing";
            if(player.clip==null){VideoError="Story clip is missing.";titleCard.SetActive(true);title.text="Story video unavailable. Use Skip to enter the lab.";while(true)yield return null;}
            if(!player.isPrepared)player.Prepare();float deadline=Time.realtimeSinceStartup+15;
            while(!player.isPrepared && VideoError==null && Time.realtimeSinceStartup<deadline)yield return null;
            if(!player.isPrepared){titleCard.SetActive(true);title.text="The video could not load. Try Replay or Skip.";while(true)yield return null;}
            Stage="Video";player.time=0;player.Play();deadline=Time.realtimeSinceStartup+(float)player.clip.length+15;
            while(!ended && VideoError==null && Time.realtimeSinceStartup<deadline)yield return null;
            player.Stop();videoQuad.SetActive(false);titleCard.SetActive(true);
            Stage="Scientist";title.text="In this lab, you are the scientist.";yield return new WaitForSeconds(3.5f);
            Stage="Mission";title.text="Mission: which group stores the fear memory?";yield return new WaitForSeconds(3.5f);
            yield return Close();
        }
        public void Replay(){if(!Playing)return;StopCoroutine(routine);player.Stop();closing=false;routine=StartCoroutine(Story());}
        public void Skip(){if(!Playing || closing)return;StopCoroutine(routine);player.Stop();routine=StartCoroutine(Close());}
        IEnumerator Close()
        {closing=true;Stage="Closing";yield return Scale(0,0.55f);storyRoot.SetActive(false);hint.SetActive(true);path.SetActive(true);lab.SetInputLocked(false);closing=false;Stage="Idle";routine=null;ShowExitGuide();}
        void OnDestroy()
        {foreach(var c in desktopOverlays)if(c.Key!=null)c.Key.enabled=c.Value;if(player!=null)player.Stop();if(texture!=null){texture.Release();Destroy(texture);}foreach(var m in materials)if(m!=null)Destroy(m);if(exhibit!=null)Destroy(exhibit.gameObject);if(path!=null)Destroy(path);if(exitGuide!=null)Destroy(exitGuide);}
    }
}
