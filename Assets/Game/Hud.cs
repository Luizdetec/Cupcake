using UnityEngine;
using UnityEngine.UI;
using static Mare.Ink;

namespace Mare
{
    public sealed class Hud
    {
        readonly RectTransform canvas, sheet, title, menu, chat, field, fight, ending;
        readonly Text heading, sub, help, speaker, words, objective, details, prompt, location;
        readonly Text status, count, threat, advice, award, closing;
        readonly RawImage portrait, horizon;
        readonly RectTransform pause;
        readonly Image arrow, warning, menuAccent;
        readonly Image[] choices = new Image[6];
        readonly Text[] labels = new Text[6];
        readonly Font book, body, heavy;
        readonly Sprite pill, disc;
        readonly Texture2D faces;
        readonly Image[] hp = new Image[2], lag = new Image[2];
        readonly Text[] names = new Text[2], health = new Text[2];
        readonly Image[] charge = new Image[4], keys = new Image[4];
        readonly Text[] moves = new Text[4], hotkeys = new Text[4];
        readonly Text exploreKeys;
        readonly string[] pc = { "AUTO", "ESPAÇO", "J", "K" };
        readonly string[] pad = { "AUTO", "B", "X", "Y" };
        readonly Text[] numbers = new Text[10];
        readonly float[] age = new float[10];
        readonly Vector3[] marks = new Vector3[10];
        int selected, size, last;
        float notice, areaClock;
        string areaName;
        Vector2 mouse;
        public int Selected => selected;
        static Vector2 Left => new(0, .5f);
        static Vector2 Top => new(.5f, 1);
        static Vector2 Bottom => new(.5f, 0);
        static Vector2 Center => new(.5f, .5f);

