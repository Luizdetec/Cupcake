// Run from the title screen with an empty Editor save slot.
using Mare;
using TMPro;
using UnityEngine;
using Mode = Mare.CupcakeGame.ScreenMode;

const string slot = "cupcake.chapter1.v1";
var game = Object.FindAnyObjectByType<CupcakeGame>();
void Check(bool ok, string reason)
{
    if (!ok) throw new System.InvalidOperationException(reason);
}
Check(Application.isEditor && Application.isPlaying && game && game.Mode == Mode.Title,
    "Execute na tela de título do Editor.");
Check(!PlayerPrefs.HasKey(slot), "Há um jogo salvo no Editor. Teste cancelado para preservar o progresso.");

var device = typeof(Controls).GetProperty("UsingPad");
void Frame(Controls input = default) => game.Advance(input, 1f / 60);
void Use() => Frame(new Controls { use = true });
void Back() => Frame(new Controls { back = true });
void Pick(int index)
{
    for (int i = 0; i < index; i++) Frame(new Controls { next = true });
    Use();
}
bool Shows(string layer, string text)
{
    Canvas.ForceUpdateCanvases();
    var root = GameObject.Find(layer);
    return root && System.Array.Exists(root.GetComponentsInChildren<TMP_Text>(), x => x.text == text);
}
// The text already on screen must change with the device, without reopening it.
void FollowsDevice(string layer, string keyboard, string gamepad)
{
    Check(Shows(layer, keyboard), $"{layer} sem o texto do teclado: {keyboard}");
    device.SetValue(null, true);
    Frame();
    Check(Shows(layer, gamepad), $"{layer} não trocou para o controle depois de um quadro: {gamepad}");
    device.SetValue(null, false);
    Frame();
    Check(Shows(layer, keyboard), $"{layer} não voltou ao teclado: {keyboard}");
}
// Checks pick menu items by position, so the order on screen is the contract.
void Lists(string screen, params string[] expected)
{
    var menu = GameObject.Find("Menu");
    Check(menu, $"{screen}: nenhum menu aberto");
    var shown = new System.Collections.Generic.List<string>();
    foreach (Transform row in menu.transform)
    {
        if (row.name != "Escolha" || !row.gameObject.activeSelf) continue;
        var label = row.GetComponentInChildren<TMP_Text>();
        label.ForceMeshUpdate();
        Check(label.textInfo.lineCount == 1 && label.GetParsedText() == label.text &&
            label.renderedWidth * label.rectTransform.localScale.x <= label.rectTransform.rect.width + 1,
            $"{screen}: o texto não coube inteiro na faixa: {label.text}");
        shown.Add(label.text);
    }
    string want = string.Join(" | ", expected), got = string.Join(" | ", shown);
    Check(got == want, $"{screen}: esperado {want}, visto {got}");
}
void ScrollArrow(char expected)
{
    var arrows = GameObject.Find("Menu").GetComponentsInChildren<TMP_Text>();
    var arrow = System.Array.Find(arrows, t => t.isActiveAndEnabled && t.text == expected.ToString());
    Check(arrow, $"Faltou a seta {expected} no menu longo");
    arrow.ForceMeshUpdate();
    Check(arrow.textInfo.characterCount == 1 && arrow.textInfo.characterInfo[0].isVisible &&
        arrow.textInfo.characterInfo[0].textElement.unicode == expected, $"A fonte não desenhou a seta {expected}");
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

var settings = game.Settings;
string Percent(int level) => $"{level * 10}%";
string YesNo(bool on) => on ? "Sim" : "Não";
try
{
    device.SetValue(null, false);
    Lists("Capa", "Começar", "Arena livre", "Opções");
    Pick(2);
    Lists("Opções", $"Música     {Percent(settings.Music)}", $"Efeitos     {Percent(settings.Effects)}", "Acessibilidade",
        $"Tela cheia     {YesNo(settings.Fullscreen)}", "Voltar");
    Pick(2);
    Lists("Acessibilidade", $"Alto contraste     {YesNo(settings.HighContrast)}",
        $"Reduzir movimento     {YesNo(settings.ReduceMotion)}", $"Reduzir clarões     {YesNo(settings.ReduceFlashes)}",
        $"Tempo extra na esquiva     {YesNo(settings.ExtraDodgeTime)}", $"Mira automática     {YesNo(settings.AutoAim)}", "Voltar");
    Back();
    Back();
    Check(game.Mode == Mode.Title, "Voltar não retornou à capa");

    Pick(1);
    Lists("Arena livre", "Lila, a Veloz", "Balu do Forno", "Capitão Bento", "Espada com Bruma", "Aula de esquiva", "Voltar");
    Pick(2);
    Check(game.Mode == Mode.Match && game.Combat.Rival == Rivals.Bento, "Falha ao abrir o duelo com Bento");
    Back();
    Check(game.Mode == Mode.Pause, "Voltar não pausou o duelo");
    Lists("Pausa no duelo", "Retomar", "Reiniciar duelo", "Opções", "Trocar adversário", "Menu principal");
    FollowsDevice("Menu",
        "Shift ou botão direito   Esquivar      J ou clique esquerdo   Estocada ou contra-ataque      K   Giro",
        "B   Esquivar      X   Estocada ou contra-ataque      Y   Giro");
    Back();
    for (int i = 0; i < 60 * 120 && game.Mode == Mode.Match; i++) Frame();
    Check(game.Mode == Mode.Result && game.Combat.Fight.Lost, "Cupcake parada não perdeu para Bento");
    Lists("Derrota", "Tentar de novo", "Escolher adversário");
    Back();
    Check(game.Mode == Mode.Sparring, "Voltar da derrota não abriu a arena");
    Back();
    Check(game.Mode == Mode.Title, "A arena não voltou à capa");

    Pick(0);
    Check(game.Mode == Mode.City && game.Stage == Chapter.Boat, "Falha ao começar");
    for (int person = 0; person < 2; person++)
    {
        Talk();
        for (int i = 0; i < 30 && game.Mode == Mode.Talk; i++) Use();
    }
    Check(game.Stage == Chapter.Dodge, $"A conversa com Bento não levou a Bruma, e sim a {game.Stage}");
    Talk();
    for (int i = 0; i < 9 && !Shows("Conversas", Hint.HoldStill.Text); i++) Use();
    FollowsDevice("Conversas",
        "Fique parada e me deixe chegar perto. Quando aparecer AGORA, aperte Shift ou clique com o botão direito uma vez.",
        "Solte o analógico e me deixe chegar perto. Quando aparecer AGORA, aperte B uma vez. Quero ver o fio passar raspando.");
    Back();
    Back();
    Check(game.Mode == Mode.Pause, "Voltar não pausou a cidade");
    Lists("Pausa na cidade", "Retomar", "Opções", "Menu principal");
    Pick(2);
    Check(game.Mode == Mode.Title, "A pausa não voltou à capa");
    PlayerPrefs.DeleteKey(slot);
    Pick(1);
    Back();
    Lists("Capa sem jogo salvo", "Começar", "Arena livre", "Opções");

    // No menu in the game is this long yet. A menu with more items than rows must scroll and keep every item reachable.
    var hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    var hud = (Hud)typeof(CupcakeGame).GetField("hud", hidden).GetValue(game);
    int picked = -1;
    var tall = new Menu("Menu longo", "", "", back: () => typeof(CupcakeGame).GetMethod("Title", hidden).Invoke(game, null));
    for (int i = 0; i < 9; i++)
    {
        int item = i;
        tall.Add($"Item {item + 1}", () => picked = item);
    }
    hud.Open(tall);
    Frame();
    Lists("Menu longo, começo", "Item 1", "Item 2", "Item 3", "Item 4", "Item 5", "Item 6");
    ScrollArrow('▼');
    for (int i = 0; i < 8; i++) Frame(new Controls { next = true });
    Lists("Menu longo, fim", "Item 4", "Item 5", "Item 6", "Item 7", "Item 8", "Item 9");
    ScrollArrow('▲');
    Use();
    Check(picked == 8, $"Confirmar no último item de um menu longo escolheu o item {picked + 1}");
    Frame(new Controls { next = true });
    Lists("Menu longo, volta ao começo", "Item 1", "Item 2", "Item 3", "Item 4", "Item 5", "Item 6");
    Back();
    Lists("Capa depois do menu longo", "Começar", "Arena livre", "Opções");
    return "Um menu com nove itens rola e alcança todos. Itens da capa, opções, acessibilidade, arena, pausas e derrota na ordem certa. Dicas da pausa e de Bruma acompanham o controle ao vivo.";
}
finally
{
    device.SetValue(null, false);
    PlayerPrefs.DeleteKey(slot);
    PlayerPrefs.Save();
}
