// Run from the title screen with an empty Editor save slot.
using Mare;
using UnityEngine;
using Mode = Mare.CupcakeGame.ScreenMode;

const string slot = "cupcake.chapter1.v1";
var game = UnityEngine.Object.FindAnyObjectByType<CupcakeGame>();

void Check(bool condition, string reason)
{
    if (!condition) throw new System.InvalidOperationException(reason);
}

Check(Application.isEditor && Application.isPlaying && game != null && game.Mode == Mode.Title,
    "Abra Porto no Editor e pressione Play. Execute o teste na tela de título.");
Check(!PlayerPrefs.HasKey(slot), "Há um jogo salvo no Editor. Teste cancelado para preservar o progresso.");

void Frame(Controls input = default) => game.Advance(input, 1f / 60);
void Use() => Frame(new Controls { use = true });
void Go(float x, float z, bool jump = false)
{
    var target = new Vector2(x, z);
    for (int i = 0; i < 780; i++)
    {
        var diff = target - game.City.Position.Flat();
        if (diff.magnitude < .35f && (!jump || i > 42)) break;
        Frame(new Controls { move = diff.magnitude > .32f ? diff.normalized : Vector2.zero, jump = jump && i == 0 });
    }
    for (int i = 0; i < 16; i++) Frame();
    Check((target - game.City.Position.Flat()).magnitude < .5f, $"Alvo {target}, posição final {game.City.Position}");
}

void Cross(float x)
{
    Go(game.City.Position.x, -.35f);
    Go(x, -.35f);
}

void Talk()
{
    for (int i = 0; i < 1200; i++)
    {
        var delta = (game.City.Goal(game.Stage) - game.City.Position).Flat();
        if (delta.magnitude <= 1.2f) break;
        Frame(new Controls { move = delta.normalized });
    }
    Frame();
    Use();
    Check(game.Mode == Mode.Talk, $"Sem diálogo em {game.Stage}, posição {game.City.Position}");
    for (int i = 0; i < 30 && game.Mode == Mode.Talk; i++) Use();
}

void Win()
{
    Check(game.Mode == Mode.Match, $"Não iniciou o duelo em {game.Stage}");
    for (int i = 0; i < 3000 && game.Mode == Mode.Match; i++)
    {
        var duel = game.Combat.Fight;
        var delta = duel.Rival.Position - duel.Hero.Position;
        bool dodge = duel.Warning && duel.WarningProgress >= .865f && duel.DodgeReady >= 1;
        bool spin = !duel.Warning && duel.Art2Ready >= 1 && delta.magnitude < 2;
        Vector2 move = game.Combat.Rival == Rivals.DodgeLesson || delta.magnitude < .75f ? Vector2.zero : delta.normalized;
        if (dodge) move = Vector2.Perpendicular(delta).normalized;
        Frame(new Controls
        {
            move = move, dodge = dodge, spin = spin,
            thrust = !spin && !duel.Warning && (duel.CounterLeft > 0 || delta.magnitude < 1.35f)
        });
    }
    Check(game.Mode == Mode.Result && game.Combat.Fight.Won, $"Duelo não vencido em {game.Stage}");
    Use();
}

