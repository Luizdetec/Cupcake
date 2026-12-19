using UnityEngine;
using UnityEngine.UI;
using static Mare.Ink;
using static Mare.Kit;

namespace Mare
{
    // The banner that announces a reward or a duel event, then fades.
    sealed class Notice
    {
        readonly Settings settings;
        readonly RectTransform reward;
        readonly CanvasGroup fade;
        readonly Text award;
        float remaining, age;
        Hint shown;

        public Notice(Kit kit, RectTransform canvas, Settings options)
        {
            settings = options;
            reward = Node(canvas, "Aviso", Top, 0, -198, 470, 61);
            fade = reward.gameObject.AddComponent<CanvasGroup>();
            Art(reward, kit.Banner, Center, 0, 0, 470, 72, Navy);
            for (int side = -1; side <= 1; side += 2)
                Art(reward, kit.Sparkle, Center, side * 187, 0, 18, 27, Gold);
            award = Label(reward, Center, 0, 1, 350, 58, 29, Gold, "", kit.Book);
        }

        public void Notify(Hint text, Color color, float duration)
        {
            shown = text;
            Fit(award, text.Text);
            award.color = color;
            remaining = duration;
            age = 0;
            reward.gameObject.SetActive(true);
            fade.alpha = 1;
        }

        public void Hide() => reward.gameObject.SetActive(false);

        public void Clear()
        {
            remaining = 0;
            Hide();
        }

        // In a duel the banner steps aside while the cue asks Cupcake to wait or dodge.
        public void Tick(float dt, bool battle, bool dodging)
        {
            if (remaining <= 0) return;
            remaining = Mathf.Max(0, remaining - dt);
            age += dt;
            Fit(award, shown.Text);
            fade.alpha = battle && dodging ? 0 : Mathf.Clamp01(remaining * 4);
            reward.localScale = settings.ReduceMotion ? Vector3.one :
                Vector3.one * (1 + .13f * Mathf.Sin(20 * age) * Mathf.Exp(-8 * age));
            float y = battle ? -138 : -155;
            reward.anchoredPosition = new Vector2(0, y + (settings.ReduceMotion ? 0 : 9 * (1 - fade.alpha)));
            if (remaining <= 0) Hide();
        }
    }
}
