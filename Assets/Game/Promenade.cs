using System.Collections.Generic;
using UnityEngine;

namespace Mare
{
    public sealed class Promenade
    {
        readonly struct Ledge
        {
            public readonly Rect bounds;
            public readonly float top;
            public Ledge(float x, float z, float w, float d, float height)
            {
                bounds = new Rect(x - w / 2, z - d / 2, w, d);
                top = height;
            }
        }
        readonly List<Ledge> ledges = new();
        readonly Market market = new();
        readonly float[] pageAltitudes = new float[5];
        readonly Transform[] charts = new Transform[5];
        readonly CatRig[] neighbors = new CatRig[6];
        readonly CatRig[] crowd = new CatRig[12];
        readonly Vector3[] homes = {
            new(27.6f,0,1.35f),new(5.6f,0,1.4f),new(-19,0,1.45f),
            new(-31,0,.6f),new(13,0,-2),new(-10,0,-1.8f)
        };
        readonly string[] prompts = { "Falar com Tito", "Falar com Bento", "Falar com Bruma", "Falar com Pingo", "Falar com Dona Nuvem", "Falar com Farofa" };
        readonly Transform props;
        readonly Soundtrack sound;
        readonly CombatInk ink;
        readonly Hud hud;
        float rising, dash, cooldown, steps, jumpBuffer, grace, dashBuffer;
        Vector2 velocity, direction;
        public Vector3 Position { get; private set; }
        public float Floor { get; private set; }
        public int Nearest { get; private set; } = -1;
        public int Pages { get; private set; }
        public Vector3 Velocity => velocity.XZ();
        public bool Dashing => dash > 0;
        public Vector3 Partner => Nearest < 0 ? Position + Vector3.right : homes[Nearest];
        public string Near => Nearest < 0 ? "" : prompts[Nearest];
        public bool OnPier => Position.x >= 30 && Mathf.Abs(Position.z) < 2.6f;
        public Vector3 Goal(Chapter step) => Story.Contact(step) < 0 ? new Vector3(31, 0, 0) : homes[Story.Contact(step)];

        public Promenade(Transform root, Soundtrack audio, CombatInk effects, Hud interfaceView)
        {
            sound = audio;
            ink = effects;
            hud = interfaceView;
            props = new GameObject("Atalhos").transform;
            props.SetParent(root, false);
            int[] variants = { 5, 4, 1, 6, 7, 8 };
            for (int i = 0; i < neighbors.Length; i++)
            {
                var cat = new CatRig(root, variants[i]);
                cat.Root.position = homes[i];
                cat.Root.rotation = Quaternion.Euler(0, 193, 0);
                neighbors[i] = cat;
            }
            for (int i = 0; i < crowd.Length; i++)
            {
                var cat = new CatRig(root, 9 + (i % 3 + i / 6 * 3 + i % 6 / 3) % 6);
                int seat = i % 6;
                cat.Root.position = new Vector3((i < 6 ? -4.2f : 4.2f) + (seat % 3 - 1) * 1.02f, .47f + seat / 3 * .68f, 6.1f + seat / 3 * 1.17f);
                cat.Root.rotation = Quaternion.Euler(0, i < 6 ? 150 : 210, 0);
                cat.Root.localScale = Vector3.one * (.69f + .034f * (i % 4));
                crowd[i] = cat;
            }
            Roof(-34, 3.5f, 1.15f, 2.4f);
            Roof(-31.3f, 3.6f, 2.35f, 2.7f);
            Roof(-27.8f, 3.5f, 1.24f, 2.2f);
            Roof(-24.9f, 3.3f, 2.44f, 2.3f);
            Roof(-12, 3.34f, 1.02f, 2.1f);
            Roof(-9.2f, 3.45f, 2.12f, 2.7f);
            Roof(9.5f, 3.32f, 1.14f, 2.25f);
            Roof(12.6f, 3.51f, 2.34f, 2.35f);
            Roof(15.6f, 3.58f, 3.32f, 2.63f);
            Roof(18.7f, 3.43f, 2.32f, 2.36f);
            Roof(21.6f, 3.46f, 1.2f, 2.4f);
            market.Finish(props);
            Chart(0, -31.3f, 3.6f, 2.35f);
            Chart(1, -24.9f, 3.3f, 2.44f);
            Chart(2, -9.2f, 3.45f, 2.12f);
            Chart(3, 15.6f, 3.58f, 3.32f);
            Chart(4, 30, -3.45f, 0);
        }

