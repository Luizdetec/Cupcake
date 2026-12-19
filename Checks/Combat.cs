using Mare;
using UnityEngine;
using System;
using System.Collections.Generic;

void Check(bool condition,string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

var backward = new Duel(Rivals.Bento);
int ripostes = 0;
backward.Cue += (kind,a,b,damage) => { if(kind==Cue.Counter) ripostes++; };
for(int tick=0;tick<240 && backward.WarningProgress<.85f;tick++)
    backward.Step(Vector2.zero,false,false,false);
backward.Step(Vector2.zero,true,false,false);
for(int tick=0;tick<20;tick++) backward.Step(Vector2.zero,false,false,false);
Check(backward.CounterLeft>0, "A esquiva para trás não abriu a resposta");
for(int tick=0;tick<16;tick++) backward.Step(Vector2.zero,false,tick==0,false);
Check(ripostes==1, "O contra-ataque após o recuo da estocada de Bento deveria atingir uma vez. Acertos: "+ripostes);

var walk = new Duel(Rivals.Lila);
walk.Step(Vector2.up, false, false, false);
Check(walk.Hero.Velocity.y > 0 && walk.Hero.Velocity.y < .2f * Footwork.DuelSpeed, "Arrancada brusca no duelo");
for (int i=0; i<13; i++) walk.Step(Vector2.up, false, false, false);
Check(Mathf.Abs(walk.Hero.Velocity.y - Footwork.DuelSpeed) < .001f, "Arrancada longa no duelo");
walk.Step(Vector2.zero, false, false, false);
Check(walk.Hero.Velocity.y > 0 && walk.Hero.Velocity.y < Footwork.DuelSpeed, "Freada brusca no duelo");
for (int i=0; i<9; i++) walk.Step(Vector2.zero, false, false, false);
Check(walk.Hero.Velocity == Vector2.zero, "Deslize no duelo");

var strafe = new Duel(Rivals.Lila);
strafe.Step(Vector2.left, false, false, false, Vector2.right);
Check(strafe.Hero.Velocity.x < 0 && strafe.Hero.Facing == Vector2.right, "Recuar desviou a mira");
strafe.Step(Vector2.up, true, false, false, Vector2.right);
Check(strafe.Hero.Velocity.y > Footwork.DuelSpeed && strafe.Hero.Facing == Vector2.right,
    "A esquiva lateral demorou ou desviou a mira");

var aimed = new Duel(Rivals.BladeLesson);
for (int i=0; i<65; i++) aimed.Step(Vector2.zero, false, false, false, Vector2.left);
Check(aimed.Hero.Action==Act.Idle && !aimed.InRange && aimed.Rival.Hp==aimed.Rival.MaxHp,
    "Cupcake atacou de costas para o rival");
for (int i=0; i<10; i++) aimed.Step(Vector2.zero, false, false, false, Vector2.right);
Check(aimed.Rival.Hp < aimed.Rival.MaxHp, "Mirar no rival não iniciou o corte automático");
int remaining = aimed.Rival.Hp;
for (int i=0; i<12; i++) aimed.Step(Vector2.zero, false, i==0, false, Vector2.left);
Check(aimed.Hero.Facing == Vector2.left && aimed.Rival.Hp==remaining, "A Estocada ignorou a mira");

var answer = new Duel(Rivals.Bento);
for (int i=0; i<240 && answer.WarningProgress<.85f; i++)
    answer.Step(Vector2.zero, false, false, false, Vector2.right);
answer.Step(Vector2.zero, true, false, false, Vector2.right);
for (int i=0; i<20; i++) answer.Step(Vector2.zero, false, false, false, Vector2.right);
Check(answer.CounterLeft>0, "A esquiva com mira não abriu o contra-ataque");
for (int i=0; i<8; i++) answer.Step(Vector2.zero, false, i==0, false, Vector2.right);
Check(answer.Hero.Action==Act.Counter && answer.Rival.Hp<answer.Rival.MaxHp, "O contra-ataque mirado não acertou");

var cancel = new Duel(Rivals.Lila);
for(int tick=0;tick<90 && cancel.Hero.Action!=Act.Attack;tick++)
    cancel.Step(Vector2.right,false,false,false);
Check(cancel.Hero.Action==Act.Attack,"O movimento bloqueou o ataque automático");
cancel.Step(Vector2.up,true,true,false);
Check(cancel.Hero.Action==Act.Dodge,"Esquiva perdeu prioridade para a estocada");

var skip = new Duel(Rivals.Lila);
for (int tick=0;tick<150 && !skip.CanChain;tick++) skip.Step(Vector2.right,false,false,false);
Check(skip.CanChain,"O primeiro corte não abriu a janela de elo");
skip.Step(Vector2.up,true,false,false);
Check(!skip.CanChain && skip.Hero.Action==Act.Dodge,"A dica de elo continuou ativa durante a esquiva");

var lesson = new Duel(Rivals.BladeLesson, true);
for (int i=0;i<570;i++) lesson.Step(Vector2.zero,false,false,false);
Check(lesson.NeedsTechnique && lesson.Rival.Hp==1 && !lesson.Won, "O treino da história foi vencido só com a espada automática");
for (int i=0;i<160 && !lesson.Won;i++) lesson.Step(Vector2.zero,false,true,false);
Check(lesson.Won && !lesson.NeedsTechnique,"A técnica não concluiu a aula");

var flanking = new Duel(Rivals.Bento);
for (int i=0; i<150 && !flanking.Warning; i++) flanking.Step(Vector2.zero,false,false,false);
Check(flanking.Guarded && flanking.Threatened,"A primeira estocada deveria ameaçar a posição inicial");
var start=flanking.Origin;
for (int i=0;i<19;i++)
    flanking.Step(new Vector2(.85f,.53f),i==0,false,false);
Check(flanking.Warning && flanking.Origin==start && !flanking.Threatened,"O aviso não permaneceu na direção anunciada");

// The first and last advertised frames must both qualify, including a neutral backstep.
for (int round = -1; round <= 3; round++)
{
    foreach (int delay in new[] { -1, 0, 11 })
    {
        var timing = new Duel(Rivals.All[round + 1]);
        int perfect = 0;
        timing.Cue += (kind, a, b, n) => { if (kind == Cue.Perfect) perfect++; };
        for (int tick = 0; tick < 240 && !timing.Warning; tick++)
            timing.Step(Vector2.zero, false, false, false);
        Check(timing.Warning, "Faltou o aviso da rodada " + round);
        timing.Step(Vector2.zero, false, false, false);
        int windup = Mathf.RoundToInt(1 / timing.WarningProgress);
        for (int warningAge = 1; warningAge < windup - 12 + delay; warningAge++)
            timing.Step(Vector2.zero, false, false, false);
        Check(timing.DodgeNow == (delay >= 0), "Sinal de esquiva fora de hora na rodada " + round);
        timing.Step(Vector2.zero, true, false, false);
        Check(!timing.DodgeNow, "Sinal ativo durante a recuperação");
        if (delay < 11)
            Check(timing.DodgedInTime == (delay == 0), "Instrução incorreta durante o recuo");
        for (int i = 0; i < 14; i++) timing.Step(Vector2.zero, false, false, false);
        Check(perfect == (delay >= 0 ? 1 : 0), "Esquiva não bate com o aviso na rodada " + round);
    }
}

// A single press must survive every valid dodge timing until the first legal response.
for (int round = 0; round <= 3; round++)
for (int delay = 0; delay < 12; delay++)
for (int press = 0; press <= 12; press++)
{
    var early = new Duel(Rivals.All[round + 1]);
    int perfect = 0, arts = 0, counters = 0;
    early.Cue += (kind, a, b, n) =>
    {
        if (kind == Cue.Perfect) perfect++;
        if (kind == Cue.Art) arts++;
        if (kind == Cue.Counter) counters++;
    };
    for (int tick = 0; tick < 240 && !early.DodgeNow; tick++) early.Step(Vector2.zero, false, false, false);
    for (int tick = 0; tick < delay; tick++) early.Step(Vector2.zero, false, false, false);
    Check(early.DodgeNow, "Faltou a janela de resposta");
    int response = Math.Max(5, Math.Max(12 - delay, press));
    for (int tick = 0; tick < 35; tick++)
    {
        early.Step(Vector2.zero, tick == 0, tick == press, false);
        if (tick < response) Check(early.Hero.Action == Act.Dodge, "O contra-ataque interrompeu a esquiva");
        if (tick == response) Check(early.Hero.Action == Act.Counter, "Comando perdido durante a esquiva");
    }
    Check(perfect == 1 && arts == 1 && counters == 1 && early.CounterFraction == 0,
        $"Erro na rodada {round}, esquiva no passo {delay}, resposta {press} passos depois");
}

// Keep the last visible opportunity usable, then expire it on the next step.
foreach (int extra in new[] { 0, 1 })
{
    var late = new Duel(Rivals.BladeLesson);
    for (int tick = 0; tick < 240 && !late.DodgeNow; tick++) late.Step(Vector2.zero, false, false, false);
    for (int tick = 0; tick < 12; tick++) late.Step(Vector2.zero, tick == 0, false, false);
    Check(late.CounterFraction == 1, "A esquiva sem ataque não abriu a resposta");
    for (int tick = 0; tick < 101 + extra; tick++) late.Step(Vector2.zero, false, false, false);
    Check((late.CounterLeft > 0) == (extra == 0) && Mathf.Approximately(late.CounterFraction, (1 - extra) / 102f),
        "Duração incorreta do contra-ataque");
    late.Step(Vector2.zero, false, true, false);
    Check(late.Hero.Action == (extra == 0 ? Act.Counter : Act.Thrust), "O golpe divergiu da indicação final");

    var link = new Duel(Rivals.BladeLesson);
    for (int tick = 0; tick < 150 && !link.CanChain; tick++) link.Step(Vector2.zero, false, false, false);
    for (int tick = 0; tick < 18 + extra; tick++) link.Step(Vector2.zero, false, false, false);
    Check(link.CanChain == (extra == 0), "Duração incorreta do elo");
    int hp = link.Rival.Hp;
    for (int tick = 0; tick < 10; tick++) link.Step(Vector2.zero, false, tick == 0, false);
    Check(hp - link.Rival.Hp == (extra == 0 ? 25 : 18), "Bônus de elo fora da janela anunciada");
}

// Balu can start his next swing while the previous counter is still available.
var twice = new Duel(Rivals.Balu);
int perfects = 0, replies = 0;
twice.Cue += (kind, a, b, n) =>
{
    if (kind == Cue.Perfect) perfects++;
    if (kind == Cue.Counter) replies++;
};
for (int tick = 0; tick < 240 && !twice.DodgeNow; tick++) twice.Step(Vector2.zero, false, false, false);
twice.Step(Vector2.right, true, false, false);
for (int tick = 0; tick < 150 && !twice.DodgeNow; tick++)
    twice.Step((twice.Rival.Position - twice.Hero.Position).normalized, false, false, false);
Check(twice.DodgeNow && twice.CounterLeft > 0, "Não houve duas janelas seguidas");
for (int tick = 0; tick < 35; tick++) twice.Step(Vector2.zero, tick == 0, tick == 1, false);
Check(perfects == 2 && replies == 1, "A resposta anterior cancelou a segunda esquiva");

var queued = new Duel(Rivals.Lila);
queued.Step(Vector2.left, true, false, false);
for (int i = 0; i < 28; i++) queued.Step(Vector2.zero, false, false, false);
queued.Step(Vector2.up, true, false, false);
for (int i = 0; i < 5; i++) queued.Step(Vector2.zero, false, false, false);
Check(queued.Hero.Action == Act.Dodge && queued.Hero.Velocity.y > 10,
    "A direção do toque foi perdida durante a recarga da esquiva");

var rng = new System.Random(751);
for(int index=0;index<36;index++)
{
    var duel=new Duel(Rivals.All[2+index%3]);
    Vector2 move=Vector2.zero;
    for (int tick=0;tick<1800 && !duel.Lost && !duel.Won;tick++)
    {
        if (tick%21==0) move=new Vector2(rng.Next(-1,2),rng.Next(-1,2)).normalized;
        duel.Step(move,tick%48==0,tick%113==0,tick%178==0);
        Check(duel.Hero.Position.magnitude<=Duel.ArenaRadius+.001f && duel.Rival.Position.magnitude<=Duel.ArenaRadius+.001f,
            $"Saída da arena ou posição inválida na luta {index}");
        Check(Vector2.Distance(duel.Hero.Position,duel.Rival.Position)>=.93f,$"Lutadores sobrepostos na luta {index}");
    }
}

var results=new List<string>();
for(int round=-1;round<=3;round++)
{
    foreach (bool play in new[]{false,true})
    {
        var d=new Duel(Rivals.All[round + 1]);
        int hits=0;
        d.Cue+=(kind,a,b,n)=>{if(kind==Cue.Hit) hits++;};
        int tick=0;
        while (!d.Won && !d.Lost && tick++<3600)
        {
            Vector2 delta=d.Rival.Position-d.Hero.Position;
            Vector2 move=!play || round<0 || delta.magnitude<.75f ? Vector2.zero : delta.normalized;
            bool dodge=play && d.Warning && d.WarningProgress>=.86f && d.DodgeReady>=1;
            if (dodge) move=Vector2.Perpendicular(delta).normalized;
            bool spin=play && !d.Warning && d.Art2Ready>=1 && delta.magnitude<2;
            bool thrust=play && !spin && !d.Warning && (d.CounterLeft>0 || delta.magnitude<1.35f);
            d.Step(move,dodge,thrust,spin);
            Check(d.Hero.Position.magnitude<=Duel.ArenaRadius+.001f,"Cupcake saiu da arena");
        }
        Check(d.Won!=d.Lost,"Duelo sem desfecho");
        if(round==-1) Check(hits==0,"Cupcake atacou sem a espada");
        Check(d.Won==(play || round==0),$"Resultado inesperado na rodada {round}, controle ativo {play}");
        results.Add($"{round}: {(play?"ativo":"parado")}, {(d.Won?"vitória":"derrota")}, {hits} acertos");
    }
}
return results.ToArray();
