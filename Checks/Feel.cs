// Quality of life and game feel, as a player sees, hears and feels them. One section per promise; fails with every section that breaks its promise.
// Run from the title screen with an empty Editor save slot: "unity command script eval --file Checks/Feel.cs".
using Mare;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mode = Mare.CupcakeGame.ScreenMode;
using Object = UnityEngine.Object;

const string slot = "cupcake.chapter1.v1";
// Letters still to be typed are drawn in this see-through colour.
const string unseen = "<color=#00000000>";
const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
var game = Object.FindAnyObjectByType<CupcakeGame>();
void Check(bool ok, string reason)
{
    if (!ok) throw new InvalidOperationException(reason);
}
Check(Application.isEditor && Application.isPlaying && game && game.Mode == Mode.Title,
    "Execute na tela de título do Editor.");
Check(!PlayerPrefs.HasKey(slot), "Há um jogo salvo no Editor. Teste cancelado para preservar o progresso.");

var settings = game.Settings;
var device = typeof(Controls).GetProperty("UsingPad");
var progress = typeof(CupcakeGame).GetField("progress", hidden).GetValue(game);
var stage = progress.GetType().GetProperty("Stage");
var voices = game.GetComponentsInChildren<AudioSource>().Where(v => !v.loop).ToArray();
float dt = 1f / 60;
void Frame(Controls input = default) => game.Advance(input, dt);
void Use() => Frame(new Controls { use = true });
void Back() => Frame(new Controls { back = true });
void Pick(int index)
{
    for (int i = 0; i < index; i++) Frame(new Controls { next = true });
    Use();
}
Text[] Labels(string layer)
{
    Canvas.ForceUpdateCanvases();
    var root = GameObject.Find(layer);
    return root ? root.GetComponentsInChildren<Text>() : new Text[0];
}
// The rows of the open menu, top to bottom. The lit row is drawn in navy on the gold ribbon.
Text[] Rows() => GameObject.Find("Menu").transform.Cast<Transform>()
    .Where(row => row.name == "Escolha" && row.gameObject.activeSelf)
    .Select(row => row.GetComponentInChildren<Text>()).ToArray();
int Lit() => Array.FindIndex(Rows(), row => row.color == Ink.Navy);
// What one frame of input sets off, as the player hears it.
(string clip, float pitch, float volume)[] Heard(Controls input = default)
{
    foreach (var v in voices) v.Stop();
    Frame(input);
    return voices.Where(v => v.isPlaying).Select(v => (v.clip.name, v.pitch, v.volume)).ToArray();
}
float Buzz() => game.Rumble.Low + game.Rumble.High;
void Duel(int index = 2)
{
    Pick(1);
    Pick(index);
    Check(game.Mode == Mode.Match && game.Combat.Rival == (index == 0 ? Rivals.Lila : Rivals.Bento), "Falha ao abrir o duelo da arena");
}
void Start()
{
    Pick(0);
    Check(game.Mode == Mode.City && game.Stage == Chapter.Boat, "Falha ao começar");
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
}

// 1. Esc on the title has nothing to go back to, so it must not sound like it did something.
void QuietTitle()
{
    var heard = Heard(new Controls { back = true });
    Check(game.Mode == Mode.Title && heard.Length == 0, $"Esc na capa tocou {heard.Length} som(ns) sem fazer nada");
}

// 2. The title offers Sair last, only where the game can close itself.
void QuitOnTitle()
{
    Check(Rows().All(row => row.text != "Sair"), "A capa oferece Sair onde o jogo não consegue fechar");
    game.CanQuit = true;
    Pick(2);
    Back();
    Check(Rows().Last().text == "Sair", $"Com saída possível, o último item da capa é {Rows().Last().text}, não Sair");
}

// 3. Left lowers and right raises a volume, and neither wraps. The preview sounds at the new volume. Confirm still steps up.
void VolumeSteps()
{
    Pick(2);
    Check(game.Mode == Mode.Options, "Opções ausentes na capa");
    settings.Music = 10;
    Frame(new Controls { right = true });
    Check(settings.Music == 10, $"→ na música no máximo foi para {settings.Music * 10}%");
    Frame(new Controls { left = true });
    Check(settings.Music == 8, $"← na música em 100% deixou {settings.Music * 10}%");
    settings.Music = 0;
    Frame(new Controls { left = true });
    Check(settings.Music == 0, $"← na música mudo foi para {settings.Music * 10}%");
    Frame(new Controls { next = true });
    settings.Effects = 4;
    var up = Heard(new Controls { right = true });
    Check(settings.Effects == 6, $"→ nos efeitos em 40% deixou {settings.Effects * 10}%");
    var down = Heard(new Controls { left = true });
    Check(settings.Effects == 4, $"← nos efeitos em 60% deixou {settings.Effects * 10}%");
    Check(up.Length == 1 && down.Length == 1 && Mathf.Abs(up[0].volume / down[0].volume - 1.5f) < .01f,
        $"A prévia não soou no volume novo: subir para 60% tocou a {up.FirstOrDefault().volume:F3}, descer para 40% a {down.FirstOrDefault().volume:F3}");
    Use();
    Check(settings.Effects == 6, $"Confirmar nos efeitos em 40% deixou {settings.Effects * 10}%");
}

