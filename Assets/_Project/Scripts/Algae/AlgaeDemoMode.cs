#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightSwitch
{
    /// <summary>
    /// Demo Mode for scene "Algae" (Editor / desktop only).
    ///   L = blue light on / off, aimed at the swarm   K = light on, aimed AWAY (press again: off)
    ///   F4 = scatter the algae again (none of these keys is used by the XR Interaction Simulator)   P = 60-second autoplay   F1 = hide / show the hint
    /// Does nothing while a hand holds the wand.
    /// </summary>
    public class AlgaeDemoMode : DemoMode
    {
        [SerializeField] LightWand wand;
        [SerializeField] AlgaeSwarm swarm;

        XRGrabInteractable grab;
        Quaternion wandHome;
        bool lightKey, awayKey;

        protected override CamView[] Views => new[]
        {
            new CamView("Wide", 0f, 0f, 0f),
            new CamView("Swarm", 0f, -4f, 46f),
            new CamView("Instructions", -28f, 8f, 32f),
            new CamView("Status", 28f, 8f, 32f),
        };

        protected override string HintText => "DEMO MODE   L light on/off   K light aimed away   F4 scatter   P autoplay";

        protected override void Awake()
        {
            base.Awake();
            if (wand != null) { grab = wand.GetComponent<XRGrabInteractable>(); wandHome = wand.transform.rotation; }
        }

        bool Held => grab != null && grab.isSelected;

        protected override void OnKey(Keyboard kb)
        {
            if (wand == null) return;
            if (kb.f4Key.wasPressedThisFrame && swarm != null) swarm.Scatter();
            if (Held) return;
            if (kb.lKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame)
            {
                bool away = kb.kKey.wasPressedThisFrame;
                if (lightKey && away == awayKey) lightKey = false;
                else { lightKey = true; awayKey = away; }
            }
            Aim(lightKey, awayKey, Vector3.zero);
        }

        // offset moves the aim point inside the swarm (metres, relative to the swarm centre)
        void Aim(bool on, bool away, Vector3 offset)
        {
            if (on)
            {
                Vector3 dir = away || swarm == null ? Vector3.up : swarm.Centre + offset - wand.Tip.position;
                wand.transform.rotation = Quaternion.LookRotation(dir);
            }
            wand.SetLight(on);
        }

        // Moves the aim point from a to b over the given seconds while the light is on.
        IEnumerator Sweep(Vector3 a, Vector3 b, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Aim(true, false, Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
        }

        // 60 s: random swimming; light on the left (they gather); sweep right (they follow); off (they drift apart);
        // aimed away (nothing); on the swarm again.
        protected override IEnumerator Autoplay()
        {
            if (wand == null || swarm == null) yield break;
            lightKey = false;
            swarm.Scatter();
            yield return Wait(6f);                                     // 0-6 s: random swimming
            var left = new Vector3(-0.7f, 0f, 0f); var right = new Vector3(0.7f, 0f, 0f);
            Aim(true, false, left); yield return Wait(10f);            // 6-16 s: they gather at the light
            yield return Sweep(left, right, 12f);                      // 16-28 s: they follow the beam
            Aim(false, false, Vector3.zero); yield return Wait(9f);    // 28-37 s: light off, they drift apart
            Aim(true, true, Vector3.zero); yield return Wait(8f);      // 37-45 s: aimed away: nothing
            Aim(true, false, Vector3.zero); yield return Wait(11f);    // 45-56 s: on the swarm again
            Aim(false, false, Vector3.zero); yield return Wait(4f);
        }

        protected override void OnAutoplayEnd()
        {
            lightKey = false;
            if (wand != null) { wand.SetLight(false); wand.transform.rotation = wandHome; }
        }
    }
}
#else
namespace LightSwitch
{
    public class AlgaeDemoMode : DemoMode { }
}
#endif
