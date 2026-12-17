using UnityEngine;
using static Mare.Ink;
using static Mare.Story;

namespace Mare
{
    public sealed class CupcakeGame : MonoBehaviour
    {
        public enum ScreenMode { Title, NewGame, Sparring, City, Talk, Match, Result, Pause, Options, Ship, Credits }
        const string SaveKey = "cupcake.chapter1.v1";
        const string Choose = "W / S    Escolher          Enter    Confirmar          Esc    Voltar";
        readonly Vector3 dock = new(35, 0, 0);
        ScreenMode resume, previous;
        Hud hud;
        PortTown town;
        CatRig hero;
        Soundtrack sound;
        CombatInk ink;
        Camera cam;
        float clock, seaTime, strength, camSpeed, pitchSpeed;
        Vector3 focus, velocity;
        int pages, line;
        bool free, shake, snap, quest;
        Line[] conversation;
        public ScreenMode Mode { get; private set; }
        public Chapter Stage { get; private set; }
        public Promenade City { get; private set; }
        public Swordplay Combat { get; private set; }
        public int Money => Stage == Chapter.Prize ? 912 : 12;

        void Awake()
        {
            cam = Camera.main;
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 120;
            shake = PlayerPrefs.GetInt("shake", 1) != 0;
            town = new PortTown(transform);
            hero = new CatRig(transform, 0);
            sound = new Soundtrack(gameObject);
            hud = new Hud(transform);
            ink = new CombatInk(transform);
            City = new Promenade(transform, sound, ink, hud);
            Combat = new Swordplay(transform, hero, ink, sound, hud);
            Title();
        }

        void Title()
        {
            Combat.End();
            free = false;
            Mode = ScreenMode.Title;
            hud.Display(false, false, false, false);
            bool saved = PlayerPrefs.HasKey(SaveKey);
            hud.Menu("", "", "W / S    Escolher          Enter    Confirmar",
                saved ? new[] { "Continuar", "Arena livre", "Opções", "Novo jogo" } : new[] { "Começar", "Arena livre", "Opções" }, true);
        }

        void Load(bool fresh)
        {
            int data = fresh ? 0 : PlayerPrefs.GetInt(SaveKey, 0);
            pages = data & 31;
            Stage = (Chapter)Mathf.Clamp(data >> 5, 0, (int)Chapter.Complete);
            free = false;
            var spawn = Stage switch
            {
                Chapter.Boat => new Vector3(22, 0, -1),
                Chapter.Dodge or Chapter.Blade => new Vector3(-16, 0, .3f),
                Chapter.Prize => new Vector3(6, 0, -.7f),
                Chapter.Sailing or Chapter.Complete => new Vector3(28, 0, .2f),
                _ => new Vector3(3, 0, .4f)
            };
            Walk(spawn);
            if (fresh || !PlayerPrefs.HasKey(SaveKey)) Save();
        }

        void Save()
        {
            PlayerPrefs.SetInt(SaveKey, ((int)Stage << 5) | pages);
            PlayerPrefs.Save();
        }

        void Walk(Vector3 spawn)
        {
            Combat.End();
            Mode = ScreenMode.City;
            town.Boat.position = dock;
            City.Reset(spawn, pages);
            City.Populate(-1, true);
            hero.Root.SetPositionAndRotation(spawn, Quaternion.Euler(0, 136, 0));
            hero.Pose(.05f, Vector3.zero, false, "idle", 0, 0);
            hud.Display(true, false, false, false);
            snap = true;
        }

        void Explore(Controls c, float dt)
        {
            int found = City.Move(c, hero, dt);
            if (found != 0) { pages |= found; Save(); }
            string near = Contact(Stage) < 0 && City.OnPier ? "Embarcar" : City.Near;
            hud.World(cam, City.Goal(Stage), Mission(Stage), near, Place(City.Position.x), Money, City.Pages, dt);
            if (!c.use || near == "") return;
            quest = Contact(Stage) < 0 ? City.OnPier : City.Nearest == Contact(Stage);
            conversation = quest ? Talk(Stage) : Chatter(City.Nearest);
            line = 0;
            Mode = ScreenMode.Talk;
            hud.Display(false, false, true, false);
            Speak();
        }

        void Speak()
        {
            Line part = conversation[line];
            hud.Talk(part.Who, part.Text, part.Face);
            sound.Play("click", .66f);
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
            if (quest)
            {
                if (Stage >= Chapter.Dodge && Stage <= Chapter.Final)
                {
                    BeginFight((int)Stage - (int)Chapter.Blade);
                    return;
                }
                if (Stage is Chapter.Sailing or Chapter.Complete) { Sail(); return; }
                Stage++;
                sound.Play("pickup");
                Save();
            }
            Mode = ScreenMode.City;
            hud.Display(true, false, false, false);
            if (Stage == Chapter.Sailing && quest) hud.Notify("A Sardinha é sua!", Gold, 2);
        }

        void Arena()
        {
            Combat.End();
            Mode = ScreenMode.Sparring;
            hud.Display(false, false, false, false);
            hud.Menu("Arena livre", "Treine com qualquer rival. Seu progresso na história fica guardado.", Choose,
                new[] { Opponent(1), Opponent(2), Opponent(3), "Treino com Bruma", "Voltar" });
        }

