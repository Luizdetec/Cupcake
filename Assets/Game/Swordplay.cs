using System.Collections.Generic;
using UnityEngine;
using static Mare.Ink;

namespace Mare
{
    // The kinds of blow that land differently. Weight (light or strong) is the other half of how a blow lands.
    enum Blow { Plain, Blocked, Spin, Counter, Hurt }

    // How one blow lands: what it sounds like, its colour and sparks, how hard the struck cat flashes and leans,
    // the camera kick and zoom, the hit-stop hold and the gamepad pulse.
    struct Impact
    {
        public Sfx Sound;
        public Color Tint;
        public int Sparks;
        public float Spread, Flash, Lean, Kick, Zoom, Hold;
        public bool Heavy, Parry;
        public Pulse Rumble;
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Swordplay
    {
        const float Tick = 1f / 60;
        // A hit of this much damage or more lands strong. Below this share of her health Cupcake is in peril.
        const int StrongDamage = 15;
        const float PerilShare = .25f;
        static readonly Pulse Graze = new(.12f, .28f, .09f);
        static readonly Impact Light = new()
        {
            Sound = Sfx.Hit, Tint = Mint, Sparks = 12, Spread = .84f,
            Flash = .31f, Lean = .079f, Kick = .047f, Zoom = .043f, Hold = .019f
        };
        static readonly Impact Strong = new()
        {
            Sound = Sfx.Heavy, Tint = Gold, Sparks = 22, Spread = 1.3f, Heavy = true,
            Flash = .46f, Lean = .21f, Kick = .126f, Zoom = .16f, Hold = .049f, Rumble = new(.32f, .6f, .14f)
        };
        // A kind changes only what sets it apart from the weight it lands with. A new kind of blow is one new row.
        static readonly Dictionary<Blow, System.Func<Impact, Impact>> Kinds = new()
        {
            [Blow.Plain] = blow => blow,
            [Blow.Blocked] = blow => { blow.Sound = Sfx.Guard; blow.Parry = true; blow.Flash = .08f; blow.Lean = .025f; blow.Kick = .015f; return blow; },
            [Blow.Spin] = blow => { blow.Kick = .21f; blow.Zoom = .32f; blow.Hold = .066f; return blow; },
            [Blow.Counter] = blow => { blow.Sound = Sfx.Riposte; blow.Kick = .175f; blow.Hold = .066f; return blow; },
            [Blow.Hurt] = blow => { blow.Sound = Sfx.Harm; blow.Tint = Coral; blow.Flash = .54f; blow.Lean = .13f; blow.Rumble = new(.6f, .35f, .32f); return blow; }
        };

        readonly CatRig hero;
        readonly Dictionary<Cat, CatRig> opponents = new();
        readonly Hud hud;
        readonly Soundtrack sound;
        readonly Rumble rumble;
        readonly CombatInk ink;
        readonly Settings settings;
        readonly TrailRenderer blade;
        readonly Dictionary<Cat, TrailRenderer> blades = new();
        CatRig opponent;
        TrailRenderer enemyBlade;
        float time, held, heroFlash, enemyFlash, beat, finalPose;
        bool dodge, thrust, spin;
        Vector2 dodgeMove;
        public float Applause { get; private set; }
        public float Focus { get; private set; }
        Vector2 leanHero, leanFoe;
        readonly struct PoseSample
        {
            public readonly Vector2 position;
            readonly Act action;
            readonly float phase;

            public PoseSample(Fighter fighter)
            {
                position = fighter.Position;
                action = fighter.Action;
                phase = fighter.Phase;
            }

            public float Phase(Fighter fighter, float blend) =>
                action == fighter.Action && phase <= fighter.Phase
                    ? Mathf.Lerp(phase, fighter.Phase, blend) : fighter.Phase;
        }

        PoseSample oldHero, oldRival;
        public Duel Fight { get; private set; }
        public Rival Rival { get; private set; }
        public Vector3 Center { get; private set; }
        public Vector3 Target => (hero.Root.position + opponent.Root.position) * .5f;
        public float Distance => Vector3.Distance(hero.Root.position, opponent.Root.position);
        Vector3 kickDirection;
        float sinceHit, kick;
        Act? winningCut;
        float lastPhase;
        public Vector3 Impulse => settings.ReduceMotion ? Vector3.zero : kickDirection * (kick * Mathf.Exp(-24 * sinceHit) * Mathf.Cos(76 * sinceHit));
        public float Zoom { get; private set; }
        public float VictoryPose => Fight.Won ? Mathf.SmoothStep(0, 1, (finalPose - .30f) / .42f) : 0;
        public bool Over => finalPose > 1.12f;
        public bool Peril => Fight != null && !Fight.Won && !Fight.Lost && Fight.Hero.Hp < Fight.Hero.MaxHp * PerilShare;

        public Swordplay(Transform root, CatRig actor, CombatInk effects, Soundtrack audio, Rumble pad, Hud view, Settings options)
        {
            hero = actor; hud = view; sound = audio; rumble = pad; ink = effects; settings = options;
            blade = ink.Trail(hero.Tip, Mint, .36f);
            foreach (var rival in Rivals.All)
            {
                if (opponents.ContainsKey(rival.Cat)) continue;
                if (!Looks.Of(rival.Cat).Armed)
                    throw new System.InvalidOperationException($"{rival.Name} luta como {rival.Cat}, que precisa de Armed em Cats/Look.cs.");
                var rig = opponents[rival.Cat] = new CatRig(root, rival.Cat);
                blades[rival.Cat] = ink.Trail(rig.Tip, Coral, .4f);
                rig.Root.gameObject.SetActive(false);
            }
        }

        public void End()
        {
            if (opponent != null) opponent.Root.gameObject.SetActive(false);
            blade.emitting = false;
            blade.Clear();
            if (enemyBlade != null) { enemyBlade.emitting = false; enemyBlade.Clear(); }
            if (Fight != null) Fight.Cue -= React;
            Fight = null;
            ink.Clear();
        }

        public void Start(Rival rival, bool lesson = false)
        {
            End();
            Rival = rival;
            Center = rival.Arena;
            Fight = new Duel(rival, lesson);
            Fight.Cue += React;
            opponent = opponents[rival.Cat];
            enemyBlade = blades[rival.Cat];
            opponent.Root.gameObject.SetActive(true);
            oldHero = new PoseSample(Fight.Hero);
            oldRival = new PoseSample(Fight.Rival);
            leanHero = leanFoe = Vector2.zero;
            time = held = heroFlash = enemyFlash = beat = finalPose = kick = Zoom = Applause = Focus = 0;
            dodge = thrust = spin = false;
            winningCut = null;
            hero.Place(Center + oldHero.position.XZ(), 90);
            opponent.Place(Center + oldRival.position.XZ(), -90);
            enemyBlade.Clear();
            enemyBlade.emitting = false;
            sound.Play(Sfx.Bell, .64f);
        }

        // Forgets the commands waiting for the next tick, so a pause does not fire them on resume.
        public void Release() => dodge = thrust = spin = false;

        void React(Cue cue, Vector2 from, Vector2 to, int damage)
        {
            var point = Center + to.XZ(1.02f);
            var direction = (to - from).normalized;
            switch (cue)
            {
                case Cue.Dodge:
                    ink.StartWake(Center + from.XZ(), false);
                    ink.Spray(Center + from.XZ(.35f), Mint, 10, .57f);
                    sound.Play(Sfx.Dodge, .67f);
                    if (Rival.WonByDodge && Fight.Warning && Fight.Threatened && !Fight.PerfectWindow)
                        hud.Notify("Cedo! Espere o AGORA.", Gold, 1.35f);
                    break;
                case Cue.Art:
                    if (Fight.Hero.Action == Act.Counter) ink.StartWake(Center + from.XZ(), true);
                    sound.Play(Fight.Hero.Action == Act.Spin ? Sfx.Whirl : Sfx.Charge, .54f);
                    ink.Wave(Center + from.XZ(.11f), Gold, .96f);
                    break;
                case Cue.Swing:
                    sound.Play(Sfx.Swing, .48f);
                    if (Fight.Hero.Action == Act.Spin && from == Fight.Hero.Position)
                        ink.Whirl(Center + from.XZ());
                    break;
                case Cue.Chain:
                    hud.Notify("Elo de maré!", Mint, .69f);
                    sound.Play(Sfx.Chain, .31f);
                    break;
                case Cue.Flank:
                    sound.Play(Sfx.Plink, .24f);
                    break;
                case Cue.Practice:
                    sound.Play(Sfx.Guard, .35f);
                    if (!Fight.Warning && Fight.Art1Ready >= 1)
                        hud.Notify(Hint.UseThrust, Gold, .8f);
                    break;
                case Cue.Perfect:
                    sound.Play(Sfx.Perfect, .82f);
                    Applause = 1;
                    ink.Starburst(Center + from.XZ(.76f), Mint);
                    ink.Wave(Center + from.XZ(.13f), Mint, 2.2f);
                    ink.Spray(Center + from.XZ(.75f), Mint, 21, 1.18f);
                    hud.Notify("Esquiva perfeita", Mint, .94f);
                    rumble.Play(Graze);
                    beat = .31f;
                    Zoom = .32f;
                    break;
                case Cue.Hit:
                case Cue.Harm:
                    bool hurt = cue == Cue.Harm;
                    if (hurt && Rival.WonByDodge && Fight.Hero.Hp > 0)
                        hud.Notify("Esquive no AGORA", Gold, 1.3f);
                    var kind = hurt ? Blow.Hurt
                        : Fight.Hero.Action == Act.Spin ? Blow.Spin
                        : Fight.Hero.Action == Act.Counter ? Blow.Counter
                        : damage == 2 && Fight.Guarded && Fight.Rival.Hp > 0 ? Blow.Blocked
                        : Blow.Plain;
                    var blow = Kinds[kind](damage >= StrongDamage ? Strong : Light);
                    sound.Play(blow.Sound, .79f);
                    hud.Number(point - Vector3.up, damage, hurt, direction.x, blow.Parry);
                    if (blow.Parry) ink.Parry(point, direction.XZ());
                    else
                    {
                        ink.Strike(Center + from.XZ(), Center + to.XZ(), blow.Tint, blow.Heavy, Fight.Combo % 2 == 1);
                        ink.Spray(point, blow.Tint, blow.Sparks, blow.Spread);
                    }
                    if (blow.Heavy) ink.Wave(Center + to.XZ(.12f), blow.Tint, 1.38f);
                    if (hurt) { heroFlash = blow.Flash; leanHero = direction * blow.Lean; }
                    else { enemyFlash = blow.Flash; leanFoe = direction * blow.Lean; }
                    rumble.Play(blow.Rumble);
                    sinceHit = 0;
                    kickDirection = (direction.XZ(.37f) + Vector3.up * (direction.y * .42f)).normalized;
                    kick = blow.Kick;
                    Zoom = blow.Zoom;
                    held = blow.Hold;
                    if (!hurt && Fight.Rival.Hp == 0)
                    {
                        winningCut = Fight.Hero.Action;
                        lastPhase = Fight.Hero.Phase;
                        beat = .46f;
                        held = .089f;
                    }
                    break;
                case Cue.Counter:
                    hud.Notify("Contra-ataque!", Gold, .94f);
                    ink.Starburst(point, Gold);
                    break;
                case Cue.Break:
                    Applause = 1;
                    hud.Notify("Guarda quebrada", Gold, .73f);
                    break;
            }
        }

        public void Update(Controls c, float dt)
        {
            if (c.dodge) dodgeMove = c.move;
            dodge |= c.dodge; thrust |= c.thrust; spin |= c.spin;
            beat = Mathf.Max(0, beat - dt);
            Applause = Mathf.Max(0, Applause - dt);
            sinceHit += dt;
            Zoom = Mathf.MoveTowards(Zoom, 0, dt * 1.1f);
            float motion = Mathf.Max(0, dt - held);
            held = Mathf.Max(0, held - dt);
            if (beat > 0) motion *= .48f;
            // Slow the decision, not the dodge that follows the button press.
            float now = settings.ExtraDodgeTime ? Mathf.Min(.5f, Rival.DodgeSlow) : Rival.DodgeSlow;
            if (!dodge && Fight.DodgeNow && now < 1)
                motion *= now;
            else if (!dodge && Fight.Warning && Fight.Threatened && Fight.CanDodge && Fight.WarningProgress > .67f)
                motion *= Rival.TellSlow;
            heroFlash = Mathf.MoveTowards(heroFlash, 0, motion * 11);
            enemyFlash = Mathf.MoveTowards(enemyFlash, 0, motion * 11);
            leanHero *= Mathf.Exp(-19 * motion);
            leanFoe *= Mathf.Exp(-19 * motion);
            time += motion;
            while (time >= Tick && !Fight.Won && !Fight.Lost)
            {
                oldHero = new PoseSample(Fight.Hero);
                oldRival = new PoseSample(Fight.Rival);
                bool tell = Fight.Warning;
                bool wasReady = Fight.DodgeNow;
                float before = Fight.Art2Ready;
                Fight.Step(dodge ? dodgeMove : c.move, dodge, thrust, spin, c.aim);
                if (!tell && Fight.Warning)
                {
                    sound.Play(Sfx.Bell, .37f);
                    if (Fight.Rival.Action == Act.Spin) sound.Play(Sfx.Whirl, .38f);
                }
                if (Fight.DodgeNow && !wasReady)
                    sound.Play(Sfx.Plink, .48f);
                if (before < 1 && Fight.Art2Ready >= 1) sound.Play(Sfx.Plink, .49f);
                dodge = thrust = spin = false;
                time -= Tick;
                if (held > 0)
                {
                    // Keep the contact pose and the damage cue on the same frame.
                    oldHero = new PoseSample(Fight.Hero);
                    oldRival = new PoseSample(Fight.Rival);
                    held = Mathf.Max(0, held - time);
                    time = 0;
                    break;
                }
            }
            if (Fight.Won || Fight.Lost)
            {
                float previous = finalPose;
                finalPose += dt;
                if (Fight.Won && previous < .42f && finalPose >= .42f)
                {
                    Applause = 1;
                    ink.Celebrate(Center + Fight.Hero.Position.XZ());
                    sound.Play(Sfx.Chain, .55f);
                }
            }
            Focus = settings.ReduceFlashes || settings.ReduceMotion ? 0 :
                Mathf.MoveTowards(Focus, beat > .12f ? 1 : 0, dt * (beat > .12f ? 10 : 3.2f));
            Animate(hero, Fight.Hero, oldHero, leanHero, heroFlash, motion, Rival.Armed, blade);
            Animate(opponent, Fight.Rival, oldRival, leanFoe, enemyFlash, motion, true, enemyBlade);
            hud.Battle(Fight, Rival, dt, VictoryPose, Peril);
        }

        void Animate(CatRig actor, Fighter fighter, PoseSample previous, Vector2 recoil, float flash, float dt, bool armed, TrailRenderer trail)
        {
            float blend = time / Tick;
            var position = Vector2.Lerp(previous.position, fighter.Position, blend) + recoil;
            actor.Root.position = Center + position.XZ();
            Vector3 heading = fighter.Action == Act.Cheer && finalPose > .42f
                ? Vector3.back : fighter.Facing.XZ();
            float phase = finalPose > 0 ? Mathf.Clamp01(finalPose * 1.75f) : previous.Phase(fighter, blend);
            Act action = fighter.Action;
            if (actor == hero && winningCut != null && finalPose < .42f)
            {
                action = winningCut.Value;
                phase = Mathf.Lerp(lastPhase, 1, Mathf.Max(0, finalPose - .09f) / .33f);
            }
            bool striking = action.IsStrike();
            actor.Turn(heading, dt, finalPose == 0, striking);
            Vector2 target = fighter == Fight.Hero ? Fight.Rival.Position : Fight.Hero.Position;
            if (fighter == Fight.Hero && Fight.Aiming)
                target = position + fighter.Facing * Mathf.Clamp(Vector2.Distance(position, target), 1.07f, 1.9f);
            if (fighter == Fight.Rival && Fight.WarningProgress > 0)
                target = Fight.Origin + Fight.Aim * Mathf.Clamp(Vector2.Distance(target, Fight.Origin), 1.07f, Fight.Reach);
            actor.ReduceFlashes = settings.ReduceFlashes;
            actor.Pose(dt, fighter.Velocity.XZ(), armed, action, phase, settings.ReduceMotion ? flash * .25f : flash, Center + target.XZ(1.02f));
            trail.emitting = !settings.ReduceMotion && !settings.ReduceFlashes && striking && phase > .29f && phase < .75f;
        }
    }
}
