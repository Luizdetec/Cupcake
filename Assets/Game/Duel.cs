using System;
using UnityEngine;

namespace Mare
{
    public sealed class Fighter
    {
        public Vector2 Position { get; internal set; }
        public Vector2 Velocity { get; internal set; }
        public Vector2 Facing { get; internal set; }
        public int Hp { get; internal set; }
        public int MaxHp { get; }
        public string Action { get; internal set; } = "idle";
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
        private const float BodyGap = 0.52f;
        private const float ContactPhase = 0.42f;
        private const int BufferTicks = 9;
        private const int DodgeDuration = 19;
        private const int DodgeCooldown = 34;
        private const int PerfectTicks = 10;
        private const int Art1Cooldown = 78;
        private const int FullCharge = 6;
        private const int CounterDuration = 102;

        private readonly struct Strike
        {
            public readonly string Action;
            public readonly string Name;
            public readonly int Windup;
            public readonly int Recovery;
            public readonly int Damage;
            public readonly float Reach;
            public readonly float HalfAngle;
            public readonly float Alignment;

            public Strike(string action, string name, int windup, int recovery, int damage,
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
            new Strike("attack", "", 8, 14, 6, 1.58f, 62f),
            new Strike("reverse", "", 7, 12, 7, 1.62f, 72f),
            new Strike("thrust", "", 9, 15, 9, 1.75f, 38f)
        };

        private static readonly Strike Lunge = new Strike("thrust", "Estocada", 10, 16, 18, 1.58f, 45f);
        private static readonly Strike Finish = new Strike("spin", "Giro de Maré", 14, 19, 36, 2.35f, 180f);
        private static readonly Strike Counter = new Strike("counter", "Contra-ataque", 7, 14, 27, 1.90f, 68f);

        private static readonly Strike[][] EnemyPatterns =
        {
            new[] { new Strike("attack", "Golpe de treino", 50, 50, 20, 1.78f, 75f) },
            new[] { new Strike("attack", "Corte aberto", 45, 34, 9, 1.53f, 69f) },
            new[]
            {
                new Strike("attack", "Corte aberto", 42, 29, 26, 1.65f, 63f),
                new Strike("thrust", "Estocada longa", 35, 34, 28, 2.30f, 29f)
            },
            new[]
            {
                new Strike("reverse", "Varredura", 34, 24, 30, 1.95f, 105f),
                new Strike("spin", "Giro de guarda", 46, 34, 34, 2.18f, 180f),
                new Strike("reverse", "Varredura", 34, 24, 30, 1.95f, 105f)
            },
            new[]
            {
                new Strike("thrust", "Estocada do Farol", 32, 24, 33, 2.65f, 27f),
                new Strike("spin", "Onda circular", 43, 31, 38, 2.48f, 180f),
                new Strike("reverse", "Corte de retorno", 29, 24, 34, 2.04f, 115f)
            }
        };

        private readonly int round;
        private readonly Strike[] pattern;
        private readonly float pursuitSpeed;
        private readonly int rivalRest;
        private int patternIndex;
        private int rivalWait = 12;
        private int rivalAge;
        private bool rivalAttacking;

        private HeroAction heroAction;
        private Strike heroStrike;
        private int heroAge;
        private int autoIndex;
        private int dodgeCooldown;
        private int art1Cooldown;
        private int dodgeBuffer;
        private int art1Buffer;
        private int art2Buffer;
        private int charge;
        private int counterTicks;
        private int chainTicks;
        private int comboTicks;
        private bool chained;
        private Vector2 dodgeDirection;
        private Vector2 dodgeOrigin;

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
        public bool CanChain => chainTicks > 0;
        public bool PerfectWindow => Warning && RivalStrike.Windup - rivalAge <= PerfectTicks;
        public string Art1Name => counterTicks > 0 ? Counter.Name : Lunge.Name;
        public string Art2Name => Finish.Name;
        public bool Warning => rivalAttacking && rivalAge < RivalStrike.Windup;
        public Vector2 Origin { get; private set; }
        public Vector2 Aim { get; private set; }
        public float Reach => RivalStrike.Reach;
        public float HalfAngle => RivalStrike.HalfAngle;
        public float WarningProgress => rivalAttacking ? Math.Min(1f, (float)rivalAge / RivalStrike.Windup) : 0f;
        public string Threat => Warning ? RivalStrike.Name : "";

        public event Action<string, Vector2, Vector2, int> Cue;

        public Duel(int round)
        {
            if (round < -1 || round > 3)
                throw new ArgumentOutOfRangeException(nameof(round));

            this.round = round;
            pattern = EnemyPatterns[round + 1];
            pursuitSpeed = 2.22f + Math.Max(0, round) * 0.24f;
            rivalRest = round switch { -1 => 33, 0 => 26, 1 => 19, 2 => 14, _ => 10 };

            int rivalHealth = round switch { -1 => 1, 0 => 85, 1 => 152, 2 => 208, _ => 265 };
            Hero = new Fighter(new Vector2(-1.6f, 0f), Vector2.right, 100);
            Rival = new Fighter(new Vector2(1.6f, 0f), Vector2.left, rivalHealth);
            Origin = Rival.Position;
            Aim = Rival.Facing;
        }

        public void Step(Vector2 move, bool dodge, bool art1, bool art2)
        {
            if (Won || Lost)
                return;

            move = Vector2.ClampMagnitude(move, 1f);
            dodgeCooldown = Math.Max(0, dodgeCooldown - 1);
            art1Cooldown = Math.Max(0, art1Cooldown - 1);
            counterTicks = Math.Max(0, counterTicks - 1);
            chainTicks = Math.Max(0, chainTicks - 1);
            if (comboTicks > 0 && --comboTicks == 0)
            {
                Combo = 0;
                autoIndex = 0;
            }

            dodgeBuffer = dodge ? BufferTicks : Math.Max(0, dodgeBuffer - 1);
            art1Buffer = art1 ? BufferTicks : Math.Max(0, art1Buffer - 1);
            art2Buffer = art2 ? BufferTicks : Math.Max(0, art2Buffer - 1);

            AcceptInput(move);
            AdvanceHero(move);
            if (!Won)
                AdvanceRival();
        }

        private void AcceptInput(Vector2 move)
        {
            if (dodgeBuffer > 0 && dodgeCooldown == 0 && heroAction != HeroAction.Hurt)
            {
                dodgeBuffer = 0;
                dodgeCooldown = DodgeCooldown;
                dodgeOrigin = Hero.Position;
                dodgeDirection = move.sqrMagnitude > 0.04f
                    ? move.normalized
                    : Direction(Hero.Position - Rival.Position, -Hero.Facing);
                Hero.Facing = dodgeDirection;
                StartHeroAction(HeroAction.Dodge, "dodge");
                Emit("dodge", Hero.Position, ArenaPoint(Hero.Position + dodgeDirection * 2.4f));
                return;
            }

            bool recoveringFromArt = (heroAction == HeroAction.Lunge || heroAction == HeroAction.Finish ||
                heroAction == HeroAction.Counter) && heroAge >= heroStrike.Windup + 7;
            bool canStartArt = heroAction == HeroAction.Idle || heroAction == HeroAction.Auto || recoveringFromArt;
            bool canCounterFromDodge = heroAction == HeroAction.Dodge && heroAge >= 5 && counterTicks > 0;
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

            if (round >= 0 && heroAction == HeroAction.Idle)
            {
                Strike auto = AutoStrikes[autoIndex];
                if ((Rival.Position - Hero.Position).sqrMagnitude <= auto.Reach * auto.Reach)
                {
                    heroStrike = auto;
                    StartHeroAction(HeroAction.Auto, auto.Action);
                }
            }
        }

        private void StartHeroAction(HeroAction action, string name)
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
            Hero.Facing = Direction(Rival.Position - Hero.Position, Hero.Facing);
            StartHeroAction(action, strike.Action);
            Emit("art", Hero.Position, Rival.Position);
            if (chained)
                Emit("chain", Hero.Position, Rival.Position);
        }

