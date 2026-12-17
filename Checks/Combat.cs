using Mare;
using UnityEngine;
using System;
using System.Collections.Generic;

void Check(bool condition,string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

var backward = new Duel(3);
int ripostes = 0;
backward.Cue += (kind,a,b,damage) => { if(kind=="counter") ripostes++; };
for(int tick=0;tick<240 && backward.WarningProgress<.85f;tick++)
    backward.Step(Vector2.zero,false,false,false);
backward.Step(Vector2.zero,true,false,false);
for(int tick=0;tick<20;tick++) backward.Step(Vector2.zero,false,false,false);
Check(backward.CounterLeft>0, "A esquiva para trás não abriu a resposta");
for(int tick=0;tick<16;tick++) backward.Step(Vector2.zero,false,tick==0,false);
Check(ripostes==1, "O contra-ataque após o recuo da estocada de Bento deveria atingir uma vez. Acertos: "+ripostes);

var cancel = new Duel(1);
for(int tick=0;tick<90 && cancel.Hero.Action!="attack";tick++)
    cancel.Step(Vector2.right,false,false,false);
Check(cancel.Hero.Action=="attack","O movimento bloqueou o ataque automático");
cancel.Step(Vector2.up,true,true,false);
Check(cancel.Hero.Action=="dodge","Esquiva perdeu prioridade para a estocada");

var skip = new Duel(1);
for (int tick=0;tick<150 && !skip.CanChain;tick++) skip.Step(Vector2.right,false,false,false);
Check(skip.CanChain,"O primeiro corte não abriu a janela de elo");
skip.Step(Vector2.up,true,false,false);
Check(!skip.CanChain && skip.Hero.Action=="dodge","A dica de elo continuou ativa durante a esquiva");

var lesson = new Duel(0, true);
for (int i=0;i<570;i++) lesson.Step(Vector2.zero,false,false,false);
Check(lesson.NeedsTechnique && lesson.Rival.Hp==1 && !lesson.Won, "O treino da história foi vencido só com a espada automática");
for (int i=0;i<160 && !lesson.Won;i++) lesson.Step(Vector2.zero,false,true,false);
Check(lesson.Won && !lesson.NeedsTechnique,"A técnica não concluiu a aula");

var flanking = new Duel(3);
for (int i=0; i<150 && !flanking.Warning; i++) flanking.Step(Vector2.zero,false,false,false);
Check(flanking.Guarded && flanking.Threatened,"A primeira estocada deveria ameaçar a posição inicial");
var start=flanking.Origin;
for (int i=0;i<19;i++)
    flanking.Step(new Vector2(.85f,.53f),i==0,false,false);
Check(flanking.Warning && flanking.Origin==start && !flanking.Threatened,"O aviso não permaneceu na direção anunciada");

var rng = new System.Random(751);
for(int index=0;index<36;index++)
{
    var duel=new Duel(1+index%3);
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
        var d=new Duel(round);
        int hits=0;
        d.Cue+=(kind,a,b,n)=>{if(kind=="hit") hits++;};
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
