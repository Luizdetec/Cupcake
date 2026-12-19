// Reproduces the bugs the audits found, one section per bug, and fails with every section that still shows its bug.
// Run from the title screen with an empty Editor save slot: "unity command script eval --file Checks/Bugs.cs".
using Mare;
using TMPro;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mode = Mare.CupcakeGame.ScreenMode;
using Object = UnityEngine.Object;

const string slot = "cupcake.chapter1.v1";
const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
var game = Object.FindAnyObjectByType<CupcakeGame>();
void Check(bool ok, string reason)
{
    if (!ok) throw new InvalidOperationException(reason);
}
Check(Application.isEditor && Application.isPlaying && game && game.Mode == Mode.Title,
    "Execute na tela de título do Editor.");
Check(!PlayerPrefs.HasKey(slot), "Há um jogo salvo no Editor. Teste cancelado para preservar o progresso.");

var cam = Camera.main;
var settings = game.Settings;
float dt = 1f / 60;
void Frame(Controls input = default) => game.Advance(input, dt);
void Use() => Frame(new Controls { use = true });
void Back() => Frame(new Controls { back = true });
void Pick(int index)
{
    for (int i = 0; i < index; i++) Frame(new Controls { next = true });
    Use();
}
Vector2 OnScreen(Transform t) => RectTransformUtility.WorldToScreenPoint(null, t.position);
bool Shows(string layer, string text)
{
    Canvas.ForceUpdateCanvases();
    var root = GameObject.Find(layer);
    return root && root.GetComponentsInChildren<TMP_Text>().Any(x => x.text == text);
}
void Start()
{
    Pick(0);
    Check(game.Mode == Mode.City && game.Stage == Chapter.Boat, "Falha ao começar");
}
void Lose()
{
    Pick(1);
    Pick(2);
    Check(game.Mode == Mode.Match && game.Combat.Rival == Rivals.Bento, "Falha ao abrir o duelo com Bento");
    for (int i = 0; i < 60 * 120 && game.Mode == Mode.Match; i++) Frame();
    Check(game.Mode == Mode.Result && game.Combat.Fight.Lost, "Cupcake parada não perdeu para Bento");
}
float Gap(CatRig a, CatRig b)
{
    var x = a.Root.GetComponent<SkinnedMeshRenderer>().bones;
    var y = b.Root.GetComponent<SkinnedMeshRenderer>().bones;
    float gap = (a.Tip.position - b.Tip.position).magnitude;
    for (int i = 0; i < x.Length; i++) gap = Mathf.Max(gap, (x[i].position - y[i].position).magnitude);
    return gap;
}

// 1. A click meant as a thrust must not pick a row of the result menu that has just opened.
void ClickIntoResult()
{
    Lose();
    var menu = GameObject.Find("Menu").transform;
    var retry = OnScreen(menu.Cast<Transform>().First(row => row.name == "Escolha" && row.gameObject.activeSelf));
    Frame(new Controls { pointer = retry, click = true });
    Check(game.Mode == Mode.Result, "Um clique no quadro seguinte à derrota escolheu \"Tentar de novo\" antes de a dica poder ser lida");
    for (int i = 0; i < 20; i++) Frame(new Controls { pointer = retry });
    Frame(new Controls { pointer = retry, click = true });
    Check(game.Mode == Mode.Match, "Passado um instante, o clique em \"Tentar de novo\" não reiniciou o duelo");
}

// 2. A jump that comes down beside a market stall must not throw Cupcake to its front.
void LandBesideStall()
{
    Start();
    // The stall at x = -12 is 2.1 wide and 2.08 deep, with its top 1.02 high. Jump at its side from many run-ups.
    float worst = 0, from = 0;
    for (float x = -17.5f; x < -15f; x += .02f)
    {
        game.City.Reset(new Vector3(x, 0, 3.7f), 0);
        float z = game.City.Position.z;
        for (int i = 0; i < 70; i++)
        {
            Frame(new Controls { move = Vector2.right, jump = i == 0 });
            float jump = Mathf.Abs(game.City.Position.z - z);
            if (jump > worst) { worst = jump; from = x; }
            z = game.City.Position.z;
        }
    }
    Check(worst < .3f, $"Ao descer rente à lateral da banca, Cupcake foi jogada {worst:F2} m para a frente num quadro (salto de x = {from:F2})");
}