        private void AdvanceHero(Vector2 move)
        {
            heroAge++;
            Vector2 targetVelocity = move * 3.75f;
            switch (heroAction)
            {
                case HeroAction.Dodge:
                    targetVelocity = dodgeDirection * (heroAge <= 11 ? 11f : 5.7f);
                    break;
                case HeroAction.Lunge:
                case HeroAction.Counter:
                    if (heroAge <= heroStrike.Windup)
                    {
                        float distance = Vector2.Distance(Hero.Position, Rival.Position);
                        float gap = Math.Max(0f, distance - .89f);
                        float speed = heroAction == HeroAction.Counter ? 36f : 11f;
                        float remaining = (heroStrike.Windup - heroAge + 1) * Tick;
                        targetVelocity = Hero.Facing * Math.Min(speed, gap / remaining);
                    }
                    else if (heroAge == heroStrike.Windup + 1)
                        Hero.Velocity = targetVelocity;
                    break;
                case HeroAction.Finish:
                    targetVelocity *= 0.72f;
                    break;
                case HeroAction.Hurt:
                    targetVelocity = Vector2.zero;
                    break;
            }

            Vector2 velocity = heroAction == HeroAction.Dodge || heroAction == HeroAction.Hurt
                ? targetVelocity
                : Vector2.MoveTowards(Hero.Velocity, targetVelocity, 0.72f);
            if ((heroAction == HeroAction.Lunge || heroAction == HeroAction.Counter) && heroAge <= heroStrike.Windup)
                velocity = targetVelocity;

            Vector2 position = ArenaPoint(Hero.Position + velocity * Tick);
            Vector2 awayFromRival = position - Rival.Position;
            if (awayFromRival.sqrMagnitude < BodyGap * BodyGap)
                position = ArenaPoint(Rival.Position + Direction(awayFromRival, -Hero.Facing) * BodyGap);

            Hero.Velocity = (position - Hero.Position) / Tick;
            Hero.Position = position;

            switch (heroAction)
            {
                case HeroAction.Idle:
                    Hero.Facing = Direction(move, Hero.Facing);
                    return;
                case HeroAction.Dodge:
                    Hero.Phase = (float)heroAge / DodgeDuration;
                    if (heroAge >= DodgeDuration)
                        StartHeroAction(HeroAction.Idle, "idle");
                    return;
                case HeroAction.Hurt:
                    const int HurtDuration = 14;
                    Hero.Phase = (float)heroAge / HurtDuration;
                    if (heroAge >= HurtDuration)
                        StartHeroAction(HeroAction.Idle, "idle");
                    return;
                case HeroAction.Auto:
                    if (heroAge <= heroStrike.Windup)
                        Hero.Facing = Direction(Rival.Position - Hero.Position, Hero.Facing);
                    break;
            }

            Hero.Phase = heroStrike.Progress(heroAge);
            if (heroAge == heroStrike.Windup)
                ResolveHeroStrike();
            if (!Won && heroAge >= heroStrike.Windup + heroStrike.Recovery)
                StartHeroAction(HeroAction.Idle, "idle");
        }

