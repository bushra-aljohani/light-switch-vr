#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightSwitch
{
    /// <summary>
    /// Demo Mode for scene "Gate" (Editor / desktop only).
    ///   L = blue light on / off (wand auto-aimed at the channel)   K = light on, aimed AWAY (press again: off)
    ///   F4 = reset counters (none of these keys is used by the XR Interaction Simulator)     P = 60-second autoplay for the demo video     F1 = hide / show the hint
    /// Does nothing while a hand holds the wand.
    /// </summary>
    public class GateDemoMode : DemoMode
    {
        [SerializeField] LightWand wand;
        [SerializeField] GateChannel channel;
        [SerializeField] GateExperiment experiment;

        XRGrabInteractable grab;
        Quaternion wandHome;
        bool lightKey, awayKey;

        // F2 cycles these views; autoplay starts in "Channel" and looks at the live current while the gate is open.
        protected override CamView[] Views => new[]
        {
            new CamView("Wide", 0f, 0f, 0f),
            new CamView("Channel", 6f, -6f, 44f),
            new CamView("Instructions", -28f, 8f, 32f),
            new CamView("Current", 28f, 8f, 32f),
        };

        protected override string HintText =>
            "DEMO MODE   L light on/off   K light aimed away   F4 reset   P autoplay";

        protected override void Awake()
        {
            base.Awake();
            if (wand != null) { grab = wand.GetComponent<XRGrabInteractable>(); wandHome = wand.transform.rotation; }
        }

        bool Held => grab != null && grab.isSelected;

        protected override void OnKey(Keyboard kb)
        {
            if (wand == null) return;
            if (kb.f4Key.wasPressedThisFrame && experiment != null) experiment.ResetCounters();
            if (Held) return;
            if (kb.lKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame)
            {
                bool away = kb.kKey.wasPressedThisFrame;                    // L = on the channel, K = aimed away
                if (lightKey && away == awayKey) lightKey = false;
                else { lightKey = true; awayKey = away; }
            }
            ApplyLight(lightKey, awayKey);
        }

        void ApplyLight(bool on, bool away)
        {
            if (on)
            {
                Vector3 dir = away || channel == null ? Vector3.up : channel.CentrePosition - wand.Tip.position;
                wand.transform.rotation = Quaternion.LookRotation(dir);
            }
            wand.SetLight(on);
        }

        // 60 s: light on (opens, current drops, settles), off (closes), on again, aimed away (nothing), on, off.
        protected override IEnumerator Autoplay()
        {
            if (wand == null || channel == null) yield break;
            lightKey = false;
            experiment?.ResetCounters();
            yield return Wait(3f);
            ApplyLight(true, false); yield return Wait(8f);      // 3-17 s: open, current peaks then settles
            SetView(3); yield return Wait(6f);                   // look at the live current
            SetView(1);
            ApplyLight(false, false); yield return Wait(9f);     // 17-26 s: closes, current returns to zero
            ApplyLight(true, false); yield return Wait(9f);      // 26-35 s: opens again
            ApplyLight(true, true); yield return Wait(10f);      // 35-45 s: aimed away: nothing happens
            ApplyLight(true, false); yield return Wait(10f);     // 45-55 s: back on the channel
            ApplyLight(false, false); yield return Wait(5f);     // 55-60 s: off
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
    public class GateDemoMode : DemoMode { }
}
#endif
