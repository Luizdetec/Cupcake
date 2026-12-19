// Run from the title with "unity command script eval --file Checks/Juice.cs".
using Mare;
using UnityEngine;
using Mode = Mare.CupcakeGame.ScreenMode;

var game = Object.FindAnyObjectByType<CupcakeGame>();
void Check(bool ok, string reason)
{
    if (!ok) throw new System.InvalidOperationException(reason);
}
Check(Application.isEditor && Application.isPlaying && game && game.Mode == Mode.Title,
    "Execute na tela de título do Editor.");
Check(PlayerPrefs.GetInt("autoAim", 0) == 0, "Este teste exige a mira manual no Editor.");

float dt = 1f / 60;
void Frame(Controls input = default) => game.Advance(input, dt);
void Pick(int index)
{
    for (int i = 0; i < index; i++) Frame(new Controls { next = true });
    Frame(new Controls { use = true });
}
void Back() => Frame(new Controls { back = true });
Vector2 ClickCue(string message, bool pressKey = false)
{
    Canvas.ForceUpdateCanvases();
    var cue = GameObject.Find("Comando");
    Check(cue && System.Array.Exists(cue.GetComponentsInChildren<TMPro.TextMeshProUGUI>(), x => x.text == message),
        $"Aviso ausente: {message}");
    var pointer = RectTransformUtility.WorldToScreenPoint(null, cue.transform.position);
    Frame(new Controls { mouseAim = true, pointer = pointer, click = true, thrust = pressKey });
    return pointer;
}

var combat = game.Combat;
var settings = game.Settings;
bool contrast = settings.HighContrast, reduced = settings.ReduceMotion, flashes = settings.ReduceFlashes;
settings.Persist = false;
try
{
    Pick(2);
    Pick(2);
    Check(game.Mode == Mode.Accessibility, "Acessibilidade ausente na capa");
    Back();
    Back();
    Check(game.Mode == Mode.Title, "Voltar não retornou à capa");
    foreach (int rate in new[] { 30, 60, 120 })
    foreach (bool quiet in new[] { false, true })
    {
        dt = 1f / rate;
        settings.HighContrast = settings.ReduceMotion = settings.ReduceFlashes = quiet;
        Pick(1);
        Pick(2);
        Check(game.Mode == Mode.Match && combat.Rival == Rivals.Bento, "Falha ao abrir a arena de Bento");
        var duel = combat.Fight;
        for (int i = 0; i < rate * 4 && !duel.DodgeNow; i++) Frame();
        Check(duel.DodgeNow && duel.Combo == 0, "Janela de esquiva ausente");
        var point = ClickCue("AGORA");
        for (int i = 0; i < rate && duel.CounterLeft == 0; i++)
            Frame(new Controls { mouseAim = true, pointer = point });
        Check(duel.CounterLeft > 0 && duel.Hero.Hp == duel.Hero.MaxHp, "A esquiva não foi perfeita");
        Back();
        Pick(2);
        Pick(2);
        Check(game.Mode == Mode.Accessibility, "Acessibilidade ausente na pausa");
        float timer = duel.CounterFraction;
        Back();
        Back();
        Back();
        Check(game.Mode == Mode.Match && timer == duel.CounterFraction, "A pausa gastou o contra-ataque");
        point = ClickCue("Contra-ataque");
        for (int i = 0; i < rate && duel.Combo == 0; i++)
            Frame(new Controls { mouseAim = true, pointer = point });
        Check(duel.Rival.MaxHp - duel.Rival.Hp == 27 && duel.Combo == 1 && !duel.Aiming,
            $"O cursor parado no aviso desviou o contra-ataque a {rate} Hz");
        Check(!quiet || (combat.Focus == 0 && combat.Impulse == Vector3.zero), "Efeito de câmera residual");
        for (int i = 0; i < rate / 4; i++)
            Frame(new Controls { mouseAim = true, pointer = point + Vector2.left * 85 });
        Check(duel.Aiming, "Mover o mouse não reativou a mira manual");
        Back();
        Pick(4);
        Check(game.Mode == Mode.Title, "O duelo não voltou à capa");
    }
    dt = 1f / 60;
    Pick(1);
    Pick(2);
    var bento = combat.Fight;
    for (int i = 0; i < 200 && !bento.DodgeNow; i++) Frame();
    var cursor = ClickCue("AGORA", true);
    for (int i = 0; i < 54 && bento.Combo == 0; i++) Frame(new Controls { mouseAim = true, pointer = cursor });
    Check(bento.Rival.MaxHp - bento.Rival.Hp == 27, "O clique na esquiva apagou a tecla de ataque simultânea");
    Back();
    Pick(1);
    Frame(new Controls { pointer = new Vector2(615, 345), click = true });
    Check(combat.Fight.Hero.Action == Act.Thrust, "Clique direto na arena não iniciou a Estocada");
    Back();
    Pick(4);
    return "Avisos clicáveis, pausa, acessibilidade, contra-ataque e retomada da mira a 30, 60 e 120 Hz. Cliques diretos e simultâneos com J.";
}
finally
{
    settings.HighContrast = contrast;
    settings.ReduceMotion = reduced;
    settings.ReduceFlashes = flashes;
    settings.Persist = true;
}
