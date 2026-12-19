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
        static readonly Hint Rest = "{Talk}   Completar        {Back}   Sair",
            Next = "{Talk}   Continuar        {Back}   Sair";
        // Letters still to come keep their place on the line, drawn see-through, so a word never jumps to the next line as it types.
        const string Unseen = "<color=#00000000>";
        const float LettersPerSecond = 45;
        const int LettersPerBlip = 3;

        readonly Kit kit;
        readonly Settings settings;
        readonly Soundtrack sound;
        readonly Image backing;
        readonly RawImage portrait;
        readonly Text speaker, words, advance;
        Hint spoken;
        float speaking, shown;
        // A whole line stays whole when the device changes its wording.
        bool whole;

        public DialogueBox(Kit kit, RectTransform chat, Settings options, Soundtrack audio)
        {
            this.kit = kit;
            settings = options;
            sound = audio;
            var card = Art(chat, kit.Frame, Bottom, 0, 145, 1118, 225).rectTransform;
            backing = Art(card, kit.Chip, Center, 0, 0, 1084, 199, Navy);
            Art(card, kit.Cut(704, 256, 320, 192), Center, -435, -48, 184, 110);
            portrait = kit.Portrait(card, -426, 0, 193, Gold);
            speaker = Label(card, Center, 102, 61, 810, 48, 30, Gold, "", kit.Book, TextAnchor.MiddleLeft);
            words = Label(card, Center, 102, -5, 810, 98, 25, Paper, "", kit.Body, TextAnchor.MiddleLeft);
            words.horizontalOverflow = HorizontalWrapMode.Wrap;
            Art(card, kit.Divider, Center, -66, -75, 475, 24);
            advance = Label(card, Center, 339, -73, 320, 37, 19, Mint, "", kit.Heavy);
            Art(card, kit.Sparkle, Center, 507, -74, 17, 23, Mint);
            void Restyle() => backing.enabled = settings.HighContrast;
            Restyle();
            settings.Changed += Restyle;
        }

        public void Talk(string who, Hint line, int face)
        {
            speaker.text = who;
            spoken = line;
            shown = 0;
            whole = settings.ReduceMotion;
            words.text = whole ? line.Text : Reveal(line.Text, 0);
            kit.Face(portrait, face);
            speaking = .16f;
        }

        // Shows the rest of the line at once. False when it was already whole.
        public bool Finish()
        {
            if (whole) return false;
            whole = true;
            words.text = spoken.Text;
            return true;
        }

        public void Tick(float dt, float clock)
        {
            speaking = Mathf.Max(0, speaking - dt);
            portrait.rectTransform.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (1 + speaking * .6f);
            string text = spoken.Text;
            if (!whole)
            {
                float before = shown;
                shown += dt * LettersPerSecond;
                whole = settings.ReduceMotion || shown >= Letters(text);
                if (!whole && (int)shown / LettersPerBlip > (int)before / LettersPerBlip) sound.Play(Tap.Letter);
            }
            words.text = whole ? text : Reveal(text, (int)shown);
            advance.text = (whole ? Next : Rest).Text;
            advance.rectTransform.anchoredPosition = new Vector2(339 + (settings.ReduceMotion ? 0 : 3 * Mathf.Sin(clock * 5)), -73);
        }

        // A tag is no letter, so a colour never shows half typed.
        static int Letters(string text)
        {
            int count = 0;
            for (int i = 0; i < text.Length; i++)
            {
                int close = text[i] == '<' ? text.IndexOf('>', i) : -1;
                if (close > 0) i = close;
                else count++;
            }
            return count;
        }

        static string Reveal(string text, int letters)
        {
            for (int i = 0; i < text.Length; i++)
            {
                int close = text[i] == '<' ? text.IndexOf('>', i) : -1;
                if (close > 0) i = close;
                else if (letters-- == 0) return text.Substring(0, i) + Unseen + text.Substring(i) + "</color>";
            }
            return text;
        }
    }
}