        void BeginFight(int round)
        {
            Mode = ScreenMode.Match;
            town.Boat.position = dock;
            City.Populate(round < 1 ? 2 : 1, round > 0);
            Combat.Start(round);
            hud.Display(false, true, false, false);
            snap = true;
        }

        void Result()
        {
            Mode = ScreenMode.Result;
            bool won = Combat.Fight.Won;
            sound.Play(won ? "win" : "lose", .71f);
            string name = won ? "Vitória!" : "Queda na arena";
            string message;
            if (!won) message = "Esquive no fim do aviso dourado. Use J logo depois da esquiva perfeita para contra-atacar.";
            else if (free) message = $"{Combat.Name} reconhece sua vitória.";
            else
            {
                message = Stage switch
                {
                    Chapter.Blade => "Bruma entrega seu sabre de treino. Fale com ela para aprender os primeiros cortes.",
                    Chapter.Quarter => "Você aprendeu os cortes automáticos, a Estocada e o Giro de Maré. Bento espera na praça.",
                    Chapter.Semi => "Lila entrega um laço de seda. Balu, o padeiro, é seu próximo adversário.",
                    Chapter.Final => "A praça inteira canta seu nome. Só o capitão está entre você e o mar.",
                    _ => "Campeã das Nove Vidas! Você recebeu 900 coroas. Já pode comprar a Sardinha."
                };
            }
            string leave = free ? "Escolher adversário" : "Voltar à cidade";
            hud.Display(false, false, false, false);
            hud.Menu(name, message, Choose, won && !free ? new[] { "Continuar" } : new[] { won ? "Lutar de novo" : "Tentar de novo", leave });
        }

        void LeaveFight()
        {
            if (free) { Arena(); return; }
            Walk(Combat.Round <= 0 ? new Vector3(-20.4f, 0, .3f) : new Vector3(4.2f, 0, .35f));
        }

        void Sail()
        {
            Combat.End();
            Mode = ScreenMode.Ship;
            seaTime = 0;
            snap = true;
            town.Boat.position = dock;
            hud.Display(false, false, false, true);
            hud.Sail("", 0);
            sound.Play("win", .7f);
        }

        void Departure(float dt, Controls c)
        {
            seaTime += dt;
            float travel = Mathf.SmoothStep(0, 1, seaTime / 11);
            town.Boat.position = dock + new Vector3(28 * travel, .057f * Mathf.Sin(clock * 2), travel * 2);
            hero.Root.position = town.Boat.TransformPoint(1.14f, .69f, -.36f);
            hero.Root.rotation = Quaternion.Euler(0, 115, 0);
            hero.Pose(dt, Vector3.zero, false, "idle", 0, 0);
            hud.Sail(seaTime < 3.5f ? "Terceira chaminé depois da peixaria." : seaTime < 7 ? "Foi um bom endereço." : "Agora, o mundo.", seaTime);
            if (seaTime < 11 && !(c.use && seaTime > 1.1f)) return;
            Stage = Chapter.Complete;
            Save();
            Mode = ScreenMode.Credits;
            hud.Menu("O primeiro horizonte", pages == 31 ? "Cupcake partiu com a carta náutica completa. Fim do capítulo I." : "A Sardinha deixa Porto Ronrom. Fim do capítulo I.",
                "Cupcake     /     Beta", new[] { "Explorar antes da partida", "Arena livre", "Menu principal" });
        }

        void Pause()
        {
            resume = Mode;
            Mode = ScreenMode.Pause;
            bool fighting = resume == ScreenMode.Match;
            string guide = fighting ? "A espada ataca ao se aproximar. Espaço esquiva. J emenda a Estocada ou contra-ataca. K usa a carga do Giro de Maré." :
                "WASD move. F salta nos toldos. Espaço esquiva. E conversa. Procure os cinco pedaços de mapa pelos telhados e pelo cais.";
            hud.Menu("Pausa", guide, "Controle     •     Analógico para mover, A confirma, B esquiva, RB salta, X e Y usam técnicas.",
                fighting ? new[] { "Retomar", "Reiniciar duelo", "Opções", free ? "Trocar adversário" : "Voltar à cidade", "Menu principal" } :
                new[] { "Retomar", "Opções", "Menu principal" });
        }

        void ResumeGame()
        {
            Mode = resume;
            hud.Display(Mode == ScreenMode.City, Mode == ScreenMode.Match, false, false);
        }

        void Options(int choice = 0)
        {
            if (Mode != ScreenMode.Options) previous = Mode;
            Mode = ScreenMode.Options;
            hud.Menu("Opções", "Selecione uma linha para mudar o ajuste.", Choose,
                new[] { $"Música     {sound.Music * 10}%", $"Efeitos     {sound.Effects * 10}%", shake ? "Tremor de câmera     Sim" : "Tremor de câmera     Não", "Voltar" }, false, choice);
        }

