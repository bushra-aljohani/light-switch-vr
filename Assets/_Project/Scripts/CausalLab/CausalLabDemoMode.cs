#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightSwitch
{
    /// <summary>
    /// Demo Mode for scene "Causal Lab" (Editor / desktop only).
    ///   1-6 = choose Group A-F      SPACE = fire blue light      M = switch mouse (learned / control)
    ///   ENTER = "this is the group" T = ask the next partner question    R = restart (letters shuffled)
    ///   P = 60-second autoplay      F1 = hide / show the hint
    /// Autoplay solves the puzzle the right way: test, ask, control, ask, compare, answer.
    /// </summary>
    public class CausalLabDemoMode : DemoMode
    {
        [SerializeField] CausalLabController lab;

        int questionIndex;
        static readonly Key[] DigitKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };
        static readonly string[] Letters = { "A", "B", "C", "D", "E", "F" };

        protected override string HintText =>
            "DEMO MODE   1-6 choose group A-F   SPACE fire light   M switch mouse   ENTER this is the group   T ask next question   R restart   P 60 s autoplay   F1 hide";

        protected override void OnKey(Keyboard kb)
        {
            if (lab == null) return;
            for (int i = 0; i < DigitKeys.Length; i++)
                if (kb[DigitKeys[i]].wasPressedThisFrame) lab.SelectGroup(lab.Model.IdOfLetter(Letters[i]));
            if (kb.spaceKey.wasPressedThisFrame) lab.FireNow();
            if (kb.mKey.wasPressedThisFrame) lab.ToggleMouse();
            if (kb.enterKey.wasPressedThisFrame) lab.SubmitSelected();
            if (kb.rKey.wasPressedThisFrame) lab.Restart();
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

        // 60 seconds: test the memory group, ask why it froze, run the control, ask why we need it,
        // test the freezing relay for comparison, then give the right answer.
        protected override IEnumerator Autoplay()
        {
            if (lab == null) yield break;
            lab.Restart(12345);                                   // same letters every recording
            yield return Wait(2f);

            lab.SelectGroup("grp_memory"); yield return Wait(1f);
            lab.FireNow(); yield return WaitIdle();               // learned mouse freezes
            lab.AskPreset("q_freeze"); yield return Wait(6f);

            lab.SetControlMouse(true); yield return Wait(1f);
            lab.FireNow(); yield return WaitIdle();               // control mouse: nothing (route closed)
            yield return Wait(1f);
            lab.AskPreset("q_control"); yield return Wait(6f);

            lab.SelectGroup("grp_freeze"); yield return Wait(1f);
            lab.FireNow(); yield return WaitIdle();               // relay freezes the control mouse too
            yield return Wait(1f);

            lab.SelectGroup("grp_memory"); yield return Wait(1f);
            lab.SubmitSelected();                                 // correct, and the control was run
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
