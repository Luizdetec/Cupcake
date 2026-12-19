using UnityEngine;
using static Mare.Ink;
using static Mare.Story;

namespace Mare
{
    public sealed class CupcakeGame : MonoBehaviour
    {
        public enum ScreenMode { Title, NewGame, Sparring, City, Talk, Match, Result, Pause, Options, Ship, Credits, Accessibility }
        static readonly Hint Choose = "{Choose}    Escolher          {Confirm}    Confirmar          {Back}    Voltar",
            ChooseOnTitle = "{Choose}    Escolher          {Confirm}    Confirmar",
            Adjust = "{Move}    Escolher e ajustar          {Confirm}    Confirmar          {Back}    Voltar",
            CityKeys = "{Move}   Mover       {Jump}   Saltar       {Dodge}   Esquivar       {Talk}   Conversar",
            DuelKeys = "{Dodge}   Esquivar      {Thrust}   Estocada ou contra-ataque      {Spin}   Giro",
            LessonKeys = "{Dodge}   Esquivar          {Confirm}   Confirmar          {Pause}   Retomar";
        readonly Vector3 dock = new(35, 0, 0);
        ScreenMode resume;
        readonly GameInput input = new();
        readonly Progress progress = new();
        Hud hud;
        PortTown town;
        CatRig hero;
        Soundtrack sound;
        CombatInk ink;
        Camera cam;
        CameraRig view;
        float clock, seaTime;
        readonly int harborTime = Shader.PropertyToID("_HarborTime");
        readonly int duelLight = Shader.PropertyToID("_DuelCenter");
        Vector3 embark;
        int line;
        bool free, quest;
        Line[] conversation;
        public ScreenMode Mode { get; private set; }
        public Chapter Stage => progress.Stage;
        public Settings Settings { get; private set; }
        public Rumble Rumble { get; private set; }
        // Only a desktop build can close itself. The Editor ignores Application.Quit, so checks set this to see the item.
        public bool CanQuit { get; set; }
        public Promenade City { get; private set; }
        public Swordplay Combat { get; private set; }
        public int Money => At(Stage).Money;
        Shot Framing => Mode switch { ScreenMode.Match => Shot.Duel, ScreenMode.Talk => Shot.Talk, ScreenMode.Ship => Shot.Sail, _ => Shot.Walk };

        void Awake()
        {
            cam = Camera.main;
            cam.orthographic = false;
            cam.fieldOfView = 21f;
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 120;
            Settings = new Settings();
            Rumble = new Rumble(Settings);
            CanQuit = Application.platform is RuntimePlatform.OSXPlayer or RuntimePlatform.WindowsPlayer or RuntimePlatform.LinuxPlayer;
            town = new PortTown(transform);
            hero = new CatRig(transform, Cat.Cupcake);
            sound = new Soundtrack(gameObject, Settings);
            hud = new Hud(transform, Settings, sound);
            ink = new CombatInk(transform, Settings);
            City = new Promenade(transform, sound, ink, hud, Settings);
            Combat = new Swordplay(transform, hero, ink, sound, Rumble, hud, Settings);
            view = new CameraRig(cam, hero, City, Combat, Settings, town.Boat);
            Title();
        }

        void Title()
        {
            Combat.End();
            free = false;
            Mode = ScreenMode.Title;
            resume = ScreenMode.Title;
            hud.Display(false, false, false, false);
            var menu = new Menu("", "", ChooseOnTitle, backdrop: Backdrop.Cover)
            {
                { progress.HasSave ? "Continuar" : "Começar", () => Load(false) },
                { "Arena livre", Arena },
                { "Opções", () => Options(Title) }
            };
            if (progress.HasSave) menu.Add("Novo jogo", NewGame);
            if (CanQuit) menu.Add("Sair", Application.Quit);
            hud.Open(menu);
        }

        void NewGame()
        {
            Mode = ScreenMode.NewGame;
            hud.Open(new Menu("Novo jogo", "Começar de novo substitui o progresso deste capítulo.", Choose, back: Title)
            {
                { "Cancelar", Title },
                { "Começar de novo", () => Load(true) }
            });
        }

        void Load(bool fresh)
        {
            if (fresh) progress.Reset(); else progress.Load();
            free = false;
            hud.ForgetCity();
            Walk(At(Stage).Spawn);
            if (fresh || !progress.HasSave) progress.Save();
        }

        void Walk(Vector3 spawn)
        {
            Combat.End();
            Mode = ScreenMode.City;
            town.Boat.position = dock;
            City.Reset(spawn, progress.Pages);
            City.Populate(null, true);
            hero.Place(spawn, 136);
            hero.Pose(.05f, Vector3.zero, false, Act.Idle, 0, 0);
            hud.Display(true, false, false, false);
            view.Cut();
        }

