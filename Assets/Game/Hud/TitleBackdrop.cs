using UnityEngine;
using UnityEngine.UI;
using static Mare.Ink;
using static Mare.Kit;

namespace Mare
{
    // The harbor painting behind the menus, with the title mast and the drifting sparks on the cover.
    sealed class TitleBackdrop
    {
        readonly Settings settings;
        readonly RawImage harbor;
        readonly RectTransform mast;
        readonly RectTransform[] stars = new RectTransform[8];

        public TitleBackdrop(Kit kit, RectTransform title, Settings options)
        {
            settings = options;
            harbor = Painting(title, "Harbor");
            harbor.rectTransform.pivot = new Vector2(.59f, .8f);
            var shade = Node(title, "Sombra do telhado", Left, 453, 0, 906, 0);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.up;
            var gradient = shade.gameObject.AddComponent<RawImage>();
            gradient.raycastTarget = false;
            var tint = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 128; i++)
                tint.SetPixel(i, 0, Alpha(Navy, .64f * (1 - Mathf.SmoothStep(0, 1, (i - 49) / 79f))));
            tint.Apply(false, true);
            gradient.texture = tint;
            mast = Node(title, "Título", Left, 352, 0, 638, 760);
            Art(mast, kit.Cut(0, 512, 1280, 512), Center, 0, 189, 569, 227);
            Shadow(Label(mast, Center, 0, 329, 620, 48, 21, Gold, "O   T O R N E I O   D A S   N O V E   V I D A S", kit.Heavy));
            Art(mast, kit.Flourish, Center, 0, 54, 376, 53);
            for (int i = 0; i < stars.Length; i++)
            {
                var star = Art(title, kit.Sparkle, new Vector2(.38f + .079f * i, .19f + (i * .34f % .69f)), 0, 0, 13, 22, Paper);
                stars[i] = star.rectTransform;
            }
        }

        public void Cover(bool on) => mast.gameObject.SetActive(on);

        public void Animate(float clock)
        {
            harbor.rectTransform.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (1.014f + .01f * Mathf.Sin(.28f * clock));
            for (int i = 0; i < stars.Length; i++)
            {
                float t = (clock * .29f + i * .38f) % 1;
                if (settings.ReduceMotion) t = .45f + .05f * Mathf.Sin(i);
                stars[i].anchoredPosition = new Vector2(17 * Mathf.Sin(i + 5 * t), 66 * t);
                float light = Mathf.Max(0, Mathf.Sin(Mathf.PI * t));
                stars[i].localScale = Vector3.one * (.83f * light * light * light * light);
            }
        }
    }
}
