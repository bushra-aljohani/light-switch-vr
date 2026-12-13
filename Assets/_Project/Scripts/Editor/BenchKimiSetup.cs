using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LightSwitch.EditorTools
{
    public static class BenchKimiSetup
    {
        const string Folder="Assets/_Project/Art/Kimi/";
        [Serializable] class Sources { public Source[] items; }
        [Serializable] class Source { public string asset,name,baseMap,normalMap,ormMap; public Color color; public float metallic,roughness; }

        public static void Prepare(BenchPresentationSettings settings)
        {
            string data=Folder+"SourceMaterials.json";
            if(!File.Exists(data))return;
            Directory.CreateDirectory(Folder+"Materials"); AssetDatabase.Refresh();
            var source=JsonUtility.FromJson<Sources>(File.ReadAllText(data));
            foreach(var group in source.items.GroupBy(m=>m.asset))
            {
                string path=Folder+group.Key+".fbx";
                var importer=AssetImporter.GetAtPath(path) as ModelImporter; if(importer==null)continue;
                importer.globalScale=1f; importer.addCollider=false; importer.importCameras=false; importer.importLights=false;
                foreach(var definition in group)
                {
                    string materialPath=Folder+"Materials/"+definition.name+".mat";
                    var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if(material==null)
                    {
                        material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=definition.name,enableInstancing=true};
                        Color color=definition.color.gamma; color.a=definition.color.a;
                        material.SetColor("_BaseColor",color); material.SetFloat("_Metallic",definition.metallic);
                        material.SetFloat("_Smoothness",1f-definition.roughness);
                        if(!string.IsNullOrEmpty(definition.baseMap)) material.SetTexture("_BaseMap",Texture(definition.baseMap,false));
                        if(!string.IsNullOrEmpty(definition.normalMap)) {material.SetTexture("_BumpMap",Texture(definition.normalMap,true));material.SetFloat("_BumpScale",0.3f);material.EnableKeyword("_NORMALMAP");}
                        if(!string.IsNullOrEmpty(definition.ormMap))
                        {
                            material.SetTexture("_MetallicGlossMap",PackORM(definition.ormMap)); material.EnableKeyword("_METALLICSPECGLOSSMAP");
                            material.SetFloat("_Metallic",1f); material.SetFloat("_Smoothness",1f);
                        }
                        if(color.a<0.99f)
                        {
                            material.SetFloat("_Surface",1f);material.SetFloat("_ZWrite",0f);
                            material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=3000;
                        }
                        AssetDatabase.CreateAsset(material,materialPath);
                    }
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),definition.name),material);
                }
                importer.SaveAndReimport();
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                switch(group.Key)
                {
                    case "Cute_Lab_Mouse":settings.kimiMouse=model;break;
                    case "Lab_Control_Knob":settings.kimiDial=model;break;
                    case "Brass_Service_Bell":settings.kimiBell=model;break;
                    case "Modern_Lab_Wall_Shelf":settings.kimiShelf=model;break;
                    case "Potted_Lab_Plant":settings.kimiPlant=model;break;
                    case "Modern_Lab_Sink":settings.kimiSink=model;break;
                }
            }
            EditorUtility.SetDirty(settings); AssetDatabase.SaveAssetIfDirty(settings);
        }
        static Texture2D Texture(string name,bool normal)
        {
            string path=Folder+"Textures/"+name;
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer!=null)
            {
                importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
                importer.sRGBTexture=!normal;importer.maxTextureSize=1024;importer.mipmapEnabled=true;importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Texture2D PackORM(string name)
        {
            const string output=Folder+"Textures/Cute_Mouse_MetallicSmoothness.png";
            var existing=AssetDatabase.LoadAssetAtPath<Texture2D>(output);if(existing!=null)return existing;
            string path=Folder+"Textures/"+name;
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            importer.sRGBTexture=false;importer.isReadable=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=1024;importer.SaveAndReimport();
            var source=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var pixels=source.GetPixels32();for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(pixels[i].b,0,0,(byte)(255-pixels[i].g));
            var packed=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false,true);packed.SetPixels32(pixels);packed.Apply();
            File.WriteAllBytes(output,packed.EncodeToPNG());UnityEngine.Object.DestroyImmediate(packed);
            importer.isReadable=false;importer.SaveAndReimport();AssetDatabase.ImportAsset(output);
            var resultImporter=AssetImporter.GetAtPath(output) as TextureImporter;resultImporter.sRGBTexture=false;resultImporter.maxTextureSize=1024;resultImporter.mipmapEnabled=true;resultImporter.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(output);
        }

        public static void Apply(Scene scene,BenchPresentationSettings settings,GameObject lab)
        {
            if(settings.kimiMouse==null)return;
            var swap=lab.GetComponent<BenchKimiVisuals>()??lab.AddComponent<BenchKimiVisuals>();swap.settings=settings;
            foreach(var root in scene.GetRootGameObjects())
            {
                foreach(var dial in root.GetComponentsInChildren<BenchDial>(true))
                {
                    var so=new SerializedObject(dial);swap.dialFace=so.FindProperty("face").objectReferenceValue as Transform;swap.existingPointer=so.FindProperty("pointer").objectReferenceValue as Transform;
                }
                foreach(var bell in root.GetComponentsInChildren<BenchBell>(true))
                {
                    var so=new SerializedObject(bell);swap.existingDome=so.FindProperty("dome").objectReferenceValue as Transform;
                    swap.existingBellRing=so.FindProperty("ringRenderer").objectReferenceValue as Renderer;
                }
            }
            var props=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Kimi room props");
            if(props!=null)return;
            props=new GameObject("Kimi room props");SceneManager.MoveGameObjectToScene(props,scene);
            Prop(settings.kimiShelf,props.transform,new Vector3(-2.78f,1.28f,0.65f),90f);
            Prop(settings.kimiSink,props.transform,new Vector3(2.35f,0f,-0.8f),-90f);
            Prop(settings.kimiPlant,props.transform,new Vector3(-2.15f,0f,-1.35f),0f);
        }
        static void Prop(GameObject prefab,Transform parent,Vector3 position,float yaw)
        {
            if(prefab==null)return;
            var anchor=new GameObject(prefab.name+" base pivot").transform;anchor.SetParent(parent,false);anchor.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent.gameObject.scene);model.transform.SetParent(anchor,false);
            var renderers=model.GetComponentsInChildren<Renderer>();var bounds=new Bounds(anchor.position,Vector3.zero);
            if(renderers.Length>0){bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);}
            model.transform.position+=anchor.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            foreach(var r in renderers){r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;}
        }
    }
}