        void Explore(Controls c, float dt)
        {
            int found = City.Move(c, hero, dt);
            if (found != 0) { progress.Pages |= found; progress.Save(); }
            string near = City.Prompt(Stage);
            if (!c.use || near == "") return;
            quest = City.AtGoal(Stage);
            conversation = quest ? At(Stage).Talk : City.Nearest.Chatter;
            line = 0;
            Mode = ScreenMode.Talk;
            hud.Display(false, false, true, false);
            Speak();
        }

        void Speak()
        {
            Line part = conversation[line];
            hud.Talk(part.Who, part.Text, part.Face);
            sound.Play(Tap.Confirm);
        }

        void AdvanceText(Controls c)
        {
            if (c.back)
            {
                Mode = ScreenMode.City;
                hud.Display(true, false, false, false);
                sound.Play(Tap.Back);
                return;
            }
            if (!c.use && !c.click) return;
            if (hud.FinishLine()) return;
            if (++line < conversation.Length) { Speak(); return; }
            string notice = null;
            if (quest)
            {
                var step = At(Stage);
                if (step.Duel != null)
                {
                    BeginFight(step.Duel);
                    return;
                }
                if (step.Goal == Pier) { Sail(); return; }
                notice = step.Notice;
                progress.Stage++;
                sound.Play(Sfx.Pickup);
                progress.Save();
            }
            Mode = ScreenMode.City;
            hud.Display(true, false, false, false);
            if (notice != null) hud.Notify(notice, Gold, 2);
        }

        void Arena()
        {
            Combat.End();
            Mode = ScreenMode.Sparring;
            hud.Display(false, false, false, false);
            hud.Open(new Menu("Arena livre", "Treine com qualquer rival. Seu progresso na história fica guardado.", Choose,
                back: Title, backdrop: Backdrop.Harbor)
            {
                { Rivals.Lila.Name, () => Spar(Rivals.Lila) },
                { Rivals.Balu.Name, () => Spar(Rivals.Balu) },
                { Rivals.Bento.Name, () => Spar(Rivals.Bento) },
                { "Espada com Bruma", () => Spar(Rivals.BladeLesson) },
                { "Aula de esquiva", () => Spar(Rivals.DodgeLesson) },
                { "Voltar", Title }
            });
        }

        void Spar(Rival rival)
        {
            free = true;
            BeginFight(rival);
        }

        void BeginFight(Rival rival)
        {
            Mode = ScreenMode.Match;
            town.Boat.position = dock;
            City.Populate(rival.Absent, rival.Crowd);
            Combat.Start(rival, !free);
            hud.Display(false, true, false, false);
            view.Cut();
        }

        void Result()
        {
            Mode = ScreenMode.Result;
            bool won = Combat.Fight.Won;
            sound.Play(won ? Sfx.Win : Sfx.Lose, .71f);
            string name = won ? "Vitória!" : "Queda na arena";
            string message;
            if (!won) message = Combat.Rival.LossTip;
            else if (free) message = $"{Combat.Rival.Name} reconhece sua vitória.";
            // The win already moved the story to the next step.
            else message = At(Stage - 1).Victory;
            hud.Display(false, false, false, false);
            var menu = new Menu(name, message, Choose, back: LeaveFight);
            if (won && !free) menu.Add("Continuar", LeaveFight);
            else
            {
                menu.Add(won ? "Lutar de novo" : "Tentar de novo", () => BeginFight(Combat.Rival));
                menu.Add(free ? "Escolher adversário" : "Voltar à cidade", LeaveFight);
            }
            hud.Open(menu);
        }

        void LeaveFight()
        {
            if (free) { Arena(); return; }
            Walk(Combat.Rival.Exit);
        }

        void Sail()
        {
            Combat.End();
            Mode = ScreenMode.Ship;
            seaTime = 0;
            embark = hero.Root.position;
            view.Cut();
            town.Boat.position = dock;
            hud.Display(false, false, false, true);
            hud.Sail("", 0);
            sound.Play(Sfx.Win, .7f);
        }

