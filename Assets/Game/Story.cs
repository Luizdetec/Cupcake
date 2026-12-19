using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mare
{
    // Saves store a chapter as its number: never reorder or renumber.
    public enum Chapter { Boat, Enter, Dodge, Blade, Quarter, Semi, Final, Prize, Sailing, Complete }
    public enum Person { Tito, Bento, Bruma, Pingo, Nuvem, Farofa }
    public readonly struct Line
    {
        public readonly int Face;
        public readonly string Who, Text;
        public readonly bool ByHero;
        public Line(int face, string who, string text, bool byHero = false)
        {
            Face = face;
            Who = who;
            Text = text;
            ByHero = byHero;
        }
    }

    public class Landmark
    {
        public string Name, Prompt;
        public Vector3 Position;
        // Height of the goal marker above the position.
        public float Marker = 2.48f;
    }

    public sealed class Neighbor : Landmark
    {
        public Cat Cat;
        public Line[] Chatter;
    }

    public sealed class Step
    {
        public string Mission;
        public string Banner;
        public Landmark Goal;
        // Built when the conversation starts, so key names follow the device in use.
        public Func<Line[]> Talk;
        public Vector3 Spawn;
        public Rival Duel;
        public string Victory;
        public string Notice;
        public int Money = 12;
        public bool WalkHint;
    }

    public static class Story
    {
        const string Tournament = "O TORNEIO DAS NOVE VIDAS";

        static Line Cupcake(string text, int face = 0) => new(face, "Cupcake", text, true);
        static Line Bruma(string text) => new(1, "Mestra Bruma", text);
        static Line Captain(string text) => new(2, "Capitão Bento", text);
        static Line Tito(string text) => new(3, "Tito, o barqueiro", text);

        public static readonly Landmark Pier = new()
        {
            Name = "Píer", Prompt = "Embarcar", Position = new Vector3(31, 0, 0), Marker = 1.05f
        };

        public static readonly Dictionary<Person, Neighbor> Townsfolk = Complete(new Dictionary<Person, Neighbor>
        {
            [Person.Tito] = new()
            {
                Name = "Tito", Prompt = "Falar com Tito", Position = new Vector3(27.6f, 0, 1.35f), Cat = Cat.Tito,
                Chatter = new[] { Tito("Um marinheiro só precisa de vento, água doce e uma caixa seca pra dormir.") }
            },
            [Person.Bento] = new()
            {
                Name = "Bento", Prompt = "Falar com Bento", Position = new Vector3(5.6f, 0, 1.4f), Cat = Cat.Bento,
                Chatter = new[] { Captain("O parágrafo nono exige uma pausa se um raio de sol atingir o tapete dos juízes.") }
            },
            [Person.Bruma] = new()
            {
                Name = "Bruma", Prompt = "Falar com Bruma", Position = new Vector3(-19, 0, 1.45f), Cat = Cat.Bruma,
                Chatter = new[] { Bruma("Quatro pedaços da carta náutica caíram nos toldos. O quinto foi parar lá no píer. Suba pelos caixotes baixos.") }
            },
            [Person.Pingo] = new()
            {
                Name = "Pingo", Prompt = "Falar com Pingo", Position = new Vector3(-31, 0, .6f), Cat = Cat.Pingo,
                Chatter = new[] { new Line(6, "Pingo, o padeiro", "A prefeitura mediu a sombra do meu toldo e decidiu que devo duas horas de sol ao vizinho.") }
            },
            [Person.Nuvem] = new()
            {
                Name = "Dona Nuvem", Prompt = "Falar com Dona Nuvem", Position = new Vector3(13, 0, -2), Cat = Cat.Nuvem,
                Chatter = new[] { new Line(7, "Dona Nuvem", "A ponte está interditada. Um filhote decidiu tirar uma soneca bem no meio dela.") }
            },
            [Person.Farofa] = new()
            {
                Name = "Farofa", Prompt = "Falar com Farofa", Position = new Vector3(-10, 0, -1.8f), Cat = Cat.Farofa,
                Chatter = new[] { new Line(8, "Farofa, o carteiro", "Levei três dias pra entregar uma caixa. Estava muito confortável lá dentro.") }
            }
        });

        // After the credits the chapter stays at the pier, ready to sail again.
        static readonly Step Embark = new()
        {
            Mission = "Embarque no fim do píer", Banner = "A SARDINHA", Goal = Pier,
            Spawn = new Vector3(28, 0, .2f),
            Talk = () => new[] { Cupcake("Passei a vida inteira vendo os barcos sumirem daqui. Hoje é a minha vez.") }
        };

        static readonly Dictionary<Chapter, Step> steps = Complete(new Dictionary<Chapter, Step>
        {
            [Chapter.Boat] = new()
            {
                Mission = "Fale com Tito no cais", Banner = Tournament, Goal = Townsfolk[Person.Tito],
                Spawn = new Vector3(22, 0, -1), WalkHint = true,
                Talk = () => new[]{
                    Cupcake("Quanto pela Sardinha hoje, Tito? Tenho doze coroas e uma bússola que aponta pra padaria."),
                    Tito("As mesmas novecentas de ontem. Mas olha o cartaz do torneio, ali na praça. A bolsa da campeã dá certinho."),
                    Cupcake("Novecentas! Vou pedir emprestada a caneta da peixaria. A espada eu resolvo depois.",9),
                    Tito("Bento cuida das inscrições. Vai logo, antes que bata o sino da soneca.")
                }
            },
            [Chapter.Enter] = new()
            {
                Mission = "Inscreva-se com Bento na praça", Banner = Tournament, Goal = Townsfolk[Person.Bento],
                Spawn = new Vector3(3, 0, .4f),
                Talk = () => new[]{
                    Captain("Nome, escola de esgrima e endereço para entrega do prêmio."),
                    Cupcake("Cupcake. Aprendi a me virar na rua. Moro na terceira chaminé depois da peixaria."),
                    Captain("Ótimo endereço. Bate sol até as quatro. E a espada?"),
                    Cupcake("Eu ia perguntar se vocês emprestam."),
                    Captain("Procure a mestra Bruma, depois dos arcos a oeste. Guardo sua vaga até o fim da soneca.")
                }
            },
            [Chapter.Dodge] = new()
            {
                Mission = "Encontre Bruma no pátio", Banner = Tournament, Goal = Townsfolk[Person.Bruma],
                Spawn = new Vector3(-16, 0, .3f), Duel = Rivals.DodgeLesson,
                Victory = "Bruma entrega seu sabre de treino. Fale com ela para aprender os primeiros cortes.",
                Talk = () => new[]{
                    Bruma("Vi você escapar de três peixeiros com um linguado na boca. Quero ver se escapa de mim."),
                    Cupcake("Dois peixeiros. O terceiro era o dono do prato.",9),
                    Bruma(Controls.UsingPad
                        ? "Solte o analógico e me deixe chegar perto. Quando aparecer AGORA, aperte B uma vez. Quero ver o fio passar raspando."
                        : "Fique parada e me deixe chegar perto. Quando aparecer AGORA, aperte Shift ou clique com o botão direito uma vez.")
                }
            },
            [Chapter.Blade] = new()
            {
                Mission = "Aprenda a atacar com Bruma", Banner = Tournament, Goal = Townsfolk[Person.Bruma],
                Spawn = new Vector3(-16, 0, .3f), Duel = Rivals.BladeLesson,
                Victory = "Você aprendeu os cortes automáticos, a Estocada e o Giro de Maré. Bento espera na praça.",
                Talk = () => new[]{
                    new Line(11,"Mestra Bruma","Nem um bigode a menos. Pegue meu sabre. Chegue perto e os cortes saem sozinhos. Pode continuar se movendo."),
                    Bruma(Controls.UsingPad
                        ? "Aperte X logo depois de um corte para emendar a Estocada. Depois de uma esquiva perfeita, X vira contra-ataque."
                        : "Logo depois de um corte, aperte J ou clique com o botão esquerdo para a Estocada. Após uma esquiva perfeita, use o mesmo comando para contra-atacar."),
                    Bruma(Controls.UsingPad?"Com a barra cheia, Y faz o Giro de Maré. Quero ver pelo menos uma técnica antes de deixar você entrar no torneio.":"Com a barra cheia, K faz o Giro de Maré. Quero ver pelo menos uma técnica antes de deixar você entrar no torneio.")
                }
            },
            [Chapter.Quarter] = new()
            {
                Mission = "Volte à praça para as quartas", Banner = Tournament, Goal = Townsfolk[Person.Bento],
                Spawn = new Vector3(3, 0, .4f), Duel = Rivals.Lila,
                Victory = "Lila pede uma revanche para depois da soneca. Balu, o padeiro, já está na praça.",
                Talk = () => new[]{
                    Captain("Primeiro duelo, contra Lila! A última vez que alguém a viu parada foi quando achou uma caixa do tamanho exato."),
                    new Line(4,"Lila, a Veloz","Coube até a cauda. Você também teria ficado lá."),
                    Cupcake("Reconheço esses passos. Você vai saltar de lado assim que errar a estocada.",10)
                }
            },
            [Chapter.Semi] = new()
            {
                Mission = "Dispute a semifinal na praça", Banner = Tournament, Goal = Townsfolk[Person.Bento],
                Spawn = new Vector3(3, 0, .4f), Duel = Rivals.Balu,
                Victory = "A praça inteira mia seu nome. Bento desce da tribuna e desembainha o sabre.",
                Talk = () => new[]{
                    new Line(5,"Balu do Forno","Tem doze pães no meu forno. Se queimar um, vou descontar do prêmio."),
                    Cupcake("O pão da ponta vai queimar. Eu durmo em cima da sua chaminé, Balu."),
                    new Line(5,"Balu do Forno","Então já sabe o barulho que eu faço antes de girar. Ouça bem.")
                }
            },
            [Chapter.Final] = new()
            {
                Mission = "Enfrente Bento na final", Banner = Tournament, Goal = Townsfolk[Person.Bento],
                Spawn = new Vector3(3, 0, .4f), Duel = Rivals.Bento,
                Victory = "Campeã das Nove Vidas! Você recebeu 900 coroas. Já pode comprar a Sardinha.",
                Talk = () => new[]{
                    Captain("A final é comigo, Cupcake. O último que me venceu hoje dorme na minha cadeira."),
                    Cupcake("E quem foi?"),
                    new Line(12,"Capitão Bento","Meu filho de três meses. Em guarda!"),
                    Cupcake("O sabre dele cobre a frente inteira. É pelo flanco que eu vou entrar.",10)
                }
            },
            [Chapter.Prize] = new()
            {
                Mission = "Compre o barco de Tito no cais", Banner = Tournament, Goal = Townsfolk[Person.Tito],
                Spawn = new Vector3(6, 0, -.7f), Money = 912, Notice = "A Sardinha é sua!",
                Talk = () => new[]{
                    Tito("Novecentas coroas, contadinhas. A Sardinha é sua. Onde quer que eu escreva seu endereço no registro?"),
                    Cupcake("Escreve aí. Onde a Sardinha estiver."),
                    Tito("Vou escrever a lápis. Nunca se sabe com o vento. Ela te espera na ponta do píer.")
                }
            },
            [Chapter.Sailing] = Embark,
            [Chapter.Complete] = Embark
        });

        public static Step At(Chapter chapter) => steps[chapter];

        static Dictionary<K, T> Complete<K, T>(Dictionary<K, T> table) where K : struct, Enum
        {
            foreach (K key in Enum.GetValues(typeof(K)))
                if (!table.ContainsKey(key))
                    throw new InvalidOperationException($"Story.cs não descreve {typeof(K).Name}.{key}.");
            return table;
        }

        public static string Place(float x) => x switch
        {
            < -26 => "Rua do Forno",
            < -11 => "Pátio das Patas",
            < 8 => "Praça das Nove Vidas",
            < 22 => "Mercado do Sol",
            _ => "Cais da Sardinha"
        };
    }
}