        public Hud(Transform owner)
        {
            canvas = Node(owner, "Interface", Center, 0, 0, 0, 0);
            canvas.gameObject.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 810);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            book = Font.CreateDynamicFontFromOSFont(new[] { "Georgia Bold Italic", "Georgia-BoldItalic", "Georgia", "Times New Roman" }, 80) ?? fallback;
            body = Font.CreateDynamicFontFromOSFont(new[] { "Avenir Next Medium", "AvenirNext-Medium", "Trebuchet MS", "Arial" }, 30) ?? fallback;
            heavy = Font.CreateDynamicFontFromOSFont(new[] { "Avenir Next Bold", "AvenirNext-Bold", "Trebuchet MS Bold", "Arial Bold" }, 36) ?? fallback;
            pill = Round(16);
            disc = Round(62);
            faces = Resources.Load<Texture2D>("Faces");
            field = Layer("Porto");
            var badge = Box(field, new(0, 1), 254, -76, 440, 94, Alpha(Navy, .94f));
            Label(badge.rectTransform, Left, 24, 20, 392, 27, 18, Gold, "O TORNEIO DAS NOVE VIDAS", heavy, TextAnchor.MiddleLeft);
            objective = Label(badge.rectTransform, Left, 24, -12, 396, 35, 24, Paper, "", heavy, TextAnchor.MiddleLeft);
            var purse = Box(field, Vector2.one, -168, -61, 268, 63, Alpha(Navy, .93f));
            details = Label(purse.rectTransform, Center, 0, 0, 257, 42, 21, Paper, "", heavy);
            location = Label(field, Top, 0, -71, 480, 58, 36, Paper, "", book);
            Shadow(location);
            arrow = Box(field, Center, 0, 0, 25, 25, Gold, false);
            arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Shadow(arrow);
            Box(arrow.rectTransform, Center, 0, 0, 13, 13, Navy, false);
            Box(arrow.rectTransform, Center, 0, 0, 7, 7, Gold, false);
            prompt = Label(Box(field, Bottom, 0, 141, 370, 48, Alpha(Navy, .94f)).rectTransform, Center, 0, 0, 350, 46, 22, Gold, "", heavy);
            exploreKeys = Label(Box(field, Bottom, 0, 54, 805, 50, Alpha(Navy, .89f)).rectTransform, Center, 0, 0, 800, 47, 20, Paper, "", heavy);
            fight = Layer("Duelo");
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                var panel = Box(fight, new Vector2(i, 1), left ? 241 : -241, -80, 418, 97, Alpha(Navy, .94f)).rectTransform;
                var color = left ? Mint : Coral;
                names[i] = Label(panel, Left, 22, 15, 277, 44, 26, Paper, "", heavy, TextAnchor.MiddleLeft);
                health[i] = Label(panel, Center, 124, 15, 124, 35, 21, color, "", heavy, TextAnchor.MiddleRight);
                var track = Box(panel, Center, 0, -20, 372, 12, Shade, false).rectTransform;
                lag[i] = Bar(track, 372, 12, Gold);
                hp[i] = Bar(track, 372, 12, color);
            }
            status = Label(fight, Top, 0, -66, 480, 36, 23, Paper, "", heavy);
            Shadow(status);
            var danger = Box(fight, Top, 0, -142, 362, 54, Alpha(Navy, .94f)).rectTransform;
            threat = Label(danger, Center, 0, 4, 340, 40, 22, Paper, "", heavy);
            warning = Bar(Box(danger, Center, 0, -17, 316, 6, Shade, false).rectTransform, 316, 6, Coral);
            count = Label(fight, new(0, .5f), 126, 72, 220, 60, 32, Paper, "", book);
            Shadow(count);
            for (int i = 0; i < 4; i++)
            {
                var holder = Box(fight, Bottom, (i - 1.5f) * 244, 77, 232, 85, Alpha(Navy, .95f)).rectTransform;
                keys[i] = Box(holder, Left, 42, 4, 65, 34, Mint);
                hotkeys[i] = Label(keys[i].rectTransform, Center, 0, 0, 65, 34, i < 2 ? 14 : 20, Navy, pc[i], heavy);
                moves[i] = Label(holder, Center, 37, 4, 147, 45, 19, Paper, "", heavy);
                charge[i] = Bar(Box(holder, Center, 0, -26, 198, 6, Shade, false).rectTransform, 198, 6, Mint);
            }
            advice = Label(fight, Bottom, 0, 157, 1220, 48, 23, Paper, "", heavy);
            Shadow(advice);
            for (int i = 0; i < numbers.Length; i++)
            {
                numbers[i] = Label(canvas, Center, 0, 0, 260, 90, 40, Gold, "", book);
                Shadow(numbers[i]);
            }
            pause = Box(canvas, Vector2.one, -58, -165, 55, 43, Alpha(Navy, .9f)).rectTransform;
            for (int side = -1; side <= 1; side += 2)
                Box(pause, Center, side * 5, 0, 5, 17, Paper, false);
            award = Label(canvas, Top, 0, -212, 950, 65, 36, Gold, "", book);
            Shadow(award);
            chat = Layer("Conversas");
            var frame = Box(chat, Bottom, 0, 141, 1100, 213, Alpha(Navy, .97f)).rectTransform;
            Box(frame, Top, 0, -2, 1050, 3, Gold, false);
            portrait = Portrait(frame, Left, 114, 0, 158, 0);
            speaker = Label(frame, Left, 224, 57, 740, 43, 29, Gold, "", book, TextAnchor.MiddleLeft);
            words = Label(frame, Left, 224, -8, 820, 94, 26, Paper, "", body, TextAnchor.MiddleLeft);
            words.horizontalOverflow = HorizontalWrapMode.Wrap;
            Label(frame, Center, 420, -78, 210, 32, 17, Mint, "E   Continuar   ›", heavy);
            ending = Layer("Partida");
            horizon = Painting(ending, "Horizon");
            Box(ending, Top, 0, 0, 6000, 187, Navy, false);
            Box(ending, Bottom, 0, 0, 6000, 218, Navy, false);
            closing = Label(ending, Bottom, 0, 56, 1400, 60, 30, Paper, "", book);

