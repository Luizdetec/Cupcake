using UnityEngine;
using static Mare.Ink;
using static Mare.Story;

namespace Mare
{
    public sealed class CupcakeGame : MonoBehaviour
    {
        public enum ScreenMode { Title, NewGame, Sparring, City, Talk, Match, Result, Pause, Options, Ship, Credits, Accessibility }
        const string Choose = "W / S    Escolher          Enter    Confirmar          Esc    Voltar";
        readonly Vector3 dock = new(35, 0, 0);
        ScreenMode resume, previous;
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
            town = new PortTown(transform);
            hero = new CatRig(transform, Cat.Cupcake);
            sound = new Soundtrack(gameObject, Settings);
            hud = new Hud(transform, Settings);
            ink = new CombatInk(transform, Settings);
            City = new Promenade(transform, sound, ink, hud, Settings);
            Combat = new Swordplay(transform, hero, ink, sound, hud, Settings);
            view = new CameraRig(cam, hero, City, Combat, Settings, town.Boat);
            Title();
        }

        void Title()
        {
            Combat.End();
            free = false;
            Mode = ScreenMode.Title;
            hud.Display(false, false, false, false);
            hud.Menu("", "", "W / S    Escolher          Enter    Confirmar",
                progress.HasSave ? new[] { "Continuar", "Arena livre", "Opções", "Novo jogo" } : new[] { "Começar", "Arena livre", "Opções" }, true);
        }

        void Load(bool fresh)
        {
            if (fresh) progress.Reset(); else progress.Load();
            free = false;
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
            conversation = quest ? At(Stage).Talk() : City.Nearest.Chatter;
            line = 0;
            Mode = ScreenMode.Talk;
            hud.Display(false, false, true, false);
            Speak();
        }

        void Speak()
        {
            Line part = conversation[line];
            hud.Talk(part.Who, part.Text, part.Face);
            sound.Play(Sfx.Click, .48f);
        }

        void AdvanceText(Controls c)
        {
            if (c.back)
            {
                Mode = ScreenMode.City;
                hud.Display(true, false, false, false);
                return;
            }
            if (!c.use && !c.click) return;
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
            hud.Menu("Arena livre", "Treine com qualquer rival. Seu progresso na história fica guardado.", Choose,
                new[] { Rivals.Lila.Name, Rivals.Balu.Name, Rivals.Bento.Name, "Espada com Bruma", "Aula de esquiva", "Voltar" });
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
            string leave = free ? "Escolher adversário" : "Voltar à cidade";
            hud.Display(false, false, false, false);
            hud.Menu(name, message, Choose, won && !free ? new[] { "Continuar" } : new[] { won ? "Lutar de novo" : "Tentar de novo", leave });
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
            hud.Menu("O primeiro horizonte", progress.ChartComplete ? "Cupcake partiu com a carta náutica completa. Fim do capítulo I." : "A Sardinha deixa Porto Ronrom. Fim do capítulo I.",
                "Cupcake     /     Beta", new[] { "Revisitar o porto", "Arena livre", "Menu principal" });
        }

        void Pause()
        {
            resume = Mode;
            Mode = ScreenMode.Pause;
            bool fighting = resume == ScreenMode.Match;
            string guide = !fighting
                ? At(Stage).Mission + ". Para completar a carta náutica, suba nos caixotes baixos e salte pelos toldos. Procure também no cais."
                : Combat.Rival.PauseTip;
            string commands = !fighting ? Controls.UsingPad
                ? "Analógico   Mover       RB   Saltar       B   Esquivar       A   Conversar"
                : "WASD ou setas   Mover       Espaço   Saltar       Shift ou botão direito   Esquivar       E   Conversar"
                : Controls.UsingPad
                ? "B   Esquivar      X   Estocada ou contra-ataque      Y   Giro"
                : "Shift ou botão direito   Esquivar      J ou clique esquerdo   Estocada ou contra-ataque      K   Giro";
            if (fighting && !Combat.Rival.Armed)
                commands = Controls.UsingPad ? "B   Esquivar          A   Confirmar          Start   Retomar" :
                    "Shift ou botão direito   Esquivar          Enter   Confirmar          Esc   Retomar";
            hud.Menu("Pausa", guide, commands,
                fighting ? new[] { "Retomar", "Reiniciar duelo", "Opções", free ? "Trocar adversário" : "Voltar à cidade", "Menu principal" } :
                new[] { "Retomar", "Opções", "Menu principal" });
        }

        void ResumeGame()
        {
            Mode = resume;
            hud.Display(Mode == ScreenMode.City, Mode == ScreenMode.Match, false, false, transition: false);
        }

        void Options(int choice = 0)
        {
            if (Mode != ScreenMode.Options && Mode != ScreenMode.Accessibility) previous = Mode;
            Mode = ScreenMode.Options;
            hud.Menu("Opções", "Ajuste o volume ou personalize os avisos, os efeitos e os controles dos duelos em Acessibilidade.", Choose,
                new[] { $"Música     {Settings.Music * 10}%", $"Efeitos     {Settings.Effects * 10}%",
                    "Acessibilidade", "Voltar" }, false, choice);
        }