        void Roof(float x, float z, float y, float width)
        {
            market.Stand(x, z, width, y, ledges.Count);
            ledges.Add(new Ledge(x, z, width, 2.08f, y));
        }

        void Chart(int i, float x, float z, float y)
        {
            var chart = Market.Scroll(props);
            charts[i] = chart;
            pageAltitudes[i] = y + .71f;
            chart.position = new Vector3(x, pageAltitudes[i], z);
        }

        public void Populate(int hidden, bool watching)
        {
            for (int i = 0; i < neighbors.Length; i++) neighbors[i].Root.gameObject.SetActive(i != hidden);
            for (int i = 0; i < crowd.Length; i++)
                crowd[i].Root.gameObject.SetActive(watching && (hidden == -1 || i % 6 < 3));
        }

        public void Reset(Vector3 place, int found)
        {
            Position = place;
            velocity = Vector2.zero;
            Floor = rising = dash = cooldown = steps = jumpBuffer = dashBuffer = 0;
            grace = .1f;
            Nearest = -1;
            Pages = 0;
            for (int i = 0; i < charts.Length; i++)
            {
                bool taken = (found & (1 << i)) != 0;
                charts[i].gameObject.SetActive(!taken);
                if (taken) Pages++;
            }
        }

        public void Animate(float dt, float time)
        {
            for (int i = 0; i < neighbors.Length; i++)
            {
                var cat = neighbors[i];
                if (!cat.Root.gameObject.activeSelf || Mathf.Abs(homes[i].x - Position.x) > 19) continue;
                Vector3 toHero = Position - homes[i];
                float yaw = toHero.sqrMagnitude < 7 ? Mathf.Atan2(toHero.x, toHero.z) * Mathf.Rad2Deg : 193 + Mathf.Sin(time + i) * 15;
                cat.Root.rotation = Quaternion.Slerp(cat.Root.rotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-dt * 9));
                cat.Pose(dt, Vector3.zero, false, "idle", 0, 0);
            }
            for (int i = 0; i < crowd.Length; i++)
            {
                var cat = crowd[i];
                if (!cat.Root.gameObject.activeSelf) continue;
                float rhythm = time * (.78f + i * .019f) + i * 2.14f;
                bool excited = Mathf.Sin(rhythm) > .33f;
                cat.Pose(dt, Vector3.zero, false, excited ? "cheer" : "idle", Mathf.Repeat(rhythm, 1), 0);
            }
            for (int i = 0; i < charts.Length; i++)
            {
                Transform chart = charts[i];
                if (!chart.gameObject.activeSelf) continue;
                var p = chart.position;
                p.y = pageAltitudes[i] + .08f * Mathf.Sin(time * 2.9f + i);
                chart.position = p;
                chart.rotation = Quaternion.Euler(-12, Mathf.Sin(time * 1.9f + i) * 29, 9 * Mathf.Cos(time * 2.1f + i));
            }
        }

        public void FacePartner(CatRig hero, float dt)
        {
            velocity = Vector2.zero;
            dash = dashBuffer = jumpBuffer = 0;
            var aim = (Partner - Position).Flat().normalized;
            if (aim != Vector2.zero)
                hero.Root.rotation = Quaternion.Slerp(hero.Root.rotation, Quaternion.LookRotation(aim.XZ()), 1 - Mathf.Exp(-dt * 13f));
            hero.Pose(dt, Vector3.zero, false, "idle", 0, 0);
        }

        public int Move(Controls input, CatRig hero, float dt)
        {
            if (dt <= 0) return 0;
            int slices = Mathf.Max(1, Mathf.CeilToInt(dt * 120));
            for (int i = 0; i < slices; i++)
            {
                Step(input, hero.Root.forward.Flat(), dt / slices);
                input.jump = input.dodge = false;
            }
            hero.Root.position = Position;
            if (velocity.sqrMagnitude > .04f)
                hero.Root.rotation = Quaternion.Slerp(hero.Root.rotation, Quaternion.LookRotation(velocity.XZ()), 1 - Mathf.Exp(-dt * 24));
            string motion = dash > 0 ? "dodge" : rising != 0 ? "jump" : "idle";
            float phase = dash > 0 ? 1 - dash / .27f : Mathf.Clamp01(.5f - rising / 17.5f);
            hero.Pose(dt, Velocity, false, motion, phase, 0);
            return PickUp();
        }

