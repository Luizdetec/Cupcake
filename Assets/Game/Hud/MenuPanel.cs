using UnityEngine;
using UnityEngine.UI;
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
            public Text label;
            public float focus;
        }

        readonly Settings settings;
        readonly Sprite sel, idle;
        readonly RectTransform sheet, menu, plaque;
        readonly CanvasGroup menuFade;
        readonly Image menuBacking;
        readonly Text heading, sub, help;
        readonly Row[] rows = new Row[6];
        Menu current;
        int size;
        // A click aimed at the screen this menu replaced must not pick one of its rows.
        float opening, settle;
        Vector2 mouse;
        public int Selected => current.Selected;
        public bool Visible => menu.gameObject.activeSelf;

        public MenuPanel(Kit kit, RectTransform canvas, Settings options)
        {
            settings = options;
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
            sub.horizontalOverflow = HorizontalWrapMode.Wrap;
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i] = new Row();
                row.hit = Node(menu, "Escolha", Center, 0, 0, 485, 65);
                row.ribbon = Art(row.hit, idle, Center, 0, 0, 490, 72);
                row.label = Label(row.ribbon.rectTransform, Center, 0, 1, 334, 54, 24, Paper, "", kit.Heavy);
            }
            help = Label(menu, Center, 0, -302, 714, 68, 19, Paper, "", kit.Body);
            help.horizontalOverflow = HorizontalWrapMode.Wrap;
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
            float half = 218 + (size - 1) * 34;
            plaque.sizeDelta = new Vector2(816, 2 * half);
            help.rectTransform.sizeDelta = new Vector2(cover ? 650 : 714, 68);
            help.rectTransform.anchoredPosition = new Vector2(0, cover ? -333 : 60 - half);
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                row.hit.gameObject.SetActive(i < size);
                if (i >= size) continue;
                float y = cover ? -26 - i * 72 : half - 264 - i * 68;
                row.hit.anchoredPosition = new Vector2(0, y);
                row.hit.sizeDelta = new Vector2(cover ? 432 : 492, 65);
                row.ribbon.rectTransform.sizeDelta = new Vector2(cover ? 446 : 507, 72);
            }
            Refresh();
            opening = settings.ReduceMotion ? 0 : .2f;
            settle = .25f;
            Highlight(0);
        }

        // Rereads the labels after a pick, so a value row shows its new value.
        public void Refresh()
        {
            if (!Visible) return;
            for (int i = 0; i < size; i++)
            {
                Fit(rows[i].label, current.Items[i].Label);
                rows[i].focus = i == current.Selected ? 1 : 0;
            }
        }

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
            for (int i = 0; i < size; i++)
            {
                var row = rows[i];
                bool active = i == current.Selected;
                row.focus = Mathf.MoveTowards(row.focus, active ? 1 : 0, dt * 9);
                row.ribbon.sprite = active ? sel : idle;
                row.label.color = active ? Navy : Paper;
                row.ribbon.rectTransform.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (.955f + row.focus * .063f);
            }
        }

        // What the input asks of the open menu: the picked item's action, the menu's back action, or nothing.
        public System.Action Select(Controls c)
        {
            ref int selected = ref current.Selected;
            if (c.next) selected = (selected + 1) % size;
            if (c.previous) selected = (selected + size - 1) % size;
            bool clicked = false;
            if (mouse != c.pointer || c.click)
            {
                mouse = c.pointer;
                for (int i = 0; i < size; i++)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(rows[i].hit, mouse)) continue;
                    selected = i;
                    clicked = c.click && settle <= 0;
                    break;
                }
            }
            Highlight(0);
            if (c.back && current.Back != null) return current.Back;
            return c.use || clicked ? current.Items[selected].Pick : null;
        }
    }
}
