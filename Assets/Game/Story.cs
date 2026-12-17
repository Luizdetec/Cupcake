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
            Chapter.Boat => "Veja o barco de Tito no cais",
            Chapter.Enter => "Inscreva-se com Bento na praça",
            Chapter.Dodge => "Encontre Bruma no pátio",
            Chapter.Blade => "Treine com a espada de Bruma",
            Chapter.Quarter => "Volte à praça para as quartas",
            Chapter.Semi => "Dispute a semifinal na praça",
            Chapter.Final => "Enfrente Bento na final",
            Chapter.Prize => "Compre o barco de Tito no cais",
            _ => "Embarque no fim do píer"
        };

        public static int Contact(Chapter step) => step switch
        {
            Chapter.Boat or Chapter.Prize => 0,
            Chapter.Dodge or Chapter.Blade => 2,
            Chapter.Sailing or Chapter.Complete => -1,
            _ => 1
        };

        static Line Cupcake(string text) => new(0, "Cupcake", text);
        static Line Bruma(string text) => new(1, "Mestra Bruma", text);
        static Line Captain(string text) => new(2, "Capitão Bento", text);
        static Line Tito(string text) => new(3, "Tito, o barqueiro", text);

        public static Line[] Talk(Chapter step) => step switch
        {
            Chapter.Boat => new[]{
                Cupcake("Quanto pela Sardinha hoje, Tito? Tenho doze coroas e uma bússola que aponta pra padaria."),
                Tito("As mesmas novecentas de ontem. Mas olha o cartaz do torneio, ali na praça. A bolsa da campeã dá certinho."),
                Cupcake("Novecentas? E eu aqui contando moeda debaixo das mesas há três verões."),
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
                Cupcake("Dois peixeiros. O terceiro era o dono do prato."),
                Bruma("Fique no alcance do meu golpe. Quando o aviso ficar dourado, esquive com Espaço. Quero ver o fio passar raspando.")
            },
            Chapter.Blade => new[]{
                Bruma("Nem um bigode a menos. Pegue meu sabre. Aproxime-se e deixe os cortes saírem no ritmo dos seus passos."),
                Bruma("Logo depois de acertar um corte, aperte J para emendar uma estocada. Depois de uma esquiva perfeita, J vira contra-ataque."),
                Bruma("Acertos carregam o Giro de Maré. Quando a barra encher, use K perto de mim. E trate de devolver o sabre inteiro.")
            },
            Chapter.Quarter => new[]{
                Captain("Primeiro duelo, contra Lila! A última vez que alguém a viu parada foi quando achou uma caixa do tamanho exato."),
                Cupcake("Vou sair da linha da estocada e encurtar a distância com J.")
            },
            Chapter.Semi => new[]{
                Captain("Balu largou uma fornada de pães para vir à semifinal. Atenção ao sabre pesado e ao golpe circular."),
                Cupcake("Se eu sair cedo demais, perco a chance de contra-atacar. Vou esperar o brilho dourado.")
            },
            Chapter.Final => new[]{
                Captain("A final é comigo, Cupcake. O último que me venceu hoje dorme na minha cadeira."),
                Cupcake("E quem foi?"),
                Captain("Meu filho de três meses. Em guarda!"),
                Cupcake("A guarda dele segura os cortes simples. Vou emendar técnicas logo depois dos acertos.")
            },
            Chapter.Prize => new[]{
                Tito("Novecentas coroas, contadinhas. A Sardinha é sua. Onde quer que eu escreva seu endereço no registro?"),
                Cupcake("Escreve aí. Onde a Sardinha estiver."),
                Tito("Que sorte. A maré está virando. Ela te espera na ponta do píer.")
            },
            _ => new[] { Cupcake("Passei a vida inteira vendo os barcos sumirem daqui. Hoje é a minha vez.") }
        };

        public static Line[] Chatter(int person) => person switch
        {
            0 => new[] { Tito("Um marinheiro só precisa de vento, água doce e uma caixa seca pra dormir.") },
            1 => new[] { Captain("O parágrafo nono exige uma pausa se um raio de sol atingir o tapete dos juízes.") },
            2 => new[] { Bruma("Até a guarda treina em cima dos telhados. Pule com F e procure os cinco pedaços do mapa.") },
            3 => new[] { new Line(3, "Pingo, o padeiro", "A prefeitura mediu a sombra do meu toldo e decidiu que devo duas horas de sol ao vizinho.") },
            4 => new[] { new Line(1, "Dona Nuvem", "A ponte está interditada. Um filhote decidiu tirar uma soneca bem no meio dela.") },
            _ => new[] { new Line(3, "Farofa, o carteiro", "Levei três dias pra entregar uma caixa. Estava muito confortável lá dentro.") }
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
