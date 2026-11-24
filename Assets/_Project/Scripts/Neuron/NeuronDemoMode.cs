#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightSwitch
{
    /// <summary>
    /// Demo Mode for scene "Neuron" (Editor / desktop only).
    ///   L = blue light on / off (wand auto-aimed at the neuron)   K = light on, aimed AWAY (press again: off)
    ///   1 2 3 4 = 5 / 10 / 20 / 30 pulses per second                   F4 = reset counters
    ///   (none of these keys is used by the XR Interaction Simulator)
    ///   P = 60-second autoplay for the demo video                      F1 = hide / show the hint
    /// Does nothing while a hand holds the wand.
    /// </summary>
    public class NeuronDemoMode : DemoMode
    {
        [SerializeField] LightWand wand;
        [SerializeField] NeuronCell neuron;
        [SerializeField] PulseRateDial dial;
        [SerializeField] NeuronExperiment experiment;

        XRGrabInteractable grab;
        Quaternion wandHome;
        bool lightKey, awayKey;

        // F2 cycles these views; autoplay starts in "Neuron" and looks at the trace while the neuron fires.
        protected override CamView[] Views => new[]
        {
            new CamView("Wide", 0f, 0f, 0f),
            new CamView("Neuron", 4f, -7f, 52f),
            new CamView("Instructions", -28f, 8f, 32f),
            new CamView("Trace", 28f, 8f, 32f),
        };

        protected override string HintText =>
            "DEMO MODE   L light on/off   K light aimed away   1-4 rate (5/10/20/30)   F4 reset   P autoplay";

        protected override void Awake()
        {
            base.Awake();
            if (wand != null) { grab = wand.GetComponent<XRGrabInteractable>(); wandHome = wand.transform.rotation; }
        }

        bool Held => grab != null && grab.isSelected;

        protected override void OnKey(Keyboard kb)
        {
            if (wand == null) return;
            if (dial != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) dial.SetIndex(0);
                if (kb.digit2Key.wasPressedThisFrame) dial.SetIndex(1);
                if (kb.digit3Key.wasPressedThisFrame) dial.SetIndex(2);
                if (kb.digit4Key.wasPressedThisFrame) dial.SetIndex(3);
            }
            if (kb.f4Key.wasPressedThisFrame && experiment != null) experiment.ResetCounters();
            if (Held) return;

            if (kb.lKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame)
            {
                bool away = kb.kKey.wasPressedThisFrame;                    // L = on the neuron, K = aimed away
                if (lightKey && away == awayKey) lightKey = false;          // same key again: off
                else { lightKey = true; awayKey = away; }                   // on (or switch aim)
            }
            ApplyLight(lightKey, awayKey);
        }

        void ApplyLight(bool on, bool away)
        {
            if (on)
            {
                Vector3 dir = away || neuron == null ? Vector3.up : neuron.SomaPosition - wand.Tip.position;
                wand.transform.rotation = Quaternion.LookRotation(dir);
            }
            wand.SetLight(on);
        }

        // 60 seconds: 10/s on the neuron, 20/s, aim away (misses), back on, then off.
        protected override IEnumerator Autoplay()
        {
            if (wand == null || dial == null || neuron == null) yield break;
            lightKey = false;
            experiment?.ResetCounters();
            dial.SetIndex(1);                       // 10 per second
            yield return Wait(2f);

            ApplyLight(true, false);                // 2-17 s: light on the neuron at 10 per second
            yield return Wait(10f);
            SetView(3); yield return Wait(5f);      // look at the live trace for a few seconds
            SetView(1);

            dial.SetIndex(2);                       // 17-30 s: 20 per second
            yield return Wait(13f);

            ApplyLight(true, true);                 // 30-42 s: aim away: pulses are missed, no spikes
            yield return Wait(12f);

            ApplyLight(true, false);                // 42-55 s: back on the neuron
            yield return Wait(13f);

            ApplyLight(false, false);               // 55-60 s: light off, trace settles
            yield return Wait(5f);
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
    public class NeuronDemoMode : DemoMode { }
}
#endif