// 3. Options opened from the title must leave the title's sound as it was, so the volume is tuned against what plays.
void TitleOptionsSound()
{
    var loops = game.GetComponents<AudioSource>().Where(s => s.loop).ToArray();
    for (int i = 0; i < 180; i++) Frame();
    var title = loops.Select(s => s.volume).ToArray();
    Pick(2);
    Check(game.Mode == Mode.Options, "Opções ausentes na capa");
    for (int i = 0; i < 180; i++) Frame();
    for (int k = 0; k < loops.Length; k++)
        Check(Mathf.Abs(loops[k].volume - title[k]) < .002f,
            $"Com as Opções abertas na capa, o som {loops[k].clip.name} toca a {loops[k].volume / Mathf.Max(title[k], 1e-6f):P0} do volume da capa");
}

// 4. A conversation started at the beginning of a hop must put Cupcake on the ground, and closing it must not finish the jump.
void TalkMidHop()
{
    Start();
    for (int i = 0; i < 1200; i++)
    {
        var delta = (game.City.Goal(game.Stage) - game.City.Position).Flat();
        if (delta.magnitude <= 1.2f) break;
        Frame(new Controls { move = delta.normalized });
    }
    for (int i = 0; i < 30; i++) Frame();
    Frame(new Controls { jump = true });
    Use();
    Check(game.Mode == Mode.Talk, $"Sem conversa ao apertar E no começo do pulo, a {game.City.Position.y:F2} do chão");
    for (int i = 0; i < 30; i++) Frame();
    Check(game.City.Position.y < .01f, $"Cupcake ficou suspensa a {game.City.Position.y:F2} do chão durante a conversa");
    Back();
    float peak = 0;
    for (int i = 0; i < 60; i++)
    {
        Frame();
        peak = Mathf.Max(peak, game.City.Position.y);
    }
    Check(peak < .01f, $"Ao fechar a conversa, Cupcake retomou o pulo até {peak:F2} do chão");
}

// 5. A command pressed on a frame without a duel tick must not survive a pause and fire on resume.
void ThrustAcrossPause()
{
    dt = 1f / 120;
    Pick(1);
    Pick(2);
    Check(game.Mode == Mode.Match, "Falha ao abrir o duelo com Bento");
    Frame(new Controls { thrust = true });
    Frame();
    Frame();
    Check(game.Combat.Fight.Hero.Action == Act.Thrust, "A 120 Hz, a estocada apertada entre dois passos do duelo se perdeu");
    Back();
    Pick(1);
    Check(game.Mode == Mode.Match, "Reiniciar duelo falhou");
    Frame(new Controls { thrust = true });
    Back();
    Check(game.Mode == Mode.Pause, "Voltar não pausou o duelo");
    Back();
    Check(game.Mode == Mode.Match, "Voltar não retomou o duelo");
    for (int i = 0; i < 6; i++) Frame();
    Check(game.Combat.Fight.Hero.Action != Act.Thrust, "Uma estocada apertada logo antes da pausa saiu sozinha ao retomar");
}

// 6. A new game on the chapter already showing must bring back the walk tutorial and the district banner.
void NewGameHud()
{
    float Banner() => GameObject.Find("Bairro").GetComponent<CanvasGroup>().alpha;
    Start();
    // Stay in the spawn's district, so only the reset can bring the banner back.
    for (int i = 0; i < 20; i++) Frame(new Controls { move = Vector2.right });
    for (int i = 0; i < 180; i++) Frame();
    Check(!Shows("Porto", Hint.Walk.Text) && Banner() == 0, "A dica de andar ou a placa do bairro não sumiram");
    Back();
    Pick(2);
    Check(game.Mode == Mode.Title, "A pausa não voltou à capa");
    Pick(3);
    Pick(1);
    Check(game.Mode == Mode.City && game.Stage == Chapter.Boat, "Novo jogo não recomeçou o capítulo");
    for (int i = 0; i < 3; i++) Frame();
    Check(Shows("Porto", Hint.Walk.Text), "No novo jogo, a dica de andar não voltou");
    Check(Banner() > .5f, "No novo jogo, a placa do bairro não voltou");
}