// 4. A held direction steps once, waits a moment, then repeats.
void HeldRepeats()
{
    Pick(2);
    var down = new Controls { move = Vector2.down };
    Frame(new Controls { next = true, move = Vector2.down });
    Check(Lit() == 1, "↓ não desceu uma linha");
    int steps = 0, lit = Lit();
    for (int i = 0; i < 18; i++)
    {
        Frame(down);
        if (Lit() != lit) { steps++; lit = Lit(); }
    }
    Check(steps == 0, $"Segurar ↓ repetiu {steps} vez(es) antes de 0,3 s");
    for (int i = 0; i < 24; i++)
    {
        Frame(down);
        if (Lit() != lit) { steps++; lit = Lit(); }
    }
    Check(steps >= 3, $"Segurar ↓ por 0,7 s repetiu só {steps} vez(es)");
}

// 5. Left turns a switch off and right turns it on, without flipping past the end. Options has Tela cheia after Acessibilidade.
void Switches()
{
    Pick(2);
    Check(Rows().Length == 5 && Rows()[3].text.StartsWith("Tela cheia"),
        $"Opções sem Tela cheia depois de Acessibilidade: {string.Join(" | ", Rows().Select(row => row.text))}");
    bool screen = settings.Fullscreen;
    for (int i = 0; i < 3; i++) Frame(new Controls { next = true });
    Frame(new Controls { right = true });
    Frame(new Controls { right = true });
    Check(settings.Fullscreen && Rows()[3].text.EndsWith("Sim"), "→ duas vezes em Tela cheia não deixou Sim");
    Frame(new Controls { left = true });
    Check(!settings.Fullscreen && Rows()[3].text.EndsWith("Não"), "← em Tela cheia não deixou Não");
    settings.Fullscreen = screen;
    Frame(new Controls { next = true });
    Frame(new Controls { next = true });
    Pick(2);
    Check(game.Mode == Mode.Accessibility, "Acessibilidade ausente nas Opções");
    bool contrast = settings.HighContrast;
    settings.HighContrast = false;
    Frame(new Controls { left = true });
    Check(!settings.HighContrast, "← em Alto contraste desligado ligou a opção");
    Frame(new Controls { right = true });
    Check(settings.HighContrast, "→ em Alto contraste não ligou a opção");
    settings.HighContrast = contrast;
}

// 6. Moving, confirming and going back in a menu sound different from each other.
void MenuVoices()
{
    var move = Heard(new Controls { next = true });
    var confirm = Heard(new Controls { use = true });
    Check(game.Mode == Mode.Sparring, "Confirmar Arena livre não abriu a arena");
    var back = Heard(new Controls { back = true });
    Check(game.Mode == Mode.Title, "Voltar da arena não abriu a capa");
    var voicesHeard = new[] { move, confirm, back };
    Check(voicesHeard.All(v => v.Length == 1), "Mover, confirmar ou voltar não tocou exatamente um som");
    var sounds = voicesHeard.Select(v => (v[0].pitch, v[0].volume)).ToArray();
    Check(sounds.Distinct().Count() == 3,
        $"Mover {sounds[0]}, confirmar {sounds[1]} e voltar {sounds[2]} soam iguais");
}

// 7. On a gamepad B goes back in menus and still dodges in a duel. On the keyboard Shift does not go back.
void BackOnB()
{
    Pick(2);
    Frame(new Controls { dodge = true });
    Check(game.Mode == Mode.Options, "Shift no teclado saiu das Opções");
    device.SetValue(null, true);
    Frame();
    Check(Labels("Menu").Any(t => t.text.Contains("B    Voltar")), "A ajuda do menu no controle não diz que B volta");
    Frame(new Controls { dodge = true });
    Check(game.Mode == Mode.Title, "B no controle não voltou das Opções");
    Duel();
    Frame(new Controls { dodge = true });
    Check(game.Mode == Mode.Match && game.Combat.Fight.Hero.Action == Act.Dodge, $"B no duelo virou {game.Mode}, {game.Combat.Fight.Hero.Action}");
}

