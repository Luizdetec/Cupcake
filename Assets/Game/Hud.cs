using UnityEngine;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;
using static Mare.Ink;

namespace Mare
{
    public sealed class Hud
    {
        sealed class Row
        {
            public RectTransform hit;
            public Image ribbon;
            public Text label;
            public float focus;
        }

        sealed class Plate
        {
            public Text name, health;
            public RawImage portrait;
            public Image bar, lag;
            public int hp = -1;
            public float flash;
        }

        sealed class Ability
        {
            public RectTransform root;
            public Image symbol, halo, key, charge;
            public Text input, name;
            public bool available;
            public float pulse;
        }

        readonly Text distanceLabel, jumpKey, dashKey, pauseKey;
        readonly RectTransform mouseKey, counterMouse;
        readonly Image[] mapPieces = new Image[Progress.Pieces];
        Vector3 lastPortPosition;
        int routeSide = -2;
        bool atDestination, nearCrate, portGamepad;
        float lastDashReady = -1;

        const float StrikeWidth = 292, SlotWidth = 244, TechniqueHeight = 84;
        readonly RectTransform matchRibbon, techniqueBar, perfectZone, victory;
        readonly Text cueKey;
        readonly Image cueCap, replyTime;
        readonly Image menuBacking, chatBacking;
        enum Prompt { None, Wait, Dodge, Counter }
        Prompt promptAction;
        readonly float[] lagHealth = new float[2];
        readonly float[] shownCharge = new float[4];
        readonly bool[] litSkill = new bool[4];
        float perfectStart = -1, shownProgress = -1;
        bool padShown;

        static void Show(RectTransform part, bool visible)
        {
            if (part.gameObject.activeSelf != visible) part.gameObject.SetActive(visible);
        }

        readonly RectTransform canvas, field, fight, chat, ending, pause, title, mast, menu, sheet, plaque;
        readonly RectTransform compass, destination, prompt, districtName, danger, stance, combo, tip, reward, exploreBar;
        readonly RectTransform route, arrow, timing, actionCue, dashMeter;
        readonly Text routeLabel, cueLabel, dashLabel, chapterTitle;
        readonly Image cueFill, dashCharge;
        readonly Font book, body, heavy;
        readonly Texture2D faces, neighbors;
        readonly Sprite frame, chip, keycap, disk, bezel, hint, sparkle, glow, flourish, sel, idle;
        readonly Text objective, money, maps, location, use, action, exploreKeys, status, threat, attitude;
        readonly Text speaker, words, advance, closing, heading, sub, help, count, advice, award;
        readonly Image warning, alert, pauseRing, curtain;
        readonly RawImage portrait, horizon, harbor;
        readonly CanvasGroup districtFade, menuFade, rewardFade;
        readonly RectTransform[] stars = new RectTransform[8];
        readonly Row[] rows = new Row[6];
        readonly Plate[] plates = new Plate[2];
        readonly Ability[] skills = new Ability[4];
        readonly string[] pc = { "AUTO", "SHIFT", "J", "K" }, pad = { "AUTO", "B", "X", "Y" };
        readonly Text[] numbers = new Text[10];
        readonly float[] age = new float[10];
        readonly Vector3[] marks = new Vector3[10];
        readonly float[] numberSide = new float[10];
        int selected, size, last, lastMoney = -1, lastMaps = -1, streak;
        float notice, noticeAge, areaClock, fade, opening, clock, speaking, streakPulse, lootPulse;
        string areaName, keyboardHint, padHint;
        int lastDistance = -1;
        Chapter lastStage = (Chapter)(-1);
        bool walked;
        Vector2 mouse;
        Vector2? controlPress;
        Duel duel;
        public int Selected => selected;
        readonly Settings settings;

        void Restyle()
        {
            bool contrast = settings.HighContrast;
            menuBacking.enabled = chatBacking.enabled = contrast;
            actionCue.localScale = Vector3.one * (contrast ? 1.19f : 1);
            advice.fontSize = contrast ? 25 : 21;
            FitAdvice(advice.text);
            sub.color = contrast ? Paper : Gold;
            foreach (var n in numbers)
                n.GetComponent<Outline>().effectDistance = contrast ? new Vector2(3, -3) : new Vector2(2, -2);
        }
        static Vector2 Left => new(0, .5f);
        static Vector2 Top => new(.5f, 1);
        static Vector2 Bottom => new(.5f, 0);
        static Vector2 Center => new(.5f, .5f);
        static Vector2 NW => new(0, 1);
        static Vector2 NE => Vector2.one;

        public Hud(Transform owner, Settings options)
        {
            settings = options;
            canvas = Node(owner, "Interface", Center, 0, 0, 0, 0);
            canvas.gameObject.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 810);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            book = Font.CreateDynamicFontFromOSFont(new[] { "Georgia Bold Italic", "Georgia-BoldItalic", "Georgia", "Times New Roman" }, 54) ?? fallback;
            body = Font.CreateDynamicFontFromOSFont(new[] { "Avenir Next Medium", "AvenirNext-Medium", "Trebuchet MS", "Arial" }, 30) ?? fallback;
            heavy = Font.CreateDynamicFontFromOSFont(new[] { "Avenir Next Bold", "AvenirNext-Bold", "Trebuchet MS Bold", "Arial Bold" }, 36) ?? fallback;
            faces = Resources.Load<Texture2D>("Faces");
            neighbors = Resources.Load<Texture2D>("Neighbors");
            var atlas = Resources.Load<Texture2D>("Nautica");
            Sprite Cut(int x, int y, int w, int h, int border = 0) =>
                Sprite.Create(atlas, new Rect(x, atlas.height - y - h, w, h), Center, 200, 0,
                    SpriteMeshType.FullRect, Vector4.one * border);
            Sprite Icon(int col, int row = 0) => Cut(col * 128, row * 128, 128, 128);
            frame = Cut(0, 256, 320, 192, 50);
            chip = Cut(320, 256, 192, 192, 33);
            keycap = Cut(512, 256, 192, 192, 44);
            hint = Cut(0, 448, 512, 64);
            sparkle = Icon(7);
            disk = Icon(0, 1);
            bezel = Icon(1, 1);
            glow = Icon(6, 1);
            sel = Cut(1024, 0, 1024, 152);
            idle = Cut(1024, 152, 1024, 152);
            flourish = Cut(1024, 304, 1024, 144);
            var divider = Cut(1024, 448, 1024, 64);
            var scroll = Cut(1280, 512, 768, 256);
            var tab = Cut(1280, 768, 768, 256);

