using System.Collections.Generic;
using UnityEngine;
using static Mare.Ink;

namespace Mare
{
    public sealed class Swordplay
    {
        const float Tick = 1f / 60;
        readonly CatRig hero;
        readonly Dictionary<Cat, CatRig> opponents = new();
        readonly Hud hud;
        readonly Soundtrack sound;
        readonly CombatInk ink;
        readonly TrailRenderer blade;
        readonly Dictionary<Cat, TrailRenderer> blades = new();
        CatRig opponent;
        TrailRenderer enemyBlade;
        float time, held, heroFlash, enemyFlash, beat, finalPose;
        bool dodge, thrust, spin;
        Vector2 dodgeMove;
        public bool ExtraTime { get; set; }
        public bool ReduceMotion { get => hud.ReduceMotion; set => ink.ReduceMotion = hud.ReduceMotion = value; }
        public bool ReduceFlashes { get => hud.ReduceFlashes; set => ink.ReduceFlashes = hud.ReduceFlashes = value; }
        public bool HighContrast { get => hud.HighContrast; set => ink.HighContrast = hud.HighContrast = value; }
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
        public Vector3 Impulse => ReduceMotion ? Vector3.zero : kickDirection * (kick * Mathf.Exp(-24 * sinceHit) * Mathf.Cos(76 * sinceHit));
        public float Zoom { get; private set; }
        public float VictoryPose => Fight.Won ? Mathf.SmoothStep(0, 1, (finalPose - .30f) / .42f) : 0;
        public bool Over => finalPose > 1.12f;

        public Swordplay(Transform root, CatRig actor, CombatInk effects, Soundtrack audio, Hud view)
        {
            hero = actor; hud = view; sound = audio; ink = effects;
            blade = ink.Trail(hero.Tip, Mint, .36f);
            foreach (var rival in Rivals.All)
            {
                if (opponents.ContainsKey(rival.Cat)) continue;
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
                        hud.Notify(Controls.UsingPad ? "X   Use a Estocada!" : "Clique esquerdo   Estocada!", Gold, .8f);
                    break;
                case Cue.Perfect:
                    sound.Play(Sfx.Perfect, .82f);
                    Applause = 1;
                    ink.Starburst(Center + from.XZ(.76f), Mint);
                    ink.Wave(Center + from.XZ(.13f), Mint, 2.2f);
                    ink.Spray(Center + from.XZ(.75f), Mint, 21, 1.18f);
                    hud.Notify("Esquiva perfeita", Mint, .94f);
                    beat = .31f;
                    Zoom = .32f;
                    break;
                case Cue.Hit:
                case Cue.Harm:
                    bool hurt = cue == Cue.Harm;
                    if (hurt && Rival.WonByDodge && Fight.Hero.Hp > 0)
                        hud.Notify("Esquive no AGORA", Gold, 1.3f);
                    bool strong = damage >= 15;
                    var color = hurt ? Coral : strong ? Gold : Mint;
                    bool counter = !hurt && Fight.Hero.Action == Act.Counter;
                    bool block = !hurt && damage == 2 && Fight.Guarded && Fight.Rival.Hp > 0;
                    bool finish = !hurt && Fight.Hero.Action == Act.Spin;
                    sound.Play(hurt ? Sfx.Harm : counter ? Sfx.Riposte : block ? Sfx.Guard : strong ? Sfx.Heavy : Sfx.Hit, .79f);
                    hud.Number(point - Vector3.up, damage, hurt, direction.x, block);
                    if (block) ink.Parry(point, direction.XZ());
                    else
                    {
                        ink.Strike(Center + from.XZ(), Center + to.XZ(), color, strong, Fight.Combo % 2 == 1);
                        ink.Spray(point, color, strong ? 22 : 12, strong ? 1.3f : .84f);
                    }
                    if (strong) ink.Wave(Center + to.XZ(.12f), color, 1.38f);
                    if (hurt) { heroFlash = .54f; leanHero = direction * .13f; }
                    else { enemyFlash = block ? .08f : strong ? .46f : .31f; leanFoe = direction * (block ? .025f : strong ? .21f : .079f); }
                    sinceHit = 0;
                    kickDirection = (direction.XZ(.37f) + Vector3.up * (direction.y * .42f)).normalized;
                    kick = block ? .015f : finish ? .21f : counter ? .175f : strong ? .126f : .047f;
                    Zoom = finish ? .32f : strong ? .16f : .043f;
                    held = finish || counter ? .066f : strong ? .049f : .019f;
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
            float now = ExtraTime ? Mathf.Min(.5f, Rival.DodgeSlow) : Rival.DodgeSlow;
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
            Focus = ReduceFlashes || ReduceMotion ? 0 :
                Mathf.MoveTowards(Focus, beat > .12f ? 1 : 0, dt * (beat > .12f ? 10 : 3.2f));
            Animate(hero, Fight.Hero, oldHero, leanHero, heroFlash, motion, Rival.Armed, blade);
            Animate(opponent, Fight.Rival, oldRival, leanFoe, enemyFlash, motion, true, enemyBlade);
            hud.Battle(Fight, Rival, dt, VictoryPose);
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
            actor.ReduceFlashes = ReduceFlashes;
            actor.Pose(dt, fighter.Velocity.XZ(), armed, action, phase, ReduceMotion ? flash * .25f : flash, Center + target.XZ(1.02f));
            trail.emitting = !ReduceMotion && !ReduceFlashes && striking && phase > .29f && phase < .75f;
        }
    }
}
