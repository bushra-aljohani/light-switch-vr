using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>Visual children only. Original tool/actor objects, interaction components and state drivers remain in place.</summary>
    [DefaultExecutionOrder(500)]
    public sealed class BenchKimiVisuals : MonoBehaviour
    {
        public BenchPresentationSettings settings;
        public Transform dialFace, existingPointer, existingDome;
        public Renderer existingBellRing;
        readonly List<MouseVisual> mice = new List<MouseVisual>();
        Transform dialPart, pointer, bellPart, plunger, dome;
        Quaternion dialHome;
        Vector3 bellHome, plungerHome;
        float domeHome;
        MaterialPropertyBlock block;
        class MouseVisual { public Renderer source; public Renderer[] visual; public Color baseTint; public Transform root; public Vector3 home; public BenchChamber chamber; }

        IEnumerator Start()
        {
            block = new MaterialPropertyBlock();
            yield return null;
            if(settings==null) yield break;
            if(settings.kimiMouse!=null)
                foreach(var actor in FindObjectsByType<BenchMouseActor>(FindObjectsSortMode.None)) ReplaceMouse(actor);
            var dial=FindAnyObjectByType<BenchDial>();
            if(dial!=null && settings.kimiDial!=null)
            {
                var face=dialFace!=null?dialFace:Find(dial.transform,"Face");
                if(face==null) face=dial.transform;
                pointer=existingPointer!=null?existingPointer:Find(dial.transform,"Pointer pivot");
                if(pointer==null) pointer=Find(dial.transform,"Pointer Pivot");
                if(pointer==null) { var tip=Find(dial.transform,"Pointer"); if(tip!=null)pointer=tip.parent; }
                var root=Instantiate(settings.kimiDial,face); root.name="Kimi dial visual";
                root.transform.localPosition=Vector3.zero;
                foreach(var r in dial.GetComponentsInChildren<MeshRenderer>())
                    if(!r.transform.IsChildOf(root.transform) && (r.name=="Plate" || r.name=="Knob")) r.enabled=false;
                var indicator=Find(dial.transform,"Pointer");
                if(indicator!=null && indicator.TryGetComponent<Renderer>(out var indicatorRenderer))indicatorRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var bodyRenderers=root.GetComponentsInChildren<Renderer>();
                if(bodyRenderers.Length>0)
                {
                    var bounds=bodyRenderers[0].bounds;foreach(var r in bodyRenderers)bounds.Encapsulate(r.bounds);
                    root.transform.position+=Vector3.up*(dial.transform.position.y-bounds.min.y);
                }
                var markings=Find(root.transform,"Three_Markings"); if(markings!=null)markings.gameObject.SetActive(false); // existing state markers stay authoritative
                dialPart=Find(root.transform,"Dial"); if(dialPart!=null)dialHome=dialPart.localRotation;
            }
            var bell=FindAnyObjectByType<BenchBell>();
            if(bell!=null && settings.kimiBell!=null)
            {
                dome=existingDome!=null?existingDome:Find(bell.transform,"Dome"); if(dome!=null)domeHome=dome.localPosition.y;
                var root=Instantiate(settings.kimiBell,bell.transform); root.name="Kimi bell visual"; root.transform.localPosition=Vector3.zero;
                foreach(var r in bell.GetComponentsInChildren<MeshRenderer>())
                    if(!r.transform.IsChildOf(root.transform) && (r.name=="Dome" || r.name=="Base" || r.name=="Knob")) r.enabled=false;
                bellPart=Find(root.transform,"Brass_Dome"); plunger=Find(root.transform,"Plunger");
                if(bellPart!=null)bellHome=bellPart.localPosition; if(plunger!=null)plungerHome=plunger.localPosition;
            }
        }

        void ReplaceMouse(BenchMouseActor actor)
        {
            var model=actor.transform.Find("Model"); if(model==null)return;
            var original=model.GetComponentsInChildren<Renderer>();
            var root=Instantiate(settings.kimiMouse,model); root.name="Kimi mouse visual";
            // FBX file-unit/root conversion stays intact; compensate only for the legacy visual's 0.14 presentation scale.
            float inherited=Mathf.Max(0.001f,Mathf.Abs(model.lossyScale.x));
            root.transform.localScale/=inherited; root.transform.localPosition=Vector3.zero;
            var renderers=root.GetComponentsInChildren<Renderer>();
            Renderer source=null;
            foreach(var r in original) { if(source==null && (r.name.Contains("Body") || r.name.Contains("Head"))) source=r; r.enabled=false; }
            foreach(var r in renderers) {r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows=true;}
            if(source!=null)mice.Add(new MouseVisual{source=source,visual=renderers,baseTint=settings.fur.GetColor("_BaseColor"),root=root.transform,home=root.transform.localPosition,chamber=actor.GetComponentInParent<BenchChamber>()});
        }

        void LateUpdate()
        {
            if(dialPart!=null && pointer!=null)
                dialPart.localRotation=dialHome*Quaternion.AngleAxis(Mathf.DeltaAngle(0f,pointer.localEulerAngles.y),Vector3.forward);
            if(dome!=null)
            {
                Vector3 delta=dome.parent.TransformVector(Vector3.up*(dome.localPosition.y-domeHome));
                if(bellPart!=null)bellPart.localPosition=bellHome+bellPart.parent.InverseTransformVector(delta);
                if(plunger!=null)plunger.localPosition=plungerHome+plunger.parent.InverseTransformVector(delta);
            }
            if(block==null)return;
            if(existingBellRing!=null)
            {
                existingBellRing.GetPropertyBlock(block);
                existingBellRing.enabled=block.GetColor("_EmissionColor").maxColorComponent>0.001f;
            }
            foreach(var mouse in mice)
            {
                if(mouse.source==null)continue;
                // Keep the displayed mesh within the existing glass, including the legacy fast/stretch pose. Actor/colliders are not moved.
                mouse.root.localPosition=mouse.home;
                if(mouse.chamber!=null && mouse.visual.Length>0)
                {
                    var collider=mouse.chamber.GetComponent<Collider>();
                    if(collider!=null)
                    {
                        var limits=collider.bounds; limits.Expand(-0.012f);
                        var bounds=mouse.visual[0].bounds;foreach(var r in mouse.visual)bounds.Encapsulate(r.bounds);
                        Vector3 delta=Vector3.zero;
                        if(bounds.min.x<limits.min.x)delta.x=limits.min.x-bounds.min.x;else if(bounds.max.x>limits.max.x)delta.x=limits.max.x-bounds.max.x;
                        if(bounds.min.z<limits.min.z)delta.z=limits.min.z-bounds.min.z;else if(bounds.max.z>limits.max.z)delta.z=limits.max.z-bounds.max.z;
                        float floor=mouse.chamber.mouseRoot.position.y;
                        if(bounds.min.y<floor)delta.y=floor-bounds.min.y;
                        mouse.root.position+=delta;
                    }
                }
                mouse.source.GetPropertyBlock(block); Color tint=block.GetColor("_BaseColor");
                if(tint.maxColorComponent<0.01f)tint=mouse.baseTint;
                Color multiplier=new Color(tint.r/Mathf.Max(0.01f,mouse.baseTint.r),tint.g/Mathf.Max(0.01f,mouse.baseTint.g),tint.b/Mathf.Max(0.01f,mouse.baseTint.b),1f);
                foreach(var r in mouse.visual)
                {
                    if(r==null)continue;
                    r.GetPropertyBlock(block); block.SetColor("_BaseColor",multiplier); r.SetPropertyBlock(block);
                }
            }
        }
        static Transform Find(Transform root,string name)
        {
            foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;
            return null;
        }
    }
}