        void Accessibility(int choice = 0)
        {
            Mode = ScreenMode.Accessibility;
            string Option(string label, bool on) => label + (on ? "     Sim" : "     Não");
            hud.Menu("Acessibilidade", "", Choose, new[] {
                Option("Alto contraste", Settings.HighContrast),
                Option("Reduzir movimento", Settings.ReduceMotion),
                Option("Reduzir clarões", Settings.ReduceFlashes),
                Option("Tempo extra na esquiva", Settings.ExtraDodgeTime),
                Option("Mira automática", Settings.AutoAim), "Voltar"
            }, false, choice);
            ExplainOption();
        }

        void ExplainOption()
        {
            hud.Describe(hud.Selected switch
            {
                0 => "Reforça os contornos no chão, amplia os avisos de combate e escurece o fundo dos textos.",
                1 => "Desliga os tremores, o zoom dos golpes e os rastros. Os avisos de perigo continuam visíveis.",
                2 => "Suaviza os brilhos da arena e remove o clarão nos personagens quando recebem um golpe.",
                3 => "Desacelera o duelo quando aparece AGORA. A esquiva começa assim que você aperta o botão.",
                4 => "Cupcake mira no rival durante o duelo, mesmo quando você ataca com o mouse.",
                _ => "As alterações são salvas automaticamente."
            });
        }

        void MenuInput(Controls c)
        {
            int prior = hud.Selected;
            int pick = hud.Select(c);
            if (Mode == ScreenMode.Accessibility && hud.Selected != prior) ExplainOption();
            if (hud.Selected != prior || pick >= 0 || c.back) sound.Play(Sfx.Click, .55f);
            if (pick < 0 && !c.back) return;
            switch (Mode)
            {
                case ScreenMode.Title:
                    if (pick == 0) Load(false);
                    if (pick == 1) Arena();
                    if (pick == 2) Options();
                    if (pick == 3)
                    {
                        Mode = ScreenMode.NewGame;
                        hud.Menu("Novo jogo", "Começar de novo substitui o progresso deste capítulo.", Choose, new[] { "Cancelar", "Começar de novo" });
                    }
                    break;
                case ScreenMode.NewGame:
                    if (pick == 1) Load(true); else Title();
                    break;
                case ScreenMode.Sparring:
                    if (c.back || pick == 5) Title();
                    else { free = true; BeginFight(pick switch { 0 => Rivals.Lila, 1 => Rivals.Balu, 2 => Rivals.Bento, 3 => Rivals.BladeLesson, _ => Rivals.DodgeLesson }); }
                    break;
                case ScreenMode.Options:
                    if (c.back || pick == 3)
                    {
                        if (previous == ScreenMode.Title) Title();
                        else { Mode = resume; Pause(); }
                    }
                    else if (pick == 2) Accessibility();
                    else
                    {
                        if (pick == 0) Settings.Music = (Settings.Music + 2) % 12;
                        else Settings.Effects = (Settings.Effects + 2) % 12;
                        Options(pick);
                    }
                    break;
                case ScreenMode.Accessibility:
                    if (c.back || pick == 5)
                    {
                        Options(2);
                    }
                    else
                    {
                        switch (pick)
                        {
                            case 0: Settings.HighContrast = !Settings.HighContrast; break;
                            case 1: Settings.ReduceMotion = !Settings.ReduceMotion; break;
                            case 2: Settings.ReduceFlashes = !Settings.ReduceFlashes; break;
                            case 3: Settings.ExtraDodgeTime = !Settings.ExtraDodgeTime; break;
                            case 4: Settings.AutoAim = !Settings.AutoAim; break;
                        }
                        Accessibility(pick);
                    }
                    break;
                case ScreenMode.Pause:
                    if (c.back || pick == 0) ResumeGame();
                    else if (resume == ScreenMode.Match && pick == 1) BeginFight(Combat.Rival);
                    else if (pick == (resume == ScreenMode.Match ? 2 : 1)) Options();
                    else if (pick == 3) LeaveFight();
                    else Title();
                    break;
                case ScreenMode.Result:
                    if ((Combat.Fight.Won && !free) || c.back || pick == 1) LeaveFight();
                    else BeginFight(Combat.Rival);
                    break;
                case ScreenMode.Credits:
                    if (pick == 0) Walk(new Vector3(26, 0, -1));
                    else if (pick == 1) Arena();
                    else Title();
                    break;
            }
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && Mode == ScreenMode.Match && !Combat.Fight.Won && !Combat.Fight.Lost)
                Pause();
        }

        void OnEnable() => input.Enable();
        void OnDisable() => input.Disable();

        void Update() => Advance(input.Read(Mode is ScreenMode.City or ScreenMode.Match),
            Mathf.Min(.075f, Time.unscaledDeltaTime));

        public void Advance(Controls c, float dt)
        {
            bool paused = Mode is ScreenMode.Pause or ScreenMode.Options or ScreenMode.Accessibility;
            float distance = Mode is ScreenMode.Title or ScreenMode.Ship or ScreenMode.Credits ? 0 : Mathf.Max(0, 28 - City.Position.x);
            sound.Mix(Mode == ScreenMode.Match || (paused && resume == ScreenMode.Match && Combat.Fight != null), paused, distance, dt);
            if (Mode is ScreenMode.City or ScreenMode.Match && (c.back || hud.PausePressed(c)))
            {
                if (Mode == ScreenMode.Match && (Combat.Fight.Won || Combat.Fight.Lost)) Result();
                else Pause();
                return;
            }
            hud.ResolveClick(ref c);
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
                    MenuInput(c);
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