// 7. Two notices raised on the same duel tick must both stay readable.
void TwoNotices()
{
    Pick(1);
    Pick(2);
    var fight = game.Combat.Fight;
    var emit = typeof(Duel).GetMethod("Emit", hidden);
    // A chained Giro de Maré that breaks the guard raises both cues on one tick of the rules.
    foreach (var cue in new[] { Cue.Chain, Cue.Break })
        emit.Invoke(fight, new object[] { cue, fight.Hero.Position, fight.Rival.Position, 0 });
    Frame();
    var seen = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude)
        .Where(t => t.transform.parent.name == "Aviso" && t.GetComponentInParent<CanvasGroup>().alpha > .5f)
        .Select(t => t.text).ToList();
    Check(seen.Contains("Elo de maré!") && seen.Contains("Guarda quebrada"),
        $"Dois avisos no mesmo instante, só ficou legível: {string.Join(", ", seen)}");
}

// 8. A damage number stays on its blow wherever the blow lands on screen. With reduced motion it holds still beside it.
void NumbersOnTheirBlow()
{
    settings.ReduceMotion = true;
    Pick(1);
    Pick(3);
    Check(game.Mode == Mode.Match && game.Combat.Rival == Rivals.BladeLesson, "Falha ao abrir a aula de espada");
    var blows = new List<(string damage, bool hurt, Vector3 at)>();
    game.Combat.Fight.Cue += (cue, from, to, damage) =>
    {
        if (cue is Cue.Hit or Cue.Harm) blows.Add((damage.ToString(), cue == Cue.Harm, game.Combat.Center + to.XZ(1.59f)));
    };
    var numbers = GameObject.Find("Duelo").GetComponentsInChildren<TMP_Text>(true)
        .Where(n => n.fontSharedMaterial.IsKeywordEnabled("OUTLINE_ON")).ToArray();
    var marks = new Dictionary<TMP_Text, Vector3>();
    var first = new Dictionary<TMP_Text, Vector2>();
    float scale = numbers[0].canvas.scaleFactor, worst = 0;
    string where = "";
    // Walking in depth turns the camera and lifts the far fighter's head towards the top of the screen.
    for (int i = 0; i < 1500 && game.Mode == Mode.Match; i++)
    {
        blows.Clear();
        Frame(new Controls { move = i % 240 < 120 ? Vector2.up : Vector2.down });
        // With reduced motion only one number per side is on screen, so the text names the blow.
        foreach (var blow in blows)
        {
            var n = numbers.FirstOrDefault(x => x.text.EndsWith(blow.damage) && x.text.StartsWith("−") == blow.hurt);
            if (n == null) continue;
            marks[n] = blow.at;
            first.Remove(n);
        }
        foreach (var n in numbers)
        {
            if (n.text == "" || !marks.TryGetValue(n, out var mark)) continue;
            Vector2 gap = ((Vector2)n.rectTransform.position - (Vector2)cam.WorldToScreenPoint(mark)) / scale;
            if (!first.TryGetValue(n, out var start)) first[n] = start = gap;
            float drift = (gap - start).magnitude;
            if (drift > worst) { worst = drift; where = $"\"{n.text}\" no quadro {i}"; }
        }
    }
    Check(marks.Count > 0, "A aula de espada não mostrou nenhum número de dano");
    Check(worst < 1, $"Um número de dano se soltou {worst:F0} px do golpe a que pertence ({where})");
}

// 9. Where the street stops, something on screen must show why.
void BarrierAtWestEnd()
{
    Start();
    game.City.Reset(new Vector3(-33, 0, 0), 0);
    for (int i = 0; i < 90; i++) Frame(new Controls { move = Vector2.left });
    float stop = game.City.Position.x;
    Check(Mathf.Abs(stop + 35.6f) < .05f, $"O fim da rua mudou de lugar: Cupcake parou em x = {stop:F2}");
    // Knee to chest high, within a stride beyond her, across the whole width of the street.
    var covered = new bool[9];
    foreach (var filter in game.transform.Find("Port of Maré").GetComponentsInChildren<MeshFilter>())
    {
        var world = filter.transform.localToWorldMatrix;
        foreach (var v in filter.sharedMesh.vertices)
        {
            var p = world.MultiplyPoint3x4(v);
            if (p.x >= stop - 1 && p.x <= stop - .2f && p.y >= .3f && p.y <= 1.2f && p.z >= -4.5f && p.z < 4.5f)
                covered[(int)(p.z + 4.5f)] = true;
        }
    }
    Check(covered.All(c => c), $"A rua termina em x = {stop:F1} sem nada que mostre o limite. Faixas da rua com barreira: {string.Concat(covered.Select(c => c ? '#' : '.'))}");
}

