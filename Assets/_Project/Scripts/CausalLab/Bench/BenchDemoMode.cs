#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightSwitch
{
    /// <summary>
    /// Demo Mode for the lab bench. Same keys and the same 60-second autoplay as the classic Causal Lab (they call the same controller methods, and the
    /// bench tools follow the model), with camera views for the bench scene. Extra here:
    ///   Space / Enter = skip the story (or press Start at its end)     I = replay the story
    ///   while the claim form is open: 1-5 pick an answer, Enter = Next / Submit, Backspace = Back (number keys never change the claim's group)
    ///   F2 = reset the view
    /// </summary>
    public class BenchDemoMode : CausalLabDemoMode
    {
        CausalLabController benchLab;
        BenchBoard board;
        BenchPartner partnerRef;
        BenchClassicPanel classic;
        BenchIntro intro;
        static readonly Key[] NumberKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };

        // desktop only: start looking at the bench the way a standing player looks down at it (a headset user just looks)
        void Start()
        {
            benchLab = FindFirstObjectByType<CausalLabController>();
            board = FindFirstObjectByType<BenchBoard>();
            intro = FindFirstObjectByType<BenchIntro>();
            partnerRef = FindFirstObjectByType<BenchPartner>();
            if (!UnityEngine.XR.XRSettings.isDeviceActive && intro.crystal==null) SetView(0, true);
        }

        // index 1 is where the autoplay starts, 2 = claim form, 3 = partner, 4 = results (the classic autoplay uses these numbers)
        protected override CamView[] Views => new[]
        {
            new CamView("Wide", 0f, 12f, 86f),
            new CamView("Bench", 0f, 10f, 66f),
            new CamView("Board", -22f, -12f, 50f),
            new CamView("Partner", 24f, -8f, 50f),
            new CamView("Results", 0f, -8f, 68f),
            new CamView("Intro bench", 2f, 41f, 72f),
            new CamView("Chambers", 0f, 22f, 76f),
            new CamView("Intro lab", 0f, -2f, 80f),              // the story's first beat: the room and the partner orb              // a close view of the bench and both chambers (used for screenshots)          // used by the story: the bench sits in the upper part of the picture, above the subtitle band
        };

        protected override bool F2Resets => true;
        protected override bool KeysBlocked => partnerRef != null && partnerRef.BlocksShortcuts;
        // F1, F2, F3 also on 6, 7, 8 (laptops where the F row needs the Fn key; the simulator does not use these digits)
        protected override bool AltKey(Keyboard kb, int n) => (n == 1 && kb.digit6Key.wasPressedThisFrame) || (n == 2 && kb.digit7Key.wasPressedThisFrame) || (n == 3 && kb.digit8Key.wasPressedThisFrame);
        public void SetClassic(BenchClassicPanel panel) { classic = panel; }
        protected override void ToggleHands() { var c = FindFirstObjectByType<BenchController>(); if (c != null) c.ModelsVisible = !c.ModelsVisible; else base.ToggleHands(); }
        protected override string HintSuffix => "   F1 or 6 hint   F2 or 7 reset view   F3 or 8 hand models";

        protected override string HintText
        {
            get
            {
                if (intro != null && intro.Playing) return "STORY   Space = skip (or Start at the end)";
                if (benchLab != null && benchLab.ClaimIsOpen) return "CLAIM   1-5 pick an answer   Enter next / submit   Backspace back   (the number keys do not change the group)";
                return "BENCH   1-4 group   J/K card   F fire   M chamber   B/N/L light   O bell   G stage B   U wand   ENTER claim   5 classic buttons   . type a question   T question   I story   F4 restart   P autoplay";
            }
        }

        protected override void OnKey(Keyboard kb)
        {
            if (benchLab == null || board == null || intro == null) { base.OnKey(kb); return; }
            if (intro.Playing)
            {
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) intro.SkipOrStart();
                return;
            }
            if (benchLab.ClaimIsOpen)
            {
                for (int i = 0; i < NumberKeys.Length; i++) if (kb[NumberKeys[i]].wasPressedThisFrame) board.PickOption(i);
                if (kb.enterKey.wasPressedThisFrame) board.Next();
                if (kb.backspaceKey.wasPressedThisFrame) board.Back();
                if (kb.f4Key.wasPressedThisFrame) benchLab.Restart();
                return;
            }
            if (kb.digit5Key.wasPressedThisFrame && classic != null) { classic.Toggle(); return; }
            if (kb.periodKey.wasPressedThisFrame && partnerRef != null) { partnerRef.BeginTyping(); return; }
            if (kb.enterKey.wasPressedThisFrame) { board.OpenClaimForLastTested(); return; }       // the claim is about the group tested last
            if (kb.iKey.wasPressedThisFrame) { intro.Play(); return; }
            for(int i=0;i<4;i++)if(kb[NumberKeys[i]].wasPressedThisFrame){benchLab.SelectGroup(benchLab.Model.IdOfLetter(BenchRoles.Letters[i]));benchLab.FireNow();return;}
            base.OnKey(kb);
        }

        protected override IEnumerator Autoplay()
        {
            if (intro != null && intro.Playing) intro.Skip();
            yield return null;
            yield return base.Autoplay();
        }
    }
}
#else
namespace LightSwitch
{
    public class BenchDemoMode : CausalLabDemoMode { public void SetClassic(BenchClassicPanel panel) { } }
}
#endif
