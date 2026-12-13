using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LightSwitch.EditorTools
{
    /// <summary>Bench-only art assets and their explicit builder hook. Existing generator materials are not edited.</summary>
    public static class BenchPresentationSetup
    {
        const string SettingsPath = "Assets/_Project/Data/BenchPresentation.asset";
        const string Art = "Assets/_Project/Art/Materials/Submission/";
        const string Data = "Assets/_Project/Data/";

        [MenuItem("Tools/Light Switch/Polish/Apply Submission Presentation")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play before applying presentation.");
            EnsureAssets();
            var scene = SceneManager.GetSceneByPath("Assets/_Project/Scenes/CausalLabBench.unity");
            if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/CausalLabBench.unity", OpenSceneMode.Additive);
            ApplyToScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void ApplyToScene(Scene scene)
        {
            var settings = AssetDatabase.LoadAssetAtPath<BenchPresentationSettings>(SettingsPath);
            if (settings == null) return;
            var roots = scene.GetRootGameObjects();
            var lab = roots.SelectMany(r => r.GetComponentsInChildren<CausalLabController>(true)).FirstOrDefault();
            if (lab == null || !lab.BenchMode) return;
            var presentation = lab.GetComponent<BenchPresentation>() ?? lab.gameObject.AddComponent<BenchPresentation>();
            presentation.settings = settings; presentation.ApplySurfaces();
            if (lab.GetComponent<BenchQuestLinkSupport>() == null) lab.gameObject.AddComponent<BenchQuestLinkSupport>();
            var comfort=lab.GetComponent<BenchRightHandComfort>()??lab.gameObject.AddComponent<BenchRightHandComfort>();
            comfort.vignettePrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/TunnelingVignette/TunnelingVignette.prefab");
            var primitiveIntro=lab.GetComponent<BenchNobelVisuals>();if(primitiveIntro!=null)Object.DestroyImmediate(primitiveIntro);
            var crystal=lab.GetComponent<BenchCrystalBall>()??lab.gameObject.AddComponent<BenchCrystalBall>();
            crystal.settings=settings;
            lab.GetComponent<BenchIntro>().crystal=crystal;
            BenchKimiSetup.Apply(scene,settings,lab.gameObject);
            var rayVisibility=lab.GetComponent<BenchRayVisibility>()??lab.gameObject.AddComponent<BenchRayVisibility>();
            foreach(var root in roots)
                foreach(var wand in root.GetComponentsInChildren<LightWand>(true))
                {
                    var selection=lab.GetComponent<BenchGroupSelection>()??lab.gameObject.AddComponent<BenchGroupSelection>();
                    selection.wand=wand;
                    rayVisibility.wand=wand;rayVisibility.wandBeam=new SerializedObject(wand).FindProperty("beamRenderer").objectReferenceValue as Renderer;
                }
            foreach (var root in roots)
            {
                foreach (var volume in root.GetComponentsInChildren<Volume>(true)) volume.sharedProfile = settings.volume;
                foreach (var light in root.GetComponentsInChildren<Light>(true))
                    if (light.name == "Soft Light")
                    {
                        light.color = new Color(1f,0.97f,0.91f); light.intensity = 1.65f;
                        light.shadows = LightShadows.Soft; light.shadowStrength = 0.6f;
                        light.shadowBias = 0.02f; light.shadowNormalBias = 0.18f;
                    }
                foreach (var monitor in root.GetComponentsInChildren<BenchMouseMonitor>(true))
                {
                    var so = new SerializedObject(monitor); so.FindProperty("furMaterial").objectReferenceValue=settings.fur; so.ApplyModifiedPropertiesWithoutUndo();
                }
                foreach(var chamber in root.GetComponentsInChildren<BenchChamber>(true))
                {
                    if(chamber.selectedLabel==null)continue;
                    var label=chamber.selectedLabel.transform;label.SetParent(chamber.transform,false);
                    float depth=chamber.GetComponent<BoxCollider>().size.z;
                    label.localPosition=new Vector3(0f,0.045f,-depth*0.5f-0.008f);label.localRotation=Quaternion.identity;
                    var text=label.GetComponent<TMPro.TMP_Text>();text.fontSize=0.13f;text.color=Color.white;text.rectTransform.sizeDelta=new Vector2(0.16f,0.035f);
                    if(label.Find("Tag backing")==null)
                    {
                        var backing=GameObject.CreatePrimitive(PrimitiveType.Quad);backing.name="Tag backing";Object.DestroyImmediate(backing.GetComponent<Collider>());
                        backing.transform.SetParent(label,false);backing.transform.localPosition=new Vector3(0,0,0.002f);backing.transform.localScale=new Vector3(0.165f,0.037f,1f);
                        var material=AssetDatabase.LoadAssetAtPath<Material>(Art+"SelectedTag.mat");
                        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",new Color(0.035f,0.085f,0.16f));AssetDatabase.CreateAsset(material,Art+"SelectedTag.mat");}
                        var renderer=backing.GetComponent<Renderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
                    }
                    else label.Find("Tag backing").localScale=new Vector3(0.165f,0.037f,1f);
                }
            }
            var probe = roots.SelectMany(r => r.GetComponentsInChildren<ReflectionProbe>(true)).FirstOrDefault();
            if (probe == null)
            {
                var go = new GameObject("Bench room reflection"); SceneManager.MoveGameObjectToScene(go,scene);
                probe = go.AddComponent<ReflectionProbe>();
            }
            probe.transform.position = new Vector3(0f,1.4f,1f);
            probe.mode=ReflectionProbeMode.Baked; probe.boxProjection=true; probe.size=new Vector3(6f,3.2f,5f);
            probe.resolution=128; probe.nearClipPlane=0.05f; probe.farClipPlane=12f; probe.intensity=0.65f;
            probe.clearFlags=ReflectionProbeClearFlags.SolidColor; probe.backgroundColor=new Color(0.7f,0.74f,0.8f);
            var baked=AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/_Project/Art/Reflections/BenchRoom.exr");
            if(baked!=null) probe.bakedTexture=baked;
            var previousScene=SceneManager.GetActiveScene();
            foreach(var root in roots)foreach(var t in root.GetComponentsInChildren<Transform>(true))
            {
                if(t.name=="Front wall")t.position=new Vector3(0,1.5f,-3.1f);
                else if(t.name=="Left wall" || t.name=="Right wall"){var p=t.position;p.z=-0.5f;t.position=p;t.localScale=new Vector3(0.1f,3f,5.4f);}
                else if(t.name=="Ceiling"){var p=t.position;p.z=-0.5f;t.position=p;t.localScale=new Vector3(6f,0.1f,5.4f);}
            }
            var labSettings=new SerializedObject(lab);labSettings.FindProperty("llmModel").stringValue=OpenRouterLabPartner.DefaultModel;labSettings.ApplyModifiedPropertiesWithoutUndo();
            SceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode=AmbientMode.Flat; RenderSettings.ambientLight=new Color(0.52f,0.55f,0.60f);
            RenderSettings.reflectionIntensity=0.75f;
            if(previousScene.IsValid() && previousScene.isLoaded)SceneManager.SetActiveScene(previousScene);
        }

        public static void BakeReflection()
        {
            var scene=SceneManager.GetSceneByPath("Assets/_Project/Scenes/CausalLabBench.unity");
            if(!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Bench must be open.");
            var probe=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ReflectionProbe>()).First();
            Directory.CreateDirectory("Assets/_Project/Art/Reflections");
            const string path="Assets/_Project/Art/Reflections/BenchRoom.exr";
            var previousScene=SceneManager.GetActiveScene();
            var hidden=new List<Renderer>();
            foreach(var root in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
                if(root.parent==null && root.gameObject.scene!=scene)
                    foreach(var renderer in root.GetComponentsInChildren<Renderer>()) if(renderer.enabled){renderer.enabled=false;hidden.Add(renderer);}
            bool success;
            try {SceneManager.SetActiveScene(scene);success=Lightmapping.BakeReflectionProbe(probe,path);}
            finally {foreach(var renderer in hidden)if(renderer!=null)renderer.enabled=true;if(previousScene.IsValid() && previousScene.isLoaded)SceneManager.SetActiveScene(previousScene);}
            if(!success) throw new InvalidOperationException("Reflection probe bake failed.");
            AssetDatabase.ImportAsset(path);
            probe.bakedTexture=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }

        static void EnsureAssets()
        {
            Directory.CreateDirectory(Art);
            AssetDatabase.Refresh();
            var settings=AssetDatabase.LoadAssetAtPath<BenchPresentationSettings>(SettingsPath);
            if(settings==null) { settings=ScriptableObject.CreateInstance<BenchPresentationSettings>(); AssetDatabase.CreateAsset(settings,SettingsPath); }
            ImportTexture("wood_table_001"); ImportTexture("granite_tile"); ImportTexture("plastered_wall_02");
            settings.benchTop=Lit("PolishBenchTop",new Color(0.9f,0.87f,0.8f),0.44f,0f,"wood_table_001",new Vector2(1.5f,0.8f),0.12f);
            settings.floor=Lit("PolishFloor",new Color(0.88f,0.9f,0.94f),0.26f,0f,"granite_tile",new Vector2(4f,4f),0.12f);
            settings.wall=Lit("PolishWall",new Color(0.93f,0.94f,0.96f),0.12f,0f,"plastered_wall_02",new Vector2(2f,2f),0.10f);
            settings.metal=Lit("PolishMetal",new Color(0.48f,0.55f,0.62f),0.72f,0.8f,null,Vector2.one,0f);
            settings.brass=Lit("PolishBrass",new Color(0.55f,0.39f,0.18f),0.78f,0.9f,null,Vector2.one,0f);
            settings.rubber=Lit("PolishRubber",new Color(0.045f,0.055f,0.07f),0.18f,0f,null,Vector2.one,0f);
            settings.fur=Lit("PolishMouseFur",new Color(0.9f,0.87f,0.82f),0.12f,0f,null,Vector2.one,0f);
            var glass=AssetDatabase.LoadAssetAtPath<Material>(Art+"PolishGlass.mat");
            if(glass==null) { glass=new Material(Shader.Find("LightSwitch/Bench Glass")); AssetDatabase.CreateAsset(glass,Art+"PolishGlass.mat"); }
            settings.glass=glass;
            settings.channelPrefab=GatePreview();
            settings.neuronPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Neuron.prefab");
            settings.storyVideo=AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>("Assets/_Project/Video/Light_Switch_Story.mp4");
            settings.volume=Volume(); settings.pcPipeline=Pipeline();
            BenchKimiSetup.Prepare(settings);
            EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets();
        }

        static GameObject GatePreview()
        {
            const string path="Assets/_Project/Prefabs/IntroGate.prefab";
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
            var root=PrefabUtility.LoadPrefabContents("Assets/_Project/Prefabs/ChannelPatch.prefab");
            try
            {
                var gate=root.GetComponent<GateChannel>()??root.AddComponent<GateChannel>();
                var all=root.GetComponentsInChildren<Transform>(true);
                var positive=all.First(t=>t.name.Contains("Half_PosX"));var negative=all.First(t=>t.name.Contains("Half_NegX"));
                var so=new SerializedObject(gate);
                so.FindProperty("halfPosX").objectReferenceValue=positive;so.FindProperty("halfNegX").objectReferenceValue=negative;
                var renderers=positive.GetComponentsInChildren<Renderer>().Concat(negative.GetComponentsInChildren<Renderer>()).ToArray();
                var array=so.FindProperty("halfRenderers");array.arraySize=renderers.Length;
                for(int i=0;i<renderers.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];
                so.ApplyModifiedPropertiesWithoutUndo();return PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally {PrefabUtility.UnloadPrefabContents(root);}
        }

        static void ImportTexture(string id)
        {
            string folder="Assets/ThirdParty/PolyHaven/"+id+"/";
            foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{folder.TrimEnd('/')}))
            {
                var path=AssetDatabase.GUIDToAssetPath(guid);
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(importer==null) continue;
                bool normal=path.Contains("_nor_gl_");
                importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
                importer.sRGBTexture=!normal; importer.maxTextureSize=1024; importer.mipmapEnabled=true;
                importer.wrapMode=TextureWrapMode.Repeat; importer.anisoLevel=4;
                importer.SaveAndReimport();
            }
        }
        static Material Lit(string name,Color color,float smooth,float metal,string id,Vector2 tiling,float normalStrength)
        {
            string path=Art+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material!=null) return material; // The referenced art asset owns its values after creation.
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};
            material.SetColor("_BaseColor",color); material.SetFloat("_Smoothness",smooth); material.SetFloat("_Metallic",metal);
            material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor",Color.black);
            if(id!=null)
            {
                material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/PolyHaven/"+id+"/"+id+"_diff_1k.jpg"));
                material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/PolyHaven/"+id+"/"+id+"_nor_gl_1k.jpg"));
                material.SetTextureScale("_BaseMap",tiling); material.SetTextureScale("_BumpMap",tiling);
                material.SetFloat("_BumpScale",normalStrength); material.EnableKeyword("_NORMALMAP");
            }
            AssetDatabase.CreateAsset(material,path); return material;
        }
        static VolumeProfile Volume()
        {
            const string path=Data+"BenchSubmissionVolume.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if(profile!=null) return profile;
            profile=ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile,path);
            var bloom=profile.Add<Bloom>(true); bloom.threshold.Override(1.15f); bloom.intensity.Override(0.16f); bloom.scatter.Override(0.45f);
            var tone=profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var grade=profile.Add<ColorAdjustments>(true); grade.postExposure.Override(0.3f); grade.contrast.Override(4f); grade.saturation.Override(-3f);
            var warm=profile.Add<WhiteBalance>(true); warm.temperature.Override(3f); warm.tint.Override(0f);
            foreach(var component in profile.components) AssetDatabase.AddObjectToAsset(component,profile);
            EditorUtility.SetDirty(profile); return profile;
        }

        static UniversalRenderPipelineAsset Pipeline()
        {
            const string path=Data+"BenchLinkURP.asset", rendererPath=Data+"BenchLinkRenderer.asset";
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if(pipeline!=null) return pipeline;
            var source=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(source==null) throw new InvalidOperationException("URP pipeline required.");
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source),path);
            pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            var so=new SerializedObject(pipeline);
            var renderers=so.FindProperty("m_RendererDataList");
            var original=renderers.GetArrayElementAtIndex(0).objectReferenceValue as ScriptableRendererData;
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original),rendererPath);
            var renderer=AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendererPath);
            renderers.GetArrayElementAtIndex(0).objectReferenceValue=renderer;
            Bool(so,"m_MainLightShadowsSupported",true); Bool(so,"m_SoftShadowsSupported",true); Bool(so,"m_AdditionalLightShadowsSupported",false);
            Bool(so,"m_RequireDepthTexture",true);
            so.FindProperty("m_ShadowDistance").floatValue=8f;
            so.FindProperty("m_ShadowCascadeCount").intValue=1;
            so.FindProperty("m_MainLightShadowmapResolution").intValue=1024;
            so.ApplyModifiedPropertiesWithoutUndo(); pipeline.supportsHDR=true;
            var feature=ScriptableObject.CreateInstance("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion") as ScriptableRendererFeature;
            if(feature==null) throw new InvalidOperationException("Installed URP SSAO feature unavailable.");
            feature.name="Bench SSAO (low cost)";
            var fs=new SerializedObject(feature); var parameters=fs.FindProperty("m_Settings");
            SetEnum(parameters,"Source","Depth"); SetEnum(parameters,"SampleCount","Low");
            var down=parameters.FindPropertyRelative("Downsample"); if(down!=null) down.boolValue=true;
            var after=parameters.FindPropertyRelative("AfterOpaque"); if(after!=null) after.boolValue=true;
            var strength=parameters.FindPropertyRelative("Intensity"); if(strength!=null) strength.floatValue=0.45f;
            var radius=parameters.FindPropertyRelative("Radius"); if(radius!=null) radius.floatValue=0.12f;
            fs.ApplyModifiedPropertiesWithoutUndo();
            renderer.rendererFeatures.Add(feature); AssetDatabase.AddObjectToAsset(feature,renderer); renderer.SetDirty();
            EditorUtility.SetDirty(renderer); EditorUtility.SetDirty(pipeline); return pipeline;
        }
        static void Bool(SerializedObject so,string field,bool value) { var p=so.FindProperty(field); if(p!=null)p.boolValue=value; }
        static void SetEnum(SerializedProperty parent,string field,string name)
        {
            var p=parent?.FindPropertyRelative(field); if(p==null || p.propertyType!=SerializedPropertyType.Enum) return;
            int i=Array.IndexOf(p.enumNames,name); if(i>=0)p.enumValueIndex=i;
        }
    }
}
