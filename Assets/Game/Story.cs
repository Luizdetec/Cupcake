using UnityEngine;

namespace Mare
{
    public enum Chapter { Boat, Enter, Dodge, Blade, Quarter, Semi, Final, Prize, Sailing, Complete }
    public readonly struct Line
    {
        public readonly int Face;
        public readonly string Who, Text;
        public Line(int face, string who, string text)
        {
            Face = face;
            Who = who;
            Text = text;
        }
    }

    public static class Story
    {
        public static string Opponent(int round) => round switch
        {
            1 => "Lila, a Veloz",
            2 => "Balu do Forno",
            3 => "Capitão Bento",
            _ => "Mestra Bruma"
        };

        public static string Match(int round) => round switch
        {
            -1 => "A primeira esquiva",
            0 => "Aula de espada",
            1 => "Quartas de final",
            2 => "Semifinal",
            _ => "Final das Nove Vidas"
        };

        public static string Mission(Chapter step) => step switch
        {
            Chapter.Boat => "Fale com Tito no cais",
            Chapter.Enter => "Inscreva-se com Bento na praça",
            Chapter.Dodge => "Encontre Bruma no pátio",
            Chapter.Blade => "Aprenda a atacar com Bruma",
            Chapter.Quarter => "Volte à praça para as quartas",
            Chapter.Semi => "Dispute a semifinal na praça",
            Chapter.Final => "Enfrente Bento na final",
            Chapter.Prize => "Compre o barco de Tito no cais",
            _ => "Embarque no fim do píer"
        };

        public static string Destination(Chapter step) => Contact(step) switch
        {
            0 => "Tito",
            1 => "Bento",
            2 => "Bruma",
            _ => "Píer"
        };

        public static int Contact(Chapter step) => step switch
        {
            Chapter.Boat or Chapter.Prize => 0,
            Chapter.Dodge or Chapter.Blade => 2,
            Chapter.Sailing or Chapter.Complete => -1,
            _ => 1
        };

        static Line Cupcake(string text, int face = 0) => new(face, "Cupcake", text);
        static Line Bruma(string text) => new(1, "Mestra Bruma", text);
        static Line Captain(string text) => new(2, "Capitão Bento", text);
        static Line Tito(string text) => new(3, "Tito, o barqueiro", text);

        public static Line[] Talk(Chapter step) => step switch
        {
            Chapter.Boat => new[]{
                Cupcake("Quanto pela Sardinha hoje, Tito? Tenho doze coroas e uma bússola que aponta pra padaria."),
                Tito("As mesmas novecentas de ontem. Mas olha o cartaz do torneio, ali na praça. A bolsa da campeã dá certinho."),
                Cupcake("Novecentas! Vou pedir emprestada a caneta da peixaria. A espada eu resolvo depois.",9),
                Tito("Bento cuida das inscrições. Vai logo, antes que bata o sino da soneca.")
            },
            Chapter.Enter => new[]{
                Captain("Nome, escola de esgrima e endereço para entrega do prêmio."),
                Cupcake("Cupcake. Aprendi a me virar na rua. Moro na terceira chaminé depois da peixaria."),
                Captain("Ótimo endereço. Bate sol até as quatro. E a espada?"),
                Cupcake("Eu ia perguntar se vocês emprestam."),
                Captain("Procure a mestra Bruma, depois dos arcos a oeste. Guardo sua vaga até o fim da soneca.")
            },
            Chapter.Dodge => new[]{
                Bruma("Vi você escapar de três peixeiros com um linguado na boca. Quero ver se escapa de mim."),
                Cupcake("Dois peixeiros. O terceiro era o dono do prato.",9),
                Bruma(Controls.UsingPad
                    ? "Solte o analógico e me deixe chegar perto. Quando aparecer AGORA, aperte B uma vez. Quero ver o fio passar raspando."
                    : "Fique parada e me deixe chegar perto. Quando aparecer AGORA, aperte Shift ou clique com o botão direito uma vez.")
            },
            Chapter.Blade => new[]{
                new Line(11,"Mestra Bruma","Nem um bigode a menos. Pegue meu sabre. Chegue perto e os cortes saem sozinhos. Pode continuar se movendo."),
                Bruma(Controls.UsingPad
                    ? "Aperte X logo depois de um corte para emendar a Estocada. Depois de uma esquiva perfeita, X vira contra-ataque."
                    : "Logo depois de um corte, aperte J ou clique com o botão esquerdo para a Estocada. Após uma esquiva perfeita, use o mesmo comando para contra-atacar."),
                Bruma(Controls.UsingPad?"Com a barra cheia, Y faz o Giro de Maré. Quero ver pelo menos uma técnica antes de deixar você entrar no torneio.":"Com a barra cheia, K faz o Giro de Maré. Quero ver pelo menos uma técnica antes de deixar você entrar no torneio.")
            },
            Chapter.Quarter => new[]{
                Captain("Primeiro duelo, contra Lila! A última vez que alguém a viu parada foi quando achou uma caixa do tamanho exato."),
                new Line(4,"Lila, a Veloz","Coube até a cauda. Você também teria ficado lá."),
                Cupcake("Reconheço esses passos. Você vai saltar de lado assim que errar a estocada.",10)
            },
            Chapter.Semi => new[]{
                new Line(5,"Balu do Forno","Tem doze pães no meu forno. Se queimar um, vou descontar do prêmio."),
                Cupcake("O pão da ponta vai queimar. Eu durmo em cima da sua chaminé, Balu."),
                new Line(5,"Balu do Forno","Então já sabe o barulho que eu faço antes de girar. Ouça bem.")
            },
            Chapter.Final => new[]{
                Captain("A final é comigo, Cupcake. O último que me venceu hoje dorme na minha cadeira."),
                Cupcake("E quem foi?"),
                new Line(12,"Capitão Bento","Meu filho de três meses. Em guarda!"),
                Cupcake("O sabre dele cobre a frente inteira. É pelo flanco que eu vou entrar.",10)
            },
            Chapter.Prize => new[]{
                Tito("Novecentas coroas, contadinhas. A Sardinha é sua. Onde quer que eu escreva seu endereço no registro?"),
                Cupcake("Escreve aí. Onde a Sardinha estiver."),
                Tito("Vou escrever a lápis. Nunca se sabe com o vento. Ela te espera na ponta do píer.")
            },
            _ => new[] { Cupcake("Passei a vida inteira vendo os barcos sumirem daqui. Hoje é a minha vez.") }
        };

        public static Line[] Chatter(int person) => person switch
        {
            0 => new[] { Tito("Um marinheiro só precisa de vento, água doce e uma caixa seca pra dormir.") },
            1 => new[] { Captain("O parágrafo nono exige uma pausa se um raio de sol atingir o tapete dos juízes.") },
            2 => new[] { Bruma("Quatro pedaços da carta náutica caíram nos toldos. O quinto foi parar lá no píer. Suba pelos caixotes baixos.") },
            3 => new[] { new Line(6, "Pingo, o padeiro", "A prefeitura mediu a sombra do meu toldo e decidiu que devo duas horas de sol ao vizinho.") },
            4 => new[] { new Line(7, "Dona Nuvem", "A ponte está interditada. Um filhote decidiu tirar uma soneca bem no meio dela.") },
            _ => new[] { new Line(8, "Farofa, o carteiro", "Levei três dias pra entregar uma caixa. Estava muito confortável lá dentro.") }
        };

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
