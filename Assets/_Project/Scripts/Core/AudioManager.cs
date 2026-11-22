using System.Collections.Generic;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// Plays 3D (spatial) one-shot sounds from a small pool of AudioSources, so a crackle can come
    /// from the neuron itself. Add one AudioManager to each scene.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField, Range(0f, 1f)] float masterVolume = 0.8f;
        [SerializeField] int poolSize = 8;
        [SerializeField] float maxDistance = 20f;

        readonly List<AudioSource> pool = new List<AudioSource>();
        int next;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            for (int i = 0; i < poolSize; i++)
                pool.Add(CreateSource(transform, $"Pooled Source {i}", loop: false));
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Play a clip at a world position (3D sound). Returns false if clip is null.</summary>
        public bool PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || pool.Count == 0) return false;
            var src = pool[next];
            next = (next + 1) % pool.Count;
            src.transform.position = position;
            src.pitch = pitch;
            src.PlayOneShot(clip, volume * masterVolume);
            return true;
        }

        /// <summary>Make a spatial AudioSource (used for looping sounds on an object, e.g. a hum).</summary>
        public AudioSource CreateSource(Transform parent, string sourceName, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 1f;                       // fully 3D
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 1f;
            src.maxDistance = maxDistance;
            src.dopplerLevel = 0f;                       // avoid pitch wobble in VR
            return src;
        }
    }
}
