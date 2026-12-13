using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightSwitch
{
    /// <summary>The normal XR UI ray selects and fires. The wand only draws the recorded experiment's beam.</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class BenchGroupSelection : MonoBehaviour
    {
        public LightWand wand;
        public int GroupLayer {get;private set;}=31;
        CausalLabController lab;
        NearFarInteractor right;
        LineRenderer beam;
        Material material;
        Transform beamTarget;
        float beamAt=-10f;
        int firedFrame=-1;

        void Start()
        {
            lab=GetComponent<CausalLabController>();
            var nodes=FindObjectsByType<GroupNode>(FindObjectsSortMode.None);
            var occupied=new HashSet<int>();foreach(var c in FindObjectsByType<Collider>(FindObjectsSortMode.None))occupied.Add(c.gameObject.layer);
            while(GroupLayer>7 && occupied.Contains(GroupLayer))GroupLayer--;
            var groupUi=new GameObject("Group selection buttons",typeof(RectTransform));groupUi.transform.SetParent(FindAnyObjectByType<CircuitView>().transform,false);
            var uiRoot=BenchUi.World(groupUi,6000,4000,0.001f);
            var caster=groupUi.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();caster.checkFor3DOcclusion=false;caster.checkFor2DOcclusion=false;
            foreach(var node in nodes)
            {
                node.gameObject.layer=GroupLayer;
                var sphere=node.GetComponent<SphereCollider>();
                if(sphere!=null)
                    foreach(var mesh in node.GetComponentsInChildren<MeshFilter>())if(mesh.name=="Cell" && mesh.sharedMesh!=null)
                    {var ext=Vector3.Scale(mesh.sharedMesh.bounds.extents,mesh.transform.localScale);sphere.radius=Mathf.Max(ext.x,Mathf.Max(ext.y,ext.z));break;}
                node.Clicked+=OnClicked;
                // These transparent button faces use the same GraphicRaycaster/trigger path as the working lab buttons.
                var button=BenchUi.Button(uiRoot,"Choose group "+node.Id,"",20,0,0,480,480,()=>SelectAndFire(node));
                var buttonRect=(RectTransform)button.transform;buttonRect.pivot=new Vector2(0.5f,0.5f);buttonRect.position=node.transform.TransformPoint(new Vector3(0,0,-0.30f));
                var colors=button.colors;colors.normalColor=colors.highlightedColor=colors.pressedColor=colors.selectedColor=Color.clear;button.colors=colors;
                button.GetComponent<Image>().color=Color.clear;
                button.GetComponent<CanvasRenderer>().cullTransparentMesh=false;
                var hover=button.gameObject.AddComponent<BenchGroupButtonHover>();hover.node=node;
            }
            foreach(var ray in FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(ray.transform.parent!=null && ray.transform.parent.name=="Right Controller")right=ray;
            if(wand!=null)
            {
                wand.SetLight(false);wand.enabled=false;
                var grab=wand.GetComponent<XRGrabInteractable>();if(grab!=null)grab.enabled=false;
                foreach(var r in wand.GetComponentsInChildren<Renderer>())if(r.name=="Beam")r.enabled=false;
                material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetFloat("_Surface",1);material.SetFloat("_ZWrite",0);
                material.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=3000;
                beam=new GameObject("Recorded test visual beam").AddComponent<LineRenderer>();beam.sharedMaterial=material;
                beam.positionCount=2;beam.startWidth=0.006f;beam.endWidth=0.015f;beam.numCapVertices=6;beam.enabled=false;
                beam.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            lab.TestStarted+=OnTest;
        }
        void OnClicked(GroupNode node){SelectAndFire(node);}
        public void SelectAndFire(GroupNode node)
        {
            if(node==null || lab.Busy || lab.InputLocked || lab.ClaimIsOpen || lab.Model.Finished || firedFrame==Time.frameCount)return;
            firedFrame=Time.frameCount;if(lab.Model.SelectedGroup!=node.Id)lab.SelectGroup(node.Id);lab.FireNow();
        }
        void Update()
        {
            if(right!=null && right.isActiveAndEnabled && (right.uiPressInput.ReadWasPerformedThisFrame() || right.activateInput.ReadWasPerformedThisFrame()))
            {
                bool ui=right.TryGetUIModel(out var model) && model.currentRaycast.isValid && model.currentRaycast.gameObject.GetComponentInParent<Selectable>()!=null;
                if(!ui)foreach(var hovered in right.interactablesHovered)
                    if(hovered is Component c && c.GetComponentInParent<GroupNode>() is GroupNode node){SelectAndFire(node);break;}
            }
            bool headset=GetComponent<BenchQuestLinkSupport>()?.HeadsetActive==true;
            if(!headset && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame && Camera.main!=null &&
                (EventSystem.current==null || !EventSystem.current.IsPointerOverGameObject()))
            {
                var ray=Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
                if(Physics.Raycast(ray,out var hit,10f,1<<GroupLayer) && hit.collider.GetComponent<GroupNode>() is GroupNode node)SelectAndFire(node);
            }
            if(beam==null)return;
            float age=Time.time-beamAt;beam.enabled=beamTarget!=null && age<0.7f;
            if(beam.enabled)
            {
                beam.SetPosition(0,wand.Tip.position);beam.SetPosition(1,Vector3.Lerp(wand.Tip.position,beamTarget.position,Mathf.SmoothStep(0,1,age/0.12f)));
                float alpha=0.45f*Mathf.Clamp01((0.7f-age)/0.3f);
                material.SetColor("_BaseColor",lab.Model.SelectedLight==LightMode.Amber?new Color(1f,0.55f,0.08f,alpha):new Color(0.08f,0.4f,1f,alpha));
            }
        }
        void OnTest(TestResult result)
        {
            beamTarget=result.groupId==null?null:FindAnyObjectByType<CircuitView>().Node(result.groupId)?.transform;beamAt=Time.time;
        }
        void OnDestroy()
        {
            if(lab!=null)lab.TestStarted-=OnTest;
            if(beam!=null)Destroy(beam.gameObject);if(material!=null)Destroy(material);
        }
    }
    public sealed class BenchGroupButtonHover : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
    {
        public GroupNode node;
        public void OnPointerEnter(PointerEventData e){if(node!=null)node.PointerHovered=true;}
        public void OnPointerExit(PointerEventData e){if(node!=null)node.PointerHovered=false;}
    }
}
