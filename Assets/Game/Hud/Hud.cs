using UnityEngine;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;
using static Mare.Ink;
using static Mare.Kit;

namespace Mare
{
    // Owns the canvas: builds the parts in draw order, switches screens, routes the pointer and runs the transition curtain.
    public sealed class Hud
    {
        readonly RectTransform canvas, field, fight, chat, sea, title, pause;
        readonly Image pauseRing, curtain;
        readonly PortHud port;
        readonly BattleHud battle;
        readonly DamageNumbers numbers;
        readonly ActionCue cue;
        readonly Notice notice;
        readonly DialogueBox dialogue;
        readonly Ending ending;
        readonly TitleBackdrop backdrop;
        readonly MenuPanel menu;
        float fade, clock;

        public Hud(Transform owner, Settings options, Soundtrack sound)
        {
            canvas = Node(owner, "Interface", Center, 0, 0, 0, 0);
            canvas.gameObject.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 810);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var kit = new Kit();

            // Creation order is draw order.
            field = Layer(canvas, "Porto");
            port = new PortHud(kit, field, options, sound);
            fight = Layer(canvas, "Duelo");
            battle = new BattleHud(kit, fight, options);
            numbers = new DamageNumbers(kit, fight, options);
            cue = new ActionCue(kit, fight, options);
            pauseRing = Art(canvas, kit.Bezel, NE, -54, -65, 61, 61);
            pause = pauseRing.rectTransform;
            for (int i = -1; i <= 1; i += 2) Art(pause, null, Center, i * 5, 0, 6, 19, Paper);
            notice = new Notice(kit, canvas, options);
            chat = Layer(canvas, "Conversas");
            dialogue = new DialogueBox(kit, chat, options, sound);
            sea = Layer(canvas, "Partida");
            ending = new Ending(kit, sea);
            title = Layer(canvas, "Capa");
            backdrop = new TitleBackdrop(kit, title, options);
            menu = new MenuPanel(kit, canvas, options, sound);
            curtain = Art(canvas, null, Center, 0, 0, 0, 0, Navy);
            curtain.rectTransform.anchorMin = Vector2.zero;
            curtain.rectTransform.anchorMax = Vector2.one;
            Display(false, false, false, false);
        }

        public void Display(bool explore, bool fightOn, bool talking, bool atSea, bool transition = true)
        {
            battle.Release();
            field.gameObject.SetActive(explore);
            pause.gameObject.SetActive(explore || fightOn);
            pause.anchoredPosition = new Vector2(-54, explore ? -65 : -136);
            fight.gameObject.SetActive(fightOn);
            chat.gameObject.SetActive(talking);
            sea.gameObject.SetActive(atSea);
            title.gameObject.SetActive(false);
            menu.Hide();
            notice.Clear();
            numbers.Clear();
            fade = transition ? .22f : 0;
            curtain.enabled = transition;
            curtain.color = Alpha(Navy, .8f);
        }

        public void Open(Menu m)
        {
            bool cover = m.Backdrop == Backdrop.Cover;
            title.gameObject.SetActive(m.Backdrop != Backdrop.Keep || title.gameObject.activeSelf);
            backdrop.Cover(cover);
            field.gameObject.SetActive(false);
            pause.gameObject.SetActive(false);
            fight.gameObject.SetActive(false);
            notice.Hide();
            menu.Open(m, cover);
        }

        public void ForgetCity() => port.Forget();
        public void Select(Controls c, float dt) => menu.Select(c, dt);
        public void Talk(string who, Hint line, int face) => dialogue.Talk(who, line, face);
        public bool FinishLine() => dialogue.Finish();
        public void Sail(string text, float time) => ending.Sail(text, time);
        public void Notify(Hint text, Color color, float duration = 1.2f) => notice.Notify(text, color, duration);
        public void Number(Vector3 at, int damage, bool hurt, float side, bool blocked) => numbers.Add(at, damage, hurt, side, blocked);
        public void PositionActionCue(Camera cam, Vector3 player) => cue.Follow(cam, player, canvas.rect.width);

        public void World(Camera cam, Promenade city, Chapter stage, string near, int coins, float dt) =>
            port.World(cam, city, stage, near, coins, dt, clock);

        public void Battle(Duel d, Rival rival, float dt, float victoryPose, bool peril)
        {
            battle.Update(d, rival, dt, victoryPose, peril, clock, cue);
            Show(pause, !(d.Won || d.Lost));
        }

        public bool PausePressed(Controls input)
        {
            if (!pause.gameObject.activeSelf) return false;
            bool hover = RectTransformUtility.RectangleContainsScreenPoint(pause, input.pointer);
            pauseRing.color = hover ? Gold : Color.white;
            return input.click && hover;
        }

        public void ResolveClick(ref Controls input, Duel live)
        {
            if (!input.click && !input.mouseAim) return;
            if (port.ResolveClick(ref input)) return;
            if (fight.gameObject.activeSelf) battle.ResolveClick(ref input, cue, live);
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
            if (menu.Visible)
            {
                menu.Tick(dt);
                if (title.gameObject.activeSelf) backdrop.Animate(clock);
                return;
            }
            if (chat.gameObject.activeSelf) dialogue.Tick(dt, clock);
            notice.Tick(dt, fight.gameObject.activeSelf, cue.Asking is ActionCue.Prompt.Dodge or ActionCue.Prompt.Wait);
            numbers.Tick(cam, dt);
        }
    }
}
