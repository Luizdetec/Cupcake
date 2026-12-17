using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Mare.Ink;

namespace Mare
{
    public sealed class CombatInk
    {
        struct Burst
        {
            public Vector3 origin, velocity;
            public Color color;
            public float age, lifetime, radius;
            public bool wave;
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

        public CombatInk(Transform root)
        {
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
            bursts.Add(new Burst { origin = origin, color = color, radius = radius, wave = true, lifetime = .34f });
        }

        public void Spray(Vector3 at, Color tint, int count, float force)
        {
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
            Color tint = d.PerfectWindow ? Gold : Coral;
            float fill = d.Reach * d.WarningProgress;
            Arc(origin, 0, d.Reach, Alpha(new Color(1, .035f, .015f), .23f), yaw, d.HalfAngle);
            Arc(origin, 0, fill, Alpha(tint.linear, .47f), yaw, d.HalfAngle);
            Arc(origin, d.Reach - .05f, d.Reach, tint.linear * 1.65f, yaw, d.HalfAngle);
            Arc(origin, Mathf.Max(0, fill - .04f), fill, Paper * 1.3f, yaw, d.HalfAngle);
            if (d.HalfAngle < 180)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float angle = (yaw + sign * d.HalfAngle) * Mathf.Deg2Rad;
                    Vector3 line = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * d.Reach;
                    Vector3 side = Vector3.Cross(line.normalized, Vector3.up) * .025f;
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
                float flash = Mathf.Max(0, 1 - p * 1.74f) * cut.length;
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
            mesh.Clear();
        }

        public void Draw(float dt, Vector3 player, float floor, Duel duel, Vector3 center, bool ring)
        {
            vertices.Clear(); colors.Clear(); indices.Clear();
            if (ring)
            {
                Arc(center + Vector3.up * .069f, Duel.ArenaRadius - .05f, Duel.ArenaRadius, Alpha(Gold, .82f));
                Telegraph(duel, center);
                var target = center + duel.Rival.Position.XZ(.10f);
                Arc(target, .48f, .53f, Coral.linear);
                Arc(target, 0, .44f, Alpha(Navy.linear, .43f));
            }
            var feet = new Vector3(player.x, floor + .095f, player.z);
            Arc(feet, 0, .41f, Alpha(Navy.linear, .40f));
            Arc(feet, .42f, .466f, Alpha(Mint.linear * 1.5f, .9f));
            DrawCuts(dt);
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                var b = bursts[i];
                b.age += dt;
                float p = b.age / b.lifetime;
                if (p >= 1) { bursts.RemoveAt(i); continue; }
                bursts[i] = b;
                Color tint = Alpha(b.color.linear * 2.35f, 1 - p * p);
                if (b.wave)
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