            field = Layer("Porto");
            var quest = Node(field, "Missão", NW, 268, -70, 488, 92);
            Art(quest, tab, Center, 21, -9, 454, 114);
            var compassCase = Art(quest, bezel, Left, 44, 0, 92, 92).rectTransform;
            Art(compassCase, Icon(0), Center, 0, 0, 76, 76);
            compass = Node(compassCase, "Agulha", Center, 0, 0, 80, 80);
            Art(compass, null, Center, 0, 32, 14, 14, Navy).rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Art(compass, null, Center, 0, 32, 10, 10, Mint).rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            chapterTitle = Label(quest, Left, 231, 15, 262, 26, 17, Gold, "", heavy, TextAnchor.MiddleLeft);
            distanceLabel = Label(quest, Left, 410, 15, 62, 26, 18, Mint, "", heavy, TextAnchor.MiddleRight);
            objective = Label(quest, Left, 271, -12, 342, 40, 24, Paper, "", heavy, TextAnchor.MiddleLeft);

            var purse = Panel(field, NE, -224, -65, 252, 65);
            Art(purse, Icon(1), Center, -89, 0, 41, 41);
            money = Label(purse, Center, -38, 0, 60, 44, 26, Paper, "", heavy);
            Art(purse, sparkle, Center, 0, 0, 12, 18, Gold);
            Art(purse, Icon(2), Center, 35, 0, 39, 39);
            maps = Label(purse, Center, 82, 4, 60, 40, 24, Paper, "", heavy);
            for (int i = 0; i < mapPieces.Length; i++)
                mapPieces[i] = Art(purse, null, Center, 62 + 10 * i, -16, 8, 4, Shade);

            districtName = Node(field, "Bairro", Top, 0, -65, 390, 80);
            districtFade = districtName.gameObject.AddComponent<CanvasGroup>();
            Art(districtName, hint, Center, 0, 0, 390, 84, Alpha(Navy, .92f));
            location = Label(districtName, Center, 0, 5, 314, 44, 27, Paper, "", book);
            Art(districtName, divider, Center, 0, -18, 245, 18);
            destination = Node(field, "Destino", Center, 0, 0, 50, 50);
            Art(destination, glow, Center, 0, 0, 80, 80);
            Art(destination, Icon(7, 1), Center, 0, 0, 50, 50);
            route = Panel(field, Center, 0, 0, 146, 50);
            routeLabel = Label(route, Center, 0, 1, 82, 36, 21, Paper, "", heavy);
            arrow = Node(route, "Direção", Center, 0, 0, 20, 24);
            for (int sign = -1; sign <= 1; sign += 2)
                Art(arrow, null, Center, 0, sign * 5, 16, 5, Gold).rectTransform.localRotation = Quaternion.Euler(0, 0, -sign * 43);

            prompt = Art(field, sel, Bottom, 0, 61, 390, 76).rectTransform;
            var interactKey = Art(prompt, keycap, Center, 0, 0, 36, 34, Navy);
            use = Label(interactKey.rectTransform, Center, 0, 1, 36, 34, 21, Paper, "E", heavy);
            action = Label(prompt, Center, 23, 1, 266, 46, 22, Navy, "", heavy);
            exploreBar = Panel(field, Bottom, 0, 57, 588, 60);
            exploreKeys = Label(exploreBar, Center, 0, 0, 524, 44, 21, Paper, "", heavy);
            exploreKeys.supportRichText = true;

            var pauseCap = Art(field, keycap, NE, -54, -100, 54, 27, Navy);
            pauseKey = Label(pauseCap.rectTransform, Center, 0, 1, 54, 27, 16, Paper, "Esc", heavy);
            dashMeter = Panel(field, new Vector2(1, 0), -219, 54, 390, 62);
            var jumpCap = Art(dashMeter, keycap, Center, -132, 0, 80, 34, Paper);
            jumpKey = Label(jumpCap.rectTransform, Center, 0, 1, 76, 34, 18, Navy, "Espaço", heavy);
            Label(dashMeter, Center, -53, 0, 72, 36, 19, Paper, "Saltar", heavy);
            Art(dashMeter, sparkle, Center, -8, 0, 11, 16, Gold);
            var dashCap = Art(dashMeter, keycap, Center, 38, 0, 60, 34, Paper);
            dashKey = Label(dashCap.rectTransform, Center, 0, 1, 56, 34, 18, Navy, "Shift", heavy);
            dashLabel = Label(dashMeter, Center, 139, 3, 84, 34, 19, Paper, "Esquiva", heavy);
            dashCharge = Bar(Art(dashMeter, null, Center, 139, -14, 72, 4, Shade).rectTransform, Mint);
            mouseKey = MouseButton(dashMeter, 86, true);

