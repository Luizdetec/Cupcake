using UnityEngine;
using UnityEngine.UI;
using static Mare.Ink;
using static Mare.Kit;

namespace Mare
{
    // The banners that announce a reward or a duel event, then fade. Two events on the same beat stack instead of replacing each other.
    sealed class Notice
    {
        sealed class Banner
        {
            public RectTransform root;
            public CanvasGroup fade;
            public Text award;
            public Hint shown;
            public float remaining, age;
        }

        readonly Settings settings;
        readonly Banner[] banners = new Banner[2];

        public Notice(Kit kit, RectTransform canvas, Settings options)
        {
            settings = options;
            for (int i = 0; i < banners.Length; i++)
            {
                var b = banners[i] = new Banner();
                b.root = Node(canvas, "Aviso", Top, 0, -198, 470, 61);
                b.fade = b.root.gameObject.AddComponent<CanvasGroup>();
                Art(b.root, kit.Banner, Center, 0, 0, 470, 72, Navy);
                for (int side = -1; side <= 1; side += 2)
                    Art(b.root, kit.Sparkle, Center, side * 187, 0, 18, 27, Gold);
                b.award = Label(b.root, Center, 0, 1, 350, 58, 29, Gold, "", kit.Book);
            }
        }

        // A free row takes the notice. With both rows busy, the older notice gives way.
        public void Notify(Hint text, Color color, float duration)
        {
            Banner b = banners[0].remaining <= 0 ? banners[0] : banners[1].remaining <= 0 ? banners[1]
                : banners[0].age >= banners[1].age ? banners[0] : banners[1];
            b.shown = text;
            Fit(b.award, text.Text);
            b.award.color = color;
            b.remaining = duration;
            b.age = 0;
            b.root.gameObject.SetActive(true);
            b.fade.alpha = 1;
        }

        public void Hide()
        {
            foreach (var b in banners) b.root.gameObject.SetActive(false);
        }

        public void Clear()
        {
            foreach (var b in banners) b.remaining = 0;
            Hide();
        }

        // In a duel the banners step aside while the cue asks Cupcake to wait or dodge.
        public void Tick(float dt, bool battle, bool dodging)
        {
            for (int row = 0; row < banners.Length; row++)
            {
                var b = banners[row];
                if (b.remaining <= 0) continue;
                b.remaining = Mathf.Max(0, b.remaining - dt);
                b.age += dt;
                Fit(b.award, b.shown.Text);
                b.fade.alpha = battle && dodging ? 0 : Mathf.Clamp01(b.remaining * 4);
                b.root.localScale = settings.ReduceMotion ? Vector3.one :
                    Vector3.one * (1 + .13f * Mathf.Sin(20 * b.age) * Mathf.Exp(-8 * b.age));
                float y = (battle ? -138 : -155) - 70 * row;
                b.root.anchoredPosition = new Vector2(0, y + (settings.ReduceMotion ? 0 : 9 * (1 - b.fade.alpha)));
                if (b.remaining <= 0) b.root.gameObject.SetActive(false);
            }
        }
    }
}
