#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightSwitch
{
    /// <summary>
    /// Demo Mode for scene "Causal Lab" (Editor / desktop only).
    ///   1-4 = choose Group A-D     J / K = predict freeze / no freeze     F = fire     M = switch mouse (learned / control)
    ///   B / N / L = blue / amber / no light     O = tone on/off     G = go to Stage B     ENTER = open the claim form
    ///   T = ask the next partner question     F4 = restart (letters shuffled)     P = 60-second autoplay     F1 = hide / show the hint
    /// None of these keys is used by the XR Interaction Simulator (it uses W A S D Q E, Z X C V, R, Space, ...).
    /// Autoplay: blue test, control, Stage B (tone alone, amber during the tone), a partner question and a correct claim.
    /// </summary>
    public class CausalLabDemoMode : DemoMode
    {
        [SerializeField] CausalLabController lab;

        int questionIndex;
        static readonly Key[] DigitKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
        static readonly string[] Letters = { "A", "B", "C", "D" };

        // F2 cycles these views. Close views make the text readable in a small Game view; autoplay starts in "Circuit".
        protected override CamView[] Views => new[]
        {
            new CamView("Wide", 0f, 0f, 0f),
            new CamView("Circuit", 0f, -9f, 46f),
            new CamView("Controls", 27f, 12f, 32f),
            new CamView("Partner", -27f, 12f, 32f),
            new CamView("Results", 0f, -2f, 46f),
        };

        protected override string HintText =>
            "DEMO MODE   1-4 group   J/K predict   F fire   M mouse   B/N/L blue/amber/none   O tone   G stage B   U wand   ENTER claim   T question   F4 restart   P autoplay";

        protected override void OnKey(Keyboard kb)
        {
            if (lab == null) return;
            if (lab.StartVisible)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame
                    || kb.digit1Key.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame || kb.digit3Key.wasPressedThisFrame || kb.digit4Key.wasPressedThisFrame)
                    lab.BeginLab();
                else return;
            }
            for (int i = 0; i < DigitKeys.Length; i++)
                if (kb[DigitKeys[i]].wasPressedThisFrame) lab.SelectGroup(lab.Model.IdOfLetter(Letters[i]));
            if (kb.jKey.wasPressedThisFrame) lab.SetPrediction(true);
            if (kb.kKey.wasPressedThisFrame) lab.SetPrediction(false);
            if (kb.fKey.wasPressedThisFrame) lab.FireNow();
            if (kb.uKey.wasPressedThisFrame) lab.WandFire();
            if (kb.mKey.wasPressedThisFrame) lab.ToggleMouse();
            if (kb.bKey.wasPressedThisFrame) lab.SetLight(LightMode.Blue);
            if (kb.nKey.wasPressedThisFrame) lab.SetLight(LightMode.Amber);
            if (kb.lKey.wasPressedThisFrame) lab.SetLight(LightMode.None);
            if (kb.oKey.wasPressedThisFrame) lab.ToggleTone();
            if (kb.gKey.wasPressedThisFrame) lab.EnterStageB();
            if (kb.enterKey.wasPressedThisFrame) lab.OpenClaim();
            if (kb.f4Key.wasPressedThisFrame) lab.Restart();
            if (kb.tKey.wasPressedThisFrame)
            {
                var qs = lab.Partner.PresetQuestions;
                lab.AskPreset(qs[questionIndex % qs.Count].id);
                questionIndex++;
            }
        }

        IEnumerator WaitIdle(float max = 14f)
        {
            float end = AutoplayTime + max;
            yield return Wait(0.2f);
            while (lab.Busy && AutoplayTime < end) yield return Wait(0.1f);
        }

        IEnumerator Run(string group, LightMode light, bool tone, bool control, bool predictFreeze, bool useWand = false)
        {
            lab.SetControlMouse(control);
            lab.SetLight(light);
            if (lab.Model.ToneOn != tone) lab.ToggleTone();
            if (group != null) lab.SelectGroup(group);
            lab.SetPrediction(predictFreeze);
            yield return Wait(0.8f);
            if (useWand) lab.WandFire(); else lab.FireNow();
            yield return WaitIdle();
        }

        // 60 seconds: Stage A (blue on the memory group, then the control), Stage B (tone alone, amber on the memory group during the
        // tone), one partner question, then the correct claim for that group.
        protected override IEnumerator Autoplay()
        {
            if (lab == null) yield break;
            lab.Restart(12345);                                   // same letters every recording (this also leaves the start screen)
            yield return Wait(1.5f);

            yield return Run("grp_memory", LightMode.Blue, false, false, true, true);   // learned mouse freezes (fired with the wand)
            yield return Run("grp_memory", LightMode.Blue, false, true, false);     // control mouse: no freezing
            lab.EnterStageB(); yield return Wait(1f);
            yield return Run(null, LightMode.None, true, false, true);              // tone alone: learned mouse freezes
            yield return Run("grp_memory", LightMode.Amber, true, false, false);    // amber during the tone: freezing stops
            SetView(3); yield return Wait(1f);                                      // look at the partner
            lab.AskPreset("q_amber"); yield return Wait(5f);

            lab.SelectGroup("grp_memory");
            SetView(2); yield return Wait(1f);                                      // look at the claim form
            lab.OpenClaim(); yield return Wait(1.2f);
            lab.ChooseClaim(ClaimKind.Both); yield return Wait(0.6f);
            lab.ChooseControl(true); yield return Wait(0.6f);
            lab.ChooseRole(RoleKind.Memory); yield return Wait(0.8f);
            lab.SubmitChosenClaim(ClaimKind.Both, true, RoleKind.Memory);   // correct, with the control run (explicit, so nothing can change it)
            SetView(4);
            yield return Wait(AutoplaySeconds - AutoplayTime);
        }

        protected override void OnAutoplayEnd()
        {
            if (lab != null) lab.Restart();
        }
    }
}
#else
namespace LightSwitch
{
    public class CausalLabDemoMode : DemoMode { }
}
#endif