            fight = Layer("Duelo");
            for (int i = 0; i < plates.Length; i++)
            {
                int side = i == 0 ? 1 : -1;
                var color = i == 0 ? Mint : Coral;
                var p = plates[i] = new Plate();
                var root = Node(fight, i == 0 ? "Cupcake" : "Rival", new Vector2(i, 1), side * 244, -63, 440, 92);
                Art(root, scroll, Center, side * 24, -8, 422, 99).rectTransform.localScale = new Vector3(side, 1, 1);
                p.portrait = Portrait(root, side * -174, 0, 94, color);
                p.name = Label(root, Center, side * -36, 12, 168, 36, 23, Paper, "", heavy,
                    i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
                p.health = Label(root, Center, side * 100, 12, 96, 36, 20, color, "", heavy,
                    i == 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                var track = Art(root, null, Center, side * 14, -13, 268, 14, Shade).rectTransform;
                p.lag = Bar(track, Gold, i == 1);
                p.bar = Bar(track, color, i == 1);
                Art(p.bar.rectTransform, null, Top, 0, -1.5f, 268, 3, Alpha(Paper, .5f));
                for (int tick = 1; tick < 4; tick++)
                    Art(track, null, Left, tick * 67, 0, 2, 14, Alpha(Navy, .5f));
            }
            matchRibbon = Art(fight, idle, Top, 0, -56, 404, 72).rectTransform;
            status = Label(matchRibbon, Center, 0, 1, 267, 42, 23, Paper, "", book);
            danger = Panel(fight, Top, 0, -58, 352, 76);
            alert = Art(danger, Icon(3, 1), Center, -130, 10, 30, 30);
            threat = Label(danger, Center, 14, 11, 250, 36, 23, Paper, "", heavy);
            var attackTrack = Art(danger, null, Center, 0, -16, StrikeWidth, 10, Shade).rectTransform;
            perfectZone = Art(attackTrack, null, Left, 0, 0, 0, 10, Alpha(Gold, .58f)).rectTransform;
            perfectZone.pivot = Left;
            warning = Bar(attackTrack, Coral);
            Art(perfectZone, null, Left, 0, 0, 3, 18, Gold);
            timing = Art(attackTrack, disk, Left, 0, 0, 19, 19, Navy).rectTransform;
            Art(timing, disk, Center, 0, 0, 13, 13, Paper);

            combo = Art(fight, hint, NW, 203, -133, 186, 50, Navy).rectTransform;
            Art(combo, Icon(5, 1), Center, -60, 0, 30, 30, Gold);
            count = Label(combo, Center, 16, 1, 118, 41, 23, Gold, "", book);
            stance = Art(fight, hint, NE, -220, -133, 220, 50, Navy).rectTransform;
            Art(stance, Icon(4, 1), Center, -74, 0, 30, 30);
            attitude = Label(stance, Center, 16, 0, 148, 38, 20, Gold, "", heavy);

            techniqueBar = Panel(fight, Bottom, 0, 63, SlotWidth * skills.Length + 22, TechniqueHeight);
            for (int i = 0; i < skills.Length; i++)
            {
                var a = skills[i] = new Ability();
                a.root = Node(techniqueBar, "Técnica", Center, (i - 1.5f) * SlotWidth, 0, SlotWidth, 84);
                if (i != 1) Art(a.root, sparkle, Left, i == 0 ? SlotWidth : 0, 0, 11, 19, Gold);
                a.halo = Art(a.root, glow, Center, -76, 6, 119, 119);
                Art(a.root, bezel, Center, -76, 6, 68, 68);
                a.symbol = Art(a.root, Icon(3 + i), Center, -76, 10, 46, 46);
                a.name = Label(a.root, Center, 39, 10, 140, 36, 20, Paper, "", heavy, TextAnchor.MiddleLeft);
                float keyWidth = i < 2 ? 72 : 43;
                a.key = Art(a.root, keycap, Center, -76, -21, keyWidth, 28, Mint);
                a.key.pixelsPerUnitMultiplier = 3;
                a.input = Label(a.key.rectTransform, Center, 0, 1, keyWidth - 8, 28, 18, Navy, pc[i], heavy);
                var track = Art(a.root, null, Center, 38, -13, 138, 8, Shade);
                a.charge = Bar(track.rectTransform, Mint);
                if (i == 3)
                    for (int j = 1; j < 6; j++) Art(track.rectTransform, null, Left, 23 * j, 0, 3, 8, Navy);
            }
            tip = Art(fight, hint, Bottom, 0, 136, 780, 54, Navy).rectTransform;
            advice = Label(tip, Center, 0, 1, 1100, 42, 21, Paper, "", heavy);
            advice.supportRichText = true;
            tip.gameObject.SetActive(false);
            victory = Art(fight, sel, Bottom, 0, 95, 484, 84).rectTransform;
            Art(victory, flourish, Top, 0, 13, 334, 47);
            Label(victory, Center, 0, 3, 310, 58, 40, Navy, "Vitória!", book);
            Show(victory, false);
            for (int i = 0; i < numbers.Length; i++)
            {
                numbers[i] = Label(fight, Center, 0, 0, 200, 90, 45, Gold, "", book);
                var outline = numbers[i].gameObject.AddComponent<Outline>();
                outline.effectColor = Navy;
            }
            actionCue = Art(fight, chip, Center, 0, 0, 218, 54, Navy).rectTransform;
            actionCue.name = "Comando";
            cueFill = Art(actionCue, chip, Center, 0, 0, 212, 48, Gold);
            cueCap = Art(actionCue, keycap, Center, -52, 0, 78, 33, Navy);
            cueCap.pixelsPerUnitMultiplier = 3;
            cueKey = Label(cueCap.rectTransform, Center, 0, 1, 68, 33, 19, Paper, "", heavy);
            counterMouse = MouseButton(cueCap.rectTransform, 15, false);
            counterMouse.localScale = Vector3.one * .8f;
            Show(counterMouse, false);
            cueLabel = Label(actionCue, Center, 0, 1, 103, 40, 24, Navy, "", heavy);
            var replyTrack = Art(actionCue, null, Bottom, 40, 14, 164, 5, Sea);
            replyTime = Bar(replyTrack.rectTransform, Navy);
            actionCue.gameObject.SetActive(false);

            pauseRing = Art(canvas, bezel, NE, -54, -65, 61, 61);
            pause = pauseRing.rectTransform;
            for (int i = -1; i <= 1; i += 2) Art(pause, null, Center, i * 5, 0, 6, 19, Paper);
            reward = Node(canvas, "Aviso", Top, 0, -198, 470, 61);
            rewardFade = reward.gameObject.AddComponent<CanvasGroup>();
            Art(reward, hint, Center, 0, 0, 470, 72, Navy);
            for (int side = -1; side <= 1; side += 2)
                Art(reward, sparkle, Center, side * 187, 0, 18, 27, Gold);
            award = Label(reward, Center, 0, 1, 350, 58, 29, Gold, "", book);

            chat = Layer("Conversas");
            var card = Art(chat, frame, Bottom, 0, 145, 1118, 225).rectTransform;
            chatBacking = Art(card, chip, Center, 0, 0, 1084, 199, Navy);
            Art(card, Cut(704, 256, 320, 192), Center, -435, -48, 184, 110);
            portrait = Portrait(card, -426, 0, 193, Gold);
            speaker = Label(card, Center, 102, 61, 810, 48, 30, Gold, "", book, TextAnchor.MiddleLeft);
            words = Label(card, Center, 102, -5, 810, 98, 25, Paper, "", body, TextAnchor.MiddleLeft);
            words.horizontalOverflow = HorizontalWrapMode.Wrap;
            Art(card, divider, Center, 8, -75, 623, 24);
            advance = Label(card, Center, 407, -73, 185, 37, 19, Mint, "", heavy);
            Art(card, sparkle, Center, 507, -74, 17, 23, Mint);
            ending = Layer("Partida");
            horizon = Painting(ending, "Horizon");
            foreach (var edge in new[] { Top, Bottom })
            {
                var band = Art(ending, null, edge, 0, 0, 0, 206, Navy).rectTransform;
                StretchWidth(band);
                var rim = Art(band, null, edge == Bottom ? Top : Bottom, 0, 0, 0, 3, Gold).rectTransform;
                StretchWidth(rim);
            }
            Art(ending, flourish, Top, 0, -52, 398, 56);
            closing = Label(ending, Bottom, 0, 53, 1250, 80, 33, Paper, "", book);

            title = Layer("Capa");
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
            Art(mast, Cut(0, 512, 1280, 512), Center, 0, 189, 569, 227);
            Shadow(Label(mast, Center, 0, 329, 620, 48, 21, Gold, "O   T O R N E I O   D A S   N O V E   V I D A S", heavy));
            Art(mast, flourish, Center, 0, 54, 376, 53);
            for (int i = 0; i < stars.Length; i++)
            {
                var star = Art(title, sparkle, new Vector2(.38f + .079f * i, .19f + (i * .34f % .69f)), 0, 0, 13, 22, Paper);
                stars[i] = star.rectTransform;
            }
            sheet = Layer("Véu");
            var veil = Art(sheet, null, Center, 0, 0, 0, 0, Alpha(Navy, .66f)).rectTransform;
            veil.anchorMin = Vector2.zero;
            veil.anchorMax = Vector2.one;
            menu = Node(canvas, "Menu", Center, 0, 0, 820, 710);
            menuFade = menu.gameObject.AddComponent<CanvasGroup>();
            plaque = Art(menu, frame, Center, 0, 0, 816, 710).rectTransform;
            menuBacking = Art(plaque, chip, Center, 0, 0, -33, -32, Navy);
            menuBacking.rectTransform.anchorMin = Vector2.zero;
            menuBacking.rectTransform.anchorMax = Vector2.one;
            Art(plaque, flourish, Top, 0, -36, 340, 46);
            heading = Label(plaque, Top, 0, -91, 724, 71, 46, Paper, "", book);
            sub = Label(plaque, Top, 0, -175, 714, 114, 23, Gold, "", body);
            sub.horizontalOverflow = HorizontalWrapMode.Wrap;
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i] = new Row();
                row.hit = Node(menu, "Escolha", Center, 0, 0, 485, 65);
                row.ribbon = Art(row.hit, idle, Center, 0, 0, 490, 72);
                row.label = Label(row.ribbon.rectTransform, Center, 0, 1, 334, 54, 24, Paper, "", heavy);
            }
            help = Label(menu, Center, 0, -302, 714, 68, 19, Paper, "", body);
            help.horizontalOverflow = HorizontalWrapMode.Wrap;
            Shadow(help);
            curtain = Art(canvas, null, Center, 0, 0, 0, 0, Navy);
            curtain.rectTransform.anchorMin = Vector2.zero;
            curtain.rectTransform.anchorMax = Vector2.one;
            Restyle();
            settings.Changed += Restyle;
            Display(false, false, false, false);
        }