        private void ResolveHeroStrike()
        {
            Emit("swing", Hero.Position, ArenaPoint(Hero.Position + Hero.Facing * heroStrike.Reach));
            if (!heroStrike.Contains(Hero.Position, Hero.Facing, Rival.Position))
            {
                Emit("miss", Hero.Position, Rival.Position);
                return;
            }

            bool auto = heroAction == HeroAction.Auto;
            bool guarded = round == 3 && (!rivalAttacking || (Warning && WarningProgress < 0.62f));
            int damage = auto && guarded ? 2 : heroStrike.Damage;
            int bonus = chained && !auto ? (heroAction == HeroAction.Finish ? 12 : 7) : 0;
            damage = Math.Min(Rival.Hp, damage + bonus);
            Rival.Hp -= damage;
            Combo++;
            comboTicks = 73;

            if (auto)
            {
                autoIndex = (autoIndex + 1) % AutoStrikes.Length;
                chainTicks = 23;
                charge = Math.Min(FullCharge, charge + 1);
            }
            else if (heroAction != HeroAction.Finish)
            {
                charge = Math.Min(FullCharge, charge + (heroAction == HeroAction.Counter ? 3 : 2));
            }

            Emit("hit", Hero.Position, Rival.Position, damage);
            if (heroAction == HeroAction.Counter)
                Emit("counter", Hero.Position, Rival.Position, damage);

            if (Rival.Hp == 0)
            {
                EndDuel(true);
                return;
            }

            bool canBreak = heroAction == HeroAction.Counter ||
                (heroAction == HeroAction.Finish && (round < 3 || WarningProgress < 0.7f));
            if (Warning && canBreak)
            {
                FinishRivalAttack(34, "hurt");
                Emit("break", Hero.Position, Rival.Position);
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
                        Rival.Action = "idle";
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

                float step = Math.Min(pursuitSpeed * Tick, Math.Max(0f, distance - startRange * 0.84f));
                if (Rival.Action == "hurt")
                    step = 0f;
                Vector2 position = ArenaPoint(Rival.Position + Rival.Facing * step);
                Rival.Velocity = (position - Rival.Position) / Tick;
                Rival.Position = position;
                Rival.Phase = Rival.Action == "hurt" ? 1f - (float)rivalWait / 34 : 0f;
                return;
            }

            rivalAge++;
            Rival.Phase = Warning
                ? 0.38f * rivalAge / (RivalStrike.Windup - 1)
                : RivalStrike.Progress(rivalAge);
            if (rivalAge == RivalStrike.Windup)
                ResolveRivalStrike();
            if (!Won && !Lost && rivalAge >= RivalStrike.Windup + RivalStrike.Recovery)
                FinishRivalAttack(rivalRest, "idle");
        }