        void Step(Controls input, Vector2 facing, float dt)
        {
            var pos = Position.Flat();
            cooldown -= dt;
            jumpBuffer = input.jump ? .13f : jumpBuffer - dt;
            dashBuffer = input.dodge ? .12f : dashBuffer - dt;
            if (dashBuffer > 0 && cooldown <= 0)
            {
                direction = input.move.sqrMagnitude > .01f ? input.move.normalized : facing.normalized;
                dash = .27f;
                cooldown = .51f;
                dashBuffer = 0;
                sound.Play("dodge", .65f);
                sound.Play("roll", .32f);
                ink.Spray(Position + Vector3.up * .4f, Ink.Mint, 8, .6f);
            }
            bool rolling = dash > 0;
            if (rolling)
            {
                velocity = direction * Mathf.Lerp(5.6f, 13f, Mathf.SmoothStep(0, 1, dash / .22f));
                dash -= dt;
            }
            else
            {
                float response = Vector2.Dot(input.move, velocity) < 0 ? 73 : 52;
                velocity = Vector2.MoveTowards(velocity, input.move * 5.85f, dt * response);
            }
            if (jumpBuffer > 0 && grace > 0)
            {
                rising = 8.75f;
                jumpBuffer = grace = 0;
                sound.Play("jump", .65f);
            }
            var wanted = velocity;
            pos += velocity * dt;
            pos.x = Mathf.Clamp(pos.x, -35.6f, 31.72f);
            pos.y = Mathf.Clamp(pos.y, -4.19f, 4.18f);
            Nearest = -1;
            float closest = 2.3f;
            for (int i = 0; i < homes.Length; i++)
            {
                Vector2 gap = pos - homes[i].Flat();
                float dist = gap.magnitude;
                if (Position.y < .7f && dist < .70f)
                {
                    var normal = dist > .0001f ? gap / dist : wanted.sqrMagnitude > .001f ? wanted.normalized : Vector2.down;
                    pos = homes[i].Flat() + normal * .70f;
                }
                if (dist < closest && Position.y < .25f)
                {
                    Nearest = i;
                    closest = dist;
                }
            }
            Floor = 0;
            foreach (var ledge in ledges)
            {
                Rect box = ledge.bounds;
                if (pos.x < box.xMin - .26f || pos.x > box.xMax + .26f || pos.y < box.yMin - .26f) continue;
                if (Position.y >= ledge.top - .035f)
                {
                    if (box.Contains(pos)) Floor = Mathf.Max(Floor, ledge.top);
                    continue;
                }
                if (pos.y < box.yMin || pos.x < box.xMin || pos.x > box.xMax)
                {
                    var edge = new Vector2(Mathf.Clamp(pos.x, box.xMin, box.xMax), Mathf.Max(pos.y, box.yMin));
                    Vector2 separation = pos - edge;
                    if (separation.sqrMagnitude < .24f * .24f)
                        pos = edge + separation.normalized * .24f;
                }
                else
                {
                    pos.y = box.yMin - .24f;
                }
            }
            // Pushing the feet clear of a neighbor on landing must not add momentum.
            velocity = Vector2.ClampMagnitude((pos - Position.Flat()) / dt, wanted.magnitude);
            if (Vector2.Dot(velocity, wanted) < 0) velocity = Vector2.zero;
            float y = Position.y + (rising - 10.5f * dt) * dt;
            rising -= dt * 21;
            grace -= dt;
            if (y <= Floor)
            {
                if (rising < -4)
                {
                    sound.Play(pos.x > 27 || Floor > 0 ? "deck" : "step", .77f);
                    ink.Spray(pos.XZ(Floor + .1f), Ink.Paper, 6, .35f);
                }
                rising = 0;
                y = Floor;
                grace = .11f;
                steps += velocity.magnitude * dt;
                if (steps > 1.19f) { sound.Play(pos.x > 27 || Floor > 0 ? "deck" : "step", .33f); steps = 0; }
            }
            Position = pos.XZ(y);
        }

        int PickUp()
        {
            for (int i = 0; i < charts.Length; i++)
            {
                var item = charts[i];
                if (!item.gameObject.activeSelf || Vector3.Distance(item.position, Position + Vector3.up * .72f) > .79f) continue;
                item.gameObject.SetActive(false);
                Pages++;
                sound.Play("pickup");
                ink.Spray(item.position, Ink.Gold, 21, 1.1f);
                hud.Notify(Pages == 5 ? "Carta náutica completa!" : $"Pedaço de mapa   {Pages}/5", Ink.Gold);
                return 1 << i;
            }
            return 0;
        }
    }
}
