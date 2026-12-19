using System.Collections.Generic;
using UnityEngine;

namespace Mare
{
    public sealed class Promenade
    {
        const float DashCooldown = .51f;
        // Each chart piece rings the next note of a major scale: do, re, mi, fa, sol.
        static readonly float[] ChartNotes = { 1, 1.122f, 1.26f, 1.335f, 1.498f };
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
        readonly float[] pageAltitudes = new float[Progress.Pieces];
        readonly Transform[] charts = new Transform[Progress.Pieces];
        readonly CatRig[] neighbors = new CatRig[Story.Townsfolk.Count];
        readonly CatRig[] crowd = new CatRig[12];
        static readonly Cat[] Audience = { Cat.Sailor, Cat.Ginger, Cat.Rosette, Cat.Beanie, Cat.Patch, Cat.Snow };
        readonly Transform props;
        readonly Soundtrack sound;
        readonly CombatInk ink;
        readonly Hud hud;
        readonly Settings settings;
        float rising, dash, cooldown, jumpBuffer, grace, dashBuffer, stepDelay;
        Vector2 velocity, direction, queuedDash;
        Vector3 conversationOffset;
        public Vector3 Position { get; private set; }
        public float Floor { get; private set; }
        public Neighbor Nearest { get; private set; }
        public int Pages { get; private set; }
        public Vector3 Velocity => velocity.XZ();
        public bool Dashing => dash > 0;
        public float DodgeReady => Mathf.Clamp01(1 - cooldown / DashCooldown);
        public bool AtGoal(Chapter step) => Story.At(step).Goal == Story.Pier ? OnPier : Nearest == Story.At(step).Goal;
        public Vector3 Partner => Nearest == null ? Position + Vector3.right : Nearest.Position;
        public string Prompt(Chapter step) => Story.At(step).Goal == Story.Pier && OnPier ? Story.Pier.Prompt : Nearest == null ? "" : Nearest.Prompt;
        public bool OnPier => Position.x >= 30 && Mathf.Abs(Position.z) < 2.6f;
        public bool NearStep
        {
            get
            {
                if (Position.y > .05f || Position.z < .9f) return false;
                foreach (var ledge in ledges)
                {
                    if (ledge.top > 1.3f || Mathf.Abs(Position.x - ledge.bounds.center.x) > 1.35f) continue;
                    foreach (var chart in charts)
                        if (chart.gameObject.activeSelf && Mathf.Abs(chart.position.x - ledge.bounds.center.x) < 6.5f)
                            return true;
                }
                return false;
            }
        }
        public Vector3 Goal(Chapter step) => Story.At(step).Goal.Position;

