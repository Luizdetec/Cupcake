// Run with "unity command script eval --file Checks/Motion.cs" in Play mode.
using Mare;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

void Check(bool ok, string why)
{
    if (!ok) throw new System.InvalidOperationException(why);
}

Check(Application.isEditor && Application.isPlaying, "Execute o teste em Play no Editor.");
var result = new List<string>();
var cat = new CatRig(null, Cat.Cupcake);
try
{
    var bones = cat.Root.GetComponent<SkinnedMeshRenderer>().bones;
    var hip = bones.Single(b => b.name == "Hips");
    var coat = bones.Single(b => b.name == "Coat");
    var boots = bones.Where(b => b.name.EndsWith(" boot")).OrderBy(b => b.name).ToArray();
    Check(boots.Length == 2, "As duas botas devem fazer parte do esqueleto.");

    foreach (int hz in new[] { 30, 60, 120 })
    {
        float dt = 1f / hz;
        cat.Place(Vector3.zero, 90);
        cat.Pose(dt, Vector3.zero, false, Act.Idle, 0, 0);
        var velocity = Vector2.zero;
        int steps = 0, planted = 0;
        float slip = 0, peakTurn = 0;
        for (int i = 0; i < hz * 6; ++i)
        {
            float time = i * dt;
            bool strafe = time >= 3 && time < 5;
            var move = time < 2 ? Vector3.right : time < 4 ? Vector3.left :
                time < 5 ? Vector3.right : Vector3.zero;
            var facing = strafe ? Vector3.back : move;
            var prevCoat = coat.rotation;
            var prevHip = hip.position;
            Vector3 left = boots[0].position, right = boots[1].position;
            for (int j = 0; j < 120 / hz; ++j)
            {
                velocity = Footwork.Run(velocity, move.Flat(), 1f / 120, false);
                cat.Root.position += velocity.XZ() / 120;
            }
            cat.Turn(facing, dt, strafe);
            cat.Pose(dt, velocity.XZ(), false, Act.Idle, 0, 0);

            float turn = Quaternion.Angle(prevCoat, coat.rotation);
            peakTurn = Mathf.Max(peakTurn, turn);
            Check(turn < 1750 * dt, $"Tronco girou {turn} graus em um quadro a {hz} Hz.");
            Check(Mathf.Abs(prevHip.y - hip.position.y) < 1.5f * dt, $"Tranco vertical a {hz} Hz.");
            var separation = boots[1].position - boots[0].position;
            Check(Vector3.Dot(separation, hip.right) > .06f && separation.magnitude > .215f,
                $"Botas cruzadas a {hz} Hz no quadro {i}.");
            if (time > 2.32f && time < 3) Check(cat.Root.forward.x < -.98f, "Inversão incompleta.");
            if (time > 3.4f && time < 5) Check(cat.Root.forward.z < -.98f, "A passada arrastou a mira.");

            if (time < .5f || time >= 2) continue;
            if (cat.Footfall) steps++;
            for (int foot = 0; foot < 2; ++foot)
            {
                var previous = foot == 0 ? left : right;
                var current = boots[foot].position;
                if (Mathf.Max(previous.y, current.y) > .108f) continue;
                planted++;
                slip += (current - previous).Flat().magnitude;
            }
        }
        Check(steps >= 7 && steps <= 9, $"Cadência fora da faixa a {hz} Hz, {steps} passos.");
        Check(planted > 0 && slip / planted < .008f, $"Deslize em apoio a {hz} Hz.");
        Check(!cat.Footfall, "Som de passo após parar.");
        result.Add($"{hz} Hz, {steps} passos em 1,5 s, giro máximo do tronco {peakTurn:F1}°, deslize médio em apoio {slip / planted:F4}.");
    }
    return result.ToArray();
}
finally
{
    UnityEngine.Object.Destroy(cat.Root.gameObject);
}