// 8. A gamepad buzzes lightly on a perfect dodge and harder on a strong hit, never with reduced motion, after a pause or on the keyboard.
void Rumble()
{
    float Perfect()
    {
        var fight = game.Combat.Fight;
        for (int i = 0; i < 600 && !fight.DodgeNow; i++) Frame();
        Check(fight.DodgeNow, "Janela de esquiva ausente");
        Frame(new Controls { dodge = true });
        for (int i = 0; i < 60 && fight.CounterLeft == 0; i++) Frame();
        Check(fight.CounterLeft > 0, "A esquiva não foi perfeita");
        return Buzz();
    }
    float Counter()
    {
        var fight = game.Combat.Fight;
        float peak = 0;
        for (int i = 0; i < 60 && fight.Combo == 0; i++) { Frame(new Controls { thrust = fight.CounterLeft > 0 }); peak = Mathf.Max(peak, Buzz()); }
        Check(fight.Combo > 0, "O contra-ataque não acertou");
        return Mathf.Max(peak, Buzz());
    }
    device.SetValue(null, true);
    Duel();
    float graze = Perfect();
    Check(graze > 0, "A esquiva perfeita não vibrou o controle");
    float strike = Counter();
    Check(strike > graze, $"O contra-ataque vibrou {strike:F2}, não mais que a esquiva perfeita ({graze:F2})");
    Back();
    Check(game.Mode == Mode.Pause && Buzz() == 0, $"O controle seguiu vibrando na pausa ({Buzz():F2})");
    settings.ReduceMotion = true;
    Pick(1);
    Check(Perfect() == 0 && Counter() == 0, "Com movimento reduzido, o controle vibrou");
    settings.ReduceMotion = false;
    Back();
    Pick(1);
    device.SetValue(null, false);
    Check(Perfect() == 0 && Counter() == 0, "Com o teclado em uso, o controle vibrou");
}

// 9. Below a quarter of her health the music is muffled, and it clears as soon as the duel ends. Lila's light cuts pass through that band.
void LowHealth()
{
    var filter = game.GetComponent<AudioLowPassFilter>();
    bool Muffled() => filter && filter.enabled && filter.cutoffFrequency < 2000;
    Duel(0);
    var fight = game.Combat.Fight;
    for (int i = 0; i < 30; i++) Frame();
    Check(!Muffled(), "A música está abafada com a vida cheia");
    bool seenLow = false;
    for (int i = 0; i < 60 * 120 && !fight.Lost; i++)
    {
        int hp = fight.Hero.Hp;
        Frame();
        if (fight.Hero.Hp != hp || fight.Lost) continue;
        bool low = hp * 4 < fight.Hero.MaxHp;
        if (low && !seenLow)
        {
            seenLow = true;
            for (int k = 0; k < 20 && fight.Hero.Hp == hp; k++) Frame();
            Check(fight.Hero.Hp != hp || Muffled(), $"Com {hp}/{fight.Hero.MaxHp} de vida, a música não abafou");
        }
        else if (!low && i % 30 == 29) Check(!Muffled(), $"Com {hp}/{fight.Hero.MaxHp} de vida, a música está abafada");
    }
    Check(seenLow && fight.Lost, "Cupcake parada diante de Lila não passou por menos de um quarto da vida até perder");
    for (int i = 0; i < 20; i++) Frame();
    Check(!Muffled(), "A música continuou abafada depois do duelo");
}

// 10. A line types itself on. The first confirm completes it and the next one moves on. With reduced motion it appears at once.
void Typing()
{
    string Plain(string text) => text.Replace(unseen, "").Replace("</color>", "");
    string Shown(Text t) => t.text.Split(new[] { unseen }, StringSplitOptions.None)[0];
    var lines = Story.At(Chapter.Boat).Talk.Select(line => line.Text.Text).ToArray();
    Start();
    Talk();
    var words = Labels("Conversas").FirstOrDefault(t => Plain(t.text) == lines[0]);
    Check(words, "A primeira fala de Tito não está na caixa de diálogo");
    for (int i = 0; i < 4; i++) Frame();
    string partial = Shown(words);
    Check(partial.Length > 0 && partial.Length < lines[0].Length && lines[0].StartsWith(partial),
        $"Quatro quadros depois, a fala mostra {partial.Length} de {lines[0].Length} letras");
    Check(Labels("Conversas").Any(t => t.text.Contains("Sair")), "A dica da conversa não diz como sair");
    int blips = Enumerable.Range(0, 8).Sum(_ => Heard().Count(h => h.clip == "click"));
    Check(blips > 0, "A fala se escreve sem nenhum som");
    Use();
    Check(Shown(words) == lines[0], "O primeiro Enter não completou a fala");
    Use();
    Check(Plain(words.text) == lines[1], "O segundo Enter não passou para a fala seguinte");
    settings.ReduceMotion = true;
    Frame();
    Use();
    Check(Shown(words) == lines[2], "Com movimento reduzido, a fala nova não apareceu inteira");
    settings.ReduceMotion = false;
    Check(Heard(new Controls { back = true }).Any(h => h.clip == "click") && game.Mode == Mode.City, "Fechar a conversa não soou");
    Check(Heard(new Controls { back = true }).Any(h => h.clip == "click") && game.Mode == Mode.Pause, "Pausar não soou");
}

