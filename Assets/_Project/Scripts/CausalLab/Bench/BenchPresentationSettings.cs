using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LightSwitch
{
    /// <summary>Persistent art references, separate from the builder's generated objects and the causal model.</summary>
    [CreateAssetMenu(menuName = "Light Switch/Bench Presentation")]
    public sealed class BenchPresentationSettings : ScriptableObject
    {
        public Material benchTop, floor, wall, metal, brass, rubber, glass, fur;
        public GameObject channelPrefab, neuronPrefab;
        public UnityEngine.Video.VideoClip storyVideo;
        public VolumeProfile volume;
        public UniversalRenderPipelineAsset pcPipeline;
        public GameObject kimiMouse, kimiDial, kimiBell, kimiShelf, kimiPlant, kimiSink;
    }
}
