using UnityEngine;
using static Mare.Ink;

namespace Mare
{
    public sealed partial class CombatInk
    {
        // Sample distance, so the wake bends around a rival and stops against a wall.
        readonly Vector3[] wake = new Vector3[40];
        int wakeCount;
        float wakeStart, lastWakePoint;
        bool riposte;

        public void StartWake(Vector3 feet, bool counter)
        {
            wakeCount = settings.ReduceMotion ? 0 : 1;
            wake[0] = feet;
            wakeStart = lastWakePoint = clock;
            riposte = counter;
        }

        void DrawWake(Vector3 feet, Duel duel)
        {
            if (wakeCount == 0) return;
            float age = clock - wakeStart;
            bool moving = riposte ? duel?.Hero.Action == Act.Counter && duel.Hero.Phase <= .42f :
                age <= .245f && (duel == null || duel.Hero.Action == Act.Dodge);
            if (moving) lastWakePoint = clock;
            float fade = 1 - Mathf.SmoothStep(0, 1, (clock - lastWakePoint) / .22f);
            if (settings.ReduceMotion || fade <= 0) { wakeCount = 0; return; }
            Vector3 last = wake[wakeCount - 1];
            float distance = Vector3.Distance(last, feet);
            if (moving && distance > .095f)
            {
                int count = Mathf.Min(wake.Length - wakeCount, Mathf.CeilToInt(distance / .16f));
                for (int i = 1; i <= count; i++)
                    wake[wakeCount++] = Vector3.Lerp(last, feet, (float)i / count);
            }
            if (wakeCount < 2) return;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 previous = default, edge = default;
                for (int i = 0; i < wakeCount; i++)
                {
                    float u = (float)i / (wakeCount - 1);
                    Vector3 dir = wake[Mathf.Min(i + 1, wakeCount - 1)] - wake[Mathf.Max(i - 1, 0)];
                    Vector3 across = Vector3.Cross(Vector3.up, dir).normalized * side;
                    float arc = Mathf.Sin(u * Mathf.PI);
                    float spread = .13f + .30f * arc + .20f * (1 - fade);
                    float height = riposte ? .84f + side * .30f * Mathf.Cos(u * 5) : .11f + arc * (side > 0 ? .12f : .31f);
                    Vector3 outer = wake[i] + across * spread + Vector3.up * height;
                    Vector3 inner = outer - (across * .15f + Vector3.up * .13f) * (arc * fade);
                    if (i > 0)
                    {
                        Color pigment = riposte ? Gold : Mint;
                        Quad(previous, edge, outer, inner, Alpha(pigment.linear * 1.6f, .72f * fade * arc));
                        Vector3 lip = Vector3.up * (.045f * arc * fade);
                        Quad(edge, edge + lip, outer + lip, outer, Alpha(Paper.linear * 1.65f, fade * arc));
                    }
                    previous = inner;
                    edge = outer;
                }
            }
        }

        void Diamond(Vector3 center, Vector3 axis, Vector3 side, Color color) =>
            Quad(center - axis, center - side, center + axis, center + side, color);

        public void Starburst(Vector3 center, Color tint)
        {
            if (settings.ReduceMotion || settings.ReduceFlashes) return;
            for (int i = 0; i < 7; i++)
            {
                float angle = i * 2.4f;
                Vector3 radial = new(Mathf.Cos(angle), Mathf.Sin(angle) * .74f, -.46f);
                bursts.Add(new Burst
                {
                    origin = center + radial * .39f, velocity = radial * (2.4f + i * .42f),
                    lifetime = .35f + i * .031f, radius = .08f + .034f * (i % 3),
                    color = tint, star = true
                });
            }
        }

        public void Parry(Vector3 center, Vector3 incoming)
        {
            if (settings.ReduceMotion) return;
            Vector3 stop = center - incoming * .39f;
            Wave(stop, Paper, .48f);
            for (int i = -2; i <= 2; i++)
            {
                bursts.Add(new Burst
                {
                    origin = stop, velocity = Vector3.up * (3.2f + i) - incoming * (3.5f + i * .77f),
                    lifetime = .23f + (i + 2) * .025f, radius = .047f, color = Gold
                });
            }
        }

        public void Celebrate(Vector3 feet)
        {
            if (settings.ReduceMotion) return;
            Starburst(feet + Vector3.up * 1.28f, Gold);
            for (int i = 0; i < 38; i++)
            {
                int side = (i & 1) == 0 ? -1 : 1;
                bursts.Add(new Burst
                {
                    origin = feet + new Vector3(side * 2.6f, .24f, .6f),
                    velocity = new Vector3(-side * Random.Range(.45f, 5.2f), Random.Range(5.8f, 10.5f), Random.Range(-2f, 2f)),
                    lifetime = Random.Range(.5f, .71f), radius = Random.Range(.042f, .091f),
                    color = i % 3 == 0 ? Coral : i % 3 == 1 ? Mint : Gold, confetti = true
                });
            }
        }

        void DrawSpark(Burst b, float progress)
        {
            float arc = b.age * (1 - .48f * progress);
            Vector3 p = b.origin + b.velocity * arc;
            float size = b.radius * Mathf.Sin(Mathf.PI * Mathf.Sqrt(progress));
            if (b.confetti)
            {
                p.y -= 4.6f * b.age * b.age;
                float spin = b.age * 13 + b.velocity.y;
                Vector3 axis = new Vector3(Mathf.Sin(spin), Mathf.Cos(spin), 0) * size;
                Diamond(p, axis, Vector3.Cross(axis, Vector3.forward) * (.64f * Mathf.Cos(spin * 2)), b.color.linear);
                return;
            }
            if (settings.ReduceFlashes) return;
            Vector3 up = Vector3.up * size;
            Vector3 right = Vector3.right * (.72f * size);
            Diamond(p, up, right * .32f, b.color.linear * 1.8f);
            Diamond(p, right, up * .22f, b.color.linear * 1.8f);
            Diamond(p, up * .53f, right * .26f, Paper * 1.6f);
        }
    }
}