        static RectTransform Node(Transform parent, string name, Vector2 anchor, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(width, height);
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

        static void StretchWidth(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0, rect.anchorMin.y);
            rect.anchorMax = new Vector2(1, rect.anchorMax.y);
        }

        RectTransform MouseButton(Transform parent, float x, bool right)
        {
            var icon = Art(parent, keycap, Center, x, 0, 20, 30, Paper).rectTransform;
            Art(icon, null, Center, 0, 9, 2, 12, Navy);
            Art(icon, null, Center, 0, 3, 20, 2, Navy);
            Art(icon, null, Center, right ? 5 : -5, 8, 8, 8, Sea);
            return icon;
        }

        static RawImage Painting(RectTransform parent, string name)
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

        static Image Art(Transform parent, Sprite sprite, Vector2 anchor, float x, float y, float w, float h, Color? tint = null)
        {
            var image = Node(parent, "Detalhe", anchor, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            if (sprite != null && sprite.border.x > 0) image.type = Image.Type.Sliced;
            if (tint.HasValue) image.color = tint.Value;
            image.raycastTarget = false;
            return image;
        }

        RectTransform Panel(Transform parent, Vector2 anchor, float x, float y, float w, float h)
        {
            var rect = Art(parent, chip, anchor, x, y, w, h, Alpha(Gold, .79f)).rectTransform;
            var inner = Art(rect, chip, Center, 0, 0, -3, -3, Navy).rectTransform;
            inner.anchorMin = Vector2.zero;
            inner.anchorMax = Vector2.one;
            return rect;
        }

        static Image Bar(RectTransform track, Color color, bool reverse = false)
        {
            Vector2 origin = reverse ? new(1, .5f) : Left;
            var bar = Art(track, null, origin, 0, 0, track.sizeDelta.x, track.sizeDelta.y, color);
            bar.rectTransform.pivot = origin;
            return bar;
        }

        static void Fill(Image bar, float value) =>
            bar.rectTransform.localScale = new Vector3(Mathf.Clamp01(value), 1, 1);

        static Text Label(Transform parent, Vector2 anchor, float x, float y, float width, float height, int px,
            Color color, string copy, Font font, TextAnchor align = TextAnchor.MiddleCenter)
        {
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

        static void Fit(Text text, string copy)
        {
            if (text.text != copy) FitWidth(text, copy);
        }

        static float FitWidth(Text text, string copy)
        {
            text.text = copy;
            float width = Mathf.Max(1, text.preferredWidth);
            float fitted = Mathf.Min(width, text.rectTransform.sizeDelta.x);
            text.rectTransform.localScale = Vector3.one * (fitted / width);
            return fitted;
        }

        static void Shadow(Graphic graphic)
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Alpha(Navy, .95f);
            shadow.effectDistance = new Vector2(1, -3);
        }

        RawImage Portrait(RectTransform parent, float x, float y, float size, Color rimColor)
        {
            var rim = Art(parent, bezel, Center, x, y, size, size).rectTransform;
            Art(rim, disk, Center, 0, 0, size * .84f, size * .84f, rimColor);
            var mask = Art(rim, disk, Center, 0, 0, size * .79f, size * .79f);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var raw = Node(mask.rectTransform, "Retrato", Center, 0, 0, size * .79f, size * .79f).gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            return raw;
        }

        void Face(RawImage image, int index)
        {
            int n = index < 4 ? 2 : 3;
            int slot = n == 2 ? index : index - 4;
            image.texture = n == 2 ? faces : neighbors;
            image.uvRect = new Rect((slot % n + .02f) / n, 1 - (slot / n + .98f) / n, .96f / n, .96f / n);
        }

        public void Display(bool explore, bool fightOn, bool talking, bool atSea, bool transition = true)
        {
            controlPress = null;
            field.gameObject.SetActive(explore);
            pause.gameObject.SetActive(explore || fightOn);
            pause.anchoredPosition = new Vector2(-54, explore ? -65 : -136);
            fight.gameObject.SetActive(fightOn);
            chat.gameObject.SetActive(talking);
            ending.gameObject.SetActive(atSea);
            title.gameObject.SetActive(false);
            menu.gameObject.SetActive(false);
            sheet.gameObject.SetActive(false);
            notice = 0;
            reward.gameObject.SetActive(false);
            foreach (var n in numbers) n.text = "";
            System.Array.Clear(age, 0, age.Length);
            fade = transition ? .22f : 0;
            curtain.enabled = transition;
            curtain.color = Alpha(Navy, .8f);
        }

        public void Menu(string name, string copy, string tip, string[] items, bool isTitle = false, int initial = 0)
        {
            bool same = menu.gameObject.activeSelf && heading.text == name;
            bool backdrop = isTitle || title.gameObject.activeSelf || name == "Arena livre";
            title.gameObject.SetActive(backdrop);
            mast.gameObject.SetActive(isTitle);
            field.gameObject.SetActive(false);
            pause.gameObject.SetActive(false);
            fight.gameObject.SetActive(false);
            reward.gameObject.SetActive(false);
            sheet.gameObject.SetActive(!isTitle);
            menu.gameObject.SetActive(true);
            menu.anchorMin = menu.anchorMax = isTitle ? Left : Center;
            menu.anchoredPosition = isTitle ? new Vector2(352, 0) : Vector2.zero;
            menu.sizeDelta = new Vector2(isTitle ? 680 : 820, 710);
            plaque.gameObject.SetActive(!isTitle);
            Fit(heading, name);
            sub.text = copy;
            keyboardHint = tip;
            padHint = isTitle ? "Analógico    Escolher          A    Confirmar" :
                tip.StartsWith("W / S", System.StringComparison.Ordinal) ? "Analógico    Escolher          A    Confirmar          Start    Voltar" : tip;
            help.text = Controls.UsingPad ? padHint : keyboardHint;
            size = items.Length;
            selected = initial;
            float half = 218 + (size - 1) * 34;
            plaque.sizeDelta = new Vector2(816, 2 * half);
            help.rectTransform.sizeDelta = new Vector2(isTitle ? 650 : 714, 68);
            help.rectTransform.anchoredPosition = new Vector2(0, isTitle ? -333 : 60 - half);
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                row.hit.gameObject.SetActive(i < size);
                if (i >= size) continue;
                float y = isTitle ? -26 - i * 72 : half - 264 - i * 68;
                row.hit.anchoredPosition = new Vector2(0, y);
                row.hit.sizeDelta = new Vector2(isTitle ? 432 : 492, 65);
                row.ribbon.rectTransform.sizeDelta = new Vector2(isTitle ? 446 : 507, 72);
                Fit(row.label, items[i]);
                row.focus = i == initial ? 1 : 0;
            }
            if (!same) opening = settings.ReduceMotion ? 0 : .2f;
            Highlight(0);
        }

