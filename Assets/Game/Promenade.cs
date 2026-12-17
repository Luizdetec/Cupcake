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
        readonly Transform[] charts = new Transform[5];
        readonly CatRig[] neighbors = new CatRig[6];
        readonly CatRig[] crowd = new CatRig[12];
        readonly Vector3[] homes = {
            new(27.6f,0,1.35f),new(5.6f,0,1.4f),new(-19,0,1.45f),
            new(-31,0,.6f),new(13,0,-2),new(-10,0,-1.8f)
        };
        readonly string[] names = { "Tito", "Bento", "Bruma", "Pingo", "Dona Nuvem", "Farofa" };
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
        public string Near => Nearest < 0 ? "" : "Falar com " + names[Nearest];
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
                var cat = new CatRig(root, 6 + i % 3);
                int seat = i % 6;
                cat.Root.position = new Vector3((i < 6 ? -4.2f : 4.2f) + (seat % 3 - 1) * 1.02f, .47f + seat / 3 * .68f, 6.1f + seat / 3 * 1.17f);
                cat.Root.rotation = Quaternion.Euler(0, i < 6 ? 150 : 210, 0);
                cat.Root.localScale = Vector3.one * (.79f + .04f * (i % 4));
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
            Chart(0, -31.3f, 3.6f, 2.35f);
            Chart(1, -24.9f, 3.3f, 2.44f);
            Chart(2, -9.2f, 3.45f, 2.12f);
            Chart(3, 15.6f, 3.58f, 3.32f);
            Chart(4, 30, -3.45f, 0);
        }

        Transform Block(Transform root, Vector3 position, Vector3 scale, string color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.GetComponent<Collider>().enabled = false;
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Ink.Paint(color);
            return go.transform;
        }

        void Roof(float x, float z, float y, float width)
        {
            ledges.Add(new Ledge(x, z, width, 2.08f, y));
            var row = new GameObject("Alpendre").transform;
            row.SetParent(props, false);
            row.localPosition = new Vector3(x, y, z);
            for (int side = -1; side <= 1; side += 2)
                Block(row, new Vector3(side * (width / 2 - .16f), -y / 2, .79f), new Vector3(.105f, y, .12f), "784844");
            Block(row, new Vector3(0, -.14f, 0), new Vector3(width + .06f, .18f, 1.98f), "844947");
            for (int i = 0; i < 9; i++)
            {
                string color = i % 2 == 1 ? "FFE5AE" : y > 2 ? "BD5940" : "247673";
                float pos = width * ((i + .5f) / 9 - .5f);
                Block(row, new Vector3(pos, -.047f, 0), new Vector3(width / 9, .094f, 2.08f), color);
                Block(row, new Vector3(pos, i % 2 == 0 ? -.16f : -.135f, -1.025f), new Vector3(width / 9, .27f, .046f), color);
            }
        }

        void Chart(int i, float x, float z, float y)
        {
            var chart = new GameObject("Fragmento de mapa").transform;
            charts[i] = chart;
            chart.SetParent(props, false);
            chart.position = new Vector3(x, y + .7f, z);
            Block(chart, Vector3.zero, new Vector3(.45f, .52f, .051f), "FFF3AE");
            Block(chart, new Vector3(0, .245f, 0), new Vector3(.52f, .08f, .10f), "DE8739");
            Block(chart, new Vector3(0, -.245f, 0), new Vector3(.52f, .08f, .10f), "DE8739");
            Block(chart, Vector3.zero, new Vector3(.17f, .17f, .062f), "A53E3C").localRotation = Quaternion.Euler(0, 0, 45);
        }

        public void Populate(int hidden, bool watching)
        {
            for (int i = 0; i < neighbors.Length; i++) neighbors[i].Root.gameObject.SetActive(i != hidden);
            foreach (var cat in crowd) cat.Root.gameObject.SetActive(watching);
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
                if (!cat.Root.gameObject.activeSelf) continue;
                Vector3 toHero = Position - homes[i];
                float yaw = toHero.sqrMagnitude < 7 ? Mathf.Atan2(toHero.x, toHero.z) * Mathf.Rad2Deg : 193 + Mathf.Sin(time + i) * 15;
                cat.Root.rotation = Quaternion.Slerp(cat.Root.rotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-dt * 9));
                cat.Pose(dt, Vector3.zero, false, "idle", 0, 0);
            }
            for (int i = 0; i < crowd.Length; i++)
            {
                var cat = crowd[i];
                if (cat.Root.gameObject.activeSelf) cat.Pose(dt, Vector3.zero, false, "cheer", Mathf.Repeat(time * .6f + i * .21f, 1), 0);
            }
            foreach (var chart in charts) chart.rotation = Quaternion.Euler(5, Mathf.Sin(time * 1.9f) * 39, time * 12);
        }

        public int Move(Controls input, CatRig hero, float dt)
        {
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
            pos += velocity * dt;
            pos.x = Mathf.Clamp(pos.x, -35.6f, 31.72f);
            pos.y = Mathf.Clamp(pos.y, -4.19f, 4.18f);
            Nearest = -1;
            float closest = 2.3f;
            for (int i = 0; i < homes.Length; i++)
            {
                Vector2 gap = pos - homes[i].Flat();
                float dist = gap.magnitude;
                if (Position.y < .7f && dist < .70f) pos = homes[i].Flat() + gap.normalized * .70f;
                if (dist < closest && Position.y < .25f)
                {
                    Nearest = i;
                    closest = dist;
                }
            }
            Floor = 0;
            foreach (var ledge in ledges)
                if (ledge.bounds.Contains(pos) && Position.y >= ledge.top - .03f) Floor = ledge.top;
            float y = Position.y + (rising - 10.5f * dt) * dt;
            rising -= dt * 21;
            grace -= dt;
            if (y <= Floor)
            {
                if (rising < -4)
                {
                    sound.Play("step", .85f);
                    ink.Spray(pos.XZ(Floor + .1f), Ink.Paper, 6, .35f);
                }
                rising = 0;
                y = Floor;
                grace = .11f;
                steps += velocity.magnitude * dt;
                if (steps > 1.19f) { sound.Play("step", .34f); steps = 0; }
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
