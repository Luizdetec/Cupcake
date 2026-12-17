using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Mare
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class CatRig
    {
        enum Cat
        {
            Cupcake, Bruma, Lila, Balu, Bento, Tito, Pingo, Nuvem, Farofa,
            Sailor, Ginger, Rosette, Beanie, Patch, Snow
        }
        enum Bone
        {
            Hip, Coat, Head, EarL, EarR, EyeL, EyeR,
            SleeveL, CuffL, SleeveR, CuffR, ThighL, ShinL, BootL, ThighR, ShinR, BootR,
            Tail, Bend, Curl, Knot, Scarf, Fringe, Count
        }

        const float HipHeight = .535f, Arm = .235f, Leg = .226f, Ankle = .105f;
        static readonly Dictionary<Cat, Costume> Wardrobe = new();
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly Color32 InkDark = C(0x261F32), Ivory = C(0xFFF1D3), Gold = C(0xF3AB46);
        static readonly Color32 Brass = C(0xBA6A33), Glint = C(0xFFF4A6), Cream = C(0xFFE0BB);

        readonly Costume suit;
        readonly Transform[] bones = new Transform[(int)Bone.Count];
        readonly Transform weapon;
        readonly SkinnedMeshRenderer body;
        readonly MeshRenderer steel;
        readonly MaterialPropertyBlock flashBlock = new();
        float clock, stride, walking, bank, landing, applause, lastFlash = -1;
        bool airborne;
        Vector3 previousHeading, course = Vector3.forward;

        public Transform Root { get; }
        public Transform Tip { get; }

        Transform Joint(Bone id) => bones[(int)id];

        public CatRig(Transform parent, int variant)
        {
            var role = (Cat)(variant < 9 ? Max(0, variant) : 9 + (variant - 9) % 6);
            if (!Wardrobe.TryGetValue(role, out suit))
            {
                suit = new Costume(role);
                Wardrobe.Add(role, suit);
            }

            Root = Pivot(parent, suit.Name, Vector3.zero);
            for (int i = 0; i < bones.Length; ++i)
            {
                var anchor = suit.Rig[i];
                var origin = anchor.Parent == Bone.Count ? Root : Joint(anchor.Parent);
                bones[i] = Pivot(origin, anchor.Name, anchor.Offset);
            }
            var paint = Ink.Paint("#FFFFFF");
            body = Root.gameObject.AddComponent<SkinnedMeshRenderer>();
            body.sharedMesh = suit.Body;
            body.bones = bones;
            body.rootBone = Root;
            body.quality = SkinQuality.Bone2;
            body.localBounds = new Bounds(new Vector3(0, 1, 0), new Vector3(3.8f, 3.1f, 3.8f));
            body.sharedMaterial = paint;
            weapon = Pivot(Joint(Bone.CuffR), "Weapon", new Vector3(0, -Arm, .012f));
            weapon.gameObject.AddComponent<MeshFilter>().sharedMesh = suit.Weapon;
            steel = weapon.gameObject.AddComponent<MeshRenderer>();
            steel.sharedMaterial = paint;
            Tip = Pivot(weapon, "Blade tip", suit.Point);
            clock = .271f * ((variant * 5) % 13);
            previousHeading = Root.forward;
            Pose(0, Vector3.zero, false, "idle", 0, 0);
        }

        static Transform Pivot(Transform parent, string name, Vector3 at)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            if (parent != null) pivot.gameObject.layer = parent.gameObject.layer;
            pivot.localPosition = at;
            return pivot;
        }

        public void Pose(float dt, Vector3 worldVelocity, bool armed, string action, float phase, float flash,
            Vector3? targetWorld = null)
        {
            clock += dt;
            Vector3 v = Root.InverseTransformDirection(worldVelocity);
            v.y = 0;
            float speed = v.magnitude;
            if (speed > .05f) course = v / speed;
            walking = MoveTowards(walking, Clamp01(speed / 3.7f), dt * (speed > 0 ? 10 : 5.5f));
            stride = Repeat(stride + dt * (4.5f + 2.73f * Min(5.85f, speed)), PI * 2);
            Vector3 heading = Root.forward;
            float turning = Vector3.Cross(previousHeading, heading).y / Max(dt, .001f);
            bank = Lerp(bank, Clamp(turning / 6, -1, 1), 1 - Exp(-11 * dt));
            previousHeading = heading;
            if (airborne && action == "idle") landing = 1;
            airborne = action == "jump";
            landing = MoveTowards(landing, 0, 5.8f * dt);

            float p = Clamp01(phase);
            bool striking = action is "attack" or "reverse" or "thrust" or "counter" or "spin";
            float vault = airborne ? Sin(PI * p) : 0;
            float dart = action == "dodge" ? Sin(PI * Pow(p, .78f)) : 0;
            float hurt = action == "hurt" ? Ramp(0, .18f, p) * (1 - Ramp(.22f, 1, p)) : 0;
            float fall = action == "down" ? Ramp(0, .58f, p) : 0;
            applause = MoveTowards(applause, action == "cheer" ? 1 : 0, dt * 6.5f);
            float cheer = applause * (.5f + .5f * Sin(clock * 9 + p * PI * 2));
            float recoil = Max(hurt, Clamp01(flash * 1.38f)) * (1 - fall);
            float breath = Sin(clock * 3.1f);
            float blink = Abs(Repeat(clock + .11f, 3.65f) - 1.825f);

            var cut = new Cut(action, p, suit.Role, targetWorld.HasValue
                ? Root.InverseTransformPoint(targetWorld.Value) : new Vector3(0, 1, 1.58f), striking);
            float run = walking * (1 - Max(Max(vault, dart), Max(fall, hurt))) * (1 - cut.Power);
            float gait = Sin(stride) * run;
            float lift = Cos(stride);
            float pace = gait * course.z;
            float shift = Sin(stride + .32f) * run;
            float tilt = -bank * (5 + 6 * run) - 3.8f * shift;
            float sink = .085f * landing + .113f * dart + .06f * recoil + .29f * fall;
            float y = HipHeight + .009f * breath - sink + run * (.037f - .089f * Sin(stride) * Sin(stride));
            if (armed) y -= .041f * (1 - run) * (1 - fall);
            y += cheer * cheer * .093f - .075f * cut.Load - cut.Drive * (.04f + .055f * cut.Extension);

            Vector3 hips = new(.024f * shift + .038f * cut.Load * cut.Side, y, -.058f * recoil);
            hips += cut.Axis * (cut.Drive * (.018f + .245f * cut.Extension) - .063f * cut.Load);
            float hipYaw = -9 * pace + cut.Turn * .45f + cut.Spin + cut.Aim;
            Quaternion pelvis = Quaternion.Euler(0, hipYaw, 0);
            Joint(Bone.Hip).localPosition = hips;
            Joint(Bone.Hip).localRotation = pelvis;

            float pitch = 1.1f * breath + 12 * run * course.z + 48 * dart + 13 * vault + 9 * landing
                - 25 * recoil - 72 * fall - 7 * cheer - 8 * cut.Load + (5 + 16 * cut.Extension) * cut.Drive;
            float twist = cut.Turn + cut.Spin + cut.Aim + 11 * pace + 14 * recoil - 6 * bank;
            float roll = tilt - 7 * run * course.x - 23 * dart + 13 * recoil + 18 * fall
                + 9 * cut.Side * cut.Load - 6 * cut.Side * cut.Drive;
            Quaternion coat = Quaternion.Euler(pitch, twist, roll);
            Joint(Bone.Coat).localRotation = Quaternion.Inverse(pelvis) * coat;
            float look = heading.x * (armed ? 14 : 20) * (1 - .75f * cut.Power);
            float gaze = look + cut.Aim + cut.Spin + cut.Turn * .22f + bank * 10 + Sin(clock * 1.79f) * 3;
            Quaternion face = Quaternion.Euler(2 + pitch * .32f - 6 * cheer - 7 * recoil + 7 * hurt,
                gaze, 2.5f * Sin(clock * 2.15f + .6f) + roll * .3f + 10 * recoil);
            Joint(Bone.Head).localRotation = Quaternion.Inverse(coat) * face;
            float lid = Max(.055f, Ramp(.009f, .091f, blink) * (1 - .94f * fall) * (1 - .86f * recoil)
                * (1 - .24f * cut.Load - .33f * dart));
            for (int side = -1; side <= 1; side += 2)
            {
                float flick = Pow(Max(0, Cos(clock * 2.24f + 2.2f * side)), 23) * Sin(clock * 24);
                var ear = Joint(side < 0 ? Bone.EarL : Bone.EarR);
                ear.localRotation = Quaternion.Euler(-6 * run + 4 * gait * side - 25 * dart - 21 * recoil,
                    side * (2 + 4 * breath + 7 * flick), side * (-3 * breath - 9 * flick - 22 * recoil - 14 * fall));
                var eye = Joint(side < 0 ? Bone.EyeL : Bone.EyeR);
                eye.localScale = new Vector3(1, lid, 1);
                eye.localPosition = new Vector3(0, .032f, .005f * (1 - lid));

                float footUp = Max(0, side * lift) * run;
                Vector3 foot = new(side * (.148f * suit.Width + .019f), Ankle, side * (armed ? .109f : .025f));
                foot += course * (side * gait * .254f);
                foot.y += footUp * (.10f + .076f * footUp) + .09f * cheer * cheer;
                foot.x += .039f * side * (cut.Load + dart);
                foot.z += side * (.15f * dart + .2f * vault);
                foot.y += vault * (side < 0 ? .16f : .072f);
                foot.z += .144f * fall;
                foot = Quaternion.Euler(0, cut.Spin + cut.Aim, 0) * foot
                    + cut.Axis * (.13f * side * cut.Drive + .145f * cut.Extension * cut.Drive);
                Vector3 socket = hips + pelvis * new Vector3(.136f * side * suit.Width, 0, 0);
                Vector3 knee = pelvis * new Vector3(.29f * side, 0, 1);
                Bone thigh = side < 0 ? Bone.ThighL : Bone.ThighR;
                Quaternion shin = Bend(thigh, pelvis, foot - socket, knee, Leg);
                var shoe = Quaternion.Euler(28 * footUp + vault * (12 - 20 * side) - 16 * fall,
                    9 * side + 17 * run * course.x + cut.Spin + cut.Aim, 0);
                Joint(side < 0 ? Bone.BootL : Bone.BootR).localRotation = Quaternion.Inverse(shin) * shoe;

                Vector3 shoulder = hips + coat * new Vector3(suit.Shoulder * side, .409f, 0);
                Vector3 hand = new(side * (.077f + .033f * run), -.415f + .105f * run, .068f - side * pace * .297f);
                if (armed && side > 0)
                    hand = new Vector3(.075f, -.201f + .017f * breath, .294f - .07f * pace);
                else if (armed)
                    hand += new Vector3(-.052f, .073f, -.115f);
                hand += new Vector3(.18f * side, .31f, -.18f * side) * vault;
                hand = Vector3.Lerp(hand, new Vector3(.164f * side, -.158f, -.33f * side), dart);
                hand = Vector3.Lerp(hand, new Vector3(.314f * side, -.135f, .22f), recoil);
                hand = Vector3.Lerp(hand, new Vector3(.212f * side, -.13f, .27f), fall);
                if (applause > 0)
                    hand = Vector3.Lerp(hand, new Vector3(side * (.309f - .098f * cheer),
                        .248f + .125f * cheer, .109f), applause);
                hand = coat * hand;
                if (striking)
                    hand = cut.Swing(shoulder, hand, coat, side);

                Bone sleeve = side < 0 ? Bone.SleeveL : Bone.SleeveR;
                var outward = coat * new Vector3(.75f * side, -.64f, -.76f);
                Quaternion cuff = Bend(sleeve, coat, hand, outward, Arm);
                if (side > 0 && armed)
                {
                    Vector3 grip = Root.InverseTransformPoint(weapon.position);
                    Quaternion sword = cut.Blade(grip, breath, dart, recoil, fall, cheer, suit.Point);
                    weapon.localRotation = Quaternion.Inverse(cuff) * sword;
                }
            }

            Flow(breath, gait, run + dart, cut, recoil, fall);
            if (weapon.gameObject.activeSelf != armed) weapon.gameObject.SetActive(armed);
            if (lastFlash != flash)
            {
                lastFlash = flash;
                flashBlock.SetFloat(FlashId, Clamp01(flash));
                body.SetPropertyBlock(flashBlock);
                steel.SetPropertyBlock(flashBlock);
            }
        }

        Quaternion Bend(Bone first, Quaternion parent, Vector3 reach, Vector3 pole, float length)
        {
            var direct = reach.normalized;
            float half = Min(length, reach.magnitude * .5f);
            Vector3 bend = Vector3.ProjectOnPlane(pole, direct).normalized * Sqrt(Max(0, length * length - half * half));
            var upper = Quaternion.FromToRotation(Vector3.down, direct * half + bend);
            var lower = Quaternion.FromToRotation(Vector3.down, direct * half - bend);
            Joint(first).localRotation = Quaternion.Inverse(parent) * upper;
            bones[(int)first + 1].localRotation = Quaternion.Inverse(upper) * lower;
            return lower;
        }

        void Flow(float breath, float gait, float rush, Cut cut, float recoil, float fall)
        {
            float t = clock * 3.52f;
            Joint(Bone.Tail).localRotation = Quaternion.Euler(5 * breath - 14 * rush + 14 * recoil,
                14 * Sin(t) - 13 * bank - 19 * cut.Side * cut.Load - 8 * gait + 35 * fall, 4 * gait);
            Joint(Bone.Bend).localRotation = Quaternion.Euler(11 * Sin(t - .8f) - 14 * rush,
                14 * Cos(t - .55f), 13 * Sin(t - .9f) - 12 * recoil);
            Joint(Bone.Curl).localRotation = Quaternion.Euler(15 * Sin(t - 1.6f), 13 * Cos(t - 1), 21 * Cos(t - 1.4f));
            float wave = clock * 5.9f;
            Joint(Bone.Knot).localRotation = Quaternion.Euler(5 * Sin(wave) + 9 * rush + 9 * cut.Drive + 84 * fall,
                -12 * bank + 6 * gait + 12 * cut.Side * cut.Drive, 4 * breath);
            Joint(Bone.Scarf).localRotation = Quaternion.Euler(9 * Sin(wave - .87f) + 7 * rush, 9 * Cos(t), 9 * gait);
            Joint(Bone.Fringe).localRotation = Quaternion.Euler(12 * Sin(wave - 1.66f), 12 * Cos(t - .8f), 11 * breath);
        }

        static float Ramp(float a, float b, float value)
        {
            float t = Clamp01((value - a) / (b - a));
            return t * t * (3 - 2 * t);
        }

        readonly struct Cut
        {
            public readonly float Side, Power, Load, Drive, Turn, Spin, Aim, Extension;
            public readonly Vector3 Axis;
            readonly float wind, release, follow, settle, windYaw, windPitch, endYaw, endPitch;
            readonly Vector3 target;
            readonly bool thrust;

            public Cut(string action, float p, Cat role, Vector3 goal, bool striking)
            {
                this = default;
                Axis = Vector3.forward;
                if (!striking) return;
                thrust = action == "thrust";
                bool whirl = action == "spin";
                Side = action is "reverse" or "counter" ? -1 : 1;
                (windYaw, windPitch, endYaw, endPitch) = action switch
                {
                    "reverse" => (-59, 53, 101, -16),
                    "counter" => (-38, 63, 87, -22),
                    "thrust" => (-4, 2, -10, -6),
                    "spin" => (82, 12, -118, 6),
                    _ => (87, 62, -94, -14)
                };
                wind = Ramp(0, .264f, p);
                release = Ramp(.316f, .42f, p);
                follow = Ramp(.42f, thrust ? .61f : .562f, p);
                settle = Ramp(.63f, 1, p);
                Power = wind * (1 - settle);
                Load = Power * (1 - release);
                Drive = release * (1 - Ramp(.48f, .91f, p));
                Turn = (thrust ? -15 : 32 * Side) * Load - Side * 37 * follow * (1 - settle)
                    - 32 * release * (1 - follow);
                Spin = whirl ? -360 * Ramp(.084f, .42f, p) : 0;
                float limit = whirl ? 180 : thrust ? (role == Cat.Bento ? 27 : 44) : Side < 0 ? 105 : 67;
                float distance = new Vector2(goal.x, goal.z).magnitude;
                float angle = Clamp(Atan2(goal.x, goal.z) * Rad2Deg, -limit, limit);
                Aim = angle * Ramp(.235f, .42f, p) * (1 - settle);
                Axis = Quaternion.Euler(0, Aim, 0) * Vector3.forward;
                target = Axis * Max(.55f, distance) + Vector3.up * Clamp(goal.y, .86f, 1.08f);
                Extension = Ramp(.87f, 1.94f, distance);
            }

            public Vector3 Swing(Vector3 shoulder, Vector3 rest, Quaternion coat, int side)
            {
                Vector3 draw = thrust ? new(-.02f, -.143f, .374f) : new(.202f * Side, .018f, .294f);
                Vector3 arc = new(-.275f * Side, -.191f, thrust ? .37f : .249f);
                if (side < 0)
                {
                    draw = new Vector3(-.131f, -.245f, .23f);
                    arc = new Vector3(-.193f, -.141f, -.348f);
                }
                Vector3 pulled = Vector3.Lerp(rest, coat * draw, wind);
                Vector3 hand = Axis * (.255f + .788f * Extension) + Vector3.up * (.873f + .076f * Extension)
                    + Vector3.Cross(Vector3.up, Axis) * .13f;
                Vector3 impact = side > 0 ? hand - shoulder : coat * arc;
                Vector3 slash = Vector3.Lerp(pulled, impact, release);
                return Vector3.Lerp(Vector3.Lerp(slash, coat * arc, follow), rest, settle);
            }

            public Quaternion Blade(Vector3 grip, float breath, float dart, float recoil, float fall, float cheer, Vector3 point)
            {
                float yaw = 21 + 4 * breath + 93 * dart + 46 * recoil + 38 * fall;
                float pitch = 42 + 3 * breath - 46 * dart + 12 * recoil - 45 * fall + 14 * cheer;
                Quaternion guard = Quaternion.Euler(-pitch, yaw, 80);
                if (wind == 0) return guard;
                var raised = Quaternion.Euler(-windPitch, Spin + Aim + windYaw, 71 * Side);
                var cut = Quaternion.LookRotation(target - grip) * Quaternion.Euler(0, 0, 78 * Side)
                    * Quaternion.Inverse(Quaternion.LookRotation(point));
                var crossed = Quaternion.Euler(-endPitch, Aim + endYaw, 54 * Side);
                var blade = Quaternion.Slerp(guard, raised, wind);
                blade = Quaternion.Slerp(blade, cut, release);
                blade = Quaternion.Slerp(blade, crossed, follow);
                return Quaternion.Slerp(blade, guard, settle);
            }
        }

        static Color32 C(uint rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        static Color32 Tone(Color32 c, float k) => new((byte)Min(255, c.r * k),
            (byte)Min(255, c.g * k), (byte)Min(255, c.b * k), 255);

        readonly struct Anchor
        {
            public readonly Bone Parent;
            public readonly string Name;
            public readonly Vector3 Offset, Origin;
            public Anchor(string name, Bone parent, Vector3 offset, Vector3 origin)
            {
                Name = name; Parent = parent; Offset = offset; Origin = origin;
            }
        }

        sealed class Costume
        {
            public readonly string Name;
            public readonly Cat Role;
            public readonly Mesh Body, Weapon;
            public readonly Anchor[] Rig = new Anchor[(int)Bone.Count];
            public readonly float Width, Shoulder;
            public readonly Vector3 Point;
            readonly Color32 fur, marking, dark, coat, lining, sash, boots, iris;
            readonly float ribbon, cheek;
            bool Sailor => Role is Cat.Tito or Cat.Pingo or Cat.Sailor;
            bool Officer => Role is Cat.Cupcake or Cat.Bento or Cat.Bruma;
            bool Tabby => Role is Cat.Tito or Cat.Pingo or Cat.Balu or Cat.Farofa or Cat.Ginger or Cat.Beanie;
            bool Beard => Role is Cat.Bruma or Cat.Bento;

            public Costume(Cat role)
            {
                Role = role;
                var look = role switch
                {
                    Cat.Bruma => ("Mentor", 0x928D9F, 0xE9DBC9, 0x57546C, 0x2E405B, 0x6CA6A7, 0xC6363C, 0x43344A, 0xFFB82F, 1.05f),
                    Cat.Lila => ("Swift", 0xC8AFDF, 0xF8DBDA, 0x60507D, 0x684088, 0xCE80A8, 0xED3A52, 0x482C58, 0xC9EB51, .9f),
                    Cat.Balu => ("Bruiser", 0xD77B38, 0xFFD9A0, 0x8A4134, 0x3F7254, 0xABBE6B, 0xFFBC2F, 0x493442, 0xE6D447, 1.19f),
                    Cat.Bento => ("Captain", 0x323044, 0xFFF1D8, 0x201E34, 0x1F2D4D, 0xD99B3F, 0xBD3345, 0x332339, 0xCED842, 1.12f),
                    Cat.Tito => ("Boat seller", 0xEA8738, 0xFFDFB8, 0x9C4230, 0x35577C, 0xEFB569, 0xDE372D, 0x683835, 0xF9C438, 1.02f),
                    Cat.Pingo => ("Villager", 0xEFA043, 0xFFE2B7, 0xA45135, 0x4976A0, 0x93C7C6, 0xEE6944, 0x4C4054, 0xAFC747, .96f),
                    Cat.Nuvem => ("Villager", 0xA7A6BF, 0xFFF0E1, 0x695977, 0x984E80, 0xE2A2AA, 0xFFD178, 0x56395E, 0xF3BA58, .97f),
                    Cat.Farofa => ("Villager", 0xC86838, 0xFFD495, 0x81373B, 0x38806F, 0xB7CA78, 0xEC7049, 0x613C39, 0xC9DB52, 1.03f),
                    Cat.Sailor => ("Sailor", 0xF0D2AD, 0xFFF1CD, 0x643F4B, 0x25456C, 0xA2D8DA, 0x11B59E, 0x503347, 0x6EC7E3, 1.1f),
                    Cat.Ginger => ("Ginger", 0xD0652F, 0xFFE4AC, 0x74352C, 0xAC3343, 0xF0AC47, 0xFFD053, 0x6D3C37, 0xB7D859, .94f),
                    Cat.Rosette => ("Rosette", 0x343450, 0xFFF4DA, 0x25223D, 0xE69B3C, 0xFED67F, 0xCC3556, 0x48334F, 0x97DF9C, .93f),
                    Cat.Beanie => ("Beanie", 0x9AA4B3, 0xF2E5DA, 0x4F526A, 0x296D60, 0xABDDB2, 0xE8703A, 0x574139, 0xECB848, 1.14f),
                    Cat.Patch => ("Patch", 0xEAC092, 0xFFF2D9, 0x733C34, 0x393C71, 0xEB935D, 0xF16E8F, 0x4B2943, 0x7CCFBA, 1.01f),
                    Cat.Snow => ("Snow", 0xFFF2E1, 0xFFEBE3, 0xC48988, 0x815DAC, 0xEBB4B1, 0xF7BE52, 0x4D3D6E, 0x7BB5DD, .92f),
                    _ => ("Cupcake", 0xFFE9C8, 0xF88932, 0x372C43, 0x233E64, 0xED9E3D, 0x0DBFB7, 0x522F41, 0x90DB52, 1f)
                };
                var (name, a, b, c, d, e, f, h, i, width) = look;
                Name = name; Width = width;
                (fur, marking, dark, coat, lining, sash, boots, iris) =
                    (C((uint)a), C((uint)b), C((uint)c), C((uint)d), C((uint)e), C((uint)f), C((uint)h), C((uint)i));
                Shoulder = .265f * Width;
                cheek = .398f + .127f * (Width - 1);
                ribbon = role switch { Cat.Cupcake => 1, Cat.Lila => .81f, Cat.Bruma => .68f, Cat.Balu => .51f, _ => 0 };
                Point = role switch
                {
                    Cat.Bruma => new(-.058f, 0, .995f),
                    Cat.Lila => new(0, 0, 1.205f),
                    Cat.Balu => new(-.135f, 0, 1.145f),
                    Cat.Bento => new(-.155f, 0, 1.331f),
                    _ => new(-.091f, 0, 1.036f)
                };
                Assemble();
                var g = new Geometry(Rig);
                Jacket(g);
                Head(g);
                for (int side = -1; side <= 1; side += 2)
                {
                    Ear(g, side);
                    Eye(g, side);
                    Sleeve(g, side);
                    Boot(g, side);
                }
                Tail(g);
                if (ribbon > 0) Scarf(g);
                Body = g.Finish(Name + " • costume");
                Weapon = Blade();
            }

            void Assemble()
            {
                void Add(Bone id, string name, Bone parent, Vector3 at)
                {
                    var root = parent == Bone.Count ? Vector3.zero : Rig[(int)parent].Origin;
                    Rig[(int)id] = new Anchor(name, parent, at, root + at);
                }
                Add(Bone.Hip, "Hips", Bone.Count, new(0, HipHeight, 0));
                Add(Bone.Coat, "Coat", Bone.Hip, Vector3.zero);
                Add(Bone.Head, "Face", Bone.Coat, new(0, .841f, .027f));
                for (int side = -1; side <= 1; side += 2)
                {
                    bool l = side < 0;
                    Add(l ? Bone.EarL : Bone.EarR, l ? "Left ear" : "Right ear", Bone.Head, new(.232f * side, .131f, 0));
                    Add(l ? Bone.EyeL : Bone.EyeR, l ? "Left eye" : "Right eye", Bone.Head, new(0, .032f, 0));
                    var sleeve = l ? Bone.SleeveL : Bone.SleeveR;
                    Add(sleeve, l ? "Left sleeve" : "Right sleeve", Bone.Coat, new(side * Shoulder, .409f, 0));
                    Add(l ? Bone.CuffL : Bone.CuffR, l ? "Left cuff" : "Right cuff", sleeve, Vector3.down * Arm);
                    var thigh = l ? Bone.ThighL : Bone.ThighR;
                    var shin = l ? Bone.ShinL : Bone.ShinR;
                    Add(thigh, l ? "Left leg" : "Right leg", Bone.Hip, new(side * .136f * Width, 0, 0));
                    Add(shin, l ? "Left shin" : "Right shin", thigh, Vector3.down * Leg);
                    Add(l ? Bone.BootL : Bone.BootR, l ? "Left boot" : "Right boot", shin, Vector3.down * Leg);
                }
                Add(Bone.Tail, "Tail", Bone.Hip, new(0, .052f, -.125f));
                Add(Bone.Bend, "Tail bend", Bone.Tail, new(.185f, .014f, -.411f));
                Add(Bone.Curl, "Tail tip", Bone.Bend, new(.124f, .272f, -.176f));
                Add(Bone.Knot, "Knot", Bone.Coat, new(-.201f, .551f, -.148f));
                Add(Bone.Scarf, "Scarf", Bone.Knot, new Vector3(-.148f, .014f, -.301f) * ribbon);
                Add(Bone.Fringe, "Scarf end", Bone.Scarf, new Vector3(-.136f, -.047f, -.232f) * ribbon);
            }

            void Jacket(Geometry g)
            {
                g.Attach(Bone.Coat);
                float w = Width;
                var thread = Officer ? Gold : lining;
                var seam = Tone(coat, .75f);
                var vest = Sailor ? Ivory : Role == Cat.Balu ? Tone(lining, .91f) : coat;
                var belt = Tone(boots, .83f);
                g.Profile(20,
                    new(-.064f, .207f * w, .151f, seam, -.017f),
                    new(-.049f, .287f * w, .175f, seam, -.019f),
                    new(-.033f, .286f * w, .178f, thread, -.017f),
                    new(-.018f, .282f * w, .176f, coat, -.015f),
                    new(.09f, .238f * w, .167f, coat),
                    new(.135f, .224f * w, .164f, seam),
                    new(.18f, .227f * w, .167f, vest),
                    new(.302f, .259f * w, .196f, vest),
                    new(.399f, .255f * w, .183f, vest),
                    new(.456f, .211f * w, .157f, vest),
                    new(.523f, .141f, .123f, fur));
                g.Profile(20, new(.068f, .248f * w, .177f, belt),
                    new(.083f, .252f * w, .18f, boots), new(.143f, .242f * w, .178f, belt),
                    new(.154f, .226f * w, .169f, Tone(boots, 1.45f)));
                g.Profile(14, new(.42f, .154f, .124f, fur), new(.669f, .124f, .11f, fur));

                if (Sailor)
                {
                    for (int k = 0; k < 4; ++k)
                    {
                        float h = .166f + .073f * k;
                        float r = .165f + .034f * Sin((h - .13f) * 9.5f);
                        g.Profile(20, new(h, .265f * w, r, coat), new(h + .033f, .264f * w, r + .006f, coat));
                    }
                }
                if (Officer || Role is Cat.Lila or Cat.Patch)
                {
                    g.Profile(12, new(.18f, .019f, .019f, Cream, .17f), new(.255f, .077f, .044f, Ivory, .17f),
                        new(.353f, .106f, .056f, Cream, .164f), new(.453f, .109f, .05f, Ivory, .142f));
                    for (int r = 0; r < 3; ++r)
                    {
                        float h = .272f + .055f * r;
                        g.Blob(new(0, h, .209f - .004f * r), .063f + .009f * r, .035f, .022f, Ivory, 0, 10);
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * w;
                        var a = new Vector3(.061f * x, .182f, .189f);
                        var b = new Vector3(.188f * x, .391f, .15f);
                        var c = new Vector3(.114f * x, .449f, .171f);
                        g.Quad(a, b, c, new(.067f * x, .327f, .207f), Vector3.forward, Tone(coat, 1.3f));
                        g.Bar(a, b, .011f, thread);
                        g.Bar(b, c, .011f, thread);
                        g.Bar(c, new(.075f * x, .414f, .201f), .008f, thread);
                        for (int k = 0; k < 2; ++k)
                            g.Blob(new((.124f + .039f * k) * x, .217f + .067f * k, .161f),
                                .019f, .019f, .014f, Gold, 0, 8);
                        g.Curve(new(.13f * x, .034f, -.157f), new(.073f * x, .28f, -.211f),
                            new(.178f * x, .399f, -.122f), .006f, .009f, Tone(lining, .93f));
                        g.Bar(new(.102f * x, .389f, -.166f), new(0, .211f, -.202f), .009f, thread);
                    }
                    var star = new Vector3(0, .315f, -.205f);
                    g.Blob(star, .052f, .052f, .01f, Gold, 0, 10);
                    g.Blob(star + Vector3.back * .008f, .036f, .036f, .01f, coat, 0, 10);
                    g.Diamond(star + Vector3.back * .021f, .02f, .072f, Glint);
                }
                if (Role is Cat.Tito or Cat.Pingo or Cat.Balu)
                {
                    var apron = Role == Cat.Tito ? C(0xA65D38) : Ivory;
                    g.Profile(14, new(-.048f, .214f, .042f, Tone(apron, .83f), .147f),
                        new(-.024f, .231f, .054f, apron, .155f), new(.141f, .175f, .05f, apron, .163f),
                        new(.281f, .153f, .041f, apron, .175f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        g.Bar(new(.13f * side, .254f, .206f), new(.179f * side, .458f, .136f), .029f, boots);
                        g.Blob(new(.132f * side, .283f, .219f), .021f, .021f, .012f, Gold, 0, 8);
                    }
                    g.Curve(new(-.142f, .144f, .192f), new(0, .077f, .245f), new(.14f, .144f, .192f), .009f, .008f, boots);
                }
                else
                {
                    g.Blob(new(0, .113f, .178f), .067f, .052f, .019f, Gold);
                    g.Blob(new(0, .113f, .19f), .044f, .033f, .014f, boots);
                    g.Diamond(new(0, .113f, .207f), .022f, .031f, Gold);
                }
                if (Role == Cat.Farofa)
                {
                    g.Curve(new(-.19f, .449f, .11f), new(0, .242f, .328f), new(.236f, .074f, .08f), .034f, .032f, boots);
                    g.Curve(new(-.19f, .449f, -.11f), new(0, .266f, -.328f), new(.234f, .083f, -.092f), .034f, .033f, boots);
                    g.Blob(new(.222f, .019f, .12f), .148f, .143f, .086f, boots, 8);
                    g.Blob(new(.218f, .062f, .165f), .141f, .075f, .056f, C(0xC3753C), 8);
                    g.Diamond(new(.215f, .032f, .221f), .031f, .042f, Gold);
                }

                float wrap = Role == Cat.Cupcake ? 1.07f : .9f;
                g.Profile(24, new(.409f, .183f * wrap, .177f, Tone(sash, .55f)),
                    new(.446f, .253f * wrap, .217f, Tone(sash, .78f), 0, 0, -.115f),
                    new(.491f, .265f * wrap, .228f, sash, 0, 0, -.071f),
                    new(.52f, .249f * wrap, .218f, Tone(sash, .78f), 0, 0, .008f),
                    new(.548f, .261f * wrap, .221f, Tone(sash, 1.16f), 0, 0, .084f),
                    new(.589f, .214f * wrap, .191f, sash, 0, 0, .138f),
                    new(.605f, .14f, .14f, Tone(sash, .73f)));
                if (ribbon > 0)
                {
                    g.Blob(new(-.19f, .548f, -.154f), .104f, .088f, .083f, Tone(sash, .81f), -12);
                    g.Curve(new(.224f, .562f, .084f), new(.089f, .416f, .36f),
                        new(-.193f, .492f, .136f), .038f, .059f, Tone(sash, 1.06f), .74f, 10, 9);
                }
                else
                {
                    for (int side = -1; side <= 1; side += 2)
                        g.Blob(new(.081f * side, .431f, .207f), .09f, .054f, .036f, sash,
                            (Role == Cat.Bento ? 21 : -33) * side);
                    g.Blob(new(0, .444f, .228f), .051f, .058f, .051f, Tone(sash, 1.16f));
                }
            }

            void Sleeve(Geometry g, int side)
            {
                g.Attach(side < 0 ? Bone.SleeveL : Bone.SleeveR);
                float w = Sqrt(Width);
                var textile = Sailor ? Ivory : coat;
                var braid = Officer ? Gold : lining;
                g.Profile(12, new(-.324f, .085f, .083f, textile, joint: 1),
                    new(-.276f, .088f, .084f, textile, joint: .93f),
                    new(-.231f, .087f * w, .089f, Tone(textile, .83f), joint: .46f),
                    new(-.194f, .089f * w, .091f, textile, joint: .09f),
                    new(-.141f, .102f * w, .102f, textile),
                    new(-.081f, .124f * w, .119f, Sailor ? coat : Tone(coat, 1.21f)),
                    new(-.011f, .117f * w, .119f, textile),
                    new(.052f, .079f, .086f, textile), new(.067f, .018f, .018f, textile));
                if (Officer || Role == Cat.Balu)
                {
                    var pad = Role == Cat.Bento ? Gold : Tone(coat, 1.3f);
                    g.Profile(14, new(-.072f, .126f * w, .129f, Tone(braid, .85f)),
                        new(-.057f, .131f * w, .135f, braid), new(-.035f, .131f * w, .135f, pad),
                        new(.029f, .12f * w, .124f, pad), new(.071f, .079f, .078f, pad),
                        new(.081f, .02f, .02f, pad));
                    if (Role == Cat.Bento)
                        for (int k = -3; k <= 3; ++k)
                        {
                            float a = k * .435f;
                            Vector3 edge = new(.128f * Cos(a) * side, -.056f, .128f * Sin(a));
                            g.Bar(edge, edge + new Vector3(.015f * side, -.081f, 0), .014f, k % 2 == 0 ? Gold : Brass);
                        }
                    else
                        g.Diamond(new(0, -.016f, .14f), .023f, .036f, Gold);
                }
                g.Attach(side < 0 ? Bone.CuffL : Bone.CuffR);
                g.Profile(12, new(-.174f, .076f, .073f, boots), new(-.156f, .101f, .096f, braid),
                    new(-.14f, .106f, .101f, braid), new(-.126f, .106f, .103f, boots),
                    new(-.067f, .096f, .094f, Tone(boots, 1.17f)), new(-.052f, .093f, .092f, braid),
                    new(-.044f, .086f, .087f, boots));
                var paw = Tabby ? marking : Role == Cat.Lila ? Cream : Ivory;
                g.Blob(new(0, -.211f, .008f), .081f, .09f, .076f, paw);
                g.Blob(new(-side * .049f, -.207f, .058f), .043f, .047f, .039f, paw, 0, 8);
                for (int k = -1; k <= 1; ++k)
                    g.Blob(new(k * .041f, -.261f, .038f), .03f, .034f, .032f, paw, 0, 8);
            }

            void Boot(Geometry g, int side)
            {
                float w = Sqrt(Width);
                var trim = Officer ? Gold : lining;
                var pants = Tone(coat, .73f);
                g.Attach(side < 0 ? Bone.ThighL : Bone.ThighR);
                g.Profile(14, new(-.282f, .08f, .079f, pants, joint: 1),
                    new(-.228f, .096f * w, .1f, pants, joint: .5f),
                    new(-.171f, .113f * w, .113f, Tone(pants, 1.22f), joint: .05f),
                    new(-.076f, .126f * w, .129f, pants), new(.06f, .109f * w, .11f, pants));
                g.Attach(side < 0 ? Bone.ShinL : Bone.ShinR);
                g.Profile(14, new(-.245f, .082f, .08f, boots), new(-.184f, .097f, .093f, boots),
                    new(-.12f, .09f, .092f, Tone(boots, 1.27f)), new(-.06f, .109f, .103f, boots),
                    new(-.039f, .128f * w, .126f, Tone(boots, 1.35f), 0, 0, .056f * side),
                    new(.013f, .116f * w, .117f, Tone(boots, 1.18f), 0, 0, .07f * side),
                    new(.024f, .112f * w, .116f, trim, 0, 0, .062f * side));
                g.Bar(new(-.053f, -.078f, .085f), new(.053f, -.094f, .087f), .011f, trim);
                g.Bar(new(-.049f, -.132f, .085f), new(.052f, -.147f, .085f), .01f, trim);
                g.Attach(side < 0 ? Bone.BootL : Bone.BootR);
                g.Profile(16, new(-Ankle, .102f * w, .156f, InkDark, .056f),
                    new(-.092f, .121f * w, .181f, InkDark, .062f),
                    new(-.069f, .123f * w, .184f, Tone(boots, .73f), .062f),
                    new(-.055f, .12f * w, .183f, boots, .062f),
                    new(-.019f, .115f * w, .173f, boots, .061f),
                    new(.008f, .109f * w, .157f, Tone(boots, 1.33f), .052f),
                    new(.04f, .089f * w, .118f, boots, .019f),
                    new(.078f, .076f * w, .082f, boots));
            }

            float Radius(float y) => cheek * (1 - .105f * y - 1.31f * y * y);
            Vector3 Front(float x, float y, float raise = 0)
            {
                float u = x / Radius(y), v = (y + .012f) / .315f;
                return new Vector3(x, y, .012f + .327f * Sqrt(Max(0, 1 - u * u - v * v)) + raise);
            }

            Color32 Fur(Vector3 p, float a)
            {
                float y = p.y + .012f * Sin(13 * a + .35f) + .008f * Cos(19 * a);
                float x = Abs(p.x);
                if (Role == Cat.Cupcake)
                {
                    if (p.z < 0)
                    {
                        if (p.x < -.08f + .53f * y) return dark;
                        if (y > -.131f + .055f * Cos(9 * a) && p.x > .07f - .61f * y) return marking;
                        return fur;
                    }
                    if (p.x < 0 && x > .086f - .29f * y && y > -.016f + .041f * Sin(a * 5)) return dark;
                    if (y > -.112f && x > .148f - .42f * y) return marking;
                    if (p.x > .017f && y > .028f + .42f * p.z - x) return marking;
                    return fur;
                }
                if (y < -.1f + .054f * Max(0, Cos(a)) && p.z > -.05f) return marking;
                if (Role == Cat.Sailor && p.z > .156f && y < .138f && x < .211f + y * .24f) return dark;
                if (Role == Cat.Patch && p.x > .112f - y && p.z > -.134f) return dark;
                if (Role == Cat.Rosette && x < .059f - .33f * y && p.z > 0) return marking;
                if (Tabby && p.z > 0 && x < .083f - .27f * y && y < .119f) return marking;
                if (Role is Cat.Lila or Cat.Nuvem && y > .098f && p.x < -.055f + .42f * y)
                    return Tone(dark, 1.25f);
                if (p.z < -.064f && y > .04f && Cos(7 * a + 3 * y) > .61f) return Tone(dark, 1.08f);
                return fur;
            }

            void Head(Geometry g)
            {
                g.Attach(Bone.Head);
                const int sides = 56, rows = 24;
                int start = g.Count;
                for (int k = 0; k <= rows; ++k)
                {
                    float t = PI * (k / (float)rows - .5f);
                    float y = .315f * Sin(t) - .012f;
                    for (int j = 0; j < sides; ++j)
                    {
                        float a = 2 * PI * j / sides;
                        Vector3 p = new(Radius(y) * Cos(t) * Sin(a), y, .012f + .327f * Cos(t) * Cos(a));
                        var n = new Vector3(.8f * Cos(t) * Sin(a), 1.17f * Sin(t) + .082f, Cos(t) * Cos(a));
                        var pigment = Fur(p, a);
                        g.Add(p, n.normalized, y < -.21f ? Tone(pigment, .93f) : pigment);
                    }
                }
                g.Join(start, rows + 1, sides, true);
                for (int side = -1; side <= 1; side += 2)
                {
                    var stripe = Role == Cat.Cupcake ? (side < 0 ? dark : marking) : fur;
                    var fluff = Role == Cat.Cupcake ? fur : marking;
                    float wide = cheek;
                    for (int k = 0; k < 4; ++k)
                    {
                        float h = .018f - k * .055f;
                        var color = k == 0 ? stripe : k == 1 ? (Role == Cat.Cupcake ? marking : fur) : fluff;
                        if (Role == Cat.Bento && k == 2) color = fur;
                        g.Curve(new((wide - .136f) * side, h, .104f),
                            new((wide + .033f) * side, h - .046f, .108f),
                            new((wide + .063f - .016f * Abs(k - 1)) * side, h + .052f - .039f * k, .039f),
                            .105f - .009f * k, .001f, color, .83f, 7, 9);
                    }
                    if (Tabby || Role == Cat.Bruma)
                    {
                        for (int j = 0; j < 2; ++j)
                        {
                            float h = .026f - j * .059f;
                            g.Curve(new(.383f * side, h, .073f), new(.355f * side, h - .029f, .209f),
                                Front((.267f - .018f * j) * side, h - .04f, .005f), .033f, .001f, dark, .65f);
                        }
                    }
                    if (Role != Cat.Bento)
                    {
                        Color32 lockColor = Role == Cat.Cupcake ? (side > 0 ? C(0xC8582D) : dark) : dark;
                        g.Curve(Front(.117f * side, .264f), Front(.097f * side, .219f, .042f),
                            Front(.061f * side, .151f, .006f), .027f, .001f, lockColor, .52f);
                    }
                    if (Beard || Role == Cat.Lila)
                    {
                        var brow = Beard ? Ivory : dark;
                        g.Curve(Front(.07f * side, .108f, .01f), Front(.147f * side, .202f, .06f),
                            Front(.244f * side, .133f, .01f), .021f, .003f, brow, .68f);
                    }
                    else
                    {
                        g.Curve(Front(.091f * side, .136f, .009f), Front(.13f * side, .166f, .018f),
                            Front(.202f * side, .142f, .006f), .012f, .004f, Tone(stripe, .66f), .49f);
                    }
                }
                if (Role is Cat.Cupcake or Cat.Bruma or Cat.Lila or Cat.Tito or Cat.Bento or Cat.Ginger or Cat.Snow)
                {
                    var forelock = Role == Cat.Cupcake ? dark : Role == Cat.Bruma ? marking : fur;
                    for (int k = 0; k < 3; ++k)
                    {
                        float x = .065f * (k - 1);
                        g.Curve(new(x, .244f, .095f), new(x - .048f, .322f, .067f),
                            new(x - .099f, .36f - .03f * Abs(k - 1), .043f),
                            .054f, .001f, k == 0 ? forelock : fur, .83f, 6, 8);
                    }
                }
                Muzzle(g);
                Millinery(g);
            }

            void Muzzle(Geometry g)
            {
                var white = Role is Cat.Bento or Cat.Bruma ? Ivory : C(0xFFE6C6);
                var lip = C(0x713046);
                bool smile = Role is Cat.Tito or Cat.Pingo or Cat.Ginger or Cat.Beanie or Cat.Snow;
                g.Blob(new(0, -.172f, .262f), .146f, .09f, .088f, white, 0, 16);
                if (smile)
                {
                    g.Blob(new(0, -.15f, .339f), .099f, .076f, .025f, lip, 0, 16);
                    g.Blob(new(0, -.177f, .36f), .061f, .029f, .009f, C(0xEF806E));
                }
                if (Role == Cat.Bruma)
                {
                    g.Curve(new(0, -.182f, .237f), new(0, -.299f, .291f),
                        new(-.025f, -.377f, .241f), .079f, .002f, white, .63f, 7, 10);
                    g.Curve(new(.032f, -.174f, .262f), new(.092f, -.283f, .28f),
                        new(.064f, -.334f, .226f), .05f, .002f, white, .63f);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    g.Blob(new(.071f * side, -.092f, .302f), .126f, .089f, .073f, white, 7 * side, 18);
                    if (Role == Cat.Bento)
                        g.Curve(new(.034f * side, -.094f, .335f), new(.154f * side, -.171f, .381f),
                            new(.258f * side, -.071f, .285f), .069f, .002f, white, .77f, 9, 10);
                    if (smile)
                        g.Curve(new(.064f * side, -.129f, .369f), new(.061f * side, -.149f, .372f),
                            new(.058f * side, -.16f, .368f), .012f, .001f, Ivory);
                    g.Curve(new(0, -.111f, .376f), new(.059f * side, -.165f, .38f),
                        new(.116f * side, -.118f, .365f), .0065f, .004f, lip, .7f, 9);
                    for (int j = 0; j < 3; ++j)
                    {
                        Vector3 root = new((.116f + .012f * (j % 2)) * side, -.071f - .022f * j, .369f - .004f * j);
                        g.Blob(root, .008f, .006f, .004f, C(0xAB6D52), 0, 6);
                        g.Curve(root + Vector3.right * side * .017f,
                            new(.32f * side, -.021f - .051f * j, .371f),
                            new((.492f - .018f * j) * side, -.02f - .101f * j, .24f - .013f * j),
                            .005f, .0013f, Ivory, 1, 7, 4);
                    }
                }
                g.Bar(new(0, -.069f, .38f), new(0, -.114f, .376f), .0056f, lip);
                g.Profile(12, new(-.082f, .006f, .005f, lip, .382f),
                    new(-.047f, .044f, .017f, C(0xB04C4D), .382f),
                    new(-.036f, .042f, .019f, C(0xE9886B), .379f),
                    new(-.028f, .024f, .012f, C(0xFFAD88), .377f));
                g.Blob(new(.014f, -.036f, .397f), .013f, .004f, .003f, Cream, 12, 6);
            }

            void Eye(Geometry g, int side)
            {
                if (Role == Cat.Bruma && side < 0)
                {
                    g.Attach(Bone.Head);
                    g.Curve(Front(-.069f, .02f, .009f), Front(-.154f, .051f, .051f),
                        Front(-.265f, .025f, .008f), .012f, .005f, InkDark);
                    g.Curve(Front(-.12f, .156f, .011f), Front(-.169f, .018f, .051f),
                        Front(-.22f, -.055f, .011f), .009f, .004f, C(0x883F43));
                    return;
                }
                g.Attach(side < 0 ? Bone.EyeL : Bone.EyeR);
                const float halfWidth = .108f;
                float upper = Beard ? .05f : .081f;
                float lower = Beard ? .035f : .048f;
                float angle = Beard ? .024f : .019f;
                float Base(float x) => .032f + (x - .153f) / halfWidth * angle;
                float Arc(float x) => Pow(Max(0, 1 - Pow((x - .153f) / halfWidth, 2)), .62f);
                Vector3 At(float x, float y, float depth) =>
                    Front(x * side, y, depth) - Vector3.up * .032f;
                Vector3 outward = new Vector3(side * .34f, .38f, 1).normalized;
                var liner = C(0x241A26);
                var milk = C(0xFFF4CC);

                void Band(float a, float b, int n, float z, Color32 bottom, Color32 top,
                    System.Func<float, Vector2> limits)
                {
                    int first = g.Count;
                    for (int j = 0; j <= n; ++j)
                    {
                        float x = Lerp(a, b, j / (float)n);
                        Vector2 span = limits(x);
                        g.Add(At(x, span.x, z), outward, bottom);
                        g.Add(At(x, span.y, z), outward, top);
                    }
                    g.Join(first, n + 1, 2, false);
                }
                Band(.04f, .267f, 22, .007f, liner, liner, x =>
                    new(Base(x) - Arc(x) * lower - .008f, Base(x) + Arc(x) * upper + .017f));
                Band(.049f, .259f, 24, .011f, milk, C(0xEDB68A), x =>
                    new(Base(x) - Arc(x) * lower, Base(x) + Arc(x) * upper));
                Band(.229f, .306f, 10, .016f, liner, liner, x =>
                {
                    float t = (x - .229f) / .077f;
                    return new Vector2(Base(x) + (.008f + .041f * (1 - t)) * (1 - t),
                        Base(x) + .066f * (1 - t));
                });
                void Disk(float x, float y, float rx, float ry, float z, Color32 bottom, Color32 top)
                {
                    Band(x - rx, x + rx, rx < .02f ? 8 : 16, z, bottom, top, at =>
                    {
                        float span = ry * Sqrt(Max(0, 1 - Pow((at - x) / rx, 2)));
                        float y0 = Base(at) - Arc(at) * lower;
                        float y1 = Base(at) + Arc(at) * upper;
                        return new Vector2(Clamp(y - span, y0, y1), Clamp(y + span, y0, y1));
                    });
                }
                float ey = Beard ? .032f : .039f;
                Disk(.139f, ey, .071f, .084f, .014f, Tone(iris, .49f), liner);
                Disk(.139f, ey, .062f, .073f, .017f, Color32.Lerp(iris, Glint, .53f), Tone(iris, .56f));
                Disk(.136f, ey + .009f, Beard ? .014f : .02f, .049f, .021f, InkDark, C(0x130F1B));
                Disk(.136f + .019f * side, ey + .027f, .013f, .014f, .024f, Ivory, C(0xFFFFFF));
                Disk(.136f - .029f * side, ey - .018f, .006f, .006f, .023f, Ivory, Glint);
            }

            void Ear(Geometry g, int side)
            {
                g.Attach(side < 0 ? Bone.EarL : Bone.EarR);
                Color32 shell = Role == Cat.Cupcake ? (side > 0 ? marking : dark) : fur;
                if (Role == Cat.Sailor || Role == Cat.Patch && side > 0) shell = dark;
                var edge = Role == Cat.Cupcake && side < 0 ? dark : Tone(shell, .72f);
                var rose = Beard ? C(0xCA8983) : C(0xF6927E);
                float tall = Role == Cat.Balu ? .349f : .408f;
                const int rows = 12, cols = 16;
                int start = g.Count;
                for (int k = 0; k <= rows; ++k)
                {
                    float t = k / (float)rows;
                    float width = .16f * Pow(1 - t, .73f) + .004f;
                    for (int j = 0; j < cols; ++j)
                    {
                        float a = 2 * PI * j / cols;
                        float u = Sin(a), z = Cos(a);
                        bool inside = z > 0 && Abs(u) < .89f && t > .16f && t < .91f;
                        float lip = z > 0 ? .064f * Sin(PI * t) * (1 - u * u) : 0;
                        Vector3 at = new(side * (.103f * t + .037f * Sin(t * PI) + width * u),
                            -.01f + tall * t + .044f * u * (1 - t),
                            .011f + (.126f * (1 - t) + .009f) * z - width * u * .56f - lip);
                        var pigment = inside ? Color32.Lerp(rose, Cream, .5f * (1 - t)) :
                            z > 0 && Abs(u) > .89f ? edge : shell;
                        var norm = new Vector3((u + .55f * z) * side, .31f, z).normalized;
                        g.Add(at, norm, pigment);
                    }
                }
                g.Join(start, rows + 1, cols, true);
                for (int k = 0; k < 2; ++k)
                {
                    float x = .038f * k * side;
                    g.Curve(new(x, .031f, .115f), new(x + .032f * side, .08f, .111f),
                        new(x + .068f * side, .164f - k * .036f, .045f), .032f, .001f, Cream, .65f);
                }
                if (Role == Cat.Cupcake && side < 0 || Role == Cat.Lila || Role == Cat.Bento && side > 0)
                    g.Hoop(new(.169f * side, .099f, -.036f), .045f, .01f, Gold);
            }

            void Millinery(Geometry g)
            {
                if (Role == Cat.Sailor)
                {
                    g.Profile(20, new(.219f, .231f, .232f, coat), new(.254f, .235f, .228f, coat),
                        new(.269f, .268f, .244f, Ivory), new(.336f, .282f, .251f, Ivory),
                        new(.382f, .18f, .173f, Cream));
                    g.Diamond(new(0, .296f, .254f), .036f, .042f, Gold);
                }
                if (Role == Cat.Beanie)
                {
                    g.Blob(new(0, .277f, -.023f), .317f, .159f, .258f, sash, 0, 16);
                    g.Blob(new(0, .217f, -.013f), .341f, .064f, .273f, Tone(sash, .81f), 0, 16);
                    g.Blob(new(0, .452f, -.044f), .066f, .064f, .066f, Ivory);
                }
                if (Role == Cat.Rosette)
                {
                    for (int petal = 0; petal < 5; ++petal)
                    {
                        float a = petal * 2 * PI / 5;
                        g.Blob(new(-.266f + .053f * Cos(a), .214f + .053f * Sin(a), .173f),
                            .042f, .04f, .031f, sash, 0, 8);
                    }
                    g.Blob(new(-.266f, .214f, .196f), .033f, .033f, .029f, Glint);
                }
                if (Role is Cat.Bruma or Cat.Lila)
                {
                    float side = Role == Cat.Lila ? 1 : -1;
                    g.Profile(28, new(.147f, .345f, .283f, Tone(sash, .65f), .003f, 0, -.036f * side),
                        new(.159f, .355f, .29f, sash, .003f, 0, -.04f * side),
                        new(.194f, .349f, .26f, Tone(sash, 1.16f), .003f, 0, -.039f * side),
                        new(.236f, .324f, .225f, sash, .002f, 0, -.044f * side),
                        new(.245f, .303f, .194f, Tone(sash, .66f), 0, 0, -.055f * side));
                    g.Blob(new(.32f * side, .173f, -.045f), .089f, .083f, .097f, sash);
                    for (int i = 0; i < 2; ++i)
                    {
                        g.Curve(new(.34f * side, .171f, -.059f),
                            new(.464f * side, .318f - .224f * i, -.146f),
                            new((.503f - i * .022f) * side, .236f - .199f * i, -.29f),
                            .056f, .007f, i == 0 ? sash : Tone(sash, .79f), .63f, 8, 7);
                    }
                    g.Diamond(new(-.086f * side, .186f, .268f), .035f, .023f, Gold);
                }
                else if (Role == Cat.Tito)
                {
                    g.Bar(new(-.287f, .083f, .008f), new(-.413f, .266f, .051f), .019f, Gold);
                    g.Bar(new(-.403f, .251f, .051f), new(-.423f, .281f, .053f), .021f, C(0xF18E80));
                }
                else if (Role is Cat.Balu or Cat.Pingo)
                {
                    bool large = Role == Cat.Balu;
                    float size = large ? .291f : .187f;
                    float h = large ? .387f : .438f;
                    g.Profile(20, new(.202f, size * .94f, .196f, Cream), new(.224f, size, .239f, Ivory),
                        new(h - .041f, size * .95f, .209f, Cream), new(h, size, .214f, Ivory));
                    g.Blob(new(0, h + .028f, -.03f), size * 1.19f, .105f, .251f, Ivory, 0, 16);
                    for (int k = 0; k < 8; ++k)
                    {
                        float a = k * PI / 4;
                        g.Blob(new(size * .83f * Sin(a), h + .033f, .17f * Cos(a)), size * .44f,
                            .079f + .013f * Cos(3 * a), .101f, k % 2 == 0 ? Ivory : C(0xFFE9CB), 0, 10);
                    }
                }
                else if (Role == Cat.Nuvem)
                {
                    g.Blob(new(.017f, .285f, -.026f), .388f, .131f, .287f, coat, -15, 20);
                    g.Blob(new(0, .23f, .016f), .341f, .045f, .264f, Tone(coat, .73f), -12, 18);
                    for (int k = 0; k < 6; ++k)
                    {
                        float a = k * PI / 3;
                        g.Blob(new(.24f + .047f * Cos(a), .237f + .047f * Sin(a), .187f), .033f,
                            .031f, .028f, C(0xBE8CE0), 0, 8);
                    }
                    g.Blob(new(.24f, .237f, .211f), .025f, .025f, .019f, Glint);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        g.Hoop(new(.14f * side, -.022f, .356f), .083f, .006f, Gold, .57f);
                        g.Curve(new(.223f * side, -.022f, .356f), new(.225f * side, -.319f, .314f),
                            new(.33f * side, -.157f, -.026f), .006f, .005f, Gold);
                    }
                    g.Curve(new(-.057f, -.019f, .36f), new(0, .014f, .37f), new(.057f, -.019f, .36f), .006f, .006f, Gold);
                }
                else if (Role == Cat.Farofa)
                {
                    g.Blob(new(0, .199f, .198f), .321f, .034f, .154f, InkDark, 6, 18);
                    g.Blob(new(-.032f, .287f, -.017f), .364f, .156f, .276f, coat, 8, 20);
                    g.Blob(new(0, .216f, 0), .335f, .061f, .266f, boots, 6, 18);
                    g.Quad(new(-.068f, .239f, .259f), new(.068f, .239f, .259f), new(.068f, .317f, .259f),
                        new(-.068f, .317f, .259f), Vector3.forward, Gold);
                    for (int side = -1; side <= 1; side += 2)
                        g.Bar(new(.063f * side, .314f, .262f), new(0, .269f, .263f), .006f, boots);
                }
            }

            void Tail(Geometry g)
            {
                g.Attach(Bone.Tail);
                Color32 tip = Role == Cat.Cupcake ? dark : marking;
                var mid = Role == Cat.Cupcake ? marking : fur;
                float w = Role == Cat.Balu ? 1.23f : 1;
                g.Sweep(12, 1,
                    new(new(0, 0, 0), .078f, dark),
                    new(new(.042f, -.011f, -.149f), .076f * w, dark),
                    new(new(.112f, -.012f, -.289f), .075f * w, dark, .09f),
                    new(new(.15f, .003f, -.358f), .077f * w, fur, .32f),
                    new(new(.185f, .025f, -.411f), .078f * w, fur, .55f),
                    new(new(.227f, .061f, -.472f), .081f * w, fur, .77f),
                    new(new(.26f, .101f, -.518f), .083f * w, mid, .95f),
                    new(new(.288f, .163f, -.561f), .087f * w, mid, 1.04f),
                    new(new(.303f, .239f, -.58f), .089f * w, mid, 1.27f),
                    new(new(.315f, .315f, -.581f), .092f * w, mid, 1.58f),
                    new(new(.335f, .381f, -.569f), .094f * w, dark, 1.82f),
                    new(new(.368f, .434f, -.541f), .091f * w, dark, 1.95f),
                    new(new(.413f, .469f, -.504f), .089f * w, tip, 2),
                    new(new(.466f, .478f, -.469f), .078f * w, tip, 2),
                    new(new(.514f, .467f, -.447f), .057f * w, tip, 2),
                    new(new(.545f, .446f, -.438f), .029f, tip, 2),
                    new(new(.555f, .434f, -.437f), .002f, tip, 2));
            }

            void Scarf(Geometry g)
            {
                g.Attach(Bone.Knot);
                const int rows = 22, cols = 9;
                for (int end = 0; end < 2; ++end)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int start = g.Count;
                        for (int i = 0; i <= rows; ++i)
                        {
                            float t = i / (float)rows;
                            for (int j = 0; j < cols; ++j)
                            {
                                float u = j / (float)(cols - 1) * 2 - 1;
                                float s = t * (1 - .086f * Pow(t, 6) * (1 - Abs(u)));
                                float phase = s * 7.7f - end * .63f;
                                float width = (.067f + .024f * Sin(t * PI) + .013f * t) * (1 - .27f * end);
                                float angle = .21f + .54f * Cos(s * 5.1f + end);
                                Vector3 center = new(-.451f * s + .029f * Sin(phase) + .168f * s * end,
                                    .076f * Sin(phase) - .051f * s - .169f * s * end, -s * (.81f - .156f * end));
                                Vector3 transverse = new(Sin(angle), Cos(angle), -.28f * Sin(angle));
                                Vector3 normal = Vector3.Cross(new Vector3(-.48f, .64f * Cos(phase), -.9f), transverse).normalized;
                                Vector3 at = center * ribbon + transverse * (u * width)
                                    + normal * (.012f * Cos(5.5f * u + 1.6f * s) + .004f * side);
                                float tint = .93f + .148f * Cos(4.8f * u + 2 * s) - .126f * end;
                                if (j == 1 || j == cols - 2 || i == rows - 2) tint = 1.31f;
                                g.Add(at, normal * side, Tone(sash, tint), Clamp(t * 2.46f - .178f, 0, 2));
                            }
                        }
                        g.Join(start, rows + 1, cols, false);
                    }
                }
            }

            Mesh Blade()
            {
                var g = new Geometry(null);
                g.Bar(new(0, 0, -.147f), new(0, 0, .13f), .031f, boots);
                g.Blob(new(0, 0, -.145f), .047f, .047f, .048f, Gold);
                g.Blob(new(0, 0, .122f), .101f, .069f, .044f, Brass);
                g.Blob(new(0, 0, .144f), .112f, .077f, .03f, Gold);
                g.Bar(new(-.146f, 0, .161f), new(.116f, 0, .154f), .021f, Gold);
                if (Role is Cat.Cupcake or Cat.Bento)
                {
                    g.Curve(new(.097f, 0, .154f), new(.211f, 0, -.086f), new(0, 0, -.142f), .025f, .017f, Gold, 1, 10, 8);
                    g.Blob(new(0, .062f, .131f), .038f, .021f, .034f, sash);
                }
                float width = Role switch { Cat.Balu => .097f, Cat.Lila => .036f, Cat.Bruma => .043f, _ => .059f };
                const int slices = 12;
                for (int k = 0; k <= slices; ++k)
                {
                    float t = k / (float)slices;
                    Vector3 center = new(Point.x * t * t * t, 0, Lerp(.15f, Point.z, t));
                    float w = width * (1 - .16f * t + .119f * Sin(PI * t)) * (1 - Ramp(.78f, 1, t));
                    var face = Role == Cat.Balu ? C(0x9BB4CD) : C(0xA5DDEF);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 n = Vector3.up * side;
                        g.Add(center + Vector3.left * w, n, face);
                        g.Add(center + n * (w * .37f), n, C(0xE7FAFF));
                        g.Add(center + Vector3.right * w, n, C(0xFFFFED));
                    }
                }
                for (int k = 0; k < slices; ++k)
                {
                    int at = g.Count - (slices + 1 - k) * 6;
                    for (int side = 0; side <= 3; side += 3)
                        for (int j = 0; j < 2; ++j)
                        {
                            int a = at + j + side;
                            g.Face(a, a + 1, a + 6);
                            g.Face(a + 1, a + 7, a + 6);
                        }
                }
                return g.Finish(Name + " • sabre");
            }
        }

        readonly struct Ring
        {
            public readonly float Height, Width, Depth, Z, X, Tilt, Joint;
            public readonly Color32 Color;
            public Ring(float y, float width, float depth, Color32 color, float z = 0, float x = 0, float tilt = 0, float joint = 0)
            {
                Height = y; Width = width; Depth = depth; Color = color;
                Z = z; X = x; Tilt = tilt; Joint = joint;
            }
            public Vector3 At(float s, float c) => new(X + Width * s, Height + Tilt * Width * s, Z + Depth * c);
        }

        readonly struct Node
        {
            public readonly Vector3 At;
            public readonly float Radius, Joint;
            public readonly Color32 Color;
            public Node(Vector3 at, float radius, Color32 color, float joint = 0)
            {
                At = at; Radius = radius; Color = color; Joint = joint;
            }
        }

        sealed class Geometry
        {
            readonly Anchor[] rig;
            readonly List<Vector3> vertices = new(), normals = new();
            readonly List<Color32> colors = new();
            readonly List<int> indices = new();
            readonly List<BoneWeight> weights = new();
            Vector3 origin;
            int bone;
            public int Count => vertices.Count;

            public Geometry(Anchor[] rig) => this.rig = rig;
            public void Attach(Bone id)
            {
                bone = (int)id;
                origin = rig[bone].Origin;
            }

            public void Add(Vector3 at, Vector3 normal, Color32 color, float joint = 0)
            {
                vertices.Add(at + origin);
                normals.Add(normal);
                colors.Add(color);
                if (rig == null) return;
                int offset = (int)joint;
                float weight = joint - offset;
                weights.Add(new BoneWeight
                {
                    boneIndex0 = bone + offset,
                    boneIndex1 = weight > 0 ? bone + offset + 1 : 0,
                    weight0 = 1 - weight,
                    weight1 = weight
                });
            }

            public void Face(int a, int b, int c)
            {
                Vector3 n = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                if (n.sqrMagnitude < 1e-16f) return;
                if (Vector3.Dot(n, normals[a] + normals[b] + normals[c]) < 0) (b, c) = (c, b);
                indices.Add(a); indices.Add(b); indices.Add(c);
            }

            public void Join(int start, int rows, int cols, bool wrap)
            {
                for (int i = 0; i < rows - 1; ++i)
                    for (int j = 0; j < (wrap ? cols : cols - 1); ++j)
                    {
                        int a = start + i * cols + j, b = start + i * cols + (j + 1) % cols;
                        Face(a, b, a + cols);
                        Face(b, b + cols, a + cols);
                    }
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color32 color)
            {
                int start = Count;
                Add(a, normal, color); Add(b, normal, color); Add(c, normal, color); Add(d, normal, color);
                Face(start, start + 1, start + 2); Face(start, start + 2, start + 3);
            }

            public void Diamond(Vector3 center, float width, float height, Color32 color)
            {
                Vector3 x = Vector3.right * width, y = Vector3.up * height;
                Quad(center - x, center + y, center + x, center - y, center.z < 0 ? Vector3.back : Vector3.forward, color);
            }

            public void Profile(int sides, params Ring[] rings)
            {
                int start = Count;
                for (int i = 0; i < rings.Length; ++i)
                {
                    Ring r = rings[i], prev = rings[Max(0, i - 1)], next = rings[Min(rings.Length - 1, i + 1)];
                    for (int j = 0; j < sides; ++j)
                    {
                        float s = Sin(2 * PI * j / sides), c = Cos(2 * PI * j / sides);
                        Vector3 tangent = new(r.Width * c, r.Width * c * r.Tilt, -r.Depth * s);
                        Vector3 n = Vector3.Cross(tangent, next.At(s, c) - prev.At(s, c)).normalized;
                        Add(r.At(s, c), n, r.Color, r.Joint);
                    }
                }
                Join(start, rings.Length, sides, true);
                for (int edge = 0; edge < 2; ++edge)
                {
                    int row = edge * (rings.Length - 1);
                    Ring r = rings[row];
                    int cap = Count;
                    for (int j = 0; j < sides; ++j)
                        Add(vertices[start + row * sides + j] - origin, edge == 0 ? Vector3.down : Vector3.up, r.Color, r.Joint);
                    for (int j = 1; j < sides - 1; ++j) Face(cap, cap + j, cap + j + 1);
                }
            }

            public void Blob(Vector3 center, float rx, float ry, float rz, Color32 color, float roll = 0, int n = 12)
            {
                var rotation = Quaternion.Euler(0, 0, roll);
                int start = Count, rows = Max(4, n / 2 + 1);
                for (int i = 0; i <= rows; ++i)
                {
                    float t = PI * (i / (float)rows - .5f);
                    for (int j = 0; j < n; ++j)
                    {
                        float a = 2 * PI * j / n;
                        float x = Cos(t) * Sin(a), y = Sin(t), z = Cos(t) * Cos(a);
                        Vector3 normal = new Vector3(x / rx, y / ry, z / rz).normalized;
                        Add(center + rotation * new Vector3(rx * x, ry * y, rz * z), rotation * normal, color);
                    }
                }
                Join(start, rows + 1, n, true);
            }

            public void Bar(Vector3 a, Vector3 b, float radius, Color32 color) =>
                Sweep(7, 1, new(a, radius, color), new(b, radius, color));

            public void Curve(Vector3 a, Vector3 b, Vector3 c, float r0, float r1, Color32 color,
                float depth = 1, int steps = 6, int sides = 6)
            {
                var path = new Node[steps + 1];
                for (int j = 0; j <= steps; ++j)
                {
                    float t = j / (float)steps;
                    path[j] = new Node(Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t),
                        Lerp(r0, r1, t), color);
                }
                Sweep(sides, depth, path);
            }

            public void Hoop(Vector3 center, float radius, float wire, Color32 color, float ratio = 1)
            {
                var path = new Node[19];
                for (int i = 0; i < path.Length; ++i)
                {
                    float a = 2 * PI * i / (path.Length - 1);
                    path[i] = new Node(center + new Vector3(Cos(a), Sin(a) * ratio, 0) * radius, wire, color);
                }
                Sweep(5, 1, path);
            }

            public void Sweep(int sides, float depth, params Node[] path)
            {
                int start = Count;
                Vector3 axis = Vector3.forward;
                for (int i = 0; i < path.Length; ++i)
                {
                    Node p = path[i], a = path[Max(0, i - 1)], b = path[Min(path.Length - 1, i + 1)];
                    Vector3 forward = (b.At - a.At).normalized;
                    if (Abs(Vector3.Dot(axis, forward)) > .995f)
                        axis = Abs(forward.y) < .98f ? Vector3.up : Vector3.right;
                    axis = Vector3.ProjectOnPlane(axis, forward).normalized;
                    Vector3 other = Vector3.Cross(forward, axis);
                    float slope = (a.Radius - b.Radius) / Max(.0001f, (b.At - a.At).magnitude);
                    for (int j = 0; j < sides; ++j)
                    {
                        Vector3 s = axis * Sin(2 * PI * j / sides), c = other * Cos(2 * PI * j / sides);
                        Vector3 normal = (s / depth + c + forward * slope).normalized;
                        Add(p.At + (s * depth + c) * p.Radius, normal, p.Color, p.Joint);
                    }
                }
                Join(start, path.Length, sides, true);
            }

            public Mesh Finish(string name)
            {
                Mesh mesh = new() { name = name };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0, true);
                if (rig != null)
                {
                    var inverseBind = new Matrix4x4[rig.Length];
                    for (int i = 0; i < rig.Length; ++i)
                        inverseBind[i] = Matrix4x4.Translate(-rig[i].Origin);
                    mesh.bindposes = inverseBind;
                    mesh.boneWeights = weights.ToArray();
                }
                else mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