// 11. Each chart piece rings a step higher than the one before.
void RisingCharts()
{
    var charts = (Transform[])typeof(Promenade).GetField("charts", hidden).GetValue(game.City);
    var pier = charts[Progress.Pieces - 1].position;
    Start();
    var pitches = new List<float>();
    for (int k = 0; k < Progress.Pieces; k++)
    {
        game.City.Reset(new Vector3(pier.x, 0, pier.z), (1 << k) - 1);
        var ring = Heard().Where(h => h.clip == "pickup").ToArray();
        Check(ring.Length == 1, $"O pedaço {k + 1} tocou {ring.Length} som(ns) de coleta");
        pitches.Add(ring[0].pitch);
    }
    Check(pitches.Zip(pitches.Skip(1), (a, b) => b > a).All(x => x), $"Tons dos pedaços: {string.Join(", ", pitches.Select(p => p.ToString("F3")))}");
}

// 12. The prize counts up in the purse instead of jumping from 12 to 912.
void PurseCounts()
{
    Start();
    for (int i = 0; i < 30; i++) Frame();
    var purse = Labels("Porto").FirstOrDefault(t => t.text == "12");
    Check(purse, "A bolsa não mostra 12 coroas no começo");
    stage.SetValue(progress, Chapter.Prize);
    var seen = new List<int>();
    int ticks = 0;
    for (int i = 0; i < 180; i++)
    {
        ticks += Heard().Count(h => h.clip == "plink");
        seen.Add(int.Parse(purse.text));
    }
    Check(seen.Any(v => v > 12 && v < 912), "A bolsa saltou de 12 para 912 sem contar");
    Check(ticks > 3, $"A bolsa contou com só {ticks} tique(s)");
    Check(seen.Zip(seen.Skip(1), (a, b) => b >= a).All(x => x) && seen.Last() == 912, $"A bolsa contou fora de ordem: {string.Join(", ", seen.Distinct())}");
}

var failures = new List<string>();
void Section(int number, Action test)
{
    try { test(); }
    catch (Exception e) { failures.Add($"{number}. {(e as TargetInvocationException)?.InnerException?.Message ?? e.Message}"); }
    finally
    {
        // Every section starts from the title with no save and the keyboard in use, whatever the one before left behind.
        dt = 1f / 60;
        device.SetValue(null, false);
        game.CanQuit = false;
        typeof(CupcakeGame).GetMethod("Title", hidden).Invoke(game, null);
        PlayerPrefs.DeleteKey(slot);
        Frame();
    }
}

int music = settings.Music, effects = settings.Effects;
bool reduced = settings.ReduceMotion, flashes = settings.ReduceFlashes, contrast = settings.HighContrast, screen = settings.Fullscreen;
settings.Persist = false;
try
{
    if (effects == 0) settings.Effects = 8;
    settings.ReduceMotion = settings.ReduceFlashes = false;
    Section(1, QuietTitle);
    Section(2, QuitOnTitle);
    Section(3, VolumeSteps);
    settings.Effects = 8;
    Section(4, HeldRepeats);
    Section(5, Switches);
    Section(6, MenuVoices);
    Section(7, BackOnB);
    Section(8, Rumble);
    settings.ReduceMotion = false;
    Section(9, LowHealth);
    Section(10, Typing);
    settings.ReduceMotion = false;
    Section(11, RisingCharts);
    Section(12, PurseCounts);
    Check(failures.Count == 0, string.Join(" | ", failures));
    return "Esc mudo, Sair, volume ← →, repetição, chaves, sons do menu, B, vibração, vida baixa, fala digitada, pausa com som, pedaços em tons crescentes e bolsa contando.";
}
finally
{
    settings.Music = music;
    settings.Effects = effects;
    settings.ReduceMotion = reduced;
    settings.ReduceFlashes = flashes;
    settings.HighContrast = contrast;
    settings.Fullscreen = screen;
    settings.Persist = true;
    device.SetValue(null, false);
    game.CanQuit = false;
    PlayerPrefs.DeleteKey(slot);
    PlayerPrefs.Save();
}
