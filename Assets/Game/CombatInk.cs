using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Mare.Ink;

namespace Mare
{
    public sealed partial class CombatInk
    {
        readonly Settings settings;

        struct Burst
        {
            public Vector3 origin, velocity;
            public Color color;
            public float age, lifetime, radius;
            public bool wave, star, confetti;
        }

        struct Slash
        {
            public Vector3 start, end;
            public float age, length, side;
            public Color color;
        }

        readonly Mesh mesh = new() { name = "Marcas de esgrima" };
        readonly List<Vector3> vertices = new(2400);
        readonly List<Color> colors = new(2400);
        readonly List<int> indices = new(4800);
        readonly List<Burst> bursts = new(100);
        readonly List<Slash> slashes = new(4);
        readonly Material paint;
        float clock;
        float swell;
        Vector3 vortex;

        public void Whirl(Vector3 at)
        {
            vortex = at;
            swell = .43f;
        }

        void DrawWhirl(float dt)
        {
            if (swell <= 0) return;
            if (settings.ReduceMotion) { swell = 0; return; }
            swell = Mathf.Max(0, swell - dt);
            float p = 1 - swell / .43f;
            float radius = 1.05f + 1.3f * (1 - Mathf.Pow(1 - p, 3));
            for (int arm = 0; arm < 3; arm++)
            {
                Vector3 previous = Vector3.zero, lastEdge = Vector3.zero;
                for (int i = 0; i <= 32; i++)
                {
                    float t = i / 32f;
                    float angle = p * 6.0f + arm * 2.0944f + t * 1.96f;
                    Vector3 outward = new(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    float width = Mathf.Pow(Mathf.Sin(Mathf.PI * .999f * t), .82f) * (1 - p);
                    var edge = vortex + outward * (radius * (.71f + .29f * t)) + Vector3.up * (.17f + .51f * t + .33f * p);
                    var inner = edge - (outward * .48f + Vector3.up * .25f) * width;
                    if (i > 0)
                    {
                        Quad(previous, lastEdge, edge, inner, Alpha(Mint.linear * 1.9f, width * .79f));
                        Quad(lastEdge, lastEdge + Vector3.up * (.062f * width), edge + Vector3.up * (.062f * width), edge, Alpha(Paper * 2, width));
                    }
                    previous = inner;
                    lastEdge = edge;
                }
            }
        }

        public CombatInk(Transform root, Settings options)
        {
            settings = options;
            paint = new Material(Resources.Load<Shader>("Ripple"));
            var go = new GameObject("Rastros e avisos", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            mesh.MarkDynamic();
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public TrailRenderer Trail(Transform tip, Color color, float width)
        {
            var trail = tip.gameObject.AddComponent<TrailRenderer>();
            trail.time = .135f;
            trail.minVertexDistance = .035f;
            trail.startWidth = width;
            trail.endWidth = .01f;
            trail.startColor = color * 1.35f;
            trail.endColor = Alpha(color, 0);
            trail.sharedMaterial = paint;
            trail.emitting = false;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            return trail;
        }

        public void Wave(Vector3 origin, Color color, float radius)
        {
            if (settings.ReduceMotion) return;
            bursts.Add(new Burst { origin = origin, color = color, radius = radius, wave = true, lifetime = .34f });
        }

        public void Scuff(Vector3 feet, Vector3 travel)
        {
            Vector3 side = Vector3.Cross(Vector3.up, travel);
            for (int i = 0; i < 4; i++)
            {
                float spread = (i - 1.5f) * .64f;
                bursts.Add(new Burst
                {
                    origin = feet + .07f * Vector3.up + .17f * travel + .14f * spread * side,
                    velocity = (.95f + .23f * i) * travel + spread * side + (.73f + .14f * (i % 2)) * Vector3.up,
                    color = Paper, lifetime = .18f + .013f * i, radius = .025f
                });
            }
        }

        public void Spray(Vector3 at, Color tint, int count, float force)
        {
            if (settings.ReduceMotion) return;
            if (settings.ReduceFlashes) count = (count + 2) / 3;
            for (int i = 0; i < count; i++)
            {
                Vector3 velocity = Random.onUnitSphere;
                velocity.y = Mathf.Max(velocity.y, -.35f);
                bursts.Add(new Burst
                {
                    origin = at,
                    velocity = velocity * (Random.Range(2.4f, 8f) * force),
                    color = i % 3 == 0 ? Paper : tint,
                    lifetime = Random.Range(.16f, .39f),
                    radius = Random.Range(.021f, .067f) * force
                });
            }
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            if (settings.ReduceFlashes)
            {
                float peak = color.maxColorComponent;
                if (peak > 1) color = Alpha(color / peak, color.a);
            }
            int index = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int i = 0; i < 4; i++) colors.Add(color);
            indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
            indices.Add(index); indices.Add(index + 2); indices.Add(index + 3);
        }

        void Arc(Vector3 center, float inner, float outer, Color color, float yaw = 0, float half = 180)
        {
            int segments = Mathf.CeilToInt(half / 4f);
            float angle = (yaw - half) * Mathf.Deg2Rad;
            Vector3 prev = new(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            for (int i = 1; i <= segments; i++)
            {
                angle = (yaw - half + i * (2 * half / segments)) * Mathf.Deg2Rad;
                Vector3 dir = new(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Quad(center + prev * inner, center + prev * outer, center + dir * outer, center + dir * inner, color);
                prev = dir;
            }
        }

        void Telegraph(Duel d, Vector3 offset)
        {
            if (!d.Warning) return;
            Vector3 origin = offset + d.Origin.XZ(.087f);
            float yaw = Mathf.Atan2(d.Aim.x, d.Aim.y) * Mathf.Rad2Deg;
            bool danger = d.Threatened;
            bool perfect = d.DodgeNow;
            Color tint = perfect ? Gold : danger ? Coral : Mint;
            float fill = d.Reach * d.WarningProgress;
            Arc(origin, 0, d.Reach, Alpha(Navy.linear, settings.HighContrast ? .83f : danger ? .46f : .18f), yaw, d.HalfAngle);
            Arc(origin, 0, fill, Alpha(tint.linear, danger ? .44f : .18f), yaw, d.HalfAngle);
            float rim = settings.HighContrast ? .115f : .068f;
            Arc(origin, d.Reach - rim - .04f, d.Reach + .04f, Alpha(Navy.linear, settings.HighContrast ? 1 : .8f), yaw, d.HalfAngle);
            Arc(origin, d.Reach - rim, d.Reach, tint.linear * (perfect ? 2.35f : 1.35f), yaw, d.HalfAngle);
            Arc(origin, Mathf.Max(0, fill - .043f), fill, Alpha(Paper * 1.3f, danger ? .96f : .57f), yaw, d.HalfAngle);
            if (danger && d.CanDodge)
            {
                var signal = offset + d.Hero.Position.XZ(.14f);
                float radius = perfect || settings.ReduceMotion ? .61f : Mathf.Lerp(1.02f, .61f, d.WarningProgress / d.PerfectStart);
                for (int i = 0; i < 4; i++)
                {
                    float width = settings.HighContrast ? .061f : .035f;
                    Arc(signal, radius - width - .032f, radius + width + .032f, Navy.linear, i * 90, 36);
                    Arc(signal, radius - width, radius + width, perfect ? Gold.linear * 2.3f : Paper.linear, i * 90, 33);
                    if (perfect)
                    {
                        var axis = i % 2 == 0 ? Vector3.forward : Vector3.right;
                        if (i >= 2) axis = -axis;
                        var side = Vector3.Cross(axis, Vector3.up);
                        var at = signal + axis * .85f;
                        Diamond(at, axis * .18f, side * .114f, Navy.linear);
                        Diamond(at, axis * .123f, side * .073f, Gold.linear * 2);
                    }
                }
                if (perfect) Arc(signal, .46f, .51f, Paper.linear * 1.75f);
            }
            if (d.HalfAngle < 180)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float angle = (yaw + sign * d.HalfAngle) * Mathf.Deg2Rad;
                    Vector3 line = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * d.Reach;
                    Vector3 side = Vector3.Cross(line.normalized, Vector3.up) * (settings.HighContrast ? .046f : .025f);
                    Quad(origin - side * 2, origin + side * 2, origin + line + side * 2, origin + line - side * 2, Navy.linear);
                    Quad(origin - side, origin + side, origin + line + side, origin + line - side, tint.linear * 1.5f);
                }
            }
        }

        public void Strike(Vector3 attacker, Vector3 victim, Color color, bool heavy, bool reverse)
        {
            slashes.Add(new Slash
            {
                start = attacker,
                end = victim,
                color = color,
                length = heavy ? 1.55f : 1.04f,
                side = reverse ? -1 : 1
            });
        }

        void DrawCuts(float dt)
        {
            for (int i = slashes.Count - 1; i >= 0; i--)
            {
                Slash cut = slashes[i];
                cut.age += dt;
                float p = cut.age / .20f;
                if (p >= 1) { slashes.RemoveAt(i); continue; }
                slashes[i] = cut;
                Vector3 center = cut.end + new Vector3(0, .88f, -.32f);
                Vector3 forward = (cut.end - cut.start).normalized;
                Vector3 across = Vector3.Cross(Vector3.up, forward) * cut.side;
                Vector3 tangent = (forward * .53f + across + Vector3.up * .7f * cut.side).normalized;
                Vector3 normal = Vector3.Cross(tangent, new Vector3(0, -.5f, .86f)).normalized;
                Vector3 Point(float u) => center + (u * tangent - forward * (.49f * u * u)) * cut.length;
                Vector3 a = Point(2 * p - 1.23f);
                Vector3 edge = a;
                for (int seg = 1; seg <= 22; seg++)
                {
                    float t = seg / 22f;
                    Vector3 b = Point(Mathf.Lerp(2 * p - 1.23f, 1.35f, t));
                    float w = Mathf.Sin(t * Mathf.PI) * (1 - p) * cut.length;
                    Vector3 outer = b + normal * (.19f * w);
                    Quad(a, b, outer, edge, Alpha(cut.color.linear * 2.3f, (1 - p) * .82f));
                    Quad(edge, outer, outer + normal * (.04f * w), edge + normal * (.04f * w), Alpha(Paper * 2, 1 - p));
                    a = b;
                    edge = outer;
                }
                if (settings.ReduceFlashes || settings.ReduceMotion) continue;
                float flash = Mathf.Max(0, 1 - p * 1.74f) * cut.length * .78f;
                for (int spoke = 0; spoke < 8; spoke++)
                {
                    float angle = .38f + spoke * Mathf.PI / 4;
                    Vector3 spokeDir = new(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                    Vector3 side = Vector3.Cross(spokeDir, Vector3.forward) * (.077f * flash);
                    float reach = spoke % 2 == 0 ? .85f : .38f;
                    Quad(center, center - side, center + spokeDir * (reach * flash), center + side, Alpha(Paper * 3, 1 - p));
                }
            }
        }

        public void Clear()
        {
            bursts.Clear();
            slashes.Clear();
            wakeCount = 0;
            swell = 0;
            mesh.Clear();
        }

        void Contact(Vector3 position, float radius)
        {
            Arc(position, 0, radius * .66f, Alpha(Navy.linear, .29f));
            Arc(position, radius * .66f, radius * .84f, Alpha(Navy.linear, .20f));
            Arc(position, radius * .84f, radius, Alpha(Navy.linear, .09f));
        }

        void DriftingPetals(Vector3 focus, bool arena)
        {
            int count = arena ? 19 : 34;
            for (int i = 0; i < count; i++)
            {
                float seed = i * 7.161f;
                float age = Mathf.Repeat(clock * (.117f + .023f * Mathf.Sin(seed)) + seed * .385f, 1);
                float x = Mathf.Repeat(seed * 13.1f + age * 4 + Mathf.Sin(clock * 1.4f + seed) - focus.x + 12, 24) - 12;
                float z = arena ? 4.5f + Mathf.Sin(seed) * 1.6f : Mathf.Sin(seed) * 4;
                float y = (1 - age) * 5.25f;
                Vector3 p = new(focus.x + x, y, z);
                float radius = .037f + .028f * Mathf.Sin(seed);
                Vector3 width = new Vector3(Mathf.Sin(seed + clock * 3), Mathf.Cos(seed + clock * 2), 0) * radius;
                Vector3 height = Vector3.Cross(width, Vector3.forward) * .53f;
                Color tint = i % 3 == 0 ? Gold : i % 3 == 1 ? Paper : Coral;
                Quad(p - width, p + height, p + width, p - height, Alpha(tint.linear * 1.5f, Mathf.Clamp01(5 * age) * Mathf.Clamp01(6 * (1 - age)) * .86f));
            }
        }

        public void Draw(float dt, Vector3 player, float floor, Duel duel, Vector3 center, bool ring, bool chat)
        {
            clock += dt;
            vertices.Clear(); colors.Clear(); indices.Clear();
            if (settings.ReduceMotion) bursts.Clear();
            else DriftingPetals(player, ring);
            DrawWake(player, duel);
            if (ring)
            {
                var edge = center + Vector3.up * .055f;
                Arc(edge, Duel.ArenaRadius - .038f, Duel.ArenaRadius, Alpha(Gold, .78f));
                Telegraph(duel, center);
                var target = center + duel.Rival.Position.XZ(.056f);
                Contact(target, .50f);
                for (int i = 0; i < 4; i++)
                    Arc(target, .51f, .557f, duel.Exposed ? Gold.linear * 2 : Coral.linear, i * 90 + (settings.ReduceMotion ? 0 : clock * 28), 36);
                if (duel.CounterLeft > 0)
                    Arc(target, .61f, .68f, Mint.linear * 1.5f, 90, 180 * duel.CounterFraction);
            }
            var feet = new Vector3(player.x, floor + .038f, player.z);
            Contact(feet, .45f - Mathf.Clamp01((player.y - floor) * .6f) * .165f);
            if (!chat)
            {
                var tone = Alpha(Mint.linear * 1.6f, ring ? .95f : .58f);
                Arc(feet, .395f, .428f, tone);
                if (ring && duel.CanChain) Arc(feet, .462f, .50f, Gold.linear * 2.15f, 90, 180 * duel.ChainFraction);
            }
            DrawCuts(dt);
            DrawWhirl(dt);
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                var b = bursts[i];
                b.age += dt;
                float p = b.age / b.lifetime;
                if (p >= 1) { bursts.RemoveAt(i); continue; }
                bursts[i] = b;
                Color tint = Alpha(b.color.linear * 2.35f, 1 - p * p);
                if (b.star || b.confetti)
                    DrawSpark(b, p);
                else if (b.wave)
                {
                    float r = b.radius * (1 - (1 - p) * (1 - p));
                    Arc(b.origin, r, r + .11f * (1 - p), tint);
                }
                else
                {
                    Vector3 point = b.origin + b.velocity * (b.age * (1 - .44f * p)) + Vector3.down * (5 * b.age * b.age);
                    Vector3 side = Vector3.Cross(b.velocity, Vector3.forward).normalized * (b.radius * (1 - p));
                    Vector3 length = b.velocity * (.053f * (1 - p));
                    Quad(point - length, point + side, point + length * .35f, point - side, tint);
                }
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }
    }
}
