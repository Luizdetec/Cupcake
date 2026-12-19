// Fingerprints the duel rules. A refactor must leave every line of the output unchanged.
// A rule change must update Checks/golden.txt in the same commit and say why.
using Mare;
using UnityEngine;
using System;
using System.Collections.Generic;

var lines = new List<string>();
for (int round = -1; round <= 3; round++)
foreach (int seed in new[] { 11, 407, 9001 })
for (int style = 0; style < 3; style++)
{
    ulong hash = 14695981039346656037UL;
    void Mix(long value)
    {
        for (int i = 0; i < 8; i++)
        {
            hash ^= (byte)(value >> (i * 8));
            hash *= 1099511628211UL;
        }
    }
    void Number(float value) => Mix(BitConverter.SingleToInt32Bits(value));
    void Point(Vector2 value) { Number(value.x); Number(value.y); }
    void Word(object value)
    {
        foreach (char c in value.ToString().ToLowerInvariant()) Mix(c);
        Mix(-1);
    }
    void Body(Fighter fighter)
    {
        Point(fighter.Position); Point(fighter.Velocity); Point(fighter.Facing);
        Mix(fighter.Hp); Word(fighter.Action); Number(fighter.Phase);
    }

    var rng = new System.Random(seed);
    var duel = new Duel(Rivals.All[round + 1], round == 0 && seed == 11);
    duel.Cue += (kind, from, to, damage) => { Word(kind); Point(from); Point(to); Mix(damage); };
    Vector2 move = Vector2.zero, aim = Vector2.zero;
    int ticks = 0;
    for (; ticks < 5400 && !duel.Won && !duel.Lost; ticks++)
    {
        if (ticks % 17 == 0)
            move = new Vector2(rng.Next(-1, 2), rng.Next(-1, 2)) * (rng.Next(3) == 0 ? .5f : 1);
        if (ticks % 61 == 0)
            aim = rng.Next(3) == 0 ? new Vector2(rng.Next(-1, 2), rng.Next(-1, 2)) : Vector2.zero;
        // Chase and answer warnings often enough for every branch of the rules to run.
        Vector2 gap = duel.Rival.Position - duel.Hero.Position;
        // Style 0 presses the attack, 1 wanders and gets hit, 2 only dodges and answers.
        bool chase = style != 1 && rng.Next(4) != 0;
        bool dodge = duel.DodgeNow ? rng.Next(style == 1 ? 9 : 3) == 0 : rng.Next(90) == 0;
        bool art1 = style != 1 && (duel.CounterLeft > 0 ? rng.Next(4) == 0 : style == 0 && rng.Next(40) == 0);
        bool art2 = style == 0 && duel.Art2Ready >= 1 && rng.Next(12) == 0;
        duel.Step(chase && gap.magnitude > 1.1f ? gap.normalized : move, dodge, art1, art2, aim);

        Body(duel.Hero); Body(duel.Rival);
        Mix(duel.Combo); Mix(duel.Won ? 1 : 0); Mix(duel.Lost ? 1 : 0);
        Number(duel.DodgeReady); Number(duel.Art1Ready); Number(duel.Art2Ready); Number(duel.AutoReady);
        Number(duel.CounterFraction); Number(duel.ChainFraction); Number(duel.WarningProgress);
        Mix((duel.CanChain ? 1 : 0) | (duel.Aiming ? 2 : 0) | (duel.InRange ? 4 : 0) | (duel.Threatened ? 8 : 0) |
            (duel.Exposed ? 16 : 0) | (duel.Guarded ? 32 : 0) | (duel.PerfectWindow ? 64 : 0) | (duel.CanDodge ? 128 : 0) |
            (duel.DodgeNow ? 256 : 0) | (duel.DodgedInTime ? 512 : 0) | (duel.Warning ? 1024 : 0) | (duel.NeedsTechnique ? 2048 : 0));
        Point(duel.Origin); Point(duel.Aim); Number(duel.Reach); Number(duel.HalfAngle);
        Word(duel.Threat); Word(duel.Art1Name); Word(duel.Art2Name);
    }
    lines.Add($"{round} {seed} {style} {ticks} {(duel.Won ? "won" : duel.Lost ? "lost" : "open")} {duel.Hero.Hp} {duel.Rival.Hp} {hash:x16}");
}
return string.Join("\n", lines);