        private void ResolveRivalStrike()
        {
            Strike strike = RivalStrike;
            Emit("swing", Origin, ArenaPoint(Origin + Aim * strike.Reach));
            bool dodging = heroAction == HeroAction.Dodge;
            if (dodging && heroAge <= PerfectTicks && strike.Contains(Origin, Aim, dodgeOrigin))
            {
                if (round >= 0)
                    counterTicks = CounterDuration;
                Emit("perfect", Hero.Position, Origin);
                if (round < 0)
                    EndDuel(true);
                return;
            }

            if (!strike.Contains(Origin, Aim, Hero.Position) || (dodging && heroAge <= 13))
            {
                Emit("miss", Origin, Hero.Position);
                return;
            }

            int damage = Math.Min(Hero.Hp, strike.Damage);
            Hero.Hp -= damage;
            Combo = 0;
            comboTicks = 0;
            autoIndex = 0;
            chainTicks = 0;
            counterTicks = 0;
            Hero.Facing = Direction(Origin - Hero.Position, Hero.Facing);
            Hero.Velocity = Vector2.zero;
            StartHeroAction(HeroAction.Hurt, "hurt");
            Emit("harm", Origin, Hero.Position, damage);
            if (Hero.Hp == 0)
                EndDuel(false);
        }

        private void FinishRivalAttack(int rest, string action)
        {
            rivalAttacking = false;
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
            Hero.Action = win ? "cheer" : "down";
            Rival.Action = win && round >= 0 ? "down" : win ? "idle" : "cheer";
            Hero.Phase = Rival.Phase = 0f;
            Hero.Velocity = Rival.Velocity = Vector2.zero;
        }

        private static Vector2 ArenaPoint(Vector2 position) => Vector2.ClampMagnitude(position, ArenaRadius);

        private static Vector2 Direction(Vector2 offset, Vector2 fallback) =>
            offset.sqrMagnitude > 0.000001f ? offset.normalized : fallback;

        private void Emit(string cue, Vector2 source, Vector2 impact, int damage = 0) =>
            Cue?.Invoke(cue, source, impact, damage);
    }
}
