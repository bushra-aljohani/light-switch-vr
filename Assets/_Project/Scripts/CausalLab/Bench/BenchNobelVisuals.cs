using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;

namespace LightSwitch
{
    /// <summary>Intro-only copies of the existing Gate and NeuroMorpho assets. No experiment or lab-model input.</summary>
    public sealed class BenchNobelVisuals : MonoBehaviour
    {
        public BenchPresentationSettings settings;
        public Transform FixedStage;
        Transform stage;
        GameObject gateRoot, neuronRoot;
        GateChannel channel;
        NeuronCell neuron;
        readonly List<Transform> ions = new List<Transform>();
        readonly List<Material> materials = new List<Material>();
        LineRenderer beam;
        Material beamMaterial;
        float began, nextSpike;
        int beat;
        public Vector3 Centre => stage == null ? transform.position : stage.position;

        void EnsureStage()
        {
            if (stage != null || settings == null) return;
            stage = new GameObject("Nobel model stage").transform;
            stage.SetParent(transform, false);
            if (settings.channelPrefab != null)
            {
                gateRoot = Instantiate(settings.channelPrefab, stage); gateRoot.name = "Intro gate (existing ChannelPatch copy)";
                Prepare(gateRoot, FixedStage!=null?0.58f:0.9f);
                channel = gateRoot.GetComponentInChildren<GateChannel>(true);
                gateRoot.SetActive(false);
            }
            if (settings.neuronPrefab != null)
            {
                neuronRoot = Instantiate(settings.neuronPrefab, stage); neuronRoot.name = "Intro neuron (existing NeuroMorpho copy)";
                Prepare(neuronRoot, FixedStage!=null?0.75f:1.05f);
                neuron = neuronRoot.GetComponentInChildren<NeuronCell>(true);
                neuronRoot.SetActive(false);
            }
            var line = new GameObject("Soft blue illumination"); line.transform.SetParent(stage, false);
            beam = line.AddComponent<LineRenderer>(); beam.useWorldSpace = false; beam.positionCount = 2;
            beam.startWidth = 0.022f; beam.endWidth = 0.065f; beam.numCapVertices = 6;
            beamMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            beamMaterial.SetFloat("_Surface",1f); beamMaterial.SetFloat("_ZWrite",0f);
            beamMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha); beamMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            beamMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); beamMaterial.renderQueue=3000;
            beam.sharedMaterial = beamMaterial; beam.shadowCastingMode = ShadowCastingMode.Off;
            beam.enabled = false;
            for (int i=0; i<5; i++)
            {
                var go = new GameObject("Positive ion +"); go.transform.SetParent(stage, false);
                var text = go.AddComponent<TextMeshPro>();
                text.text = "+"; text.fontSize = 0.52f; text.alignment = TextAlignmentOptions.Center;
                text.rectTransform.sizeDelta = new Vector2(0.12f,0.12f); text.color = new Color(1f,0.46f,0.12f);
                BenchUi.ApplyFont(text); ions.Add(go.transform); go.SetActive(false);
            }
        }

        void Prepare(GameObject root, float diameter)
        {
            foreach (var collider in root.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            var bounds = new Bounds(root.transform.position, Vector3.zero);
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            float scale = diameter / Mathf.Max(0.01f, Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y,bounds.size.z)));
            Vector3 centre = root.transform.InverseTransformPoint(bounds.center);
            root.transform.localScale = Vector3.one * scale;
            root.transform.localPosition = -centre * scale;
            foreach (var r in renderers)
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                var copies = r.sharedMaterials;
                for (int i=0; i<copies.Length; i++)
                {
                    if (copies[i] == null) continue;
                    var copy = new Material(copies[i]); materials.Add(copy); copies[i]=copy;
                    if (copy.HasProperty("_SpikeTimeWidth")) copy.SetFloat("_SpikeTimeWidth",0.12f);
                    if (copy.HasProperty("_SpikeWidth")) copy.SetFloat("_SpikeWidth",0.15f);
                    if (copy.HasProperty("_SpikeColor")) copy.SetColor("_SpikeColor", new Color(0.1f,0.65f,1.8f));
                }
                r.sharedMaterials = copies;
            }
        }

        public void ShowGate() { Show(1); if (channel != null) { channel.ResetInstantly(); channel.SetIlluminated(true); } }
        public void ShowNeuron() { Show(2); if (neuron != null) { neuron.ResetCounter(); neuron.SetIlluminated(true); } nextSpike=Time.time+0.8f; }
        void Show(int which)
        {
            EnsureStage(); if (stage == null) return;
            Hide(); beat=which; began=Time.time;
            var camera = Camera.main;
            if(FixedStage!=null)stage.SetPositionAndRotation(FixedStage.position,FixedStage.rotation);
            else if (camera != null)
            {
                var forward=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized;
                if (forward.sqrMagnitude<0.1f) forward=Vector3.forward;
                stage.SetPositionAndRotation(camera.transform.position+forward*1.65f+Vector3.up*0.18f,Quaternion.LookRotation(forward));
            }
            stage.gameObject.SetActive(true);
            if (gateRoot != null) gateRoot.SetActive(which==1);
            if (neuronRoot != null) neuronRoot.SetActive(which==2);
            foreach (var ion in ions) ion.gameObject.SetActive(which==1);
            if (beam != null) { beam.enabled=true; beam.SetPosition(0,new Vector3(-0.35f,0.18f,-0.2f)); beam.SetPosition(1,Vector3.zero); }
        }
        void Update()
        {
            if (beat==0 || stage==null) return;
            float age=Time.time-began;
            float light=Mathf.SmoothStep(0f,1f,age/0.9f);
            if (beamMaterial != null) beamMaterial.SetColor("_BaseColor", new Color(0.08f,0.35f,1.2f,0.2f*light));
            for (int i=0;i<ions.Count;i++)
            {
                float t=Mathf.Repeat(age*0.45f+i*0.2f,1f);
                ions[i].localPosition=new Vector3((i%3-1)*0.065f,(i%2)*0.06f,Mathf.Lerp(-0.38f,0.38f,t));
            }
            if (beat==2 && neuron!=null && Time.time>=nextSpike) { neuron.Fire(); nextSpike=Time.time+2.2f; }
        }
        public void Hide()
        {
            beat=0;
            if(channel!=null) channel.SetIlluminated(false);
            if(neuron!=null) neuron.SetIlluminated(false);
            if(stage!=null) stage.gameObject.SetActive(false);
        }
        void OnDisable() { Hide(); }
        void OnDestroy()
        {
            foreach(var material in materials) if(material!=null) Destroy(material);
            if(beamMaterial!=null) Destroy(beamMaterial);
        }
    }
}
