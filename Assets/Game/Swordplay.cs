using UnityEngine;
using static Mare.Ink;

namespace Mare
{
    public sealed class Swordplay
    {
        const float Tick = 1f / 60;
        readonly CatRig hero;
        readonly CatRig[] opponents = new CatRig[4];
        readonly Hud hud;
        readonly Soundtrack sound;
        readonly CombatInk ink;
        readonly TrailRenderer blade;
        readonly TrailRenderer[] blades = new TrailRenderer[4];
        readonly TrailRenderer wind;
        CatRig opponent;
        TrailRenderer enemyBlade;
        float time, held, heroFlash, enemyFlash, beat, finalPose;
        bool dodge, thrust, spin;
        Vector2 oldHero, oldRival, leanHero, leanFoe;
        public Duel Fight { get; private set; }
        public int Round { get; private set; }
        public Vector3 Center { get; private set; }
        public Vector3 Target => (hero.Root.position + opponent.Root.position) * .5f;
        public float Distance => Vector3.Distance(hero.Root.position, opponent.Root.position);
        public float Kick { get; private set; }
        public float Zoom { get; private set; }
        public bool Over => finalPose > 1.12f;
        public string Name => Story.Opponent(Round);

        public Swordplay(Transform root, CatRig actor, CombatInk effects, Soundtrack audio, Hud view)
        {
            hero = actor; hud = view; sound = audio; ink = effects;
            blade = ink.Trail(hero.Tip, Mint, .36f);
            var slip = new GameObject("Rastro").transform;
            slip.SetParent(hero.Root, false);
            slip.localPosition = new Vector3(0, .68f, 0);
            wind = ink.Trail(slip, Mint, .52f);
            for (int i = 0; i < opponents.Length; i++)
            {
                opponents[i] = new CatRig(root, i + 1);
                blades[i] = ink.Trail(opponents[i].Tip, Coral, .4f);
                opponents[i].Root.gameObject.SetActive(false);
            }
        }

        public void End()
        {
            if (opponent != null) opponent.Root.gameObject.SetActive(false);
            blade.emitting = wind.emitting = false;
            blade.Clear(); wind.Clear();
            if (Fight != null) Fight.Cue -= React;
            Fight = null;
            ink.Clear();
        }

        public void Start(int round)
        {
            End();
            Round = round;
            Center = round <= 0 ? new Vector3(-19, 0, 0) : Vector3.zero;
            Fight = new Duel(round);
            Fight.Cue += React;
            opponent = opponents[Mathf.Max(0, round)];
            enemyBlade = blades[Mathf.Max(0, round)];
            opponent.Root.gameObject.SetActive(true);
            oldHero = Fight.Hero.Position; oldRival = Fight.Rival.Position;
            leanHero = leanFoe = Vector2.zero;
            time = held = heroFlash = enemyFlash = beat = finalPose = Kick = Zoom = 0;
            dodge = thrust = spin = false;
            hero.Root.SetPositionAndRotation(Center + oldHero.XZ(), Quaternion.Euler(0, 90, 0));
            opponent.Root.SetPositionAndRotation(Center + oldRival.XZ(), Quaternion.Euler(0, -90, 0));
            enemyBlade.Clear();
            enemyBlade.emitting = false;
            sound.Play("bell", .64f);
        }

