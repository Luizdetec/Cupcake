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