// 10. Two spectators in the same costume, on two seats of the stands, must not blink in step.
void CrowdOutOfStep()
{
    var a = new CatRig(null, Cat.Sailor);
    var b = new CatRig(null, Cat.Sailor);
    try
    {
        a.Place(new Vector3(-5.22f, .47f, 6.1f), 150);
        b.Place(new Vector3(5.22f, 1.15f, 7.27f), 210);
        Transform Lids(CatRig cat) => cat.Root.GetComponent<SkinnedMeshRenderer>().bones.Single(t => t.name == "Closed lids");
        Transform lidsA = Lids(a), lidsB = Lids(b);
        int shut = 0, apart = 0;
        for (int i = 0; i < 60 * 8; i++)
        {
            a.Pose(1f / 60, Vector3.zero, false, Act.Idle, 0, 0);
            b.Pose(1f / 60, Vector3.zero, false, Act.Idle, 0, 0);
            bool closedA = lidsA.localPosition.z > -.023f, closedB = lidsB.localPosition.z > -.023f;
            if (closedA || closedB) shut++;
            if (closedA != closedB) apart++;
        }
        Check(shut > 0, "Nenhum dos dois gatos piscou em 8 s");
        Check(apart > 0, $"Dois gatos com a mesma roupa, em lugares diferentes, piscaram juntos em todos os {shut} quadros de olho fechado");
    }
    finally
    {
        Object.Destroy(a.Root.gameObject);
        Object.Destroy(b.Root.gameObject);
    }
}

// 11. A rig placed somewhere new must pose exactly like a fresh one, whatever it did before.
void PlaceStartsClean()
{
    var used = new CatRig(null, Cat.Cupcake);
    var fresh = new CatRig(null, Cat.Cupcake);
    try
    {
        var target = new Vector3(1.37f, 1.02f, .41f);
        used.Place(new Vector3(8, 0, -2), 30);
        for (int i = 0; i < 50; i++)
            used.Pose(1f / 60, new Vector3(2, 0, 1), true, i < 25 ? Act.Hurt : Act.Spin, i % 25 / 24f, .5f, used.Root.position + target);
        var spot = new Vector3(-3, 0, 1);
        used.Place(spot, 90);
        fresh.Place(spot, 90);
        float gap = 0;
        for (int i = 0; i < 5; i++)
        {
            foreach (var cat in new[] { used, fresh })
                cat.Pose(1f / 60, Vector3.zero, true, Act.Thrust, i * .05f, 0, spot + target);
            gap = Mathf.Max(gap, Gap(used, fresh));
        }
        Check(gap < 1e-4f, $"Uma estocada logo depois de reposicionar Cupcake ainda carrega a pose anterior ({gap:F3} m de diferença)");
    }
    finally
    {
        Object.Destroy(used.Root.gameObject);
        Object.Destroy(fresh.Root.gameObject);
    }
}

// 12. The pose a moment into a new action must not depend on the frame rate. A hit taken right after another action shows it most.
void EntryBlendInTime()
{
    var target = new Vector3(1.37f, 1.02f, .41f);
    CatRig Hurt(int hz, float seconds)
    {
        var cat = new CatRig(null, Cat.Cupcake);
        cat.Place(Vector3.zero, 90);
        for (int i = 0; i < hz; i++) cat.Pose(1f / hz, Vector3.zero, true, Act.Idle, 0, 0, target);
        for (int i = 0; i < Mathf.RoundToInt(hz * seconds); i++) cat.Pose(1f / hz, Vector3.zero, true, Act.Hurt, .04f, 0, target);
        return cat;
    }
    var rigs = new[] { Hurt(30, 1f / 30), Hurt(120, 1f / 30), Hurt(30, 0), Hurt(30, .3f) };
    try
    {
        float drift = Gap(rigs[0], rigs[1]), entry = Gap(rigs[2], rigs[3]);
        Check(drift < .05f * entry, $"Um quadro de 30 Hz depois de um golpe recebido, a pose a 30 Hz e a 120 Hz difere {drift:F3} m, {drift / entry:P0} da entrada inteira");
    }
    finally
    {
        foreach (var cat in rigs) Object.Destroy(cat.Root.gameObject);
    }
}

