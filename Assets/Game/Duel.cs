using System;
using UnityEngine;

namespace Mare
{
    public enum Act { Idle, Attack, Reverse, Thrust, Spin, Counter, Dodge, Hurt, Cheer, Down, Talk, Jump }

    public enum Cue { Dodge, Art, Swing, Miss, Practice, Hit, Chain, Flank, Counter, Break, Perfect, Harm }

    public static class Acts
    {
        public static bool IsStrike(this Act act) =>
            act is Act.Attack or Act.Reverse or Act.Thrust or Act.Counter or Act.Spin;
    }

    public sealed class Fighter
    {
        public Vector2 Position { get; internal set; }
        public Vector2 Velocity { get; internal set; }
        public Vector2 Facing { get; internal set; }
        public int Hp { get; internal set; }
        public int MaxHp { get; }
        public Act Action { get; internal set; } = Act.Idle;
        public float Phase { get; internal set; }

        internal Fighter(Vector2 position, Vector2 facing, int health)
        {
            Position = position;
            Facing = facing;
            Hp = MaxHp = health;
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Duel
    {
        public const float ArenaRadius = 4.2f;
        private const float Tick = 1f / 60f;
        private const float BodyGap = 0.94f;
        private const float ContactPhase = 0.42f;
        private const int BufferTicks = 9;
        private const int DodgeDuration = 19;
        private const int DodgeCooldown = 34;
        private const int PerfectTicks = 12;
        private const int ChainTicks = 19;
        private const int Art1Cooldown = 78;
        private const int FullCharge = 6;
        private const int CounterDuration = 102;

        private readonly struct Strike
        {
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

        private enum HeroAction { Idle, Auto, Dodge, Lunge, Finish, Counter, Hurt }

        private static readonly Strike[] AutoStrikes =
        {
            new Strike(Act.Attack, "", 8, 14, 6, 1.58f, 62f),
            new Strike(Act.Reverse, "", 7, 12, 7, 1.62f, 72f),
            new Strike(Act.Thrust, "", 9, 15, 9, 1.75f, 38f)
        };

        private static readonly Strike Lunge = new Strike(Act.Thrust, "Estocada", 10, 16, 18, 1.58f, 45f);
        private static readonly Strike Finish = new Strike(Act.Spin, "Giro de Maré", 14, 19, 36, 2.35f, 180f);
        private static readonly Strike Counter = new Strike(Act.Counter, "Contra-ataque", 7, 14, 27, 1.90f, 68f);

        private static readonly Strike[][] EnemyPatterns =
        {
            new[] { new Strike(Act.Attack, "Golpe de treino", 50, 50, 20, 1.78f, 75f) },
            new[] { new Strike(Act.Attack, "Corte aberto", 45, 34, 9, 1.53f, 69f) },
            new[]
            {
                new Strike(Act.Attack, "Corte aberto", 42, 29, 26, 1.65f, 63f),
                new Strike(Act.Thrust, "Estocada longa", 35, 34, 28, 2.30f, 29f)
            },
            new[]
            {
                new Strike(Act.Reverse, "Varredura", 34, 24, 30, 1.95f, 105f),
                new Strike(Act.Spin, "Giro de guarda", 46, 34, 34, 2.18f, 180f),
                new Strike(Act.Reverse, "Varredura", 34, 24, 30, 1.95f, 105f)
            },
            new[]
            {
                new Strike(Act.Thrust, "Estocada do Farol", 32, 24, 33, 2.65f, 27f),
                new Strike(Act.Spin, "Onda circular", 43, 31, 38, 2.48f, 180f),
                new Strike(Act.Reverse, "Corte de retorno", 29, 24, 34, 2.04f, 115f)
            }
        };

        private readonly int round;
        private readonly Strike[] pattern;
        private readonly float pursuitSpeed;
        private readonly int rivalRest;
        private int patternIndex;
        private int rivalWait = 12;
        private int rivalAge;
        private int exchanges;
        private bool rivalAttacking;

        private HeroAction heroAction;
        private Strike heroStrike;
        private int heroAge;
        private int autoIndex;
        private int dodgeCooldown;
        private int art1Cooldown;
        private int dodgeBuffer;
        private Vector2 bufferedDirection;
        private int art1Buffer;
        private int art2Buffer;
        private int charge;
        private int counterTicks;
        private int chainTicks;
        private int comboTicks;
        private bool chained;
        private Vector2 manualAim;
        private Vector2 dodgeDirection;
        private Vector2 dodgeOrigin;
        private Vector2 shove;
        private float dodgeSide;

        private Strike RivalStrike => pattern[patternIndex];

        public Fighter Hero { get; }
        public Fighter Rival { get; }
        public bool Won { get; private set; }
        public bool Lost { get; private set; }
        public int Combo { get; private set; }
        public float DodgeReady => 1f - (float)dodgeCooldown / DodgeCooldown;
        public float Art1Ready => round < 0 ? 0f : counterTicks > 0 ? 1f : 1f - (float)art1Cooldown / Art1Cooldown;
        public float Art2Ready => (float)charge / FullCharge;
        public float AutoReady => round < 0 ? 0f : heroAction switch
        {
            HeroAction.Idle => 1f,
            HeroAction.Auto => Hero.Phase,
            _ => 0f
        };
        public float CounterLeft => counterTicks * Tick;
        public float CounterFraction => (float)counterTicks / CounterDuration;
        public bool CanChain => chainTicks > 0;
        public float ChainFraction => (float)chainTicks / ChainTicks;
        public bool Aiming => manualAim != Vector2.zero;
        private Vector2 AttackDirection => Aiming ? manualAim : Direction(Rival.Position - Hero.Position, Hero.Facing);
        public bool InRange => round >= 0 && AutoStrikes[autoIndex].Contains(Hero.Position, AttackDirection, Rival.Position);
        public bool Threatened => Warning && RivalStrike.Contains(Origin, Aim, Hero.Position);
        public bool Exposed => rivalAttacking && Vector2.Dot(Rival.Facing, Direction(Hero.Position - Rival.Position, -Rival.Facing)) < .30f;
        public bool Guarded => round == 3 && !Exposed && Rival.Action != Act.Hurt && (!rivalAttacking || (Warning && WarningProgress < .62f));
        public bool PerfectWindow => Warning && RivalStrike.Windup - rivalAge <= PerfectTicks;
        public float PerfectStart => 1f - (float)PerfectTicks / RivalStrike.Windup;
        public bool CanDodge => dodgeCooldown <= 1 && heroAction != HeroAction.Hurt && !Won && !Lost;
        public bool DodgeNow => PerfectWindow && Threatened && CanDodge;
        public bool DodgedInTime => Warning && heroAction == HeroAction.Dodge &&
            heroAge + RivalStrike.Windup - rivalAge <= PerfectTicks && RivalStrike.Contains(Origin, Aim, dodgeOrigin);
        public string Art1Name => counterTicks > 0 ? Counter.Name : Lunge.Name;
        public string Art2Name => Finish.Name;
        public bool Warning => rivalAttacking && rivalAge < RivalStrike.Windup;
        public Vector2 Origin { get; private set; }
        public Vector2 Aim { get; private set; }
        public float Reach => RivalStrike.Reach;
        public float HalfAngle => RivalStrike.HalfAngle;
        public float WarningProgress => rivalAttacking ? Math.Min(1f, (float)rivalAge / RivalStrike.Windup) : 0f;
        public string Threat => Warning ? RivalStrike.Name : "";

        public event Action<Cue, Vector2, Vector2, int> Cue;

        public bool NeedsTechnique { get; private set; }

        public Duel(int round, bool lesson = false)
        {
            if (round < -1 || round > 3)
                throw new ArgumentOutOfRangeException(nameof(round));

            this.round = round;
            NeedsTechnique = round == 0 && lesson;
            pattern = EnemyPatterns[round + 1];
            pursuitSpeed = round switch { 1 => 3.4f, 2 => 2.12f, 3 => 3.06f, _ => 2.22f };
            rivalRest = round switch { -1 => 33, 0 => 26, 1 => 19, 2 => 14, _ => 10 };

            int rivalHealth = round switch { -1 => 1, 0 => 85, 1 => 152, 2 => 208, _ => 265 };
            Hero = new Fighter(new Vector2(-1.6f, 0f), Vector2.right, 100);
            Rival = new Fighter(new Vector2(1.6f, 0f), Vector2.left, rivalHealth);
            Origin = Rival.Position;
            Aim = Rival.Facing;
        }

        public void Step(Vector2 move, bool dodge, bool art1, bool art2, Vector2 aim = default)
        {
            if (Won || Lost)
                return;

            manualAim = aim.normalized;
            if (Aiming) Hero.Facing = manualAim;
            move = Vector2.ClampMagnitude(move, 1f);
            dodgeCooldown = Math.Max(0, dodgeCooldown - 1);
            art1Cooldown = Math.Max(0, art1Cooldown - 1);
            if (comboTicks > 0 && --comboTicks == 0)
            {
                Combo = 0;
                autoIndex = 0;
            }

            if (dodge) bufferedDirection = move;
            dodgeBuffer = dodge ? BufferTicks : Math.Max(0, dodgeBuffer - 1);
            art1Buffer = art1 ? BufferTicks : Math.Max(0, art1Buffer - 1);
            art2Buffer = art2 ? BufferTicks : Math.Max(0, art2Buffer - 1);

            AcceptInput();
            // A press during a perfect dodge must survive until the step after contact.
            if (art1 && round >= 0 && DodgedInTime)
                art1Buffer = Math.Max(art1Buffer, RivalStrike.Windup - rivalAge + 1);

            // Consume the windows shown on the HUD before aging them.
            counterTicks = Math.Max(0, counterTicks - 1);
            chainTicks = Math.Max(0, chainTicks - 1);
            AdvanceHero(move);
            if (!Won)
                AdvanceRival();
        }

        private void AcceptInput()
        {
            if (dodgeBuffer > 0 && dodgeCooldown == 0 && heroAction != HeroAction.Hurt)
            {
                dodgeBuffer = 0;
                chainTicks = 0;
                dodgeCooldown = DodgeCooldown;
                dodgeOrigin = Hero.Position;
                dodgeDirection = bufferedDirection.sqrMagnitude > 0.04f
                    ? bufferedDirection.normalized
                    : Direction(Hero.Position - Rival.Position, -Hero.Facing);
                Vector2 line = Rival.Position - Hero.Position;
                dodgeSide = Vector2.Dot(Vector2.Perpendicular(line), dodgeDirection) < 0 ? -1 : 1;
                if (!Aiming) Hero.Facing = Direction(line, Hero.Facing);
                StartHeroAction(HeroAction.Dodge, Act.Dodge);
                Emit(Mare.Cue.Dodge, Hero.Position, ArenaPoint(Hero.Position + dodgeDirection * 2.4f));
                return;
            }

            bool recoveringFromArt = (heroAction == HeroAction.Lunge || heroAction == HeroAction.Finish ||
                heroAction == HeroAction.Counter) && heroAge >= heroStrike.Windup + 7;
            bool canStartArt = heroAction == HeroAction.Idle || heroAction == HeroAction.Auto || recoveringFromArt;
            bool canCounterFromDodge = heroAction == HeroAction.Dodge && heroAge >= 5 &&
                counterTicks > 0 && !DodgedInTime;
            if (round >= 0 && (canStartArt || canCounterFromDodge))
            {
                if (art1Buffer > 0 && (counterTicks > 0 || art1Cooldown == 0))
                {
                    art1Buffer = 0;
                    if (counterTicks > 0)
                    {
                        counterTicks = 0;
                        StartArt(HeroAction.Counter, Counter);
                    }
                    else
                    {
                        art1Cooldown = Art1Cooldown;
                        StartArt(HeroAction.Lunge, Lunge);
                    }
                    return;
                }

                if (canStartArt && art2Buffer > 0 && charge == FullCharge)
                {
                    art2Buffer = 0;
                    charge = 0;
                    StartArt(HeroAction.Finish, Finish);
                    return;
                }
            }

            if (heroAction == HeroAction.Idle && InRange)
            {
                heroStrike = AutoStrikes[autoIndex];
                StartHeroAction(HeroAction.Auto, heroStrike.Action);
            }
        }

        private void StartHeroAction(HeroAction action, Act name)
        {
            heroAction = action;
            heroAge = 0;
            Hero.Action = name;
            Hero.Phase = 0f;
        }

        private void StartArt(HeroAction action, Strike strike)
        {
            chained = chainTicks > 0;
            chainTicks = 0;
            heroStrike = strike;
            Hero.Facing = AttackDirection;
            StartHeroAction(action, strike.Action);
            Emit(Mare.Cue.Art, Hero.Position, Rival.Position);
        }

        private void AdvanceHero(Vector2 move)
        {
            heroAge++;
            Vector2 targetVelocity = move * Footwork.DuelSpeed;
            switch (heroAction)
            {
                case HeroAction.Dodge:
                    Vector2 toward = Rival.Position - Hero.Position;
                    float close = 1f - Mathf.InverseLerp(.85f, 1.88f, toward.magnitude);
                    float angle = Mathf.Max(0, Vector2.Dot(dodgeDirection, toward.normalized));
                    var tangent = Vector2.Perpendicular(toward.normalized) * dodgeSide;
                    Vector2 evade = Vector2.Lerp(dodgeDirection, tangent, close * Mathf.Sqrt(angle)).normalized;
                    float coast = Mathf.SmoothStep(0, 1, (heroAge - 7) / 12f);
                    targetVelocity = Vector2.Lerp(evade * 12.6f, move * Footwork.DuelSpeed, coast);
                    if (!Aiming) Hero.Facing = Direction(toward, Hero.Facing);
                    break;
                case HeroAction.Lunge:
                case HeroAction.Counter:
                    if (heroAge <= heroStrike.Windup)
                    {
                        float distance = Vector2.Distance(Hero.Position, Rival.Position);
                        float gap = Math.Max(0f, distance - 1.07f);
                        float speed = heroAction == HeroAction.Counter ? 36f : 11f;
                        float remaining = (heroStrike.Windup - heroAge + 1) * Tick;
                        Hero.Facing = AttackDirection;
                        targetVelocity = Hero.Facing * Math.Min(speed, gap / remaining);
                    }
                    else if (heroAge == heroStrike.Windup + 1)
                        Hero.Velocity = targetVelocity;
                    break;
                case HeroAction.Finish:
                    targetVelocity *= 0.72f;
                    break;
                case HeroAction.Hurt:
                    targetVelocity = shove * (1 - Mathf.Clamp01(heroAge / 10f));
                    break;
            }

            bool driven = heroAction is HeroAction.Dodge or HeroAction.Hurt ||
                (heroAction is HeroAction.Lunge or HeroAction.Counter && heroAge <= heroStrike.Windup);
            Vector2 velocity = driven ? targetVelocity : Footwork.Duel(Hero.Velocity, targetVelocity, Tick);

            Vector2 position = ArenaPoint(Hero.Position + velocity * Tick);
            Vector2 awayFromRival = position - Rival.Position;
            if (awayFromRival.sqrMagnitude < BodyGap * BodyGap)
            {
                var radial = Direction(awayFromRival, -Hero.Facing);
                position = Rival.Position + radial * BodyGap;
                if (position.sqrMagnitude > ArenaRadius * ArenaRadius)
                {
                    Vector2 outward = Rival.Position.normalized;
                    float dist = Rival.Position.magnitude;
                    float along = (ArenaRadius * ArenaRadius - dist * dist - BodyGap * BodyGap) / (2 * dist);
                    var side = Vector2.Perpendicular(outward);
                    float across = Mathf.Sqrt(Mathf.Max(0, BodyGap * BodyGap - along * along));
                    position = Rival.Position + along * outward + side * (Vector2.Dot(radial, side) < 0 ? -across : across);
                }
            }

            Hero.Velocity = (position - Hero.Position) / Tick;
            Hero.Position = position;

            switch (heroAction)
            {
                case HeroAction.Idle:
                    if (Aiming) return;
                    Hero.Facing = round >= 0 && (Rival.Position - Hero.Position).sqrMagnitude < 8
                        ? Direction(Rival.Position - Hero.Position, Hero.Facing) : Direction(move, Hero.Facing);
                    return;
                case HeroAction.Dodge:
                    Hero.Phase = (float)heroAge / DodgeDuration;
                    if (heroAge >= DodgeDuration)
                        StartHeroAction(HeroAction.Idle, Act.Idle);
                    return;
                case HeroAction.Hurt:
                    const int HurtDuration = 14;
                    Hero.Phase = (float)heroAge / HurtDuration;
                    if (heroAge >= HurtDuration)
                        StartHeroAction(HeroAction.Idle, Act.Idle);
                    return;
                case HeroAction.Auto:
                    if (heroAge <= heroStrike.Windup)
                        Hero.Facing = AttackDirection;
                    break;
            }

            Hero.Phase = heroStrike.Progress(heroAge);
            if (heroAge == heroStrike.Windup)
                ResolveHeroStrike();
            if (!Won && heroAge >= heroStrike.Windup + heroStrike.Recovery)
                StartHeroAction(HeroAction.Idle, Act.Idle);
        }

        private void ResolveHeroStrike()
        {
            Emit(Mare.Cue.Swing, Hero.Position, ArenaPoint(Hero.Position + Hero.Facing * heroStrike.Reach));
            if (!heroStrike.Contains(Hero.Position, Hero.Facing, Rival.Position))
            {
                Emit(Mare.Cue.Miss, Hero.Position, Rival.Position);
                return;
            }

            bool auto = heroAction == HeroAction.Auto;
            bool flank = round > 0 && Exposed;
            int damage = auto && Guarded ? 2 : heroStrike.Damage;
            if (flank) damage += auto ? 3 : 9;
            int bonus = chained && !auto ? (heroAction == HeroAction.Finish ? 12 : 7) : 0;
            if (!auto) NeedsTechnique = false;
            damage = Math.Min(Rival.Hp - (NeedsTechnique ? 1 : 0), damage + bonus);
            if (damage == 0)
            {
                Emit(Mare.Cue.Practice, Hero.Position, Rival.Position);
                return;
            }
            Rival.Hp -= damage;
            Combo++;
            comboTicks = 73;

            if (auto)
            {
                autoIndex = (autoIndex + 1) % AutoStrikes.Length;
                chainTicks = ChainTicks;
                charge = Math.Min(FullCharge, charge + (flank ? 2 : 1));
            }
            else if (heroAction != HeroAction.Finish)
            {
                charge = Math.Min(FullCharge, charge + (heroAction == HeroAction.Counter ? 3 : 2));
            }

            Emit(Mare.Cue.Hit, Hero.Position, Rival.Position, damage);
            if (bonus > 0) Emit(Mare.Cue.Chain, Hero.Position, Rival.Position);
            else if (flank && heroAction != HeroAction.Counter) Emit(Mare.Cue.Flank, Hero.Position, Rival.Position);
            if (heroAction == HeroAction.Counter)
                Emit(Mare.Cue.Counter, Hero.Position, Rival.Position, damage);

            if (Rival.Hp == 0)
            {
                EndDuel(true);
                return;
            }

            bool canBreak = heroAction == HeroAction.Counter ||
                (heroAction == HeroAction.Finish && (round < 3 || WarningProgress < 0.7f));
            if (Warning && canBreak)
            {
                FinishRivalAttack(34, Act.Hurt);
                Emit(Mare.Cue.Break, Hero.Position, Rival.Position);
            }
        }

        private void AdvanceRival()
        {
            if (!rivalAttacking)
            {
                Vector2 offset = Hero.Position - Rival.Position;
                float distance = offset.magnitude;
                Rival.Facing = Direction(offset, Rival.Facing);
                if (rivalWait > 0)
                {
                    rivalWait--;
                    if (rivalWait == 0)
                        Rival.Action = Act.Idle;
                }

                float startRange = RivalStrike.Reach * 0.87f;
                if (distance <= startRange && rivalWait == 0)
                {
                    rivalAttacking = true;
                    rivalAge = 0;
                    Origin = Rival.Position;
                    Aim = Rival.Facing;
                    Rival.Action = RivalStrike.Action;
                    Rival.Phase = 0f;
                    Rival.Velocity = Vector2.zero;
                    return;
                }

                float speed = Math.Min(pursuitSpeed, Math.Max(0f, distance - startRange * .88f) / Tick);
                Vector2 desired = Rival.Facing * speed;
                if (rivalWait > 0 && exchanges > 0 && (round == 1 || round == 3))
                {
                    float strafe = round == 1 ? 3.15f : 1.93f;
                    desired = Vector2.Perpendicular(Rival.Facing) * (exchanges % 2 == 0 ? strafe : -strafe);
                    if (distance < 1.35f) desired -= Rival.Facing * 1.9f;
                }
                Vector2 motion = Rival.Action == Act.Hurt ? Vector2.zero : Vector2.MoveTowards(Rival.Velocity, desired, .42f);
                Vector2 position = ArenaPoint(Rival.Position + motion * Tick);
                if ((position - Hero.Position).sqrMagnitude < BodyGap * BodyGap) position = Rival.Position;
                Rival.Velocity = (position - Rival.Position) / Tick;
                Rival.Position = position;
                Rival.Phase = Rival.Action == Act.Hurt ? 1f - (float)rivalWait / 34 : 0f;
                return;
            }

            rivalAge++;
            Rival.Phase = Warning
                ? 0.38f * rivalAge / (RivalStrike.Windup - 1)
                : RivalStrike.Progress(rivalAge);
            if (rivalAge == RivalStrike.Windup)
                ResolveRivalStrike();
            if (!Won && !Lost && rivalAge >= RivalStrike.Windup + RivalStrike.Recovery)
                FinishRivalAttack(rivalRest, Act.Idle);
        }

        private void ResolveRivalStrike()
        {
            Strike strike = RivalStrike;
            Emit(Mare.Cue.Swing, Origin, ArenaPoint(Origin + Aim * strike.Reach));
            bool dodging = heroAction == HeroAction.Dodge;
            if (dodging && heroAge <= PerfectTicks && strike.Contains(Origin, Aim, dodgeOrigin))
            {
                if (round >= 0)
                    counterTicks = CounterDuration;
                Emit(Mare.Cue.Perfect, Hero.Position, Origin);
                if (round < 0)
                    EndDuel(true);
                return;
            }

            if (!strike.Contains(Origin, Aim, Hero.Position) || (dodging && heroAge <= 13))
            {
                Emit(Mare.Cue.Miss, Origin, Hero.Position);
                return;
            }

            int damage = Math.Min(Hero.Hp, strike.Damage);
            Hero.Hp -= damage;
            Combo = 0;
            comboTicks = 0;
            autoIndex = 0;
            chainTicks = 0;
            counterTicks = 0;
            var incoming = Direction(Origin - Hero.Position, Hero.Facing);
            if (!Aiming) Hero.Facing = incoming;
            shove = -incoming * (round == 2 ? 8.6f : 5.2f);
            Hero.Velocity = Vector2.zero;
            StartHeroAction(HeroAction.Hurt, Act.Hurt);
            Emit(Mare.Cue.Harm, Origin, Hero.Position, damage);
            if (Hero.Hp == 0)
                EndDuel(false);
        }

        private void FinishRivalAttack(int rest, Act action)
        {
            rivalAttacking = false;
            exchanges++;
            patternIndex = (patternIndex + 1) % pattern.Length;
            rivalWait = rest;
            Rival.Action = action;
            Rival.Phase = 0f;
        }

        private void EndDuel(bool win)
        {
            Won = win;
            Lost = !win;
            rivalAttacking = false;
            Hero.Action = win ? Act.Cheer : Act.Down;
            Rival.Action = win && round >= 0 ? Act.Down : win ? Act.Idle : Act.Cheer;
            Hero.Phase = Rival.Phase = 0f;
            Hero.Velocity = Rival.Velocity = Vector2.zero;
        }

        private static Vector2 ArenaPoint(Vector2 position) => Vector2.ClampMagnitude(position, ArenaRadius);

        private static Vector2 Direction(Vector2 offset, Vector2 fallback) =>
            offset.sqrMagnitude > 0.000001f ? offset.normalized : fallback;

        private void Emit(Cue cue, Vector2 source, Vector2 impact, int damage = 0) =>
            Cue?.Invoke(cue, source, impact, damage);
    }
}
