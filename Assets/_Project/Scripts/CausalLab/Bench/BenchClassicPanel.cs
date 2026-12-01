using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LightSwitch
{
    /// <summary>
    /// "Classic controls": a plain button panel next to the bench (group A-D, prediction, light, tone, which mouse, fire, make a claim). It calls
    /// the same CausalLabController methods as the keys and the physical tools, and shows what the model says. Toggle: key 5, the board's
    /// "Classic" button or this panel's own close button. For desktop users and the demo video; works with the mouse and with rays and fingertips.
    /// </summary>
    public class BenchClassicPanel : MonoBehaviour
    {
        const float W = 600f, H = 760f;
        CausalLabController lab;
        BenchBoard board;
        BenchDial dial;
        readonly Button[] groups = new Button[4];
        Button freeze, noFreeze, off, blue, amber, stageB, tone, learned, control, fire, claim, close;
        TMP_Text title;
        bool built;

        public bool Shown => gameObject.activeSelf;

        public static BenchClassicPanel Create(Transform parent, CausalLabController lab, BenchBoard board, BenchDial dial)
        {
            var go = new GameObject("Classic Controls", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<BenchClassicPanel>();
            p.lab = lab; p.board = board; p.dial = dial;
            p.Build();
            go.SetActive(false);
            return p;
        }

        void Build()
        {
            var root = BenchUi.World(gameObject, W, H, 0.00062f);
            BenchUi.Card(root, "Panel", BenchUi.Paper, 0f, 0f, W, H, 18f);
            BenchUi.Panel(root, "Band", BenchUi.Ink, 0f, 0f, W, 70f);
            BenchUi.Panel(root, "Band fill", BenchUi.Ink, 0f, 30f, W, 40f, false);
            title = BenchUi.Text(root, "Title", "Classic controls", 38f, Color.white, 28f, 8f, 400f, 56f, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            close = BenchUi.Button(root, "Close", "Hide", 26f, 456f, 12f, 130f, 48f, () => Show(false), BenchIcons.Lucide("x"));
            BenchUi.SetColor(close, new Color(0.36f, 0.43f, 0.54f));

            float y = 88f;
            Row(root, "Group", ref y);
            for (int i = 0; i < 4; i++) { int k = i; groups[i] = Btn(root, "Group " + BenchRoles.Letters[i], BenchRoles.Letters[i], 34f, 28f + i * 138f, y, 126f, 64f, () => lab.SelectGroup(lab.Model.IdOfLetter(BenchRoles.Letters[k]))); }
            y += 78f;
            Row(root, "Prediction", ref y);
            freeze = Btn(root, "Freeze", "Freeze", 30f, 28f, y, 270f, 64f, () => lab.SetPrediction(true), BenchIcons.Freeze);
            noFreeze = Btn(root, "No freeze", "No freeze", 30f, 310f, y, 262f, 64f, () => lab.SetPrediction(false), BenchIcons.Dash);
            y += 78f;
            Row(root, "Light", ref y);
            off = Btn(root, "Off", "Off", 30f, 28f, y, 130f, 64f, () => lab.SetLight(LightMode.None));
            blue = Btn(root, "Blue", "Blue", 30f, 170f, y, 190f, 64f, () => lab.SetLight(LightMode.Blue));
            amber = Btn(root, "Amber", "Amber", 30f, 372f, y, 200f, 64f, () => lab.SetLight(LightMode.Amber));
            y += 78f;
            Row(root, "Stage B and tone", ref y);
            stageB = Btn(root, "Stage B", "Stage B", 30f, 28f, y, 270f, 64f, () => lab.EnterStageB());
            tone = Btn(root, "Tone", "Tone", 30f, 310f, y, 262f, 64f, () => lab.ToggleTone(), BenchIcons.Lucide("bell-ring"));
            y += 78f;
            Row(root, "Mouse", ref y);
            learned = Btn(root, "Learned", "Learned", 30f, 28f, y, 270f, 64f, () => lab.SetControlMouse(false));
            control = Btn(root, "Control", "Control", 30f, 310f, y, 262f, 64f, () => lab.SetControlMouse(true));
            y += 84f;
            fire = BenchUi.Button(root, "Fire", "Fire", 38f, 28f, y, 270f, 78f, () => lab.FireNow(), BenchIcons.Lucide("zap"));
            claim = BenchUi.Button(root, "Claim", "Make a claim", 30f, 310f, y, 262f, 78f, () => board.OpenClaimForLastTested(), BenchIcons.Lucide("pencil"));
            built = true;
            lab.Changed += Refresh;
        }

        void OnDestroy() { if (lab != null) lab.Changed -= Refresh; }

        static void Row(RectTransform root, string label, ref float y)
        {
            BenchUi.Text(root, "Label " + label, label, 26f, BenchUi.InkMuted, 30f, y, 400f, 30f, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            y += 30f;
        }

        static Button Btn(RectTransform root, string name, string label, float size, float x, float y, float w, float h, UnityEngine.Events.UnityAction a, Sprite icon = null)
        {
            return BenchUi.Button(root, name, label, size, x, y, w, h, a, icon);
        }

        // chosen = blue with white text, not chosen = light with dark text
        static void Style(Button b, bool chosen, bool enabled = true)
        {
            if (b == null) return;
            b.interactable = enabled;
            var img = b.GetComponent<Image>();
            img.color = chosen ? BenchUi.ButtonBlue : new Color(0.88f, 0.91f, 0.96f);
            foreach (var t in b.GetComponentsInChildren<TMP_Text>()) t.color = chosen ? Color.white : BenchUi.Ink;
            foreach (var i in b.GetComponentsInChildren<Image>()) if (i != img) i.color = chosen ? Color.white : BenchUi.Ink;
        }

        public void Show(bool on)
        {
            if (on)
            {
                Place();
                gameObject.SetActive(true);
                Refresh();
            }
            else gameObject.SetActive(false);
        }

        public void Toggle() => Show(!Shown);

        /// <summary>Floats to the right of the bench, tilted towards the player.</summary>
        void Place()
        {
            var cam = Camera.main;
            Vector3 head = cam != null ? cam.transform.position : new Vector3(0f, 1.5f, 0f);
            Vector3 pos = new Vector3(0.40f, 1.40f, 0.70f);
            var look = pos - head; look.y = 0f;
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look.normalized, Vector3.up));
        }

        void Refresh()
        {
            if (!built || !gameObject.activeInHierarchy) return;
            var m = lab.Model;
            bool open = lab.ClaimIsOpen, done = m.Finished;
            bool on = !open && !done && !lab.Busy;
            for (int i = 0; i < 4; i++) Style(groups[i], m.SelectedGroup == lab.Model.IdOfLetter(BenchRoles.Letters[i]), on);
            Style(freeze, m.Prediction == true, on);
            Style(noFreeze, m.Prediction == false, on);
            Style(blue, m.SelectedLight == LightMode.Blue, on);
            Style(off, m.SelectedLight == LightMode.None, on && m.InStageB);
            Style(amber, m.SelectedLight == LightMode.Amber, on && m.InStageB);
            Style(stageB, m.InStageB, on && !m.InStageB);
            Style(tone, m.ToneOn, on && m.InStageB);
            Style(learned, !m.ControlMouseSelected, on);
            Style(control, m.ControlMouseSelected, on);
            fire.interactable = on; claim.interactable = !open && !done && m.Last != null;
            title.text = open ? "Classic controls (claim open)" : "Classic controls";
        }

        void Update() { if (Shown && Time.frameCount % 15 == 0) Refresh(); }
    }
}
