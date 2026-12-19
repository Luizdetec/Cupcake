using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;
using static Mare.Ink;

namespace Mare
{
    // The fonts, the atlas cuts and the builders every HUD part draws with.
    sealed class Kit
    {
        public readonly TMP_FontAsset Book, Body, Heavy;
        public readonly Sprite Frame, Chip, Keycap, Banner, Sparkle, Disk, Bezel, Glow, Sel, Idle, Flourish, Divider;
        readonly Texture2D atlas, faces, neighbors;

        public Kit()
        {
            Book = Typeface("Georgia", "Bold Italic");
            Body = Typeface("Avenir Next", "Medium");
            Heavy = Typeface("Avenir Next", "Bold");
            faces = Resources.Load<Texture2D>("Faces");
            neighbors = Resources.Load<Texture2D>("Neighbors");
            atlas = Resources.Load<Texture2D>("Nautica");
            Frame = Cut(0, 256, 320, 192, 50);
            Chip = Cut(320, 256, 192, 192, 33);
            Keycap = Cut(512, 256, 192, 192, 44);
            Banner = Cut(0, 448, 512, 64);
            Sparkle = Icon(7);
            Disk = Icon(0, 1);
            Bezel = Icon(1, 1);
            Glow = Icon(6, 1);
            Sel = Cut(1024, 0, 1024, 152);
            Idle = Cut(1024, 152, 1024, 152);
            Flourish = Cut(1024, 304, 1024, 144);
            Divider = Cut(1024, 448, 1024, 64);
        }

        static TMP_FontAsset Typeface(string family, string style) =>
            TMP_FontAsset.CreateFontAsset(family, style, 90) ?? TMP_Settings.defaultFontAsset;

        public Sprite Cut(int x, int y, int w, int h, int border = 0) =>
            Sprite.Create(atlas, new Rect(x, atlas.height - y - h, w, h), Center, 200, 0,
                SpriteMeshType.FullRect, Vector4.one * border);

        public Sprite Icon(int col, int row = 0) => Cut(col * 128, row * 128, 128, 128);

        public static Vector2 Left => new(0, .5f);
        public static Vector2 Top => new(.5f, 1);
        public static Vector2 Bottom => new(.5f, 0);
        public static Vector2 Center => new(.5f, .5f);
        public static Vector2 NW => new(0, 1);
        public static Vector2 NE => Vector2.one;

        public static void Show(RectTransform part, bool visible)
        {
            if (part.gameObject.activeSelf != visible) part.gameObject.SetActive(visible);
        }

        public static RectTransform Node(Transform parent, string name, Vector2 anchor, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        public static RectTransform Layer(Transform canvas, string name)
        {
            var layer = Node(canvas, name, Center, 0, 0, 0, 0);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            return layer;
        }

        public static void StretchWidth(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0, rect.anchorMin.y);
            rect.anchorMax = new Vector2(1, rect.anchorMax.y);
        }

        public RectTransform MouseButton(Transform parent, float x, bool right)
        {
            var icon = Art(parent, Keycap, Center, x, 0, 20, 30, Paper).rectTransform;
            Art(icon, null, Center, 0, 9, 2, 12, Navy);
            Art(icon, null, Center, 0, 3, 20, 2, Navy);
            Art(icon, null, Center, right ? 5 : -5, 8, 8, 8, Sea);
            return icon;
        }

        public static RawImage Painting(RectTransform parent, string name)
        {
            var cover = Node(parent, name, Center, 0, 0, 1440, 810);
            var image = cover.gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>(name);
            image.raycastTarget = false;
            var aspect = cover.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = (float)image.texture.width / image.texture.height;
            return image;
        }

        public static Image Art(Transform parent, Sprite sprite, Vector2 anchor, float x, float y, float w, float h, Color? tint = null)
        {
            var image = Node(parent, "Detalhe", anchor, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            if (sprite != null && sprite.border.x > 0) image.type = Image.Type.Sliced;
            if (tint.HasValue) image.color = tint.Value;
            image.raycastTarget = false;
            return image;
        }

        public RectTransform Panel(Transform parent, Vector2 anchor, float x, float y, float w, float h)
        {
            var rect = Art(parent, Chip, anchor, x, y, w, h, Alpha(Gold, .79f)).rectTransform;
            var inner = Art(rect, Chip, Center, 0, 0, -3, -3, Navy).rectTransform;
            inner.anchorMin = Vector2.zero;
            inner.anchorMax = Vector2.one;
            return rect;
        }

        public static Image Bar(RectTransform track, Color color, bool reverse = false)
        {
            Vector2 origin = reverse ? new(1, .5f) : Left;
            var bar = Art(track, null, origin, 0, 0, track.sizeDelta.x, track.sizeDelta.y, color);
            bar.rectTransform.pivot = origin;
            return bar;
        }

        public static void Fill(Image bar, float value) =>
            bar.rectTransform.localScale = new Vector3(Mathf.Clamp01(value), 1, 1);

        public static TMP_Text Label(Transform parent, Vector2 anchor, float x, float y, float width, float height, int px,
            Color color, string copy, TMP_FontAsset font, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var text = Node(parent, "Texto", anchor, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = px;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = align;
            text.raycastTarget = false;
            text.color = color;
            text.text = copy;
            return text;
        }

        public static void Fit(TMP_Text text, string copy)
        {
            if (text.text != copy) FitWidth(text, copy);
        }

        public static float FitWidth(TMP_Text text, string copy)
        {
            text.text = copy;
            float width = Mathf.Max(1, text.preferredWidth);
            float fitted = Mathf.Min(width, text.rectTransform.sizeDelta.x);
            text.rectTransform.localScale = Vector3.one * (fitted / width);
            return fitted;
        }

        public static void Shadow(TMP_Text text)
        {
            var material = text.fontMaterial;
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor(ShaderUtilities.ID_UnderlayColor, Alpha(Navy, .95f));
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, .45f);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -1);
            text.UpdateMeshPadding();
        }

        public RawImage Portrait(RectTransform parent, float x, float y, float size, Color rimColor)
        {
            var rim = Art(parent, Bezel, Center, x, y, size, size).rectTransform;
            Art(rim, Disk, Center, 0, 0, size * .84f, size * .84f, rimColor);
            var mask = Art(rim, Disk, Center, 0, 0, size * .79f, size * .79f);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var raw = Node(mask.rectTransform, "Retrato", Center, 0, 0, size * .79f, size * .79f).gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            return raw;
        }

        public void Face(RawImage image, int index)
        {
            int n = index < 4 ? 2 : 3;
            int slot = n == 2 ? index : index - 4;
            image.texture = n == 2 ? faces : neighbors;
            image.uvRect = new Rect((slot % n + .02f) / n, 1 - (slot / n + .98f) / n, .96f / n, .96f / n);
        }
    }
}