        public void Describe(string description) => sub.text = description;

        void Highlight(float dt)
        {
            float t = opening / .2f;
            menuFade.alpha = 1 - .36f * t;
            menu.localScale = Vector3.one * (1 - .027f * t * t);
            for (int i = 0; i < size; i++)
            {
                var row = rows[i];
                bool active = i == selected;
                row.focus = Mathf.MoveTowards(row.focus, active ? 1 : 0, dt * 9);
                row.ribbon.sprite = active ? sel : idle;
                row.label.color = active ? Navy : Paper;
                row.ribbon.rectTransform.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (.955f + row.focus * .063f);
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
                    if (!RectTransformUtility.RectangleContainsScreenPoint(rows[i].hit, mouse)) continue;
                    selected = i;
                    clicked = c.click;
                    break;
                }
            }
            Highlight(0);
            return c.use || clicked ? selected : -1;
        }

        public void Talk(string who, string line, int face)
        {
            speaker.text = who;
            words.text = line;
            Face(portrait, face);
            speaking = .16f;
        }

        public bool PausePressed(Controls input)
        {
            if (!pause.gameObject.activeSelf) return false;
            bool hover = RectTransformUtility.RectangleContainsScreenPoint(pause, input.pointer);
            pauseRing.color = hover ? Gold : Color.white;
            return input.click && hover;
        }

        public void ResolveClick(ref Controls input)
        {
            if (!input.click && !input.mouseAim) return;
            if (dashMeter.gameObject.activeInHierarchy &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(dashMeter, input.pointer, null, out var local) &&
                dashMeter.rect.Contains(local))
            {
                input.mouseAim = false;
                input.jump |= input.click && local.x < -8;
                input.dodge |= input.click && local.x >= -8;
                return;
            }
            if (input.click && prompt.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(prompt, input.pointer)) input.use = true;
            if (!fight.gameObject.activeSelf) return;
            if (duel == null || duel.Won || duel.Lost)
            {
                input.thrust |= input.click;
                return;
            }
            // The button can disappear under the pointer while the thrust is winding up.
            if (controlPress is Vector2 point)
            {
                if (input.click || (input.pointer - point).sqrMagnitude > 36) controlPress = null;
                else input.mouseAim = false;
            }
            if (actionCue.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(actionCue, input.pointer))
            {
                input.mouseAim = false;
                if (input.click)
                {
                    controlPress = input.pointer;
                    input.thrust |= promptAction == Prompt.Counter && duel.CounterLeft > 0;
                    input.dodge |= promptAction == Prompt.Dodge && duel.DodgeNow;
                }
                return;
            }
            for (int i = 0; i < skills.Length; i++)
            {
                var row = skills[i].root;
                if (!row.gameObject.activeSelf || !RectTransformUtility.RectangleContainsScreenPoint(row, input.pointer)) continue;
                input.mouseAim = false;
                if (!input.click) return;
                controlPress = input.pointer;
                input.thrust |= i == 2;
                input.dodge |= i == 1;
                input.spin |= i == 3;
                return;
            }
            // Only a click on the arena is a thrust. A simultaneous key press survives a UI click.
            input.thrust |= input.click;
        }

        public void Sail(string text, float time)
        {
            closing.text = text;
            horizon.color = Alpha(Color.white, Mathf.SmoothStep(0, 1, (time - 6) * .75f));
        }

        public void World(Camera cam, Promenade city, Chapter stage, string near, int coins, float dt)
        {
            bool first = routeSide == -2;
            bool newStage = lastStage != stage;
            var step = Story.At(stage);
            bool arrived = city.AtGoal(stage);
            var goal = city.Goal(stage);
            if (newStage)
            {
                lastStage = stage;
                walked = false;
                Fit(objective, step.Mission);
                Fit(routeLabel, step.Goal.Name);
            }
            if (newStage || arrived != atDestination)
            {
                atDestination = arrived;
                chapterTitle.color = arrived ? Mint : Gold;
                Fit(chapterTitle, arrived ? "VOCÊ CHEGOU" : step.Banner);
                distanceLabel.enabled = !arrived;
                compass.gameObject.SetActive(!arrived);
            }
            if (newStage || city.Position != lastPortPosition || city.Pages != lastMaps)
            {
                lastPortPosition = city.Position;
                nearCrate = city.Pages < mapPieces.Length && city.NearStep;
                Vector2 bearing = (goal - city.Position).Flat();
                int distance = Mathf.CeilToInt(bearing.magnitude);
                if (distance != lastDistance)
                {
                    lastDistance = distance;
                    distanceLabel.text = $"{distance} m";
                }
                compass.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-bearing.x, bearing.y) * Mathf.Rad2Deg);
                string district = Story.Place(city.Position.x);
                if (areaName != district)
                {
                    areaName = district;
                    Fit(location, district);
                    areaClock = 2.3f;
                }
            }
            if (areaClock > 0)
            {
                areaClock = Mathf.Max(0, areaClock - dt);
                districtFade.alpha = Mathf.Clamp01(areaClock * 2.5f);
                float lift = settings.ReduceMotion ? 0 : 10 * Mathf.Max(0, areaClock - 1.8f);
                districtName.anchoredPosition = new Vector2(0, -65 + lift);
            }

            var point = cam.WorldToViewportPoint(goal + Vector3.up * step.Goal.Marker);
            int side = point.x < .04f ? -1 : point.x > .96f ? 1 : 0;
            if (side != routeSide)
            {
                routeSide = side;
                route.gameObject.SetActive(side != 0);
                destination.gameObject.SetActive(side == 0);
                if (side != 0)
                {
                    route.anchorMin = route.anchorMax = new Vector2(side < 0 ? 0 : 1, .57f);
                    route.anchoredPosition = new Vector2(-side * 97, 0);
                    arrow.anchoredPosition = new Vector2(side * 44, 0);
                    arrow.localScale = new Vector3(side, 1, 1);
                    routeLabel.rectTransform.anchoredPosition = new Vector2(-side * 12, 0);
                }
            }
            if (side == 0)
            {
                destination.anchorMin = destination.anchorMax = new Vector2(point.x, Mathf.Clamp(point.y, .26f, .77f));
                destination.anchoredPosition = settings.ReduceMotion ? Vector2.zero : Vector2.up * (4 * Mathf.Sin(clock * 4));
            }

            walked |= city.Velocity.sqrMagnitude > .25f;
            PortControls(city, near, first);
            if (coins != lastMoney) { lastMoney = coins; money.text = coins.ToString(); }
            if (city.Pages != lastMaps)
            {
                if (lastMaps >= 0 && city.Pages > lastMaps && !settings.ReduceMotion) lootPulse = .37f;
                lastMaps = city.Pages;
                maps.text = $"{lastMaps}/{mapPieces.Length}";
                maps.color = lastMaps == mapPieces.Length ? Gold : Paper;
                for (int i = 0; i < mapPieces.Length; i++)
                    mapPieces[i].color = i < lastMaps ? Gold : Shade;
            }
            if (lootPulse > 0)
            {
                lootPulse = settings.ReduceMotion ? 0 : Mathf.Max(0, lootPulse - dt);
                maps.rectTransform.localScale = Vector3.one * (1 + .16f * Mathf.Sin(lootPulse * 8.49f));
            }
        }

        void PortControls(Promenade city, string near, bool first)
        {
            if (first || portGamepad != Controls.UsingPad)
            {
                portGamepad = Controls.UsingPad;
                use.text = portGamepad ? "A" : "E";
                pauseKey.text = portGamepad ? "Start" : "Esc";
                jumpKey.text = portGamepad ? "RB" : "Espaço";
                dashKey.text = portGamepad ? "B" : "Shift";
                mouseKey.gameObject.SetActive(!portGamepad);
                ((RectTransform)dashKey.transform.parent).anchoredPosition = new Vector2(portGamepad ? 58 : 38, 0);
            }
            bool interact = near != "";
            Show(prompt, interact);
            if (interact && action.text != near)
            {
                float line = FitWidth(action, near);
                prompt.sizeDelta = new Vector2(Mathf.Max(320, (line + 60) * 1.55f), 76);
                ((RectTransform)use.transform.parent).anchoredPosition = new Vector2(-line * .5f - 5, 0);
            }
            string hintText = "";
            if (!interact && Story.At(lastStage).WalkHint && !walked)
                hintText = portGamepad ? "Use o <color=#FFC369>analógico</color> para ir até Tito, no cais."
                    : "Use <color=#FFC369>WASD</color> ou as <color=#FFC369>setas</color> para ir até Tito, no cais.";
            else if (!interact && nearCrate)
                hintText = portGamepad ? "<color=#FFC369>RB</color>   Salte no caixote baixo e nos toldos até o mapa."
                    : "<color=#FFC369>Espaço</color>   Salte no caixote baixo e nos toldos até o mapa.";
            bool tutorial = hintText != "";
            Show(exploreBar, tutorial);
            if (tutorial && exploreKeys.text != hintText)
            {
                float width = FitWidth(exploreKeys, hintText);
                exploreBar.sizeDelta = new Vector2(Mathf.Ceil(width) + 64, 60);
            }
            float ready = city.DodgeReady;
            bool showDock = !tutorial || ready < 1;
            Show(dashMeter, showDock);
            if (ready != lastDashReady)
            {
                lastDashReady = ready;
                Fill(dashCharge, ready);
                dashLabel.color = ready >= 1 ? Paper : Gold;
                dashLabel.text = city.Dashing || ready >= 1 ? "Esquiva" : "Recarga";
            }
        }

        public void PositionActionCue(Camera cam, Vector3 player)
        {
            if (!actionCue.gameObject.activeSelf) return;
            var p = cam.WorldToViewportPoint(player + Vector3.up * 2.42f);
            float margin = .012f + actionCue.sizeDelta.x * actionCue.localScale.x * .5f / canvas.rect.width;
            var anchor = new Vector2(Mathf.Clamp(p.x, margin, 1 - margin), Mathf.Clamp(p.y, .3f, .76f));
            if (actionCue.anchorMin != anchor) actionCue.anchorMin = actionCue.anchorMax = anchor;
        }

        void UpdateHealth(int i, Fighter actor, bool training, float dt)
        {
            var p = plates[i];
            float ratio = (float)actor.Hp / actor.MaxHp;
            bool changed = actor.Hp != p.hp;
            if (!changed && p.flash <= 0 && lagHealth[i] == ratio) return;
            if (changed)
            {
                if (p.hp < 0) lagHealth[i] = ratio;
                if (p.hp > actor.Hp) p.flash = .24f;
                p.hp = actor.Hp;
                Fit(p.health, training ? "Treino" : $"{actor.Hp}/{actor.MaxHp}");
                Fill(p.bar, ratio);
            }
            p.flash = Mathf.Max(0, p.flash - dt);
            p.bar.color = Color.Lerp(i == 0 ? Mint : Coral, Paper, settings.ReduceFlashes ? 0 : p.flash * 4);
            if (p.flash <= .14f) lagHealth[i] = Mathf.MoveTowards(lagHealth[i], ratio, dt * .96f);
            Fill(p.lag, lagHealth[i]);
            p.portrait.rectTransform.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (1 + .32f * p.flash);
        }

        void UpdateWarning(Duel d, bool lesson, bool threatened, bool dodge, bool dodged)
        {
            Show(matchRibbon, !d.Warning);
            Show(danger, d.Warning);
            var next = d.Won || d.Lost ? Prompt.None :
                dodge ? Prompt.Dodge :
                threatened && d.CanDodge && (lesson || settings.HighContrast) ? Prompt.Wait :
                !threatened && d.CounterLeft > 0 && !dodged ? Prompt.Counter : Prompt.None;
            if (next != promptAction)
            {
                promptAction = next;
                bool counter = next == Prompt.Counter;
                bool key = counter || dodge;
                Show(actionCue, next != Prompt.None);
                Show((RectTransform)replyTime.transform.parent, counter);
                actionCue.sizeDelta = counter ? new Vector2(300, 66) : new Vector2(218, 54);
                cueFill.rectTransform.sizeDelta = actionCue.sizeDelta - Vector2.one * 6;
                cueFill.color = counter ? Mint : Gold;
                cueFill.enabled = key;
                cueCap.gameObject.SetActive(key);
                cueCap.rectTransform.anchoredPosition = new Vector2(counter ? -93 : -52, 0);
                cueLabel.color = key ? Navy : Paper;
                cueLabel.text = counter ? "Contra-ataque" : dodge ? "AGORA" : "Espere...";
                cueLabel.rectTransform.anchoredPosition = new Vector2(key ? 40 : 0, counter ? 5 : 1);
            }
            if (next == Prompt.Counter) Fill(replyTime, d.CounterFraction);
            bool mouseHint = next == Prompt.Counter && !Controls.UsingPad;
            Show(counterMouse, mouseHint);
            cueKey.rectTransform.anchoredPosition = new Vector2(mouseHint ? -14 : 0, 1);
            cueKey.text = (Controls.UsingPad ? pad : pc)[next == Prompt.Counter ? 2 : 1];
            if (!d.Warning) return;
            alert.color = warning.color = dodge ? Gold : threatened && !dodged ? Coral : Mint;
            threat.color = dodge ? Gold : Paper;
            Fit(threat, dodge ? "Esquive!" : dodged ? "Boa esquiva!" : !threatened ? "Fora de alcance" :
                !d.CanDodge ? "Saia da área!" : d.Threat);
            if (perfectStart != d.PerfectStart)
            {
                perfectStart = d.PerfectStart;
                perfectZone.anchoredPosition = new Vector2(StrikeWidth * perfectStart, 0);
                perfectZone.sizeDelta = new Vector2(StrikeWidth * (1 - perfectStart), 10);
            }
            if (shownProgress != d.WarningProgress)
            {
                shownProgress = d.WarningProgress;
                Fill(warning, shownProgress);
                timing.anchoredPosition = new Vector2(StrikeWidth * shownProgress, 0);
            }
        }

        void UpdateSkill(int i, string name, float value, bool ready, bool lit, float dt)
        {
            var slot = skills[i];
            bool changed = shownCharge[i] < 0 || slot.available != ready || litSkill[i] != lit || slot.name.text != name;
            if (shownCharge[i] != value)
            {
                shownCharge[i] = value;
                Fill(slot.charge, value);
            }
            if (!changed && slot.pulse <= 0 && !lit) return;
            if (changed)
            {
                Fit(slot.name, name);
                if (!slot.available && ready) slot.pulse = .25f;
                slot.available = ready;
                litSkill[i] = lit;
                Color accent = lit || i == 3 ? Gold : Mint;
                slot.name.color = lit ? Gold : Paper;
                slot.symbol.color = ready || lit ? Color.white : Alpha(Paper, .58f);
                slot.key.color = ready ? accent : Color.Lerp(Shade, Paper, .73f);
                slot.charge.color = accent;
            }
            slot.pulse = Mathf.Max(0, slot.pulse - dt);
            slot.halo.color = Alpha(Color.white, lit ? .85f : slot.pulse * 3);
            slot.symbol.rectTransform.localScale = settings.ReduceMotion ? Vector3.one :
                Vector3.one * (1 + slot.pulse * .36f + (lit ? .042f * Mathf.Sin(16 * clock) : 0));
        }

        public void Battle(Duel d, Rival rival, float dt, float victoryPose = 0)
        {
            bool lesson = !rival.Armed;
            bool gamepad = Controls.UsingPad;
            bool end = d.Won || d.Lost;
            if (duel != d)
            {
                duel = d;
                Fit(status, rival.Title);
                Fit(plates[0].name, "Cupcake");
                Fit(plates[1].name, rival.Name);
                Face(plates[0].portrait, 10);
                Face(plates[1].portrait, rival.Face);
                foreach (var p in plates) { p.hp = -1; p.flash = 0; }
                techniqueBar.sizeDelta = new Vector2((lesson ? 1 : skills.Length) * SlotWidth + 22, TechniqueHeight);
                skills[1].root.anchoredPosition = lesson ? Vector2.zero : Vector2.left * (SlotWidth * .5f);
                for (int i = 0; i < skills.Length; i++)
                {
                    var slot = skills[i];
                    Show(slot.root, !lesson || i == 1);
                    slot.available = true;
                    slot.pulse = 0;
                    shownCharge[i] = -1;
                }
                streak = 0;
                streakPulse = 0;
                combo.localScale = Vector3.one;
                padShown = !gamepad;
            }
            if (gamepad != padShown)
            {
                padShown = gamepad;
                var bindings = gamepad ? pad : pc;
                for (int i = 0; i < skills.Length; i++) Fit(skills[i].input, bindings[i]);
            }
            UpdateHealth(0, d.Hero, false, dt);
            UpdateHealth(1, d.Rival, lesson, dt);
            Show(techniqueBar, !end);
            Show(pause, !end);
            Show(victory, victoryPose > 0);
            if (victoryPose > 0)
            {
                float scale = 1 - victoryPose;
                victory.localScale = settings.ReduceMotion ? Vector3.one :
                    Vector3.one * (1 + scale * scale * (1.7f - 2.7f * scale));
            }

            bool flank = rival.Flanks && d.Exposed;
            bool threatened = d.Threatened;
            bool dodge = d.DodgeNow;
            bool dodged = d.DodgedInTime;
            bool chain = d.CanChain && d.Art1Ready >= 1;
            bool counter = d.CounterLeft > 0;
            bool inRange = !lesson && d.InRange;
            UpdateWarning(d, lesson, threatened, dodge, dodged);
            Show(stance, !end && (flank || d.Guarded));
            if (stance.gameObject.activeSelf)
            {
                attitude.text = flank ? "Flanco aberto" : "Em guarda";
                attitude.color = flank ? Mint : Gold;
            }
            Show(combo, d.Combo >= 2);
            if (streak != d.Combo)
            {
                streak = d.Combo;
                if (streak >= 2) { Fit(count, $"{streak} golpes"); streakPulse = .23f; }
            }
            if (streakPulse > 0)
            {
                streakPulse = Mathf.Max(0, streakPulse - dt);
                combo.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (1 + streakPulse * .44f);
            }
            UpdateSkill(1, d.CanDodge || end ? "Esquiva" : "Recuperando", d.DodgeReady, d.CanDodge, dodge, dt);
            if (!lesson)
            {
                UpdateSkill(0, "Espada", d.AutoReady, inRange && d.AutoReady >= 1, false, dt);
                UpdateSkill(2, d.Art1Name, counter ? d.CounterFraction : chain ? d.ChainFraction : d.Art1Ready,
                    d.Art1Ready >= 1, chain || counter, dt);
                UpdateSkill(3, d.Art2Name, d.Art2Ready, d.Art2Ready >= 1, d.Art2Ready >= 1, dt);
            }

            string message;
            if (end || dodge || dodged || d.Hero.Action == Act.Dodge) message = "";
            else if (lesson)
            {
                if (d.Warning && !threatened) message = "Espere Bruma se aproximar sem se mover.";
                else if (d.Warning) message = gamepad ? "Ao ver <color=#FFC369>AGORA</color>, aperte B." :
                    "Ao ver <color=#FFC369>AGORA</color>, use Shift ou o botão direito.";
                else message = "Solte a direção e espere Bruma se aproximar para esquivar.";
            }
            else if (threatened && d.CanDodge) message = gamepad ? "Espere o aviso para esquivar com B." :
                "Espere o aviso para esquivar com Shift ou o botão direito.";
            else if (counter) message = "";
            else if (chain) message = gamepad ? "<color=#FFC369>X</color>   Emendar estocada" :
                "<color=#FFC369>J ou clique esquerdo</color>   Emendar estocada";
            else if (d.NeedsTechnique)
            {
                if (!inRange) message = d.Aiming ? "Aproxime-se e mire em Bruma com o mouse. O corte é automático." :
                    "Aproxime-se de Bruma para cortar automaticamente.";
                else if (d.Art1Ready >= 1 && d.Art2Ready >= 1) message = gamepad ? "Acerte Bruma com X ou Y para vencer." :
                    "Acerte Bruma com o clique esquerdo ou K.";
                else if (d.Art2Ready >= 1) message = gamepad ? "Aperte Y para acertar Bruma com o Giro de Maré." :
                    "Aperte K para acertar Bruma com o Giro de Maré.";
                else if (d.Art1Ready >= 1) message = gamepad ? "Após um corte, aperte X para dar a Estocada." :
                    "Após um corte, clique com o botão esquerdo para dar a Estocada.";
                else message = "Aguarde a Estocada recarregar.";
            }
            else if (flank && d.Art1Ready >= 1) message = gamepad ? "<color=#FFC369>X</color>   Atacar pelo flanco" :
                "<color=#FFC369>J ou clique esquerdo</color>   Atacar pelo flanco";
            else if (d.Art2Ready >= 1) message = gamepad ? "<color=#FFC369>Y</color>   Giro de Maré carregado" :
                "<color=#FFC369>K</color>   Giro de Maré carregado";
            else if (rival.TeachesBlade) message = !inRange ? "Chegue perto e mire no rival para cortar." :
                gamepad ? "Aperte X logo após o corte para emendar a estocada." :
                    "Após um corte, clique com o botão esquerdo para emendar a estocada.";
            else message = "";
            if (advice.text != message) FitAdvice(message);
        }

        void FitAdvice(string message)
        {
            Show(tip, message != "");
            float width = FitWidth(advice, message);
            if (message != "") tip.sizeDelta = new Vector2((width + 38) * 1.18f, 54);
        }

        public void Notify(string text, Color color, float duration = 1.2f)
        {
            Fit(award, text);
            award.color = color;
            notice = duration;
            noticeAge = 0;
            reward.gameObject.SetActive(true);
            rewardFade.alpha = 1;
        }

        public void Number(Vector3 at, int damage, bool hurt, float side, bool blocked)
        {
            int i = settings.ReduceMotion ? (hurt ? 0 : 1) : last;
            if (!settings.ReduceMotion) last = (last + 1) % age.Length;
            marks[i] = at + Vector3.up * 1.57f;
            numberSide[i] = Mathf.Abs(side) > .24f ? Mathf.Sign(side) : hurt ? -1 : 1;
            age[i] = .76f;
            numbers[i].text = blocked ? $"Defesa  {damage}" : hurt ? $"−{damage}" : damage.ToString();
            numbers[i].color = hurt ? Coral : damage >= 15 ? Gold : Paper;
            numbers[i].fontSize = blocked ? 29 : damage >= 15 ? 56 : 41;
        }

        public void Tick(Camera cam, float dt)
        {
            clock += dt;
            if (fade > 0)
            {
                fade = Mathf.Max(0, fade - dt);
                curtain.color = Alpha(Navy, .8f * Mathf.SmoothStep(0, 1, fade / .22f));
                curtain.enabled = fade > 0;
            }
            if (menu.gameObject.activeSelf)
            {
                opening = Mathf.Max(0, opening - dt);
                Highlight(dt);
                help.text = Controls.UsingPad ? padHint : keyboardHint;
                if (title.gameObject.activeSelf)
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
                return;
            }
            if (chat.gameObject.activeSelf)
            {
                speaking = Mathf.Max(0, speaking - dt);
                portrait.rectTransform.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (1 + speaking * .6f);
                advance.text = Controls.UsingPad ? "A    Continuar" : "E    Continuar";
                advance.rectTransform.anchoredPosition = new Vector2(407 + (settings.ReduceMotion ? 0 : 3 * Mathf.Sin(clock * 5)), -73);
            }
            if (notice > 0)
            {
                notice = Mathf.Max(0, notice - dt);
                noticeAge += dt;
                bool battle = fight.gameObject.activeSelf;
                rewardFade.alpha = battle && (promptAction == Prompt.Dodge || promptAction == Prompt.Wait)
                    ? 0 : Mathf.Clamp01(notice * 4);
                reward.localScale = settings.ReduceMotion ? Vector3.one :
                    Vector3.one * (1 + .13f * Mathf.Sin(20 * noticeAge) * Mathf.Exp(-8 * noticeAge));
                float y = battle ? -138 : -155;
                reward.anchoredPosition = new Vector2(0, y + (settings.ReduceMotion ? 0 : 9 * (1 - rewardFade.alpha)));
                if (notice <= 0) reward.gameObject.SetActive(false);
            }
            for (int i = 0; i < age.Length; i++)
            {
                if (age[i] <= 0) continue;
                age[i] -= dt;
                var n = numbers[i];
                var point = cam.WorldToViewportPoint(marks[i]);
                n.rectTransform.anchorMin = n.rectTransform.anchorMax = new Vector2(Mathf.Clamp(point.x, .16f, .84f), Mathf.Clamp(point.y, .32f, .64f));
                float t = .76f - age[i];
                n.rectTransform.anchoredPosition = settings.ReduceMotion ? new Vector2(numberSide[i] * 114, 37) :
                    new Vector2(numberSide[i] * (106 + 73 * t), 12 + 176 * t - 142 * t * t);
                n.rectTransform.localScale = settings.ReduceMotion ? Vector3.one : Vector3.one * (1 + .22f * Mathf.Exp(-t * 8));
                n.color = Alpha(n.color, Mathf.Clamp01(age[i] * 4));
                if (age[i] <= 0) n.text = "";
            }
        }
    }
}