            title = Layer("Capa");
            Painting(title, "Harbor");
            var gradient = Node(title, "Sombra do telhado", Left, 440, 0, 880, 4000).gameObject.AddComponent<RawImage>();
            var fade = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 128; i++) fade.SetPixel(i, 0, Alpha(Navy, .56f * (1 - Mathf.SmoothStep(0, 1, (i - 50) / 78f))));
            fade.Apply(false, true);
            gradient.texture = fade;
            var mast = Node(title, "Título", Left, 367, 0, 608, 740);
            Shadow(Label(mast, Center, 0, 245, 590, 50, 22, Gold, "O   T O R N E I O   D A S   N O V E   V I D A S", heavy));
            Shadow(Label(mast, Center, 0, 155, 645, 183, 116, Paper, "Cupcake", book));
            Rule(mast, 65);
            sheet = Layer("Véu");
            Box(sheet, Center, 0, 0, 6200, 6200, Alpha(Navy, .73f), false);
            menu = Node(canvas, "Menu", Center, 0, 0, 720, 760);
            menuAccent = Box(menu, Center, 0, 0, 723, 710, Alpha(Navy, .94f));
            heading = Label(menu, Center, 0, 268, 690, 81, 47, Paper, "", book);
            sub = Label(menu, Center, 0, 184, 660, 113, 23, Gold, "", heavy);
            sub.horizontalOverflow = HorizontalWrapMode.Wrap;
            for (int i = 0; i < choices.Length; i++)
            {
                choices[i] = Box(menu, Center, 0, 0, 410, 58, Shade);
                labels[i] = Label(choices[i].rectTransform, Center, 0, 0, 405, 56, 24, Paper, "", heavy);
            }
            help = Label(menu, Center, 0, -307, 680, 60, 18, Paper, "", body);
            help.horizontalOverflow = HorizontalWrapMode.Wrap;
            Display(false, false, false, false);
        }

        static RawImage Painting(RectTransform parent, string name)
        {
            var cover = Node(parent, name, Center, 0, 0, 1440, 810);
            var image = cover.gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>(name);
            var aspect = cover.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = (float)image.texture.width / image.texture.height;
            return image;
        }

        static RectTransform Node(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        RectTransform Layer(string name)
        {
            var layer = Node(canvas, name, Center, 0, 0, 0, 0);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            return layer;
        }

        static Sprite Round(int radius)
        {
            const int side = 128;
            var tex = new Texture2D(side, side, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    var delta = new Vector2(Mathf.Max(0, Mathf.Abs(x - 63.5f) - 63 + radius), Mathf.Max(0, Mathf.Abs(y - 63.5f) - 63 + radius));
                    tex.SetPixel(x, y, Alpha(Color.white, Mathf.Clamp01(radius + .5f - delta.magnitude)));
                }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, side, side), Center, 100, 0, SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
        }

        Image Box(Transform parent, Vector2 anchor, float x, float y, float w, float h, Color color, bool round = true)
        {
            var box = Node(parent, "Fundo", anchor, x, y, w, h).gameObject.AddComponent<Image>();
            if (round) { box.sprite = pill; box.type = Image.Type.Sliced; }
            box.color = color;
            box.raycastTarget = false;
            return box;
        }

        Image Bar(Transform track, float width, float height, Color color)
        {
            var bar = Box(track, Left, 0, 0, width, height, color, false);
            bar.rectTransform.pivot = Left;
            return bar;
        }

        static void Fill(Image bar, float value) => bar.rectTransform.localScale = new Vector3(Mathf.Clamp01(value), 1, 1);

        static Text Label(Transform parent, Vector2 anchor, float x, float y, float width, float height, int px, Color color, string copy, Font font, TextAnchor align = TextAnchor.MiddleCenter)
        {
            if (align == TextAnchor.MiddleLeft) x += width * .5f;
            var text = Node(parent, "Texto", anchor, x, y, width, height).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = px;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignment = align;
            text.raycastTarget = false;
            text.color = color;
            text.text = copy;
            return text;
        }

        static void Shadow(Graphic graphic)
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Alpha(Navy, .93f);
            shadow.effectDistance = new Vector2(1, -3);
        }

        RawImage Portrait(Transform parent, Vector2 anchor, float x, float y, float size, int which)
        {
            var rim = Box(parent, anchor, x, y, size + 10, size + 10, Gold, false);
            rim.sprite = disc;
            var mask = Box(rim.rectTransform, Center, 0, 0, size, size, Paper, false);
            mask.sprite = disc;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var raw = Node(mask.rectTransform, "Retrato", Center, 0, 0, size, size).gameObject.AddComponent<RawImage>();
            raw.texture = faces;
            raw.uvRect = Face(which);
            return raw;
        }

        static Rect Face(int i) => new(i % 2 * .5f, i < 2 ? .5f : 0, .5f, .5f);

        void Rule(RectTransform parent, float y)
        {
            for (int i = -1; i <= 1; i += 2)
                Box(parent, Center, 139 * i, y, 222, 2, Gold, false);
            Box(parent, Center, 0, y, 16, 16, Gold, false).rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        public void Display(bool explore, bool fightOn, bool talking, bool atSea)
        {
            field.gameObject.SetActive(explore);
            pause.gameObject.SetActive(explore || fightOn);
            pause.anchoredPosition = new Vector2(-58, explore ? -128 : -165);
            fight.gameObject.SetActive(fightOn);
            chat.gameObject.SetActive(talking);
            ending.gameObject.SetActive(atSea);
            title.gameObject.SetActive(false);
            menu.gameObject.SetActive(false);
            sheet.gameObject.SetActive(false);
            notice = 0;
            award.text = "";
            foreach (var n in numbers) n.text = "";
            System.Array.Clear(age, 0, age.Length);
        }

        public void Menu(string name, string copy, string tip, string[] items, bool isTitle = false, int initial = 0)
        {
            title.gameObject.SetActive(isTitle);
            sheet.gameObject.SetActive(!isTitle);
            menu.gameObject.SetActive(true);
            menu.anchorMin = menu.anchorMax = isTitle ? Left : Center;
            menu.anchoredPosition = isTitle ? new Vector2(367, 0) : Vector2.zero;
            menuAccent.enabled = !isTitle;
            heading.text = name; sub.text = copy; help.text = tip;
            size = items.Length;
            selected = initial;
            for (int i = 0; i < choices.Length; i++)
            {
                choices[i].gameObject.SetActive(i < size);
                if (i >= size) continue;
                choices[i].rectTransform.anchoredPosition = new Vector2(0, (isTitle ? 1 : 88) - i * 71);
                labels[i].text = items[i];
            }
            Highlight();
        }

        void Highlight()
        {
            for (int i = 0; i < size; i++)
            {
                bool active = i == selected;
                choices[i].color = active ? Gold : Alpha(Shade, .95f);
                labels[i].color = active ? Navy : Paper;
                choices[i].rectTransform.localScale = Vector3.one * (active ? 1.04f : 1);
            }
        }

        public int Select(Controls c)
        {
            if (c.next) selected = (selected + 1) % size;
            if (c.previous) selected = (selected + size - 1) % size;
            bool clicked = false;
            if (mouse != c.pointer || c.click)
            {
                mouse = c.pointer;
                for (int i = 0; i < size; i++)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(choices[i].rectTransform, mouse)) continue;
                    selected = i;
                    clicked = c.click;
                }
            }
            Highlight();
            return c.use || clicked ? selected : -1;
        }

        public void Talk(string who, string line, int face)
        {
            speaker.text = who;
            words.text = line;
            portrait.uvRect = Face(face);
        }

        public bool PausePressed(Controls input) => input.click &&
            RectTransformUtility.RectangleContainsScreenPoint(pause, input.pointer);

        public void Sail(string text, float time)
        {
            closing.text = text;
            horizon.color = Alpha(Color.white, Mathf.SmoothStep(0, 1, (time - 6) * .75f));
        }

        public void World(Camera cam, Vector3 goal, string hint, string near, string district, int coins, int pages, float dt)
        {
            objective.text = hint;
            prompt.transform.parent.gameObject.SetActive(near != "");
            exploreKeys.text = Controls.UsingPad ? "Analógico   Mover       RB   Saltar       B   Esquivar       A   Conversar       Start   Pausa" :
                "WASD   Mover       F   Saltar       Espaço   Esquivar       E   Conversar       Esc   Pausa";
            prompt.text = (Controls.UsingPad ? "A    " : "E    ") + near;
            details.text = $"{coins}  coroas     {pages}/5  mapas";
            if (areaName != district) { areaName = district; areaClock = 2; }
            areaClock -= dt;
            location.text = areaClock > 0 ? district : "";
            var p = cam.WorldToViewportPoint(goal + Vector3.up * 2.48f);
            var mark = arrow.rectTransform;
            mark.anchorMin = mark.anchorMax = new Vector2(Mathf.Clamp(p.x, .042f, .958f), Mathf.Clamp(p.y, .28f, .79f));
            mark.anchoredPosition = Vector2.up * (6 * Mathf.Sin(Time.unscaledTime * 4));
        }

        public void Battle(Duel d, int round, string opponent, string match, float dt)
        {
            status.text = match;
            names[0].text = "Cupcake"; names[1].text = opponent;
            for (int i = 0; i < 2; i++)
            {
                var actor = i == 0 ? d.Hero : d.Rival;
                if (i == 1 && round < 0) health[i].text = "Treino";
                else health[i].text = $"{actor.Hp} / {actor.MaxHp}";
                float ratio = (float)actor.Hp / actor.MaxHp;
                Fill(hp[i], ratio);
                Fill(lag[i], Mathf.MoveTowards(Mathf.Max(ratio, lag[i].rectTransform.localScale.x), ratio, dt * .56f));
            }
            threat.transform.parent.gameObject.SetActive(d.Warning);
            threat.text = d.Threat;
            Fill(warning, d.WarningProgress);
            warning.color = d.PerfectWindow ? Gold : Coral;
            count.text = d.Combo >= 2 ? $"{d.Combo} golpes" : "";
            bool evade = round < 0;
            var bindings = Controls.UsingPad ? pad : pc;
            for (int i = 0; i < 4; i++)
            {
                bool show = !evade || i == 1;
                var r = (RectTransform)keys[i].transform.parent;
                r.gameObject.SetActive(show);
                if (!show) continue;
                hotkeys[i].text = bindings[i];
                r.anchoredPosition = new Vector2(evade ? 0 : (i - 1.5f) * 244, 77);
                float value = i switch { 0 => d.AutoReady, 1 => d.DodgeReady, 2 => d.Art1Ready, _ => d.Art2Ready };
                Color tint = (i == 2 && (d.CounterLeft > 0 || d.CanChain)) || i == 3 ? Gold : Mint;
                keys[i].color = value >= 1 ? tint : new Color(.53f, .58f, .65f);
                moves[i].text = i switch { 0 => "Espada", 1 => "Esquiva", 2 => d.Art1Name, _ => d.Art2Name };
                charge[i].color = tint;
                Fill(charge[i], value);
            }
            if (evade) advice.text = d.PerfectWindow ? $"Agora!   {bindings[1]}" : $"Fique perto. Quando o aviso ficar dourado, aperte {bindings[1]}.";
            else if (d.CounterLeft > 0) advice.text = bindings[2] + "    Contra-ataque!";
            else if (d.Art2Ready >= 1) advice.text = bindings[3] + "    Giro de Maré carregado";
            else if (d.CanChain && d.Art1Ready >= 1) advice.text = bindings[2] + "    Emendar estocada";
            else if (round == 0) advice.text = $"Aproxime-se para atacar. Use {bindings[2]} logo após o corte para emendar a estocada.";
            else advice.text = "";
        }

        public void Notify(string text, Color color, float duration = 1.2f)
        {
            award.text = text;
            award.color = color;
            notice = duration;
        }

        public void Number(Vector3 at, int damage, bool hurt)
        {
            int i = last++ % age.Length;
            marks[i] = at + Vector3.up * 1.75f;
            age[i] = .76f;
            numbers[i].text = damage.ToString();
            numbers[i].color = hurt ? Coral : damage >= 15 ? Gold : Paper;
            numbers[i].fontSize = damage >= 15 ? 56 : 39;
        }

        public void Tick(Camera cam, float dt)
        {
            notice = Mathf.Max(0, notice - dt);
            award.color = Alpha(award.color, Mathf.Clamp01(notice * 4));
            award.rectTransform.localScale = Vector3.one * (1 + .08f * Mathf.Sin(notice * 12));
            for (int i = 0; i < age.Length; i++)
            {
                if (age[i] <= 0) continue;
                age[i] -= dt;
                var n = numbers[i];
                var point = cam.WorldToViewportPoint(marks[i]);
                n.rectTransform.anchorMin = n.rectTransform.anchorMax = new Vector2(point.x, point.y);
                n.rectTransform.anchoredPosition = new Vector2((i % 2 == 0 ? 1 : -1) * (64 - age[i] * 50), 79 - age[i] * 83);
                n.color = Alpha(n.color, Mathf.Clamp01(age[i] * 4));
            }
        }
    }
}
