using System;
using UnityEngine;

namespace Mare
{
    public readonly struct Strike
    {
        const float ContactPhase = 0.42f;
        public readonly Act Action;
        public readonly string Name;
        public readonly int Windup;
        public readonly int Recovery;
        public readonly int Damage;
        public readonly float Reach;
        public readonly float HalfAngle;
        public readonly float Alignment;

        public Strike(Act action, string name, int windup, int recovery, int damage,
            float reach, float halfAngle)
        {
            Action = action;
            Name = name;
            Windup = windup;
            Recovery = recovery;
            Damage = damage;
            Reach = reach;
            HalfAngle = halfAngle;
            Alignment = (float)Math.Cos(halfAngle * Math.PI / 180);
        }

        public float Progress(int age)
        {
            return age <= Windup
                ? ContactPhase * age / Windup
                : ContactPhase + (1f - ContactPhase) * (age - Windup) / Recovery;
        }

        public bool Contains(Vector2 origin, Vector2 aim, Vector2 point)
        {
            Vector2 offset = point - origin;
            float distanceSquared = offset.sqrMagnitude;
            if (distanceSquared > Reach * Reach)
                return false;

            return HalfAngle >= 180f ||
                Vector2.Dot(aim, offset) >= Alignment * (float)Math.Sqrt(distanceSquared);
        }
    }

    public sealed class Rival
    {
        public string Name, Title;
        // Row in the free arena menu. Empty shows the name.
        public string Sparring;
        public int Health, Rest;
        public float Pursuit;
        public Strike[] Pattern;
        // Sidestep speed between attacks. Zero walks straight back in.
        public float Strafe;
        public float Shove = 5.2f;
        public bool Armed = true;
        public bool Flanks;
        public bool Guards;
        public bool ShrugsLateFinish;
        public bool WonByDodge;
        // In the story the last hit must wait for a technique, and the HUD coaches the strikes.
        public bool TeachesBlade;

        public Cat Cat;
        public int Face;
        public Vector3 Arena, Exit;
        // Time scale while AGORA shows. At 1 only the extra dodge time option slows it, to .5.
        public float DodgeSlow = 1;
        // Time scale late in a tell that is about to land.
        public float TellSlow = 1;
        public string LossTip;
        public string PauseTip = "Os cortes saem sozinhos de perto. Esquive no AGORA para liberar o contra-ataque. Sem direção, Cupcake recua.";
        public Person? Absent;
        public bool Crowd;
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Rivals
    {
        public static readonly Rival DodgeLesson = new()
        {
            Name = "Mestra Bruma", Title = "A primeira esquiva", Sparring = "Aula de esquiva",
            Health = 1, Rest = 33, Pursuit = 2.22f,
            Pattern = new[] { new Strike(Act.Attack, "Golpe de treino", 50, 50, 20, 1.78f, 75f) },
            Armed = false, WonByDodge = true,
            Cat = Cat.Bruma, Face = 1, Arena = new Vector3(-19, 0, 0), Exit = new Vector3(-20.4f, 0, .3f),
            DodgeSlow = .35f, TellSlow = .55f,
            LossTip = "Solte a direção e deixe Bruma se aproximar. Espere aparecer AGORA para esquivar. Uma esquiva perfeita basta.",
            PauseTip = "Uma esquiva perfeita basta. Fique no alcance de Bruma, solte a direção e esquive quando aparecer AGORA.",
            Absent = Person.Bruma
        };

        public static readonly Rival BladeLesson = new()
        {
            Name = "Mestra Bruma", Title = "Aula de espada", Sparring = "Espada com Bruma",
            Health = 85, Rest = 26, Pursuit = 2.22f,
            Pattern = new[] { new Strike(Act.Attack, "Corte aberto", 45, 34, 9, 1.53f, 69f) },
            TeachesBlade = true,
            Cat = Cat.Bruma, Face = 1, Arena = new Vector3(-19, 0, 0), Exit = new Vector3(-20.4f, 0, .3f),
            TellSlow = .80f,
            LossTip = "Ao acertar um corte, emende a Estocada antes que a janela de elo se feche.",
            Absent = Person.Bruma
        };

        public static readonly Rival Lila = new()
        {
            Name = "Lila, a Veloz", Title = "Quartas de final",
            Health = 152, Rest = 19, Pursuit = 3.4f,
            Pattern = new[]
            {
                new Strike(Act.Attack, "Corte aberto", 42, 29, 26, 1.65f, 63f),
                new Strike(Act.Thrust, "Estocada longa", 35, 34, 28, 2.30f, 29f)
            },
            Strafe = 3.15f, Flanks = true,
            Cat = Cat.Lila, Face = 4, Exit = new Vector3(4.2f, 0, .35f),
            LossTip = "Lila sai de lado depois de atacar. Deixe que ela venha até você e use a Estocada para recuperar a distância.",
            Absent = Person.Bento, Crowd = true
        };

        public static readonly Rival Balu = new()
        {
            Name = "Balu do Forno", Title = "Semifinal",
            Health = 208, Rest = 14, Pursuit = 2.12f,
            Pattern = new[]
            {
                new Strike(Act.Reverse, "Varredura", 34, 24, 30, 1.95f, 105f),
                new Strike(Act.Spin, "Giro de guarda", 46, 34, 34, 2.18f, 180f),
                new Strike(Act.Reverse, "Varredura", 34, 24, 30, 1.95f, 105f)
            },
            Shove = 8.6f, Flanks = true,
            Cat = Cat.Balu, Face = 5, Exit = new Vector3(4.2f, 0, .35f),
            LossTip = "O giro de Balu atinge todos os lados. Quando aparecer AGORA, esquive para atravessar o golpe.",
            Absent = Person.Bento, Crowd = true
        };

        public static readonly Rival Bento = new()
        {
            Name = "Capitão Bento", Title = "Final das Nove Vidas",
            Health = 265, Rest = 10, Pursuit = 3.06f,
            Pattern = new[]
            {
                new Strike(Act.Thrust, "Estocada do Farol", 32, 24, 33, 2.65f, 27f),
                new Strike(Act.Spin, "Onda circular", 43, 31, 38, 2.48f, 180f),
                new Strike(Act.Reverse, "Corte de retorno", 29, 24, 34, 2.04f, 115f)
            },
            Strafe = 1.93f, Flanks = true, Guards = true, ShrugsLateFinish = true,
            Cat = Cat.Bento, Face = 2, Exit = new Vector3(4.2f, 0, .35f),
            LossTip = "Se Bento levantar a guarda, circule até o flanco dele. Aproveite o instante depois da estocada.",
            Absent = Person.Bento, Crowd = true
        };

        public static readonly Rival[] All = { DodgeLesson, BladeLesson, Lila, Balu, Bento };
        // The free arena lists them in this order.
        public static readonly Rival[] Arena = { Lila, Balu, Bento, BladeLesson, DodgeLesson };
    }
}