        void React(string cue, Vector2 from, Vector2 to, int damage)
        {
            var point = Center + to.XZ(1.02f);
            var direction = (to - from).normalized;
            switch (cue)
            {
                case "dodge":
                    ink.Spray(Center + from.XZ(.35f), Mint, 10, .57f);
                    sound.Play("dodge", .67f);
                    break;
                case "art":
                    sound.Play("charge", .52f);
                    ink.Wave(Center + from.XZ(.11f), Gold, .96f);
                    break;
                case "swing":
                    sound.Play("swing", .48f);
                    break;
                case "chain":
                    hud.Notify("Elo de maré!", Mint, .69f);
                    break;
                case "perfect":
                    sound.Play("perfect", .82f);
                    ink.Wave(Center + from.XZ(.13f), Mint, 2.2f);
                    ink.Spray(Center + from.XZ(.75f), Mint, 21, 1.18f);
                    hud.Notify("Esquiva perfeita", Mint, .94f);
                    beat = .31f;
                    Zoom = .32f;
                    break;
                case "hit":
                case "harm":
                    bool hurt = cue == "harm";
                    bool strong = damage >= 15;
                    var color = hurt ? Coral : strong ? Gold : Mint;
                    sound.Play(hurt ? "harm" : strong ? "heavy" : "hit", .76f);
                    hud.Number(point - Vector3.up, damage, hurt);
                    ink.Strike(Center + from.XZ(), Center + to.XZ(), color, strong, Fight.Combo % 2 == 1);
                    ink.Spray(point, color, strong ? 28 : 14, strong ? 1.3f : .84f);
                    if (strong) ink.Wave(Center + to.XZ(.12f), color, 1.38f);
                    if (hurt) { heroFlash = .78f; leanHero = direction * .21f; }
                    else { enemyFlash = strong ? .84f : .57f; leanFoe = direction * (strong ? .25f : .105f); }
                    Kick = strong ? .119f : .052f;
                    Zoom = strong ? .18f : .075f;
                    held = strong ? .063f : .033f;
                    if (!hurt && Fight.Rival.Hp == 0) { beat = .44f; held = .095f; }
                    break;
                case "counter":
                    hud.Notify("Contra-ataque!", Gold, .94f);
                    ink.Spray(point, Gold, 17, 1.4f);
                    break;
                case "break":
                    hud.Notify("Guarda quebrada", Gold, .73f);
                    break;
            }
        }

        public void Update(Controls c, float dt)
        {
            dodge |= c.dodge; thrust |= c.thrust; spin |= c.spin;
            beat = Mathf.Max(0, beat - dt);
            Kick = Mathf.MoveTowards(Kick, 0, dt * .83f);
            Zoom = Mathf.MoveTowards(Zoom, 0, dt * 1.1f);
            float motion = beat > 0 ? dt * .45f : dt;
            if (Round < 0 && Fight.WarningProgress > .67f && Fight.Warning) motion *= .57f;
            if (held > 0)
            {
                held -= dt;
                motion = 0;
            }
            heroFlash = Mathf.MoveTowards(heroFlash, 0, motion * 11);
            enemyFlash = Mathf.MoveTowards(enemyFlash, 0, motion * 11);
            leanHero *= Mathf.Exp(-19 * motion);
            leanFoe *= Mathf.Exp(-19 * motion);
            time += motion;
            while (time >= Tick && !Fight.Won && !Fight.Lost)
            {
                oldHero = Fight.Hero.Position;
                oldRival = Fight.Rival.Position;
                bool tell = Fight.Warning;
                float before = Fight.Art2Ready;
                Fight.Step(c.move, dodge, thrust, spin);
                if (!tell && Fight.Warning) sound.Play("bell", .37f);
                if (before < 1 && Fight.Art2Ready >= 1) sound.Play("charge", .55f);
                dodge = thrust = spin = false;
                time -= Tick;
                if (held > 0) { time = 0; break; }
            }
            if (Fight.Won || Fight.Lost) finalPose += dt;
            Animate(hero, Fight.Hero, oldHero, leanHero, heroFlash, motion, Round >= 0, blade);
            Animate(opponent, Fight.Rival, oldRival, leanFoe, enemyFlash, motion, true, enemyBlade);
            wind.emitting = Fight.Hero.Action == "dodge";
            hud.Battle(Fight, Round, Name, Story.Match(Round), dt);
        }

        void Animate(CatRig actor, Fighter fighter, Vector2 previous, Vector2 recoil, float flash, float dt, bool armed, TrailRenderer trail)
        {
            var position = Vector2.Lerp(previous, fighter.Position, time / Tick) + recoil;
            actor.Root.position = Center + position.XZ();
            var aim = Quaternion.LookRotation(fighter.Facing.XZ());
            actor.Root.rotation = Quaternion.Slerp(actor.Root.rotation, aim, 1 - Mathf.Exp(-dt * 32));
            float phase = finalPose > 0 ? Mathf.Clamp01(finalPose * 1.75f) : fighter.Phase;
            actor.Pose(dt, fighter.Velocity.XZ(), armed, fighter.Action, phase, flash);
            bool striking = fighter.Action is "attack" or "reverse" or "spin" or "counter" or "thrust";
            trail.emitting = striking && phase > .29f && phase < .75f;
        }
    }
}
