using TMPro;
using UnityEngine;
using Image = UnityEngine.UI.Image;
using static Mare.Ink;
using static Mare.Kit;

namespace Mare
{
    // The city layer: quest card, purse, district banner, destination marker, interact prompt, tutorial bar and dash dock.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    sealed class PortHud
    {
        static readonly Hint Crate = "<color=#FFC369>{Jump}</color>   Salte no caixote baixo e nos toldos até o mapa.";
        // The purse waits for the screen to settle, then counts to the new sum with a tick every CoinTick, grows while it counts
        // and swells as it lands. A new mission swells the quest card. A swell lasts Swell seconds.
        const float CountDelay = .35f, CountTime = 1.1f, CoinTick = .06f, Swell = .37f, PurseSwell = .22f, PurseCounting = .08f, QuestSwell = .06f;

        readonly Settings settings;
        readonly Soundtrack sound;
        readonly RectTransform quest, compass, destination, prompt, districtName, exploreBar, route, arrow, dashMeter, mouseKey;
        readonly TMP_Text chapterTitle, distanceLabel, objective, money, maps, location, routeLabel, use, action, exploreKeys;
        readonly TMP_Text pauseKey, jumpKey, dashKey, dashLabel;
        readonly Image dashCharge;
        readonly Image[] mapPieces = new Image[Progress.Pieces];
        readonly CanvasGroup districtFade;
        // What the layer last drew. Forget clears it, so the next frame redraws everything as on a first visit.
        Vector3 lastPortPosition;
        int routeSide, lastDistance, lastMoney, lastMaps, countFrom;
        bool atDestination, nearCrate, portGamepad, walked;
        float lastDashReady, areaClock, lootPulse, questPulse, pursePulse, counting;
        string areaName;
        Chapter lastStage;

        public PortHud(Kit kit, RectTransform field, Settings options, Soundtrack audio)
        {
            settings = options;
            sound = audio;
            var heavy = kit.Heavy;
            quest = Node(field, "Missão", NW, 268, -70, 488, 92);
            Art(quest, kit.Cut(1280, 768, 768, 256), Center, 21, -9, 454, 114);
            var compassCase = Art(quest, kit.Bezel, Left, 44, 0, 92, 92).rectTransform;
            Art(compassCase, kit.Icon(0), Center, 0, 0, 76, 76);
            compass = Node(compassCase, "Agulha", Center, 0, 0, 80, 80);
            Art(compass, null, Center, 0, 32, 14, 14, Navy).rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Art(compass, null, Center, 0, 32, 10, 10, Mint).rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            chapterTitle = Label(quest, Left, 231, 15, 262, 26, 17, Gold, "", heavy, TextAlignmentOptions.Left);
            distanceLabel = Label(quest, Left, 410, 15, 62, 26, 18, Mint, "", heavy, TextAlignmentOptions.Right);
            objective = Label(quest, Left, 271, -12, 342, 40, 24, Paper, "", heavy, TextAlignmentOptions.Left);

            var purse = kit.Panel(field, NE, -224, -65, 252, 65);
            Art(purse, kit.Icon(1), Center, -89, 0, 41, 41);
            money = Label(purse, Center, -38, 0, 60, 44, 26, Paper, "", heavy);
            Art(purse, kit.Sparkle, Center, 0, 0, 12, 18, Gold);
            Art(purse, kit.Icon(2), Center, 35, 0, 39, 39);
            maps = Label(purse, Center, 82, 4, 60, 40, 24, Paper, "", heavy);
            for (int i = 0; i < mapPieces.Length; i++)
                mapPieces[i] = Art(purse, null, Center, 62 + 10 * i, -16, 8, 4, Shade);

            districtName = Node(field, "Bairro", Top, 0, -65, 390, 80);
            districtFade = districtName.gameObject.AddComponent<CanvasGroup>();
            Art(districtName, kit.Banner, Center, 0, 0, 390, 84, Alpha(Navy, .92f));
            location = Label(districtName, Center, 0, 5, 314, 44, 27, Paper, "", kit.Book);
            Art(districtName, kit.Divider, Center, 0, -18, 245, 18);
            destination = Node(field, "Destino", Center, 0, 0, 50, 50);
            Art(destination, kit.Glow, Center, 0, 0, 80, 80);
            Art(destination, kit.Icon(7, 1), Center, 0, 0, 50, 50);
            route = kit.Panel(field, Center, 0, 0, 146, 50);
            routeLabel = Label(route, Center, 0, 1, 82, 36, 21, Paper, "", heavy);
            arrow = Node(route, "Direção", Center, 0, 0, 20, 24);
            for (int sign = -1; sign <= 1; sign += 2)
                Art(arrow, null, Center, 0, sign * 5, 16, 5, Gold).rectTransform.localRotation = Quaternion.Euler(0, 0, -sign * 43);

            prompt = Art(field, kit.Sel, Bottom, 0, 61, 390, 76).rectTransform;
            var interactKey = Art(prompt, kit.Keycap, Center, 0, 0, 36, 34, Navy);
            use = Label(interactKey.rectTransform, Center, 0, 1, 36, 34, 21, Paper, Hint.Key(Verb.Talk, false), heavy);
            action = Label(prompt, Center, 23, 1, 266, 46, 22, Navy, "", heavy);
            exploreBar = kit.Panel(field, Bottom, 0, 57, 588, 60);
            exploreKeys = Label(exploreBar, Center, 0, 0, 524, 44, 21, Paper, "", heavy);

            var pauseCap = Art(field, kit.Keycap, NE, -54, -100, 54, 27, Navy);
            pauseKey = Label(pauseCap.rectTransform, Center, 0, 1, 54, 27, 16, Paper, Hint.Key(Verb.Pause, false), heavy);
            dashMeter = kit.Panel(field, new Vector2(1, 0), -219, 54, 390, 62);
            var jumpCap = Art(dashMeter, kit.Keycap, Center, -132, 0, 80, 34, Paper);
            jumpKey = Label(jumpCap.rectTransform, Center, 0, 1, 76, 34, 18, Navy, Hint.Key(Verb.Jump, false), heavy);
            Label(dashMeter, Center, -53, 0, 72, 36, 19, Paper, "Saltar", heavy);
            Art(dashMeter, kit.Sparkle, Center, -8, 0, 11, 16, Gold);
            var dashCap = Art(dashMeter, kit.Keycap, Center, 38, 0, 60, 34, Paper);
            dashKey = Label(dashCap.rectTransform, Center, 0, 1, 56, 34, 18, Navy, Hint.Key(Verb.Dodge, false), heavy);
            dashLabel = Label(dashMeter, Center, 139, 3, 84, 34, 19, Paper, "Esquiva", heavy);
            dashCharge = Bar(Art(dashMeter, null, Center, 139, -14, 72, 4, Shade).rectTransform, Mint);
            mouseKey = kit.MouseButton(dashMeter, 86, true);
            Forget();
        }

        public void Forget()
        {
            routeSide = -2;
            lastDistance = lastMoney = lastMaps = -1;
            lastDashReady = -1;
            walked = false;
            areaName = null;
            lastStage = (Chapter)(-1);
        }

        // True when the dash dock took the pointer, so nothing under it sees the click.
        public bool ResolveClick(ref Controls input)
        {
            if (dashMeter.gameObject.activeInHierarchy &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(dashMeter, input.pointer, null, out var local) &&
                dashMeter.rect.Contains(local))
            {
                input.mouseAim = false;
                input.jump |= input.click && local.x < -8;
                input.dodge |= input.click && local.x >= -8;
                return true;
            }
            if (input.click && prompt.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(prompt, input.pointer)) input.use = true;
            return false;
        }

        public void World(Camera cam, Promenade city, Chapter stage, string near, int coins, float dt, float clock)
        {
            bool first = routeSide == -2;
            bool newStage = lastStage != stage;
            var step = Story.At(stage);
            bool arrived = city.AtGoal(stage);
            var goal = city.Goal(stage);
            if (newStage)
            {
                if (!first && !settings.ReduceMotion) questPulse = Swell;
                lastStage = stage;
                walked = false;
                Fit(objective, step.Mission);
                Fit(routeLabel, step.Goal.Name);
            }
            if (newStage || arrived != atDestination)
            {
                if (arrived && !atDestination && !newStage) sound.Play(Sfx.Plink, .3f);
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
            Purse(coins, dt);
            if (questPulse > 0)
            {
                questPulse = settings.ReduceMotion ? 0 : Mathf.Max(0, questPulse - dt);
                quest.localScale = Vector3.one * (1 + QuestSwell * Mathf.Sin(questPulse * Mathf.PI / Swell));
            }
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

        // A first look shows the sum as it is. A change counts there from what the purse showed.
        void Purse(int coins, float dt)
        {
            if (coins != lastMoney)
            {
                bool first = lastMoney < 0;
                countFrom = first ? coins : int.Parse(money.text);
                counting = first ? CountTime : -CountDelay;
                lastMoney = coins;
                if (first) money.text = coins.ToString();
            }
            pursePulse = settings.ReduceMotion ? 0 : Mathf.Max(0, pursePulse - dt);
            if (counting < CountTime)
            {
                float before = counting;
                counting += dt;
                if (counting > 0 && counting < CountTime && Mathf.FloorToInt(counting / CoinTick) > Mathf.FloorToInt(Mathf.Max(0, before) / CoinTick))
                    sound.Play(Tap.Coin);
                float t = Mathf.Clamp01(counting / CountTime);
                money.text = Mathf.RoundToInt(Mathf.Lerp(countFrom, coins, 1 - Mathf.Pow(1 - t, 3))).ToString();
                if (t >= 1 && !settings.ReduceMotion) pursePulse = Swell;
            }
            bool rolling = counting > 0 && counting < CountTime;
            money.color = rolling ? Gold : Paper;
            money.rectTransform.localScale = settings.ReduceMotion ? Vector3.one :
                Vector3.one * (1 + PurseSwell * Mathf.Sin(pursePulse * Mathf.PI / Swell) + (rolling ? PurseCounting : 0));
        }

        void PortControls(Promenade city, string near, bool first)
        {
            if (first || portGamepad != Controls.UsingPad)
            {
                portGamepad = Controls.UsingPad;
                use.text = Hint.Key(Verb.Talk, portGamepad);
                pauseKey.text = Hint.Key(Verb.Pause, portGamepad);
                jumpKey.text = Hint.Key(Verb.Jump, portGamepad);
                dashKey.text = Hint.Key(Verb.Dodge, portGamepad);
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
                hintText = Hint.Walk.Text;
            else if (!interact && nearCrate)
                hintText = Crate.Text;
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
    }
}
