#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Management;
using Object = UnityEngine.Object;

namespace LightSwitch.EditorTools
{
    /// <summary>Editor-only launch/restore. Never saves a scene or changes the lab's runtime scripts.</summary>
    [InitializeOnLoad]
    public static class SubmissionDemoRecorder
    {
        const string Prefix="LightSwitch.SubmissionRecording.";
        static SubmissionDemoRecording active;
        static SubmissionDemoRecorder(){EditorApplication.playModeStateChanged+=OnPlayMode;}
        [MenuItem("Tools/Light Switch/Recording/Rehearse submission demo")]
        public static void Rehearse()=>Queue(1);
        [MenuItem("Tools/Light Switch/Recording/Record submission demo")]
        public static void Record()=>Queue(2);
        public static void SmokeTest()=>Queue(0);
        public static string OutputDirectory=>SessionState.GetString(Prefix+"output","");
        public static string Status()=>File.Exists(Path.Combine(OutputDirectory,"manifest.json"))?File.ReadAllText(Path.Combine(OutputDirectory,"manifest.json")):"Not started";
        public static void Queue(int mode)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play mode first.");
            string name=(mode==0?"Recorder_probe_":mode==1?"Rehearsal_":"Light_Switch_Submission_")+DateTime.UtcNow.AddHours(3).ToString("yyyy-MM-dd_HHmmss");
            string output=Path.GetFullPath(Path.Combine("Recordings",name));Directory.CreateDirectory(output);
            SessionState.SetString(Prefix+"output",output);SessionState.SetInt(Prefix+"mode",mode);
            SessionState.SetString(Prefix+"playStart",EditorSceneManager.playModeStartScene==null?"":AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            var settings=AssetDatabase.LoadAllAssetsAtPath("Assets/XR/XRGeneralSettingsPerBuildTarget.asset").OfType<XRGeneralSettings>().First(s=>s.name=="Standalone Settings");
            SessionState.SetBool(Prefix+"xr",settings.InitManagerOnStart);
            var serialized=new SerializedObject(settings);serialized.FindProperty("m_InitManagerOnStart").boolValue=false;serialized.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssetIfDirty(settings);
            SessionState.SetBool(Prefix+"restore",true);SessionState.SetBool(Prefix+"pending",true);
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Project/Scenes/CausalLabBench.unity");
            EditorApplication.isPlaying=true;
        }
        static void OnPlayMode(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Prefix+"pending",false))
            {
                SessionState.SetBool(Prefix+"pending",false);
                EditorApplication.delayCall+=()=>{active=new SubmissionDemoRecording();active.Begin(SessionState.GetInt(Prefix+"mode",1),OutputDirectory);};
            }
            if(state==PlayModeStateChange.ExitingPlayMode){active?.Dispose();active=null;}
            if(state==PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Prefix+"restore",false))
            {
                SessionState.SetBool(Prefix+"restore",false);
                var settings=AssetDatabase.LoadAllAssetsAtPath("Assets/XR/XRGeneralSettingsPerBuildTarget.asset").OfType<XRGeneralSettings>().First(s=>s.name=="Standalone Settings");
                var serialized=new SerializedObject(settings);serialized.FindProperty("m_InitManagerOnStart").boolValue=SessionState.GetBool(Prefix+"xr",true);serialized.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssetIfDirty(settings);
                string path=SessionState.GetString(Prefix+"playStart","");EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(path)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            }
        }
    }

    public sealed class SubmissionDemoRecording
    {
        [Serializable] public sealed class ActionNote{public float seconds;public string action;}
        [Serializable] public sealed class LiveReply{public string question,answer,model,decision;public double costUsd;public float visibleSeconds;}
        [Serializable] public sealed class Trial{public string group,light,mouse;public bool tone,froze,prediction;}
        [Serializable] public sealed class Report
        {
            public string state="starting",error,video,recorder="Unity Recorder 5.1.8",codec="H.264 High / MP4",rules;
            public int width=1920,height=1080,fps=30,tests;
            public float durationSeconds;
            public bool success,recording;
            public List<ActionNote> actions=new List<ActionNote>();
            public List<LiveReply> liveReplies=new List<LiveReply>();
            public List<Trial> trials=new List<Trial>();
        }
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        CausalLabController lab;
        BenchDemoMode demo;
        BenchPartner partner;
        BenchBoard board;
        BenchCrystalBall ball;
        BenchSimDriver input;
        Camera camera;
        RecorderController recorder;
        Report report=new Report();
        string output;
        int mode;
        float pace,startTime,oldTimeScale;
        int oldTarget,oldVsync;
        Vector3 cameraPosition;
        Quaternion cameraRotation;
        float cameraFov;
        bool ownsCamera,finished;
        Renderer[] controllers;
        Canvas corner;
        readonly List<InputDevice> mutedDevices=new List<InputDevice>();

        public void Begin(int runMode,string directory)
        {mode=runMode;output=directory;pace=mode==1?0.15f:1f;Directory.CreateDirectory(Path.Combine(output,"Stills"));BenchSimDriver.Ensure().StartCoroutine(Guard(Run()));}
        IEnumerator Guard(IEnumerator routine)
        {
            var stack=new Stack<IEnumerator>();stack.Push(routine);
            while(stack.Count>0)
            {
                object value;bool more;
                try{more=stack.Peek().MoveNext();value=more?stack.Peek().Current:null;}
                catch(Exception e){Fail(e);yield break;}
                if(!more){stack.Pop();continue;}
                if(value is IEnumerator nested){stack.Push(nested);continue;}
                yield return value;
            }
        }
        void Mark(string action)
        {report.state=action;report.actions.Add(new ActionNote{seconds=Time.time-startTime,action=action});Save();}
        void Save(){File.WriteAllText(Path.Combine(output,"manifest.json"),JsonUtility.ToJson(report,true));}
        void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        IEnumerator Pause(float seconds){yield return new WaitForSeconds(seconds*pace);}
        IEnumerator Move(Vector3 position,Vector3 target,float fov,float seconds=2f)
        {
            var from=cameraPosition;var rotation=cameraRotation;float lens=cameraFov;
            var to=Quaternion.LookRotation(target-position,Vector3.up);float duration=Mathf.Max(.1f,seconds*pace);
            for(float t=0;t<duration;t+=Time.deltaTime)
            {float k=Mathf.SmoothStep(0,1,t/duration);cameraPosition=Vector3.Lerp(from,position,k);cameraRotation=Quaternion.Slerp(rotation,to,k);cameraFov=Mathf.Lerp(lens,fov,k);yield return null;}
            cameraPosition=position;cameraRotation=to;cameraFov=fov;ApplyView();
        }
        Vector3 Wide=>new Vector3(-.30f,1.6f,-1.0f);
        Vector3 Close=>new Vector3(0,1.6f,-.40f);
        Vector3 BoardTarget=>board.transform.position;
        IEnumerator BoardView()=>Move(new Vector3(BoardTarget.x,1.6f,-.15f),BoardTarget,29,2.5f);
        IEnumerator TestView()=>Move(new Vector3(0,1.6f,-.80f),new Vector3(0,1.18f,.95f),48,2f);
        IEnumerator ToolView()=>Move(new Vector3(0,1.6f,-.70f),new Vector3(-.40f,1.08f,.62f),44,2f);
        IEnumerator Key(Key key)=>input.Press(key);
        IEnumerator Click(Transform target)
        {
            var rect=target as RectTransform;Vector3 point=rect==null?target.position:rect.TransformPoint(rect.rect.center);
            if(target.GetComponent<BenchBell>()!=null)point=target.GetComponent<Collider>().bounds.center;
            yield return input.Aim(point,.45f,new Vector3(.12f,1.30f,-.26f));yield return input.PullTap();yield return null;
        }
        Transform Button(string name)
        {var go=GameObject.Find("Button "+name);if(go==null)throw new InvalidOperationException("Missing button: "+name);return go.transform;}
        IEnumerator Predict(bool freeze)
        {
            yield return ToolView();Mark("Place prediction card: "+(freeze?"Freeze":"No freeze"));
            yield return Key(freeze?UnityEngine.InputSystem.Key.J:UnityEngine.InputSystem.Key.K);yield return Pause(2.5f);
            Require(lab.Model.Prediction==freeze,"Prediction card was not registered.");
        }
        IEnumerator Mouse(bool control)
        {
            if(lab.Model.ControlMouseSelected==control)yield break;
            yield return TestView();Mark("Choose "+(control?"control mouse":"learned mouse"));yield return Key(UnityEngine.InputSystem.Key.M);yield return Pause(2.5f);
            Require(lab.Model.ControlMouseSelected==control,"Mouse selection failed.");
        }
        IEnumerator Fire(string group,bool blueStill=false)
        {
            yield return TestView();int before=lab.Model.TestsUsed;Mark("Run test "+(before+1)+(group==null?": tone only":": group "+lab.Model.Letter(group)));
            if(group==null)yield return Key(UnityEngine.InputSystem.Key.F);
            else yield return Click(Button("Choose group "+group));
            Require(lab.Model.TestsUsed==before+1,"The test did not fire.");
            Require(lab.Model.Last.groupId==group,"The recorded group does not match the aimed group.");
            float end=Time.realtimeSinceStartup+25;
            if(blueStill){yield return Pause(.6f);Still("03_blue_light_test");}
            while(lab.Busy && Time.realtimeSinceStartup<end)yield return null;
            Require(!lab.Busy,"Test animation did not finish.");
            var r=lab.Model.Last;
            report.trials.Add(new Trial{group=r.groupId==null?"tone only":lab.Model.Letter(r.groupId),light=r.light.ToString(),mouse=r.mouseLearnedFear?"learned":"control",tone=r.tone,froze=r.Froze,prediction=r.predictedFreeze??false});
            yield return Pause(2.5f);yield return BoardView();yield return Pause(2.5f);Save();
        }
        IEnumerator Ask(string id,string question,bool takeStill)
        {
            yield return Move(Close,partner.BubbleRoot.transform.position,32,3f);
            Mark("Live AI question: "+question);
            for(int i=0;i<10;i++)partner.Dismiss();
            // Preset controls are the same buttons used by a learner; the normal controller ray presses them.
            var field=typeof(BenchPartner).GetField("suggestIds",Private);var ids=(string[])field.GetValue(partner);
            int index=Array.IndexOf(ids,id);Require(index>=0,"Required suggested question is not visible.");
            int count=lab.Model.AiQuestions;yield return Click(Button("Suggest "+index));
            Require(lab.Model.AiQuestions==count+1,"Suggested question was not submitted.");
            float deadline=Time.realtimeSinceStartup+11;while(lab.PartnerThinking && Time.realtimeSinceStartup<deadline)yield return null;
            var ai=lab.Partner as OpenRouterLabPartner;
            Require(ai!=null && ai.Name.Contains("(AI)") && ai.LastDecision=="accepted by the safety filter" && ai.LastCompletionTokens>0 && ai.LastCostUsd.HasValue,"The requested live AI reply fell back, lacked live usage metadata or was rejected; recording is not accepted.");
            string shown=((TMP_Text)typeof(BenchPartner).GetField("said",Private).GetValue(partner)).text;
            Require(shown==BenchPartner.TwoSentences(lab.LastAnswerText),"AI answer is not the visible message.");
            Mark("Read live AI answer");
            var reply=new LiveReply{question=question,answer=shown,model=ai.ModelName,decision=ai.LastDecision,costUsd=ai.LastCostUsd??0};
            report.liveReplies.Add(reply);float readingStarted=Time.time;
            yield return Pause(1f);if(takeStill)Still("05_live_AI_answer");yield return Pause(5.5f);reply.visibleSeconds=Time.time-readingStarted;partner.Dismiss();Save();
        }
        IEnumerator Run()
        {
            yield return null;yield return null;
            lab=Object.FindAnyObjectByType<CausalLabController>();demo=Object.FindAnyObjectByType<BenchDemoMode>();partner=Object.FindAnyObjectByType<BenchPartner>();board=Object.FindAnyObjectByType<BenchBoard>();ball=Object.FindAnyObjectByType<BenchCrystalBall>();camera=Camera.main;
            Require(lab!=null && lab.BenchMode && ball!=null,"CausalLabBench is required.");
            Require(!lab.GetComponent<BenchQuestLinkSupport>().HeadsetActive,"Recording must run in desktop mode, without an active headset.");
            ReasoningLog.DirectoryOverride=Path.Combine(output,"LabLog");
            report.rules=RuleCheck.Run().Split('\n')[0];Require(report.rules.Contains("21 pass, 0 fail"),"RuleCheck failed.");
            lab.Restart(12345);
            input=BenchSimDriver.Ensure();input.UseDirect(true);yield return null;
            foreach(var device in InputSystem.devices)
                if(device.enabled && device!=input.Keys && device!=input.Mouse && !device.layout.Contains("Simulat") && (device is Keyboard || device is Mouse))
                {InputSystem.DisableDevice(device);mutedDevices.Add(device);}
            foreach(var provider in Object.FindObjectsByType<LocomotionProvider>(FindObjectsInactive.Include))provider.enabled=false;
            var pose=camera.GetComponent<TrackedPoseDriver>();if(pose!=null)pose.enabled=false;
            demo.ReleaseCameraView();demo.SetControllersHidden(true);
            controllers=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t=>t.name=="Left Controller" || t.name=="Right Controller").SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).ToArray();
            oldTimeScale=Time.timeScale;oldTarget=Application.targetFrameRate;oldVsync=QualitySettings.vSyncCount;
            Time.timeScale=1;Application.targetFrameRate=30;Application.runInBackground=true;QualitySettings.vSyncCount=0;
            cameraPosition=BenchCrystalBall.Entrance;cameraRotation=Quaternion.LookRotation(new Vector3(-.25f,1.20f,-2.125f)-cameraPosition);cameraFov=70;ownsCamera=true;
            Application.onBeforeRender+=ApplyView;Camera.onPreCull+=BeforeCamera;BuildCorner();yield return null;
            if(mode!=1)StartRecorder();startTime=Time.time;Mark(mode==0?"Recorder probe":"Crystal ball");
            if(mode==0){yield return Pause(3);Finish(true);yield break;}
            Still("01_crystal_ball");yield return Pause(2.5f);
            Mark("Touch crystal ball");
            var touch=GameObject.Find("Magic crystal ball").GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            touch.activated.Invoke(new UnityEngine.XR.Interaction.Toolkit.ActivateEventArgs());
            Require(ball.Playing,"Crystal ball did not open.");
            yield return Move(BenchCrystalBall.Entrance,new Vector3(0,1.65f,-2.925f),36,2.5f);
            float videoEnd=Time.realtimeSinceStartup+20;while(ball.Stage!="Video" && Time.realtimeSinceStartup<videoEnd)yield return null;
            Require(ball.Stage=="Video","Story video did not start.");
            var player=Object.FindObjectsByType<VideoPlayer>(FindObjectsInactive.Include).First(p=>p.gameObject.name=="Crystal ball entrance exhibit");
            player.timeUpdateMode=VideoTimeUpdateMode.GameTime;
            yield return new WaitForSeconds(mode==1?2f:20f);
            // Recording-only edit to the live player's completion flag: original clip and story code stay unchanged.
            typeof(BenchCrystalBall).GetField("ended",Private).SetValue(ball,true);Mark("Existing scientist and mission title cards");
            while(ball.Playing)yield return null;yield return Pause(2.5f);
            Mark("Turn and approach bench");yield return Move(BenchCrystalBall.Entrance,new Vector3(-.30f,1.25f,1),70,6f);yield return Move(Wide,new Vector3(-.30f,1.25f,.95f),70,3f);yield return Pause(2.5f);Still("02_bench_wide");
            yield return Ask("q_light","What does blue light do?",false);
            var groups=BenchRoles.Letters.Select(l=>lab.Model.IdOfLetter(l)).ToArray();
            bool first=true;
            foreach(string group in groups)
            {yield return Mouse(false);yield return Predict(group==CausalLabModel.MemoryGroup || group=="grp_freeze");yield return Fire(group,first);first=false;}
            var freezeGroups=lab.Model.History.Where(t=>t.mouseLearnedFear && t.light==LightMode.Blue && t.Froze).Select(t=>t.groupId).Distinct().ToArray();
            Require(freezeGroups.Length==2,"Expected two learned-mouse freezing groups.");
            foreach(string group in freezeGroups)
            {
                yield return Mouse(true);yield return Predict(group=="grp_freeze");yield return Fire(group);
                if(report.liveReplies.Count==1)yield return Ask("q_control","Why do we need the control mouse?",true);
            }
            yield return BoardView();Still("04_evidence_board");Require(lab.Model.TestsUsed==6 && lab.Model.StageAComplete,"Stage A sequence is incomplete.");
            Mark("Open Stage B");yield return Key(UnityEngine.InputSystem.Key.G);yield return Pause(2.5f);Require(lab.Model.InStageB,"Stage B did not unlock.");
            yield return Mouse(false);yield return ToolView();Mark("Ring the learned tone");yield return Click(Object.FindAnyObjectByType<BenchBell>().transform);yield return Pause(2.5f);Require(lab.Model.ToneOn,"Bell did not turn the tone condition on.");
            Mark("Tone-only baseline: light off");yield return Key(UnityEngine.InputSystem.Key.L);yield return Pause(2.5f);yield return Predict(true);yield return Fire(null);
            Require(lab.Model.Last.Froze,"The tone-only baseline must freeze the learned mouse.");
            yield return ToolView();Mark("Amber on the memory group");yield return Click(Object.FindAnyObjectByType<BenchDial>().transform.Find("Face/Amber marker"));yield return Pause(2.5f);Require(lab.Model.SelectedLight==LightMode.Amber,"Amber position was not selected.");
            yield return Predict(false);yield return Fire(CausalLabModel.MemoryGroup);Require(!lab.Model.Last.Froze,"Amber on the memory group must stop freezing.");
            Mark("Claim immediately after the memory-group test");yield return Key(UnityEngine.InputSystem.Key.Enter);yield return Pause(2.5f);Require(lab.ClaimIsOpen,"Claim did not open.");
            yield return Key(UnityEngine.InputSystem.Key.Enter);yield return Pause(2.5f);yield return Key(UnityEngine.InputSystem.Key.Digit3);yield return Pause(2.5f);yield return Key(UnityEngine.InputSystem.Key.Digit1);yield return Pause(2.5f);yield return Key(UnityEngine.InputSystem.Key.Digit1);
            Require(lab.Model.Phase==LabPhase.Success,"The unchanged rules did not produce Success.");
            Mark("Success");yield return Pause(2.5f);Still("06_success");yield return Pause(5.5f);Finish(true);
        }
        void StartRecorder()
        {
            var config=ScriptableObject.CreateInstance<RecorderControllerSettings>();config.FrameRate=30;config.CapFrameRate=true;config.FrameRatePlayback=FrameRatePlayback.Constant;config.SetRecordModeToManual();
            var movie=ScriptableObject.CreateInstance<MovieRecorderSettings>();movie.name="Submission H264";movie.Enabled=true;movie.CaptureAlpha=false;movie.CaptureAudio=true;
            movie.EncoderSettings=new CoreEncoderSettings{Codec=CoreEncoderSettings.OutputCodec.MP4,EncodingQuality=CoreEncoderSettings.VideoEncodingQuality.Custom,TargetBitRate=20,EncodingProfile=CoreEncoderSettings.H264EncodingProfile.High,GopSize=60};
            movie.ImageInputSettings=new GameViewInputSettings{OutputWidth=1920,OutputHeight=1080};movie.OutputFile=Path.Combine(output,"Light_Switch_Automated_Demo");config.AddRecorderSettings(movie);
            recorder=new RecorderController(config);RecorderOptions.VerboseMode=false;recorder.PrepareRecording();Require(recorder.StartRecording(),"Unity Recorder could not start.");
            report.recording=true;report.video=movie.OutputFile+".mp4";
        }
        void BuildCorner()
        {
            var scene=SceneManager.CreateScene("Temporary recording label");var go=new GameObject("Automated demo label",typeof(RectTransform));SceneManager.MoveGameObjectToScene(go,scene);
            corner=go.AddComponent<Canvas>();corner.renderMode=RenderMode.ScreenSpaceOverlay;corner.sortingOrder=1000;
            var scale=go.AddComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1920,1080);
            var back=new GameObject("Label",typeof(RectTransform),typeof(Image));back.transform.SetParent(go.transform,false);var rt=(RectTransform)back.transform;rt.anchorMin=rt.anchorMax=new Vector2(0,1);rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(24,-22);rt.sizeDelta=new Vector2(292,46);back.GetComponent<Image>().color=new Color(.02f,.04f,.08f,.78f);back.GetComponent<Image>().raycastTarget=false;
            var textGo=new GameObject("Automated demo run",typeof(RectTransform));textGo.transform.SetParent(back.transform,false);var text=textGo.AddComponent<TextMeshProUGUI>();text.text="Automated demo run";text.fontSize=26;text.color=Color.white;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;BenchUi.ApplyFont(text);var tr=text.rectTransform;tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=tr.offsetMax=Vector2.zero;
        }
        void Still(string name)
        {
            ApplyView();
            var type=Type.GetType("Unity.Pipeline.Editor.Commands.Capture.CaptureCommands, Unity.Pipeline.Editor",true);
            type.GetMethod("CaptureGameView",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{1920,1080,camera.name,Path.Combine(output,"Stills",name+".png"),false,0,"camera","false"});
        }
        void BeforeCamera(Camera renderedCamera){if(renderedCamera==camera)ApplyView();}
        [BeforeRenderOrder(40000)]
        void ApplyView()
        {
            if(!ownsCamera || camera==null)return;demo.ReleaseCameraView();camera.transform.SetPositionAndRotation(cameraPosition,cameraRotation);camera.fieldOfView=cameraFov;
            if(controllers!=null)foreach(var renderer in controllers)if(renderer!=null)renderer.enabled=false;
            // Simulator help is an Editor overlay, not part of the lab being demonstrated.
            foreach(var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
                if(canvas!=corner && canvas.renderMode==RenderMode.ScreenSpaceOverlay)canvas.enabled=false;
        }
        void Finish(bool success)
        {
            if(finished)return;finished=true;report.success=success;report.tests=lab==null?0:lab.Model.TestsUsed;report.durationSeconds=Time.time-startTime;
            if(recorder!=null && recorder.IsRecording())recorder.StopRecording();report.recording=false;report.state=success?"complete":"failed";Save();
            EditorApplication.delayCall+=()=>EditorApplication.isPlaying=false;
        }
        void Fail(Exception error){report.error=error.GetBaseException().Message;Debug.LogWarning("Submission recording stopped: "+report.error);Finish(false);}
        public void Dispose()
        {
            Application.onBeforeRender-=ApplyView;
            Camera.onPreCull-=BeforeCamera;
            if(recorder!=null && recorder.IsRecording())recorder.StopRecording();
            foreach(var device in mutedDevices)if(device!=null && device.added)InputSystem.EnableDevice(device);
            Time.timeScale=oldTimeScale<=0?1:oldTimeScale;Application.targetFrameRate=oldTarget;QualitySettings.vSyncCount=oldVsync;
            ReasoningLog.DirectoryOverride=null;
        }
    }
}
#endif