        void Departure(float dt, Controls c)
        {
            seaTime += dt;
            float travel = Mathf.SmoothStep(0, 1, (seaTime - .83f) / 10.17f);
            town.Boat.position = dock + new Vector3(28 * travel, .057f * Mathf.Sin(clock * 2), travel * 2);
            var landing = town.Boat.TransformPoint(1.14f, .69f, -.36f);
            float jump = Mathf.Clamp01(seaTime / .83f);
            if (seaTime <= dt) sound.Play(Sfx.Jump, .6f);
            if (seaTime >= .83f && seaTime - dt < .83f) sound.Play(Sfx.Deck, .83f);
            hero.Root.position = Vector3.Lerp(embark, landing, jump) + Vector3.up * (6.7f * jump * (1 - jump));
            hero.Root.rotation = town.Boat.rotation * Quaternion.Euler(0, 90 + 25 * jump, 0);
            hero.Pose(dt, Vector3.zero, false, jump < 1 ? Act.Jump : Act.Idle, jump, 0);
            hud.Sail(seaTime < 3.5f ? "Terceira chaminé depois da peixaria." : seaTime < 7 ? "Foi um bom endereço." : "Agora, o mundo.", seaTime);
            if (seaTime < 11 && !(c.use && seaTime > 1.1f)) return;
            progress.Stage = Chapter.Complete;
            progress.Save();
            Mode = ScreenMode.Credits;
            sound.Play(Sfx.Chain, .55f);
            hud.Open(new Menu("O primeiro horizonte", progress.ChartComplete ? "Cupcake partiu com a carta náutica completa. Fim do capítulo I." : "A Sardinha deixa Porto Ronrom. Fim do capítulo I.",
                "Cupcake     /     Beta", back: Title)
            {
                { "Revisitar o porto", () => Walk(new Vector3(26, 0, -1)) },
                { "Arena livre", Arena },
                { "Menu principal", Title }
            });
        }

        void Pause()
        {
            resume = Mode;
            Mode = ScreenMode.Pause;
            Rumble.Stop();
            bool fighting = resume == ScreenMode.Match;
            if (fighting) Combat.Release();
            string guide = !fighting
                ? At(Stage).Mission + ". Para completar a carta náutica, suba nos caixotes baixos e salte pelos toldos. Procure também no cais."
                : Combat.Rival.PauseTip;
            var menu = new Menu("Pausa", guide, !fighting ? CityKeys : Combat.Rival.Armed ? DuelKeys : LessonKeys, back: ResumeGame)
            {
                { "Retomar", ResumeGame }
            };
            if (fighting) menu.Add("Reiniciar duelo", () => BeginFight(Combat.Rival));
            menu.Add("Opções", () => Options(() => { Mode = resume; Pause(); }));
            if (fighting) menu.Add(free ? "Trocar adversário" : "Voltar à cidade", LeaveFight);
            menu.Add("Menu principal", Title);
            hud.Open(menu);
        }

        void ResumeGame()
        {
            Mode = resume;
            hud.Display(Mode == ScreenMode.City, Mode == ScreenMode.Match, false, false, transition: false);
        }

        void Options(System.Action leave)
        {
            Mode = ScreenMode.Options;
            Menu options = null;
            options = new Menu("Opções", "Ajuste o volume ou personalize os avisos, os efeitos e os controles dos duelos em Acessibilidade.", Adjust, back: leave)
            {
                { "Música", () => Settings.Music, level => Settings.Music = level },
                { "Efeitos", () => Settings.Effects, level => Settings.Effects = level },
                { "Acessibilidade", () => Accessibility(options) },
                { "Tela cheia", () => Settings.Fullscreen, on => Settings.Fullscreen = on },
                { "Voltar", leave }
            };
            hud.Open(options);
        }

        void Accessibility(Menu options)
        {
            Mode = ScreenMode.Accessibility;
            void Return()
            {
                Mode = ScreenMode.Options;
                hud.Open(options);
            }
            hud.Open(new Menu("Acessibilidade", "", Adjust, back: Return)
            {
                { "Alto contraste", () => Settings.HighContrast, on => Settings.HighContrast = on,
                    "Reforça os contornos no chão, amplia os avisos de combate e escurece o fundo dos textos." },
                { "Reduzir movimento", () => Settings.ReduceMotion, on => Settings.ReduceMotion = on,
                    "Desliga os tremores, o zoom dos golpes, os rastros e a vibração do controle. Os avisos de perigo continuam visíveis." },
                { "Reduzir clarões", () => Settings.ReduceFlashes, on => Settings.ReduceFlashes = on,
                    "Suaviza os brilhos da arena e remove o clarão nos personagens quando recebem um golpe." },
                { "Tempo extra na esquiva", () => Settings.ExtraDodgeTime, on => Settings.ExtraDodgeTime = on,
                    "Desacelera o duelo quando aparece AGORA. A esquiva começa assim que você aperta o botão." },
                { "Mira automática", () => Settings.AutoAim, on => Settings.AutoAim = on,
                    "Cupcake mira no rival durante o duelo, mesmo quando você ataca com o mouse." },
                { "Voltar", Return, "As alterações são salvas automaticamente." }
            });
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            Rumble.Stop();
            if (Mode == ScreenMode.Match && !Combat.Fight.Won && !Combat.Fight.Lost)
                Pause();
        }