        void MenuInput(Controls c)
        {
            int prior = hud.Selected;
            int pick = hud.Select(c);
            if (hud.Selected != prior || pick >= 0 || c.back) sound.Play("click", .55f);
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
                    if (c.back || pick == 4) Title();
                    else { free = true; BeginFight((pick + 1) % 4); }
                    break;
                case ScreenMode.Options:
                    if (c.back || pick == 3)
                    {
                        if (previous == ScreenMode.Title) Title();
                        else { Mode = resume; Pause(); }
                    }
                    else
                    {
                        if (pick == 2) { shake = !shake; PlayerPrefs.SetInt("shake", shake ? 1 : 0); PlayerPrefs.Save(); }
                        else sound.Adjust(pick == 0);
                        Options(pick);
                    }
                    break;
                case ScreenMode.Pause:
                    if (c.back || pick == 0) ResumeGame();
                    else if (resume == ScreenMode.Match && pick == 1) BeginFight(Combat.Round);
                    else if (pick == (resume == ScreenMode.Match ? 2 : 1)) Options();
                    else if (pick == 3) LeaveFight();
                    else Title();
                    break;
                case ScreenMode.Result:
                    if ((Combat.Fight.Won && !free) || c.back || pick == 1) LeaveFight();
                    else BeginFight(Combat.Round);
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

        void Update() => Advance(Controls.Read(), Mathf.Min(.075f, Time.unscaledDeltaTime));

        public void Advance(Controls c, float dt)
        {
            sound.Mix(Mode == ScreenMode.Match || (Mode == ScreenMode.Pause && resume == ScreenMode.Match),
                Mode is ScreenMode.Pause or ScreenMode.Options, dt);
            if (Mode is ScreenMode.City or ScreenMode.Match && (c.back || hud.PausePressed(c)))
            {
                if (Mode == ScreenMode.Match && (Combat.Fight.Won || Combat.Fight.Lost)) Result();
                else Pause();
                return;
            }
            clock += dt;
            switch (Mode)
            {
                case ScreenMode.City: Explore(c, dt); break;
                case ScreenMode.Talk:
                    hero.Pose(dt, Vector3.zero, false, "idle", 0, 0);
                    AdvanceText(c);
                    break;
                case ScreenMode.Match:
                    bool alreadyWon = Combat.Fight.Won;
                    Combat.Update(c, dt);
                    if (!free && !alreadyWon && Combat.Fight.Won)
                    {
                        Stage++;
                        Save();
                    }
                    if (Combat.Over) Result();
                    break;
                case ScreenMode.Ship: Departure(dt, c); break;
                default: MenuInput(c); return;
            }
            town.Animate(clock);
            if (Mode == ScreenMode.City || Mode == ScreenMode.Match || Mode == ScreenMode.Talk)
            {
                City.Animate(dt, clock);
                bool fighting = Mode == ScreenMode.Match;
                ink.Draw(dt, hero.Root.position, fighting ? 0 : City.Floor, Combat.Fight, Combat.Center, fighting);
            }
            if (Mode is ScreenMode.City or ScreenMode.Talk or ScreenMode.Match or ScreenMode.Ship) Follow(dt);
            hud.Tick(cam, dt);
        }

        void Follow(float dt)
        {
            bool fight = Mode == ScreenMode.Match;
            bool sailing = Mode == ScreenMode.Ship;
            float angle = 24, zoom = 4.3f;
            Vector3 goal = hero.Root.position + Vector3.up * 1.65f;
            if (fight)
            {
                angle = 25;
                goal = Combat.Target + Vector3.up * 1.27f;
                zoom = 3.42f + Mathf.Max(0, Combat.Distance - 2.55f) * .32f;
                strength = Combat.Kick;
            }
            else if (sailing)
            {
                goal = town.Boat.position + new Vector3(1.45f, 2.13f, 0);
                angle = 12;
                zoom = 4.64f + seaTime * .19f;
            }
            else if (Mode == ScreenMode.Talk)
            {
                angle = 16;
                goal.y -= 1.42f;
                zoom = 2.77f;
            }
            else
            {
                goal += Vector3.ClampMagnitude(City.Velocity, 6) * .16f;
                goal.y -= City.Position.y * .53f;
            }
            zoom *= Mathf.Max(1, 1.39f / cam.aspect);
            if (snap)
            {
                focus = goal; velocity = Vector3.zero;
                pitchSpeed = camSpeed = strength = 0;
                cam.orthographicSize = zoom;
                cam.transform.rotation = Quaternion.Euler(angle, 0, 0);
                snap = false;
            }
            focus = Vector3.SmoothDamp(focus, goal, ref velocity, fight ? .105f : .155f, 1000, dt);
            float pitch = Mathf.SmoothDampAngle(cam.transform.eulerAngles.x, angle, ref pitchSpeed, .24f, 500, dt);
            cam.transform.rotation = Quaternion.Euler(pitch, 0, 0);
            cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, zoom - (fight ? Combat.Zoom : 0), ref camSpeed, .13f, 200, dt);
            var tremor = shake && fight ? new Vector3(Mathf.Sin(clock * 157), Mathf.Sin(clock * 216), 0) * strength : Vector3.zero;
            cam.transform.position = focus + tremor - cam.transform.forward * 24;
        }
    }
}
