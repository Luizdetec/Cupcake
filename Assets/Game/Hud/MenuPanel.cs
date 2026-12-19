using TMPro;
using UnityEngine;
using Image = UnityEngine.UI.Image;
using static Mare.Ink;
using static Mare.Kit;

namespace Mare
{
    // The open menu: the veil behind it, the plaque, its rows and the key help.
    sealed class MenuPanel
    {
        sealed class Row
        {
            public RectTransform hit;
            public Image ribbon;
            public TMP_Text label;
            public float focus, pulse;
        }

        // A held direction steps once, waits RepeatDelay, then steps every RepeatEvery. A changed value swells for ValuePulse.
        const float RepeatDelay = .35f, RepeatEvery = .09f, ValuePulse = .26f, PulseSwell = .14f;

        readonly Settings settings;
        readonly Soundtrack sound;
        readonly Sprite sel, idle;
        readonly RectTransform sheet, menu, plaque;
        readonly CanvasGroup menuFade;
        readonly Image menuBacking;
        readonly TMP_Text heading, sub, help;
        // A longer menu scrolls through this many rows, so the plaque always fits the screen.
        readonly Row[] rows = new Row[6];
        readonly TMP_Text above, below;
        Menu current;
        int size, shown, first;
        // A click aimed at the screen this menu replaced must not pick one of its rows.
        float opening, settle, holding;
        Vector2 mouse;
        Vector2Int held;
        public bool Visible => menu.gameObject.activeSelf;