        public Promenade(Transform root, Soundtrack audio, CombatInk effects, Hud interfaceView, Settings options)
        {
            settings = options;
            sound = audio;
            ink = effects;
            hud = interfaceView;
            props = new GameObject("Atalhos").transform;
            props.SetParent(root, false);
            for (int i = 0; i < neighbors.Length; i++)
            {
                var person = Story.Townsfolk[(Person)i];
                var cat = new CatRig(root, person.Cat);
                cat.Place(person.Position, 193);
                neighbors[i] = cat;
            }
            for (int i = 0; i < crowd.Length; i++)
            {
                var cat = new CatRig(root, Audience[(i % 3 + i / 6 * 3 + i % 6 / 3) % 6]);
                int seat = i % 6;
                var position = new Vector3((i < 6 ? -4.2f : 4.2f) + (seat % 3 - 1) * 1.02f, .47f + seat / 3 * .68f, 6.1f + seat / 3 * 1.17f);
                cat.Place(position, i < 6 ? 150 : 210);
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

        public void Populate(Person? hidden, bool watching)
        {
            for (int i = 0; i < neighbors.Length; i++) neighbors[i].Root.gameObject.SetActive((Person)i != hidden);
            for (int i = 0; i < crowd.Length; i++)
                crowd[i].Root.gameObject.SetActive(watching && (hidden == null || i % 6 < 3));
        }

        public void Reset(Vector3 place, int found)
        {
            Position = place;
            conversationOffset = Vector3.zero;
            velocity = Vector2.zero;
            Floor = rising = dash = cooldown = jumpBuffer = dashBuffer = stepDelay = 0;
            grace = .1f;
            Nearest = null;
            Pages = 0;
            for (int i = 0; i < charts.Length; i++)
            {
                bool taken = (found & (1 << i)) != 0;
                charts[i].gameObject.SetActive(!taken);
                if (taken) Pages++;
            }
        }

        public void Animate(float dt, float time, bool partnerSpeaking = false, float applause = 0)
        {
            for (int i = 0; i < neighbors.Length; i++)
            {
                var cat = neighbors[i];
                var person = Story.Townsfolk[(Person)i];
                if (!cat.Root.gameObject.activeSelf || Mathf.Abs(person.Position.x - Position.x) > 19) continue;
                Vector3 toHero = Position - person.Position;
                float yaw = toHero.sqrMagnitude < 7 ? Mathf.Atan2(toHero.x, toHero.z) * Mathf.Rad2Deg : 193 + Mathf.Sin(time + i) * 15;
                cat.Turn(Quaternion.Euler(0, yaw, 0) * Vector3.forward, dt);
                cat.Pose(dt, Vector3.zero, false, partnerSpeaking && Nearest == person ? Act.Talk : Act.Idle, 0, 0);
            }
            for (int i = 0; i < crowd.Length; i++)
            {
                var cat = crowd[i];
                if (!cat.Root.gameObject.activeSelf) continue;
                float rhythm = time * (.78f + i * .019f) + i * 2.14f;
                float wave = 1 - applause - (i % 3 + i / 6 * 3) * .045f;
                bool reacts = wave >= 0 && wave < .62f;
                bool excited = reacts || Mathf.Sin(rhythm) > .33f;
                float jump = reacts && !settings.ReduceMotion ? .25f * Mathf.Max(0, Mathf.Sin(wave * 9)) : 0;
                var seat = cat.Root.position;
                seat.y = .47f + i % 6 / 3 * .68f + jump;
                cat.Root.position = seat;
                cat.Pose(dt, Vector3.zero, false, excited ? Act.Cheer : Act.Idle, Mathf.Repeat(rhythm, 1), 0);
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

        public void FacePartner(CatRig hero, float dt, bool speaking)
        {
            velocity = Vector2.zero;
            dash = dashBuffer = jumpBuffer = rising = 0;
            // A conversation can start at the beginning of a hop. Settle on the floor instead of hanging there.
            Position = Position.Flat().XZ(Mathf.MoveTowards(Position.y, Floor, dt * 6));
            var gap = (Partner - Position).Flat();
            var aim = gap.normalized;
            // Give the two faces space without moving the player's collision point.
            Vector3 offset = -aim.XZ() * Mathf.Max(0, 1.36f - gap.magnitude);
            conversationOffset = Vector3.Lerp(conversationOffset, offset, 1 - Mathf.Exp(-dt * 14));
            hero.Root.position = Position + conversationOffset;
            hero.Turn(aim.XZ(), dt);
            hero.Pose(dt, Vector3.zero, false, speaking ? Act.Talk : Act.Idle, 0, 0);
        }

        public int Move(Controls input, CatRig hero, float dt)
        {
            if (dt <= 0) return 0;
            var incoming = velocity;
            bool running = !Dashing && rising == 0;
            int slices = Mathf.Max(1, Mathf.CeilToInt(dt * 120));
            for (int i = 0; i < slices; i++)
            {
                Step(input, input.aim != Vector2.zero ? input.aim : hero.Root.forward.Flat(), dt / slices);
                input.jump = input.dodge = false;
            }
            conversationOffset = Vector3.MoveTowards(conversationOffset, Vector3.zero, dt * 4);
            hero.Root.position = Position + conversationOffset;
            bool aiming = input.aim != Vector2.zero;
            var facing = aiming ? input.aim : Dashing ? direction : input.move;
            if (!aiming && !Dashing && Vector2.Dot(facing, velocity) > 0)
                facing = Vector2.Lerp(facing, velocity / Footwork.RunSpeed, .26f);
            hero.Turn(facing.XZ(), dt, aiming);
            Act motion = dash > 0 ? Act.Dodge : rising != 0 ? Act.Jump : Act.Idle;
            float phase = dash > 0 ? 1 - dash / .27f : Mathf.Clamp01(.5f - rising / 17.5f);
            hero.Pose(dt, Velocity, false, motion, phase, 0);
            const float plantSpeed = .71f * Footwork.RunSpeed;
            bool braking = running && motion == Act.Idle && incoming.magnitude >= plantSpeed &&
                velocity.magnitude < plantSpeed && Vector2.Dot(input.move, incoming) <= 0;
            if (braking && !settings.ReduceMotion) ink.Scuff(Position, incoming.normalized.XZ());
            stepDelay -= dt;
            if (motion == Act.Idle && (braking || hero.Footfall) && stepDelay <= 0)
            {
                sound.Play(Position.x > 27 || Floor > 0 ? Sfx.Deck : Sfx.Step,
                    braking ? .43f : Mathf.Lerp(.16f, .35f, velocity.magnitude / Footwork.RunSpeed));
                stepDelay = .09f;
            }
            return PickUp();
        }

        void Step(Controls input, Vector2 facing, float dt)
        {
            var pos = Position.Flat();
            cooldown -= dt;
            jumpBuffer = input.jump ? .13f : jumpBuffer - dt;
            if (input.dodge) queuedDash = input.move.sqrMagnitude > .01f ? input.move.normalized : facing.normalized;
            dashBuffer = input.dodge ? .12f : dashBuffer - dt;
            if (dashBuffer > 0 && cooldown <= 0)
            {
                direction = queuedDash;
                dash = .27f;
                cooldown = DashCooldown;
                dashBuffer = 0;
                sound.Play(Sfx.Dodge, .65f);
                sound.Play(Sfx.Roll, .32f);
                ink.StartWake(Position, false);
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
                velocity = Footwork.Run(velocity, input.move, dt, rising != 0);
            }
            if (jumpBuffer > 0 && grace > 0)
            {
                rising = 8.75f;
                jumpBuffer = grace = 0;
                sound.Play(Sfx.Jump, .65f);
            }
            var wanted = velocity;
            pos += velocity * dt;
            pos.x = Mathf.Clamp(pos.x, -35.6f, 31.72f);
            pos.y = Mathf.Clamp(pos.y, -4.19f, 4.18f);
            Nearest = null;
            float closest = 2.3f;
            for (int i = 0; i < neighbors.Length; i++)
            {
                var person = Story.Townsfolk[(Person)i];
                Vector2 gap = pos - person.Position.Flat();
                float dist = gap.magnitude;
                if (Position.y < .7f && dist < .70f)
                {
                    var normal = dist > .0001f ? gap / dist : wanted.sqrMagnitude > .001f ? wanted.normalized : Vector2.down;
                    pos = person.Position.Flat() + normal * .70f;
                }
                if (dist < closest && Position.y < .25f)
                {
                    Nearest = person;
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
                    // Came down past the top beside the stall: leave through the nearest face, not always the front.
                    float left = pos.x - box.xMin, right = box.xMax - pos.x, front = pos.y - box.yMin;
                    if (front <= Mathf.Min(left, right)) pos.y = box.yMin - .24f;
                    else pos.x = left < right ? box.xMin - .24f : box.xMax + .24f;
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
                    sound.Play(pos.x > 27 || Floor > 0 ? Sfx.Deck : Sfx.Step, .77f);
                    ink.Spray(pos.XZ(Floor + .1f), Ink.Paper, 6, .35f);
                }
                rising = 0;
                y = Floor;
                grace = .11f;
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
                sound.Play(Sfx.Pickup, 1, ChartNotes[Mathf.Min(Pages, ChartNotes.Length) - 1]);
                ink.Spray(item.position, Ink.Gold, 21, 1.1f);
                hud.Notify(Pages == Progress.Pieces ? "Carta náutica completa!" : $"Pedaço de mapa   {Pages}/{Progress.Pieces}", Ink.Gold);
                return 1 << i;
            }
            return 0;
        }
    }
}
