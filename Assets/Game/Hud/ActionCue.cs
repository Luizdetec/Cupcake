using UnityEngine;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;
using static Mare.Ink;
using static Mare.Kit;

namespace Mare
{
    // The clickable cue over Cupcake in a duel: wait, dodge now, or counter.
    sealed class ActionCue
    {
        public enum Prompt { None, Wait, Dodge, Counter }

        readonly RectTransform cue, counterMouse;
        readonly Image fill, cap, replyTime;
        readonly Text key, label;
        readonly string[] pc = BattleHud.Caps(false), pad = BattleHud.Caps(true);
        public Prompt Asking { get; private set; }

        public ActionCue(Kit kit, RectTransform fight, Settings settings)
        {
            cue = Art(fight, kit.Chip, Center, 0, 0, 218, 54, Navy).rectTransform;
            cue.name = "Comando";
            fill = Art(cue, kit.Chip, Center, 0, 0, 212, 48, Gold);
            cap = Art(cue, kit.Keycap, Center, -52, 0, 78, 33, Navy);
            cap.pixelsPerUnitMultiplier = 3;
            key = Label(cap.rectTransform, Center, 0, 1, 68, 33, 19, Paper, "", kit.Heavy);
            counterMouse = kit.MouseButton(cap.rectTransform, 15, false);
            counterMouse.localScale = Vector3.one * .8f;
            Show(counterMouse, false);
            label = Label(cue, Center, 0, 1, 103, 40, 24, Navy, "", kit.Heavy);
            var replyTrack = Art(cue, null, Bottom, 40, 14, 164, 5, Sea);
            replyTime = Bar(replyTrack.rectTransform, Navy);
            cue.gameObject.SetActive(false);
            void Restyle() => cue.localScale = Vector3.one * (settings.HighContrast ? 1.19f : 1);
            Restyle();
            settings.Changed += Restyle;
        }

        public bool Contains(Vector2 pointer) =>
            cue.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(cue, pointer);

        public void Ask(Prompt next, bool dodge, Duel d)
        {
            if (next != Asking)
            {
                Asking = next;
                bool counter = next == Prompt.Counter;
                bool keyed = counter || dodge;
                Show(cue, next != Prompt.None);
                Show((RectTransform)replyTime.transform.parent, counter);
                cue.sizeDelta = counter ? new Vector2(300, 66) : new Vector2(218, 54);
                fill.rectTransform.sizeDelta = cue.sizeDelta - Vector2.one * 6;
                fill.color = counter ? Mint : Gold;
                fill.enabled = keyed;
                cap.gameObject.SetActive(keyed);
                cap.rectTransform.anchoredPosition = new Vector2(counter ? -93 : -52, 0);
                label.color = keyed ? Navy : Paper;
                label.text = counter ? "Contra-ataque" : dodge ? "AGORA" : "Espere...";
                label.rectTransform.anchoredPosition = new Vector2(keyed ? 40 : 0, counter ? 5 : 1);
            }
            if (next == Prompt.Counter) Fill(replyTime, d.CounterFraction);
            bool mouseHint = next == Prompt.Counter && !Controls.UsingPad;
            Show(counterMouse, mouseHint);
            key.rectTransform.anchoredPosition = new Vector2(mouseHint ? -14 : 0, 1);
            key.text = (Controls.UsingPad ? pad : pc)[next == Prompt.Counter ? 2 : 1];
        }

        public void Follow(Camera cam, Vector3 player, float canvasWidth)
        {
            if (!cue.gameObject.activeSelf) return;
            var p = cam.WorldToViewportPoint(player + Vector3.up * 2.42f);
            float margin = .012f + cue.sizeDelta.x * cue.localScale.x * .5f / canvasWidth;
            var anchor = new Vector2(Mathf.Clamp(p.x, margin, 1 - margin), Mathf.Clamp(p.y, .3f, .76f));
            if (cue.anchorMin != anchor) cue.anchorMin = cue.anchorMax = anchor;
        }
    }
}