// 13. Unity calls OnDisable without OnEnable when Awake throws, so input that was never enabled must disable quietly.
void DisableBeforeEnable()
{
    try { new GameInput().Disable(); }
    catch (NullReferenceException)
    {
        throw new InvalidOperationException("Desligar a entrada que nunca foi ligada lançou NullReferenceException");
    }
}

// 14. The first click after "Tentar de novo" must be routed against the new duel.
void ClickAfterRetry()
{
    Lose();
    for (int i = 0; i < 30; i++) Frame();
    Use();
    Check(game.Mode == Mode.Match && !game.Combat.Fight.Lost, "Tentar de novo não reiniciou o duelo");
    var dodge = GameObject.Find("Duelo").GetComponentsInChildren<RectTransform>(true).Where(t => t.name == "Técnica").ElementAt(1);
    Frame(new Controls { pointer = OnScreen(dodge), click = true });
    Check(game.Combat.Fight.Hero.Action == Act.Dodge,
        $"O primeiro clique no botão de esquiva depois de Tentar de novo virou {game.Combat.Fight.Hero.Action}");
}

// 15. A save adds a fifth ribbon on desktop. The keyboard help must clear the last ribbon.
void TitleHelp()
{
    Start();
    game.CanQuit = true;
    try
    {
        Back();
        Pick(2);
        for (int i = 0; i < 20; i++) Frame();
        var labels = GameObject.Find("Menu").GetComponentsInChildren<TMP_Text>();
        var quit = labels.Single(t => t.text == "Sair");
        var help = labels.Single(t => t.text.Contains("Escolher"));
        help.ForceMeshUpdate();
        var ribbon = quit.transform.parent.GetComponentInChildren<UnityEngine.UI.Image>().rectTransform;
        float bottom = ribbon.TransformPoint(ribbon.rect.min).y;
        float top = help.transform.TransformPoint(help.textBounds.max).y;
        Check(top < bottom, "A ajuda da capa invade a faixa de Sair quando há progresso salvo");
    }
    finally { game.CanQuit = false; }
}

var failures = new List<string>();
void Bug(int number, Action test)
{
    try { test(); }
    catch (Exception e) { failures.Add($"{number}. {(e as TargetInvocationException)?.InnerException?.Message ?? e.Message}"); }
    finally
    {
        // Every section starts from the title with no save, whatever the one before left behind.
        dt = 1f / 60;
        typeof(CupcakeGame).GetMethod("Title", hidden).Invoke(game, null);
        PlayerPrefs.DeleteKey(slot);
        Frame();
    }
}

int music = settings.Music;
bool reduced = settings.ReduceMotion;
settings.Persist = false;
try
{
    if (music == 0) settings.Music = 6;
    Bug(1, ClickIntoResult);
    Bug(2, LandBesideStall);
    Bug(3, TitleOptionsSound);
    Bug(4, TalkMidHop);
    Bug(5, ThrustAcrossPause);
    Bug(6, NewGameHud);
    Bug(7, TwoNotices);
    Bug(8, NumbersOnTheirBlow);
    Bug(9, BarrierAtWestEnd);
    Bug(10, CrowdOutOfStep);
    Bug(11, PlaceStartsClean);
    Bug(12, EntryBlendInTime);
    Bug(13, DisableBeforeEnable);
    Bug(14, ClickAfterRetry);
    Bug(15, TitleHelp);
    Check(failures.Count == 0, string.Join(" | ", failures));
    return "Clique no resultado, banca, som das opções, conversa no pulo, pausa, novo jogo, avisos, números, fim da rua, plateia, Place, mistura no tempo, entrada desligada e clique ao reiniciar.";
}
finally
{
    settings.Music = music;
    settings.ReduceMotion = reduced;
    settings.Persist = true;
    PlayerPrefs.DeleteKey(slot);
    PlayerPrefs.Save();
}
