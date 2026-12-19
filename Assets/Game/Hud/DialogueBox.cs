using UnityEngine;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;
using static Mare.Ink;
using static Mare.Kit;

namespace Mare
{
    // The conversation card: who speaks, their portrait and the line.
    sealed class DialogueBox
    {
        static readonly Hint Continue = "{Talk}    Continuar";

        readonly Kit kit;
        readonly Settings settings;
        readonly Image backing;
        readonly RawImage portrait;
        readonly Text speaker, words, advance;
        Hint spoken;
        float speaking;

        public DialogueBox(Kit kit, RectTransform chat, Settings options)
        {
            this.kit = kit;
            settings = options;
            var card = Art(chat, kit.Frame, Bottom, 0, 145, 1118, 225).rectTransform;
            backing = Art(card, kit.Chip, Center, 0, 0, 1084, 199, Navy);
            Art(card, kit.Cut(704, 256, 320, 192), Center, -435, -48, 184, 110);
            portrait = kit.Portrait(card, -426, 0, 193, Gold);
            speaker = Label(card, Center, 102, 61, 810, 48, 30, Gold, "", kit.Book, TextAnchor.MiddleLeft);
            words = Label(card, Center, 102, -5, 810, 98, 25, Paper, "", kit.Body, TextAnchor.MiddleLeft);
            words.horizontalOverflow = HorizontalWrapMode.Wrap;
            Art(card, kit.Divider, Center, 8, -75, 623, 24);
            advance = Label(card, Center, 407, -73, 185, 37, 19, Mint, "", kit.Heavy);
            Art(card, kit.Sparkle, Center, 507, -74, 17, 23, Mint);
            void Restyle() => backing.enabled = settings.HighContrast;
            Restyle();
            settings.Changed += Restyle;
        }

        public void Talk(string who, Hint line, int face)
        {
            speaker.text = who;
            spoken = line;
            words.text = line.Text;
            kit.Face(portrait, face);
            speaking = .16f;
        }

        public void Tick(float dt, float clock)
        {
            speaking = Mathf.Max(0, speaking - dt);
            portrait.rectTransform.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (1 + speaking * .6f);
            words.text = spoken.Text;
            advance.text = Continue.Text;
            advance.rectTransform.anchoredPosition = new Vector2(407 + (settings.ReduceMotion ? 0 : 3 * Mathf.Sin(clock * 5)), -73);
        }
    }
}