        void OnEnable() => input.Enable();

        void OnDisable()
        {
            input.Disable();
            Rumble?.Stop();
        }

        void Update() => Advance(input.Read(Mode is ScreenMode.City or ScreenMode.Match),
            Mathf.Min(.075f, Time.unscaledDeltaTime));

        public void Advance(Controls c, float dt)
        {
            if (Mode is not (ScreenMode.City or ScreenMode.Match)) c = c.InMenus;
            Rumble.Tick(dt, Mode == ScreenMode.Match);
            // Options opened from the title cover no game, so the title's mix keeps playing under them.
            bool title = Mode == ScreenMode.Title || (Mode is ScreenMode.Options or ScreenMode.Accessibility && resume == ScreenMode.Title);
            bool paused = !title && Mode is ScreenMode.Pause or ScreenMode.Options or ScreenMode.Accessibility;
            float distance = title || Mode is ScreenMode.Ship or ScreenMode.Credits ? 0 : Mathf.Max(0, 28 - City.Position.x);
            sound.Mix(Mode == ScreenMode.Match || (paused && resume == ScreenMode.Match && Combat.Fight != null), paused, distance, Combat.Peril, dt);
            if (Mode is ScreenMode.City or ScreenMode.Match && (c.back || hud.PausePressed(c)))
            {
                if (Mode == ScreenMode.Match && (Combat.Fight.Won || Combat.Fight.Lost)) Result();
                else
                {
                    Pause();
                    sound.Play(Tap.Confirm);
                }
                return;
            }
            hud.ResolveClick(ref c, Combat.Fight);
            if (c.mouseAim && cam.pixelRect.Contains(c.pointer) && (Mode == ScreenMode.City || (Mode == ScreenMode.Match && !Settings.AutoAim)))
                c.aim = view.PointerDirection(Framing, c.pointer);
            clock += dt;
            town.Boat.rotation = Quaternion.Euler(Mathf.Sin(clock * 1.73f) * 1.1f, 0, Mathf.Sin(clock * 1.29f) * 1.4f);
            switch (Mode)
            {
                case ScreenMode.City: Explore(c, dt); break;
                case ScreenMode.Talk:
                    City.FacePartner(hero, dt, conversation[line].ByHero);
                    AdvanceText(c);
                    break;
                case ScreenMode.Match:
                    c.move = view.RotateInput(c.move);
                    bool alreadyWon = Combat.Fight.Won;
                    Combat.Update(c, dt);
                    if (!free && !alreadyWon && Combat.Fight.Won)
                    {
                        progress.Stage++;
                        progress.Save();
                    }
                    if (Combat.Over) Result();
                    break;
                case ScreenMode.Ship: Departure(dt, c); break;
                default:
                    hud.Select(c, dt);
                    hud.Tick(cam, dt);
                    return;
            }
            Shader.SetGlobalFloat(harborTime, clock);
            Shader.SetGlobalVector(duelLight, Mode == ScreenMode.Match ? new Vector4(Combat.Center.x, Combat.Focus, 0, 1) : Vector4.zero);
            if (Mode != ScreenMode.Ship && Mode != ScreenMode.Credits)
                town.Boat.position = dock + Vector3.up * (.04f * Mathf.Sin(clock * 1.74f));
            town.Animate(clock);
            if (Mode == ScreenMode.City || Mode == ScreenMode.Match || Mode == ScreenMode.Talk)
            {
                bool fighting = Mode == ScreenMode.Match;
                City.Animate(dt, clock, Mode == ScreenMode.Talk && !conversation[line].ByHero,
                    fighting ? Combat.Applause : 0);
                ink.Draw(dt, hero.Root.position, fighting ? 0 : City.Floor, Combat.Fight, Combat.Center, fighting, Mode == ScreenMode.Talk);
            }
            if (Mode is ScreenMode.City or ScreenMode.Talk or ScreenMode.Match or ScreenMode.Ship) view.Follow(Framing, seaTime, dt);
            if (Mode == ScreenMode.City)
            {
                hud.World(cam, City, Stage, City.Prompt(Stage), Money, dt);
            }
            if (Mode == ScreenMode.Match) hud.PositionActionCue(cam, hero.Root.position);
            hud.Tick(cam, dt);
        }
    }
}