try
{
    // Replay the lesson from the arena without creating campaign progress.
    Frame(new Controls { next = true });
    Use();
    for (int i = 0; i < 4; i++) Frame(new Controls { next = true });
    Use();
    Check(game.Mode == Mode.Match && game.Combat.Rival == Rivals.DodgeLesson, "Aula de esquiva indisponível");
    for (int i = 0; i < 180 && !game.Combat.Fight.DodgeNow; i++) Frame();
    Check(game.Combat.Fight.DodgeNow, "A aula não mostrou a janela de esquiva");
    Frame(new Controls { dodge = true });
    for (int i = 0; i < 120 && game.Mode == Mode.Match; i++) Frame();
    Check(game.Mode == Mode.Result && game.Combat.Fight.Won && !PlayerPrefs.HasKey(slot),
        "Uma esquiva perfeita deveria concluir o treino livre sem gravar a campanha");
    Frame(new Controls { back = true });
    Frame(new Controls { back = true });
    Check(game.Mode == Mode.Title, "A arena não voltou ao menu");
    Frame(new Controls { previous = true });
    Frame(new Controls { next = true });
    Use();
    Check(game.Mode == Mode.City && game.Stage == Chapter.Boat, "Falha ao começar");
    Talk();
    Talk();
    for (int i = 0; i < 5; i++)
    {
        Talk();
        Win();
    }
    Check(game.Stage == Chapter.Prize && game.Money == 912, "Prêmio incorreto");
    Talk();
    Check(game.Stage == Chapter.Sailing && game.Money == 12, "Falha na compra da Sardinha");
    Cross(30);
    Go(30, -3.45f);
    Cross(21.6f);
    Go(21.6f, 1.9f);
    Go(21.6f, 3.46f, true);
    Go(18.7f, 3.43f, true);
    Go(15.6f, 3.58f, true);
    Cross(-12);
    Go(-12, 1.93f);
    Go(-12, 3.32f, true);
    Go(-9.2f, 3.45f, true);
    Cross(-27.8f);
    Go(-27.8f, 1.98f);
    Go(-27.8f, 3.5f, true);
    Go(-24.9f, 3.3f, true);
    Go(-27.8f, 3.5f, true);
    Go(-31.3f, 3.6f, true);
    Check(game.City.Pages == 5, "Carta náutica incompleta");
    Cross(-23);
    Go(-23, 1.45f);
    foreach (int hz in new[] { 30, 60, 120 })
    {
        float dt = 1f / hz;
        var start = new Vector3(-2.8f, 0, -.6f);
        void Run(Vector2 move, int count)
        {
            for (int i = 0; i < count; i++) game.Advance(new Controls { move = move }, dt);
        }
        game.City.Reset(start, 31);
        Run(Vector2.right, 1);
        Check(game.City.Position.x > start.x, $"Arrancada atrasada a {hz} Hz");
        Run(Vector2.right, hz / 10 - 1);
        float fraction = game.City.Velocity.x / Footwork.RunSpeed;
        Check(fraction > .25f && fraction < .5f, $"Arrancada fora da curva a {hz} Hz");
        Run(Vector2.right, hz / 2);
        float release = game.City.Position.x;
        Check(Mathf.Abs(game.City.Velocity.x - Footwork.RunSpeed) < .001f, "Velocidade máxima incorreta");
        Run(Vector2.zero, hz / 4);
        float coast = game.City.Position.x - release;
        Check(coast > .38f && coast < .47f && game.City.Velocity == Vector3.zero, $"Freada a {hz} Hz, {coast}");
        Run(Vector2.left, hz / 2);
        float turn = game.City.Position.x;
        Run(Vector2.right, hz * 2 / 15);
        Check(game.City.Velocity.x > 0 && turn - game.City.Position.x < coast, "A meia-volta não freou a corrida");
        Run(Vector2.right, hz / 2);
        Run(Vector2.up, 1);
        Check(game.City.Velocity.x > 0 && game.City.Velocity.z > 0, "Curva sem inércia");
        game.Advance(new Controls { move = Vector2.left, dodge = true }, dt);
        Check(game.City.Dashing && game.City.Velocity.x < -Footwork.RunSpeed, "A inércia atrasou a esquiva");
        game.City.Reset(start, 31);
        Check(!game.City.Dashing && game.City.Velocity == Vector3.zero, "Impulso residual após reiniciar");
        Run(.4f * Vector2.one.normalized, hz / 2);
        Check(Mathf.Abs(game.City.Velocity.magnitude - .4f * Footwork.RunSpeed) < .001f, "Perdeu o passo analógico");

        game.City.Reset(new Vector3(-23, 0, 1.45f), 31);
        for (int i = 0; i < hz; i++)
        {
            game.Advance(new Controls { move = Vector2.right, jump = i == 0 }, 1f / hz);
            Check(game.City.Velocity.magnitude <= 5.851f, $"Impulso extra ao aterrissar sobre Bruma a {hz} Hz");
        }
        Check(game.City.Position.x > -18.5f && game.City.Position.x < -16, "O salto não terminou atrás de Bruma");
    }
    Cross(30.7f);
    Talk();
    Check(game.Mode == Mode.Ship, "Embarque não iniciado");
    for (int i = 0; i < 690 && game.Mode == Mode.Ship; i++) Frame();
    Check(game.Mode == Mode.Credits && game.Stage == Chapter.Complete, "Créditos ausentes");
    Frame(new Controls { previous = true });
    Use();
    Check(game.Mode == Mode.Title, "Falha ao voltar ao menu");
    Use();
    Check(game.Mode == Mode.City && game.Stage == Chapter.Complete && game.City.Pages == 5, "Retomada incorreta");
    return "Capítulo concluído. Duas aulas, três duelos, prêmio, barco, cinco mapas, saltos a 30/60/120 Hz, créditos e retomada.";
}
finally
{
    PlayerPrefs.DeleteKey(slot);
    PlayerPrefs.Save();
}