        public MenuPanel(Kit kit, RectTransform canvas, Settings options, Soundtrack audio)
        {
            settings = options;
            sound = audio;
            sel = kit.Sel;
            idle = kit.Idle;
            sheet = Layer(canvas, "Véu");
            var veil = Art(sheet, null, Center, 0, 0, 0, 0, Alpha(Navy, .66f)).rectTransform;
            veil.anchorMin = Vector2.zero;
            veil.anchorMax = Vector2.one;
            menu = Node(canvas, "Menu", Center, 0, 0, 820, 710);
            menuFade = menu.gameObject.AddComponent<CanvasGroup>();
            plaque = Art(menu, kit.Frame, Center, 0, 0, 816, 710).rectTransform;
            menuBacking = Art(plaque, kit.Chip, Center, 0, 0, -33, -32, Navy);
            menuBacking.rectTransform.anchorMin = Vector2.zero;
            menuBacking.rectTransform.anchorMax = Vector2.one;
            Art(plaque, kit.Flourish, Top, 0, -36, 340, 46);
            heading = Label(plaque, Top, 0, -91, 724, 71, 46, Paper, "", kit.Book);
            sub = Label(plaque, Top, 0, -175, 714, 114, 23, Gold, "", kit.Body);
            sub.textWrappingMode = TextWrappingModes.Normal;
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i] = new Row();
                row.hit = Node(menu, "Escolha", Center, 0, 0, 485, 65);
                row.ribbon = Art(row.hit, idle, Center, 0, 0, 490, 72);
                row.label = Label(row.hit, Center, 0, 1, 334, 54, 24, Paper, "", kit.Heavy);
            }
            above = Label(menu, Center, 0, 0, 60, 26, 18, Gold, "▲", TMP_Settings.defaultFontAsset);
            below = Label(menu, Center, 0, 0, 60, 26, 18, Gold, "▼", TMP_Settings.defaultFontAsset);
            help = Label(menu, Center, 0, -302, 714, 68, 19, Paper, "", kit.Body);
            help.textWrappingMode = TextWrappingModes.Normal;
            Shadow(help);
            Restyle();
            settings.Changed += Restyle;
        }

        void Restyle()
        {
            bool contrast = settings.HighContrast;
            menuBacking.enabled = contrast;
            sub.color = contrast ? Paper : Gold;
        }

        public void Hide()
        {
            menu.gameObject.SetActive(false);
            sheet.gameObject.SetActive(false);
        }

        public void Open(Menu m, bool cover)
        {
            current = m;
            sheet.gameObject.SetActive(!cover);
            menu.gameObject.SetActive(true);
            menu.anchorMin = menu.anchorMax = cover ? Left : Center;
            menu.anchoredPosition = cover ? new Vector2(352, 0) : Vector2.zero;
            menu.sizeDelta = new Vector2(cover ? 680 : 820, 710);
            plaque.gameObject.SetActive(!cover);
            Fit(heading, m.Title);
            help.text = m.Help.Text;
            size = m.Items.Count;
            shown = Mathf.Min(size, rows.Length);
            first = 0;
            float half = 218 + (shown - 1) * 34;
            plaque.sizeDelta = new Vector2(816, 2 * half);
            help.rectTransform.sizeDelta = new Vector2(cover ? 650 : 714, 68);
            const float coverTop = -26, coverStep = 72;
            float lastRow = coverTop - (shown - 1) * coverStep;
            help.rectTransform.anchoredPosition = new Vector2(0, cover ? Mathf.Min(-333, lastRow - 60) : 60 - half);
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                row.hit.gameObject.SetActive(i < shown);
                if (i >= shown) continue;
                float y = cover ? coverTop - i * coverStep : half - 264 - i * 68;
                row.hit.anchoredPosition = new Vector2(0, y);
                if (i == 0) above.rectTransform.anchoredPosition = new Vector2(0, y + 46);
                below.rectTransform.anchoredPosition = new Vector2(0, y - 46);
                row.hit.sizeDelta = new Vector2(cover ? 432 : 492, 65);
                row.ribbon.rectTransform.sizeDelta = new Vector2(cover ? 446 : 507, 72);
            }
            Refresh();
            foreach (var row in rows) row.pulse = 0;
            held = Vector2Int.zero;
            opening = settings.ReduceMotion ? 0 : .2f;
            settle = .25f;
            Highlight(0);
        }

        // Rereads the labels after a pick, so a value row shows its new value.
        void Refresh()
        {
            if (!Visible) return;
            Scroll();
            for (int i = 0; i < shown; i++)
            {
                Fit(rows[i].label, current.Items[first + i].Label);
                rows[i].focus = first + i == current.Selected ? 1 : 0;
            }
            above.enabled = first > 0;
            below.enabled = first + shown < size;
        }

        // Keeps the selected item inside the rows on screen.
        void Scroll() => first = Mathf.Clamp(first, Mathf.Max(0, current.Selected - shown + 1), Mathf.Min(current.Selected, size - shown));

        public void Tick(float dt)
        {
            opening = Mathf.Max(0, opening - dt);
            settle = Mathf.Max(0, settle - dt);
            Highlight(dt);
            help.text = current.Help.Text;
        }

        void Highlight(float dt)
        {
            sub.text = current.Items[current.Selected].About ?? current.Copy;
            float t = opening / .2f;
            menuFade.alpha = 1 - .36f * t;
            menu.localScale = Vector3.one * (1 - .027f * t * t);
            for (int i = 0; i < shown; i++)
            {
                var row = rows[i];
                bool active = first + i == current.Selected;
                row.focus = Mathf.MoveTowards(row.focus, active ? 1 : 0, dt * 9);
                row.pulse = Mathf.Max(0, row.pulse - dt);
                row.ribbon.sprite = active ? sel : idle;
                row.label.color = active ? Navy : Paper;
                row.ribbon.rectTransform.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (.955f + row.focus * .063f);
                row.hit.localScale = settings.ReduceMotion ? Vector3.one :
                    Vector3.one * (1 + PulseSwell * Mathf.Sin(Mathf.PI * row.pulse / ValuePulse));
            }
        }

        // The direction pressed this frame, or the one still held long enough to repeat. Holding without a fresh press never starts a run.
        Vector2Int Steer(Controls c, float dt)
        {
            var press = new Vector2Int((c.right ? 1 : 0) - (c.left ? 1 : 0), (c.previous ? 1 : 0) - (c.next ? 1 : 0));
            var hold = Mathf.Abs(c.move.x) > Mathf.Abs(c.move.y)
                ? new Vector2Int(Mathf.Abs(c.move.x) > .5f ? (int)Mathf.Sign(c.move.x) : 0, 0)
                : new Vector2Int(0, Mathf.Abs(c.move.y) > .5f ? (int)Mathf.Sign(c.move.y) : 0);
            if (press != Vector2Int.zero)
            {
                held = press;
                holding = 0;
                return press;
            }
            if (hold != held) held = Vector2Int.zero;
            if (held == Vector2Int.zero) return held;
            holding += dt;
            if (holding < RepeatDelay) return Vector2Int.zero;
            holding -= RepeatEvery;
            return held;
        }

        // Moves, steps a value, picks or goes back as the input asks, and answers with a sound after the change, so a volume preview plays at the new level.
        public void Select(Controls c, float dt)
        {
            var open = current;
            ref int selected = ref open.Selected;
            int before = selected;
            var step = Steer(c, dt);
            bool fresh = holding == 0;
            if (step.y != 0) selected = (selected - step.y + size) % size;
            bool clicked = false;
            if (mouse != c.pointer || c.click)
            {
                mouse = c.pointer;
                for (int i = 0; i < shown; i++)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(rows[i].hit, mouse)) continue;
                    selected = first + i;
                    clicked = c.click && settle <= 0;
                    break;
                }
            }
            Scroll();
            var item = open.Items[selected];
            System.Action act = null;
            Tap? tap = selected != before ? Tap.Move : null;
            if (c.back)
            {
                act = open.Back;
                if (act != null) tap = Tap.Back;
            }
            else if (c.use || clicked)
            {
                act = item.Pick;
                tap = Tap.Confirm;
            }
            else if (step.x != 0 && item.Step != null)
            {
                act = () => item.Step(step.x);
                tap = fresh ? Tap.Limit : null;
            }
            string was = item.Label;
            act?.Invoke();
            if (current == open && item.Value != null && item.Label != was)
            {
                tap = Tap.Change;
                rows[selected - first].pulse = ValuePulse;
            }
            if (tap != null) sound.Play(tap.Value);
            if (current == open) Refresh();
            Highlight(0);
        }
    }
}
