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
        float clock, seaTime, camSpeed, pitchSpeed, size, headingSpeed;
        readonly int harborTime = Shader.PropertyToID("_HarborTime");
        readonly int duelLight = Shader.PropertyToID("_DuelCenter");
        Vector3 focus, velocity;
        Vector3 embark;
        float sideOfAction;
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
            cam.orthographic = false;
            cam.fieldOfView = 21f;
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
            sound.Play("click", .48f);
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
            Combat.Start(round, !free && round == 0);
            sideOfAction = 0;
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
            if (!won) message = Combat.Round switch
            {
                -1 => "Fique perto de Bruma, espere o dourado e esquive sem segurar a direção. Você só precisa conseguir uma vez.",
                0 => "Ao acertar um corte, emende a Estocada antes que a janela de elo se feche.",
                1 => "Lila sai de lado depois de atacar. Deixe que ela venha até você e use a Estocada para recuperar a distância.",
                2 => "O giro de Balu atinge todos os lados. Espere o dourado para atravessar o golpe com a esquiva.",
                _ => "Se Bento levantar a guarda, circule até o flanco dele. Aproveite o instante depois da estocada."
            };
            else if (free) message = $"{Combat.Name} reconhece sua vitória.";
            else
            {
                message = Stage switch
                {
                    Chapter.Blade => "Bruma entrega seu sabre de treino. Fale com ela para aprender os primeiros cortes.",
                    Chapter.Quarter => "Você aprendeu os cortes automáticos, a Estocada e o Giro de Maré. Bento espera na praça.",
                    Chapter.Semi => "Lila pede uma revanche para depois da soneca. Balu, o padeiro, já está na praça.",
                    Chapter.Final => "A praça inteira mia seu nome. Bento desce da tribuna e desembainha o sabre.",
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
            embark = hero.Root.position;
            snap = true;
            town.Boat.position = dock;
            hud.Display(false, false, false, true);
            hud.Sail("", 0);
            sound.Play("win", .7f);
        }

        void Departure(float dt, Controls c)
        {
            seaTime += dt;
            float travel = Mathf.SmoothStep(0, 1, (seaTime - .83f) / 10.17f);
            town.Boat.position = dock + new Vector3(28 * travel, .057f * Mathf.Sin(clock * 2), travel * 2);
            var landing = town.Boat.TransformPoint(1.14f, .69f, -.36f);
            float jump = Mathf.Clamp01(seaTime / .83f);
            if (seaTime <= dt) sound.Play("jump", .6f);
            if (seaTime >= .83f && seaTime - dt < .83f) sound.Play("deck", .83f);
            hero.Root.position = Vector3.Lerp(embark, landing, jump) + Vector3.up * (6.7f * jump * (1 - jump));
            hero.Root.rotation = town.Boat.rotation * Quaternion.Euler(0, 90 + 25 * jump, 0);
            hero.Pose(dt, Vector3.zero, false, jump < 1 ? "jump" : "idle", jump, 0);
            hud.Sail(seaTime < 3.5f ? "Terceira chaminé depois da peixaria." : seaTime < 7 ? "Foi um bom endereço." : "Agora, o mundo.", seaTime);
            if (seaTime < 11 && !(c.use && seaTime > 1.1f)) return;
            Stage = Chapter.Complete;
            Save();
            Mode = ScreenMode.Credits;
            hud.Menu("O primeiro horizonte", pages == 31 ? "Cupcake partiu com a carta náutica completa. Fim do capítulo I." : "A Sardinha deixa Porto Ronrom. Fim do capítulo I.",
                "Cupcake     /     Beta", new[] { "Revisitar o porto", "Arena livre", "Menu principal" });
        }

        void Pause()
        {
            resume = Mode;
            Mode = ScreenMode.Pause;
            bool fighting = resume == ScreenMode.Match;
            string guide = fighting ? "Perto do rival, os cortes são automáticos. Esquive no dourado e contra-ataque. Atacar pelo flanco aumenta o dano." :
                "WASD move. F salta nos toldos. Espaço esquiva. E conversa. Procure os cinco pedaços de mapa pelos telhados e pelo cais.";
            hud.Menu("Pausa", guide, "Controle     •     Analógico para mover, A confirma, B esquiva, RB salta, X e Y usam técnicas.",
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
            bool paused = Mode is ScreenMode.Pause or ScreenMode.Options;
            float distance = Mode is ScreenMode.Title or ScreenMode.Ship or ScreenMode.Credits ? 0 : Mathf.Max(0, 28 - City.Position.x);
            sound.Mix(Mode == ScreenMode.Match || (paused && resume == ScreenMode.Match && Combat.Fight != null), paused, distance, dt);
            if (Mode is ScreenMode.City or ScreenMode.Match && (c.back || hud.PausePressed(c)))
            {
                if (Mode == ScreenMode.Match && (Combat.Fight.Won || Combat.Fight.Lost)) Result();
                else Pause();
                return;
            }
            hud.ResolveClick(ref c);
            clock += dt;
            town.Boat.rotation = Quaternion.Euler(Mathf.Sin(clock * 1.73f) * 1.1f, 0, Mathf.Sin(clock * 1.29f) * 1.4f);
            switch (Mode)
            {
                case ScreenMode.City: Explore(c, dt); break;
                case ScreenMode.Talk:
                    City.FacePartner(hero, dt);
                    AdvanceText(c);
                    break;
                case ScreenMode.Match:
                    c.move = RotateInput(c.move);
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
                default:
                    MenuInput(c);
                    hud.Tick(cam, dt);
                    return;
            }
            Shader.SetGlobalFloat(harborTime, clock);
            Shader.SetGlobalVector(duelLight, Mode == ScreenMode.Match ? new Vector4(Combat.Center.x, 0, 0, 1) : Vector4.zero);
            if (Mode != ScreenMode.Ship && Mode != ScreenMode.Credits)
                town.Boat.position = dock + Vector3.up * (.04f * Mathf.Sin(clock * 1.74f));
            town.Animate(clock);
            if (Mode == ScreenMode.City || Mode == ScreenMode.Match || Mode == ScreenMode.Talk)
            {
                City.Animate(dt, clock);
                bool fighting = Mode == ScreenMode.Match;
                ink.Draw(dt, hero.Root.position, fighting ? 0 : City.Floor, Combat.Fight, Combat.Center, fighting, Mode == ScreenMode.Talk);
            }
            if (Mode is ScreenMode.City or ScreenMode.Talk or ScreenMode.Match or ScreenMode.Ship) Follow(dt);
            if (Mode == ScreenMode.City)
            {
                string prompt = Contact(Stage) < 0 && City.OnPier ? "Embarcar" : City.Near;
                hud.World(cam, City.Goal(Stage), Mission(Stage), prompt, Place(City.Position.x), Money, City.Pages, dt);
            }
            hud.Tick(cam, dt);
        }

        Vector2 RotateInput(Vector2 move)
        {
            Vector2 right = cam.transform.right.Flat();
            return right * move.x + Vector2.Perpendicular(right) * move.y;
        }

        void Follow(float dt)
        {
            bool fight = Mode == ScreenMode.Match;
            bool sailing = Mode == ScreenMode.Ship;
            float angle = 22.5f, zoom = 4.32f, yaw = 0;
            Vector3 goal = hero.Root.position + Vector3.up * 1.65f;
            if (fight)
            {
                var separation = Combat.Fight.Rival.Position - Combat.Fight.Hero.Position;
                var axis = separation.normalized;
                float depth = Mathf.Abs(axis.y);
                if (depth < .55f) sideOfAction = 0;
                if (depth > .73f && sideOfAction == 0) sideOfAction = -Mathf.Sign(axis.x * axis.y);
                float overlap = Mathf.SmoothStep(0, 1, (depth - .66f) / .32f);
                yaw = sideOfAction * overlap * 23;
                angle = 24.5f + 14f * overlap;
                goal = Combat.Target + Vector3.up * 1.18f;
                zoom = 3.35f + Mathf.Max(0, Combat.Distance - 2.55f) * .35f;
                if (Combat.Fight.Won || Combat.Fight.Lost)
                    zoom = Mathf.Max(2.75f, zoom - .55f);
            }
            else if (sailing)
            {
                goal = town.Boat.position + new Vector3(Mathf.Lerp(-1.45f, 1.45f, seaTime / 3), 2.13f, 0);
                angle = Mathf.Lerp(15, 9, seaTime / 7);
                yaw = -9 + seaTime;
                zoom = 4.66f + seaTime * .19f;
            }
            else if (Mode == ScreenMode.Talk)
            {
                var other = City.Partner;
                angle = 13;
                goal = (other + hero.Root.position) * .5f + Vector3.up * .32f;
                var delta = (other - hero.Root.position).Flat().normalized;
                yaw = Mathf.Clamp(-Mathf.Atan2(delta.y * Mathf.Sign(delta.x), Mathf.Abs(delta.x)) * Mathf.Rad2Deg, -52, 52);
                zoom = 2.39f;
            }
            else
            {
                goal += Vector3.ClampMagnitude(City.Velocity, 6) * .15f;
                goal.y -= City.Position.y * .49f;
                float coast = Mathf.SmoothStep(0, 1, (City.Position.x - 20) / 10);
                goal.x += coast * 1.38f;
                goal.y += coast * .28f;
                angle -= coast * 3;
            }
            zoom *= Mathf.Max(1, 1.39f / cam.aspect);
            if (snap)
            {
                focus = goal; velocity = Vector3.zero;
                pitchSpeed = camSpeed = headingSpeed = 0;
                size = zoom;
                cam.transform.rotation = Quaternion.Euler(angle, yaw, 0);
                snap = false;
            }
            focus = Vector3.SmoothDamp(focus, goal, ref velocity, fight ? .105f : .155f, 1000, dt);
            float pitch = Mathf.SmoothDampAngle(cam.transform.eulerAngles.x, angle, ref pitchSpeed, .24f, 500, dt);
            float heading = Mathf.SmoothDampAngle(cam.transform.eulerAngles.y, yaw, ref headingSpeed, fight ? .20f : .27f, fight ? 96 : 240, dt);
            cam.transform.rotation = Quaternion.Euler(pitch, heading, 0);
            size = Mathf.SmoothDamp(size, zoom - (fight ? Combat.Zoom : 0), ref camSpeed, fight ? .13f : .22f, 200, dt);
            var tremor = shake && fight ? Combat.Impulse : Vector3.zero;
            cam.transform.position = focus + tremor - cam.transform.forward * (size / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * .5f));
        }
    }
}
