using System.Collections.Generic;
using UnityEngine;

namespace Mare
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class CatRig
    {
        static readonly Dictionary<int, Costumes> Meshes = new();
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly Vector3 VUp = Vector3.up;
        static readonly Vector3 VForward = Vector3.forward;
        static readonly Color32 InkDark = C("282335");
        static readonly Color32 Ivory = C("FFF0CD");
        static readonly Color32 Gold = C("EAA34C");
        static readonly Color32 Silver = C("CBD8D9");

        readonly Costumes clothes;
        readonly Transform hip, torso, head, earL, earR, eyeL, eyeR, armL, armR, legL, legR;
        readonly Transform tail, tailEnd, scarf, scarfEnd, weapon;
        readonly List<MeshRenderer> renderers = new(18);
        readonly MaterialPropertyBlock flashBlock = new();
        float clock, stride, walking, lastFlash = -1f;

        public Transform Root { get; }
        public Transform Tip { get; }

        public CatRig(Transform parent, int variant)
        {
            int look = variant < 6 ? Mathf.Max(0, variant) : 6 + (variant - 6) % 3;
            if (!Meshes.TryGetValue(look, out clothes))
            {
                clothes = new Costumes(look);
                Meshes.Add(look, clothes);
            }

            Root = Joint(parent, clothes.Name, Vector3.zero);
            hip = Joint(Root, "Hips", new Vector3(0, .59f, 0));
            torso = Joint(hip, "Coat", Vector3.zero, clothes.Jacket);
            head = Joint(torso, "Face", new Vector3(0, .795f, .04f), clothes.Head);
            earL = Joint(head, "Left ear", new Vector3(-.213f, .177f, -.005f), clothes.Ears[0]);
            earR = Joint(head, "Right ear", new Vector3(.213f, .177f, -.005f), clothes.Ears[1]);
            eyeL = Joint(head, "Left eye", new Vector3(-.126f, .058f, .268f), clothes.Eyes);
            eyeR = Joint(head, "Right eye", new Vector3(.126f, .058f, .268f), clothes.Eyes);
            armL = Joint(torso, "Left sleeve", new Vector3(-clothes.Shoulder, .507f, 0), clothes.Arm);
            armR = Joint(torso, "Right sleeve", new Vector3(clothes.Shoulder, .507f, 0), clothes.Arm);
            legL = Joint(hip, "Left boot", new Vector3(-.145f, 0, 0), clothes.Leg);
            legR = Joint(hip, "Right boot", new Vector3(.145f, 0, 0), clothes.Leg);
            tail = Joint(torso, "Tail", new Vector3(0, .045f, -.159f), clothes.Tail);
            tailEnd = Joint(tail, "Tail tip", new Vector3(.12f, .19f, -.29f), clothes.TailEnd);
            scarf = Joint(torso, "Scarf", new Vector3(-.13f, .675f, -.126f), clothes.Scarf);
            scarfEnd = Joint(scarf, "Scarf end", new Vector3(-.20f, -.017f, -.22f), clothes.ScarfEnd);
            weapon = Joint(armR, "Weapon", new Vector3(0, -.38f, .018f), clothes.Weapon);
            Tip = Joint(weapon, "Blade tip", new Vector3(clothes.TipX, 0, clothes.Reach));
            if (look == 0)
                scarf.localScale = new Vector3(1.54f, 1.8f, 1.9f);
            clock = .19f * ((variant * 3) % 11);
            Pose(0, Vector3.zero, false, "idle", 0, 0);
        }

        Transform Joint(Transform parent, string name, Vector3 at, Mesh mesh = null)
        {
            var part = new GameObject(name).transform;
            part.SetParent(parent, false);
            if (parent != null)
                part.gameObject.layer = parent.gameObject.layer;
            part.localPosition = at;
            if (mesh != null)
            {
                part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Ink.Paint("#FFFFFF");
                renderers.Add(renderer);
            }
            return part;
        }

        public void Pose(float dt, Vector3 worldVelocity, bool armed, string action, float phase, float flash)
        {
            clock += dt;
            Vector3 velocity = Root.InverseTransformDirection(worldVelocity);
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            walking = Mathf.MoveTowards(walking, Mathf.Clamp01(speed / 3.1f), dt * 11f);
            stride += dt * (3.6f + 1.9f * Mathf.Min(6, speed));
            float gait = Mathf.Sin(stride) * walking;
            float bounce = Mathf.Abs(Mathf.Cos(stride)) * walking;
            float breath = Mathf.Sin(clock * 3.2f);
            float p = Mathf.Clamp01(phase);
            Vector3 movement = speed > .06f ? velocity / speed : VForward;
            float moveYaw = Mathf.Atan2(movement.x, movement.z) * Mathf.Rad2Deg;
            float hipYaw = Mathf.DeltaAngle(0, moveYaw);
            if (Mathf.Abs(hipYaw) > 90f)
            {
                hipYaw = Mathf.DeltaAngle(0, moveYaw + 180f);
                gait = -gait;
            }

            Vector3 hipAt = new(0, .59f - bounce * .034f + .009f * breath, 0);
            Vector3 lean = new(walking * 8f, 0, -gait * 3f);
            Vector3 neck = new(-walking * 6f + breath * 2f, 0, gait * 2f);
            Vector3 leftAim = new(-.24f, -1, gait * .65f);
            Vector3 rightAim = new(.22f, -1, -.65f * gait);
            Vector3 bladeAim = Direction(47, -33);
            float kneeL = -gait * 37f;
            float kneeR = gait * 37f;
            float legLiftL = Mathf.Max(0, Mathf.Cos(stride)) * walking * .083f;
            float legLiftR = Mathf.Max(0, -Mathf.Cos(stride)) * walking * .083f;
            float flatten = 1;
            float stretch = 1;
            float tailSwing = 22;
            float eyeOpen = 1;
            bool attack = action is "attack" or "reverse" or "thrust" or "spin" or "counter";
            if (armed && !attack)
            {
                rightAim = new Vector3(.42f, -.65f, .47f - .24f * gait);
                bladeAim = Direction(57f, 18f + 3f * breath);
                leftAim.x -= .08f;
            }

            if (attack)
            {
                Strike strike = Strike.For(action);
                float wind = Ease(p / .36f);
                float cut = Ease((p - .36f) / .16f);
                float land = Ease((p - .52f) / .27f);
                float rest = Ease((p - .72f) / .28f);
                float contact = Mathf.Clamp01((p - .36f) / .06f);
                float followThrough = Mathf.Clamp01((p - .42f) / .10f);
                float yaw = Mathf.Lerp(47, strike.WindYaw, wind);
                yaw = Mathf.Lerp(yaw, -9f, contact);
                yaw = Mathf.Lerp(yaw, strike.EndYaw, followThrough);
                yaw = Mathf.Lerp(yaw, strike.RestYaw, land);
                yaw = Mathf.Lerp(yaw, 47, rest);
                float pitch = Mathf.Lerp(18, strike.WindPitch, wind);
                pitch = Mathf.Lerp(pitch, 5f, contact);
                pitch = Mathf.Lerp(pitch, strike.EndPitch, followThrough);
                pitch = Mathf.Lerp(pitch, strike.RestPitch, land);
                pitch = Mathf.Lerp(pitch, 18, rest);
                bladeAim = Direction(yaw, pitch);
                float load = wind * (1 - cut) * (1 - rest);
                float hit = Mathf.Sin(Mathf.PI * Mathf.Clamp01((p - .36f) / .31f)) * (1 - rest);
                float turn = strike.BodyTurn;
                float twist = (-turn * .63f * load + turn * hit);
                if (action == "spin")
                    twist += 360f * Ease((p - .28f) / .54f);

                hipAt += new Vector3(.065f * load * Mathf.Sign(turn), -.13f * load - .026f * hit, .10f * hit);
                lean = new Vector3(-7f * load + 18f * hit, twist, 12f * load * Mathf.Sign(turn));
                neck.x -= 7f * hit;
                neck.y = Mathf.DeltaAngle(twist, 0) * .25f;
                rightAim = new Vector3(.31f, -.60f, .38f) + bladeAim * (.24f + .83f * hit);
                rightAim.y += .83f * load * Mathf.Max(.0f, Mathf.Sin(strike.WindPitch * Mathf.Deg2Rad));
                bladeAim = Quaternion.Euler(0, -twist, 0) * bladeAim;
                leftAim = new Vector3(-.40f - .76f * hit, -.75f, .25f - .81f * hit);
                kneeL = -33f * hit + 12f * load;
                kneeR = 22f * hit - 18f * load;
                hipYaw *= .30f * (1 - hit);
                legLiftL *= .3f;
                legLiftR *= .3f;
                tailSwing = 35 + 24 * hit;
                eyeOpen = .84f - .20f * load;
                flatten = 1 - .08f * load;
                stretch = 1 + .07f * hit;
            }
            else
            {
                float arc = Mathf.Sin(p * Mathf.PI);
                switch (action)
                {
                    case "jump":
                        lean.x = Mathf.Lerp(-14, 22, p);
                        kneeL = -34f * arc;
                        kneeR = 48f * arc;
                        leftAim += new Vector3(-.30f, .81f, .30f) * arc;
                        rightAim += new Vector3(.3f, .63f, .3f) * arc;
                        hipAt.y -= .08f * arc;
                        stretch = 1 + .09f * arc;
                        break;
                    case "dodge":
                        hipAt.y -= .16f * arc;
                        lean = new Vector3(66f * arc, 0, -24f * arc);
                        kneeL = -54f * arc;
                        kneeR = 49f * arc;
                        flatten = 1 - .25f * arc;
                        stretch = 1 + .12f * arc;
                        eyeOpen = 1 - .7f * arc;
                        break;
                    case "hurt":
                        hipAt.z -= .084f * arc;
                        hipAt.y -= .096f * arc;
                        lean = new Vector3(-26f * arc, 12f * arc, 16f * arc);
                        leftAim += new Vector3(-.8f, .65f, .15f) * arc;
                        rightAim += new Vector3(.7f, .7f, .15f) * arc;
                        eyeOpen = 1 - .9f * arc;
                        break;
                    case "down":
                        float fall = Ease(p * 2f);
                        hipAt.y -= .365f * fall;
                        lean = new Vector3(75f * fall, 0, 16f * fall);
                        kneeL = -77f * fall;
                        kneeR = 66f * fall;
                        leftAim = new Vector3(-.73f, -.33f, .41f);
                        rightAim = new Vector3(.68f, -.41f, .50f);
                        eyeOpen = 1 - .97f * fall;
                        break;
                    case "cheer":
                        float pump = .82f + .17f * Mathf.Sin(clock * 12);
                        leftAim = Vector3.Lerp(leftAim, new Vector3(-.7f, 1, .35f), pump);
                        rightAim = Vector3.Lerp(rightAim, new Vector3(.7f, 1, .37f), pump);
                        hipAt.y += .11f * Mathf.Abs(Mathf.Sin(clock * 7));
                        lean.x = -8f;
                        tailSwing = 42;
                        break;
                }
            }

            hip.localPosition = hipAt;
            hip.localRotation = Quaternion.Euler(0, hipYaw * walking, 0);
            torso.localRotation = Quaternion.Euler(lean) * Quaternion.Euler(0, -hipYaw * walking, 0);
            torso.localScale = new Vector3(stretch, flatten, stretch);
            head.localRotation = Quaternion.Euler(neck);
            earL.localRotation = Quaternion.Euler(-5f * breath + 11f * gait, -9, -6f + 6f * Mathf.Sin(clock * 4.7f));
            earR.localRotation = Quaternion.Euler(5f * breath - 9f * gait, 9, 6f + 4f * Mathf.Sin(clock * 5.1f - .6f));
            float blink = Mathf.Abs(Mathf.Repeat(clock + .30f, 3.27f) - 1.635f);
            float lid = Mathf.Max(.045f, Mathf.Min(eyeOpen, Mathf.Clamp01(blink / .085f)));
            eyeL.localScale = new Vector3(1, lid, 1);
            eyeR.localScale = eyeL.localScale;
            eyeL.localRotation = Quaternion.Euler(-5, -17, -6);
            eyeR.localRotation = Quaternion.Euler(-5, 17, 6);
            armL.localRotation = Quaternion.FromToRotation(Vector3.down, leftAim);
            armR.localRotation = Quaternion.FromToRotation(Vector3.down, rightAim);
            legL.localPosition = new Vector3(-.145f, legLiftL + bounce * .02f, 0);
            legR.localPosition = new Vector3(.145f, legLiftR + bounce * .02f, 0);
            legL.localRotation = Quaternion.Euler(kneeL, -6, -4);
            legR.localRotation = Quaternion.Euler(kneeR, 6, 4);
            tail.localRotation = Quaternion.Euler(8f * Mathf.Sin(clock * 4.0f) + 11f * walking,
                tailSwing * Mathf.Sin(clock * (3.2f + walking)), -10f * gait);
            tailEnd.localRotation = Quaternion.Euler(13f * Mathf.Sin(clock * 4.0f - .7f),
                19f * Mathf.Sin(clock * 3.2f - .65f), -10f * breath);
            scarf.localRotation = Quaternion.Euler(17f * walking + 8f * Mathf.Sin(clock * 5), 15f * gait,
                8f * Mathf.Sin(clock * 6));
            scarfEnd.localRotation = Quaternion.Euler(13f * Mathf.Sin(clock * 6 - 1), -18f * gait,
                15f * Mathf.Sin(clock * 5 - .6f));

            if (weapon.gameObject.activeSelf != armed)
                weapon.gameObject.SetActive(armed);
            weapon.localRotation = Quaternion.Inverse(armR.localRotation) * Quaternion.LookRotation(bladeAim);
            if (lastFlash != flash)
            {
                lastFlash = flash;
                flashBlock.SetFloat(FlashId, Mathf.Clamp01(flash));
                foreach (MeshRenderer part in renderers)
                    part.SetPropertyBlock(flashBlock);
            }
        }

        static float Ease(float p)
        {
            p = Mathf.Clamp01(p);
            return p * p * (3f - 2f * p);
        }

        static Vector3 Direction(float yaw, float pitch)
        {
            float a = yaw * Mathf.Deg2Rad;
            float b = pitch * Mathf.Deg2Rad;
            float horizontal = Mathf.Cos(b);
            return new Vector3(Mathf.Sin(a) * horizontal, Mathf.Sin(b), Mathf.Cos(a) * horizontal);
        }

        readonly struct Strike
        {
            public readonly float WindYaw, WindPitch, EndYaw, EndPitch, RestYaw, RestPitch, BodyTurn;

            Strike(float windYaw, float windPitch, float endYaw, float endPitch, float restYaw, float restPitch, float bodyTurn)
            {
                WindYaw = windYaw;
                WindPitch = windPitch;
                EndYaw = endYaw;
                EndPitch = endPitch;
                RestYaw = restYaw;
                RestPitch = restPitch;
                BodyTurn = bodyTurn;
            }

            public static Strike For(string action) => action switch
            {
                "reverse" => new Strike(-70, 43, 95, -20, 105, -24, 48),
                "thrust" => new Strike(29, 27, -13, -2, -9, 6, 15),
                "spin" => new Strike(72, 18, -119, 9, -159, 1, -36),
                "counter" => new Strike(-66, 64, 88, -28, 104, -20, 49),
                _ => new Strike(79, 56, -95, -22, -114, -34, -53)
            };
        }

        static Color32 C(string hex)
        {
            uint rgb = System.Convert.ToUInt32(hex, 16);
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        static Color32 Shade(Color32 color, float amount) => new(
            (byte)Mathf.Clamp(color.r * amount, 0, 255),
            (byte)Mathf.Clamp(color.g * amount, 0, 255),
            (byte)Mathf.Clamp(color.b * amount, 0, 255), 255);

        sealed class Costumes
        {
            public readonly string Name;
            public readonly Mesh Jacket, Head, Eyes, Arm, Leg, Tail, TailEnd, Scarf, ScarfEnd, Weapon;
            public readonly Mesh[] Ears;
            public readonly float Reach, TipX, Shoulder;

            readonly Color32 fur, marking, earDark, coat, lining, sash, boots, iris;
            readonly int look;
            readonly float width;

            public Costumes(int look)
            {
                this.look = look;
                var style = look switch
                {
                    1 => ("Mentor", "88848F", "E0D9CE", "525267", "34495C", "6E8C8C", "BE514D", "39364C", "E7BB68", 1.08f),
                    2 => ("Swift", "C6ACD8", "F9DFC4", "55506E", "59437A", "9B709E", "E2535E", "412B56", "DDE06C", .87f),
                    3 => ("Bruiser", "C98C5C", "FFE4B2", "654857", "567252", "9DAD7C", "D99654", "3C4944", "D4B06A", 1.24f),
                    4 => ("Captain", "39374C", "202339", "202437", "252A3D", "575673", "B94C5E", "252334", "D4BC51", 1.10f),
                    5 => ("Boat seller", "DF975D", "F6DAC6", "926052", "4A7789", "91B6B8", "EAC56A", "454661", "AEC5CC", 1.04f),
                    6 => ("Villager", "D9A36F", "F3D4AA", "784E59", "537B9A", "8BAFC2", "EBA15D", "4C4966", "B2CC7A", .95f),
                    7 => ("Villager", "A6A1B6", "E9D1D9", "54495F", "956889", "C193A7", "E7B86D", "5E3F63", "EFC36E", .91f),
                    8 => ("Villager", "C17C64", "F4C79B", "6E4855", "5D8779", "A4AD7C", "DE8559", "4C5959", "CBCA78", 1.05f),
                    _ => ("Cupcake", "FBE6BF", "E68447", "433A54", "304463", "BA965B", "36B5AF", "453149", "83C66C", 1.00f)
                };
                var (name, furRgb, markRgb, earRgb, coatRgb, trimRgb, scarfRgb, bootRgb, irisRgb, bodyWidth) = style;
                Name = name;
                width = bodyWidth;
                (fur, marking, earDark, coat, lining, sash, boots, iris) =
                    (C(furRgb), C(markRgb), C(earRgb), C(coatRgb), C(trimRgb), C(scarfRgb), C(bootRgb), C(irisRgb));

                Shoulder = .285f * width;
                Reach = look switch { 2 => .62f, 3 => .77f, 4 => .86f, 1 => .68f, _ => .75f };
                TipX = look switch { 1 or 2 => 0f, 4 => -.18f, _ => -.12f };
                Jacket = BuildJacket();
                Head = BuildHead();
                Eyes = BuildEyes();
                Ears = new[] { BuildEar(-1), BuildEar(1) };
                Arm = BuildArm();
                Leg = BuildLeg();
                Tail = BuildTail(false);
                TailEnd = BuildTail(true);
                Scarf = BuildScarf(false);
                ScarfEnd = BuildScarf(true);
                Weapon = BuildWeapon();
            }

            Mesh BuildJacket()
            {
                var g = new Geometry();
                g.Ball(new Vector3(0, .104f, -.006f), new Vector3(.249f * width, .17f, .155f), boots);
                g.Ball(new Vector3(0, .325f, 0), new Vector3(.292f * width, .291f, .184f), coat);
                g.Ball(new Vector3(0, .575f, .006f), new Vector3(.135f, .152f, .118f), fur);
                Color32 shirt = look is 0 or 4 ? Ivory : Shade(lining, .79f);
                g.Ball(new Vector3(0, .346f, .139f), new Vector3(.140f, .231f, .066f), shirt);
                if (look == 4)
                {
                    g.Crystal(new Vector3(-.056f, .499f, .180f), new Vector3(0, .458f, .207f),
                        new Vector3(-.054f, .443f, .188f), .016f, sash);
                    g.Crystal(new Vector3(.056f, .499f, .180f), new Vector3(0, .458f, .207f),
                        new Vector3(.054f, .443f, .188f), .016f, sash);
                }
                if (look == 3)
                    g.Ball(new Vector3(0, .355f, .143f), new Vector3(.217f, .209f, .078f), Shade(lining, .72f));
                if (look == 5 || look == 6)
                {
                    for (int stripe = 0; stripe < 4; stripe++)
                        g.Ball(new Vector3(0, .242f + stripe * .073f, .176f),
                            new Vector3(.159f, .018f, .029f), Ivory);
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * width;
                    g.Taper(new Vector3(.235f * x, .271f, -.038f), new Vector3(.199f * x, .017f, -.053f),
                        .102f, .076f, Shade(coat, .83f));
                    g.Taper(new Vector3(.217f * x, .220f, .112f), new Vector3(.175f * x, .044f, .122f),
                        .074f, .046f, coat);
                    g.Crystal(new Vector3(.10f * x, .557f, .117f), new Vector3(.227f * x, .473f, .137f),
                        new Vector3(.080f * x, .310f, .196f), .013f, lining);
                    g.Bar(new Vector3(.191f * x, .147f, .115f), new Vector3(.239f * x, .179f, .081f),
                        .013f, Shade(lining, .90f), 6);
                    g.Bar(new Vector3(.10f * x, .083f, -.163f), new Vector3(.11f * x, .235f, -.183f),
                        .008f, Shade(lining, .75f), 6);
                    g.Ball(new Vector3(.114f * x, .293f, .172f), new Vector3(.018f, .021f, .012f), Gold);
                    g.Ball(new Vector3(.129f * x, .377f, .168f), new Vector3(.015f, .018f, .012f), Gold);
                }

                g.Ball(new Vector3(0, .186f, -.006f), new Vector3(.269f * width, .060f, .183f), boots);
                g.Box(new Vector3(0, .185f, .186f), new Vector3(.109f, .080f, .026f), Gold);
                g.Box(new Vector3(0, .186f, .201f), new Vector3(.070f, .046f, .014f), InkDark);
                g.Box(new Vector3(0, .186f, .211f), new Vector3(.013f, .052f, .008f), Gold);
                g.Ball(new Vector3(0, .638f, .002f), new Vector3(.171f, .097f, .150f), Shade(sash, .72f));
                g.Ball(new Vector3(0, .664f, .024f), new Vector3(.176f, .076f, .147f), sash);
                g.Ball(new Vector3(-.132f, .644f, .069f), new Vector3(.072f, .059f, .082f), sash, -26);
                g.Ball(new Vector3(.011f, .673f, .132f), new Vector3(.112f, .029f, .034f), Shade(sash, 1.20f), -10);
                if (look == 0)
                {
                    g.Ball(new Vector3(0, .536f, .033f), new Vector3(.261f, .086f, .216f), sash, -5);
                    g.Ball(new Vector3(-.012f, .556f, .038f), new Vector3(.259f, .068f, .22f), Shade(sash, 1.13f), 7);
                }
                if (look is 0 or 1 or 4)
                {
                    g.Bar(new Vector3(-.10f, .505f, -.159f), new Vector3(0, .547f, -.172f), .0085f, Gold, 6);
                    g.Bar(new Vector3(0, .547f, -.172f), new Vector3(.10f, .505f, -.159f), .0085f, Gold, 6);
                    g.Crystal(new Vector3(-.038f, .433f, -.179f), new Vector3(0, .376f, -.188f),
                        new Vector3(.038f, .433f, -.179f), .007f, Shade(lining, 1.2f));
                }
                return g.Finish(Name + " coat");
            }

            Mesh BuildHead()
            {
                var g = new Geometry();
                Vector3 center = new(0, -.008f, .026f);
                Vector3 radius = new(.304f + .07f * (width - 1), .252f, .255f);
                g.Ball(center, radius, fur, rows: 13, sides: 22);
                if (look == 0)
                {
                    g.Patch(center, radius, -54, 24, 44, 53, marking);
                    g.Patch(center, radius, 117, 29, 69, 49, earDark);
                    g.Patch(center, radius, 49, -21, 21, 25, marking);
                }
                else
                {
                    g.Patch(center, radius, -89, 3, 46, 56, Shade(marking, .93f));
                    g.Patch(center, radius, 87, 13, 43, 39, marking);
                    g.Patch(center, radius, 169, 22, 34, 28, Shade(fur, .85f));
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    Color32 cheek = look == 0 && side < 0 ? C("F0B679") : fur;
                    g.Ball(new Vector3(.194f * side, -.077f, .116f), new Vector3(.120f, .110f, .125f), cheek, 14 * side);
                    g.Crystal(new Vector3(.235f * side, -.057f, .126f), new Vector3(.365f * side, -.055f, .103f),
                        new Vector3(.275f * side, -.143f, .044f), .033f, cheek);
                    g.Crystal(new Vector3(.21f * side, -.109f, .141f), new Vector3(.325f * side, -.137f, .113f),
                        new Vector3(.22f * side, -.171f, .057f), .029f, cheek);
                    float eyebrow = side == 1 ? .151f : .157f;
                    g.Ball(new Vector3(.129f * side, eyebrow, .251f), new Vector3(.076f, .020f, .028f),
                        look == 1 ? Ivory : Shade(earDark, .87f), 17 * side);
                    g.Ball(new Vector3(.225f * side, -.067f, .220f), new Vector3(.048f, .021f, .030f), C("EBA081"), -9 * side);
                    g.Ball(new Vector3(.058f * side, -.097f, .274f), new Vector3(.104f, .061f, .067f), Ivory, 10 * side);
                    for (int whisker = 0; whisker < 3; whisker++)
                    {
                        var start = new Vector3((.086f + whisker * .012f) * side, -.084f - whisker * .020f, .323f - whisker * .009f);
                        var end = new Vector3((.301f - whisker * .015f) * side, -.047f - whisker * .052f, .262f - whisker * .004f);
                        g.Bar(start, end, .0064f - .0007f * whisker, look == 1 ? Ivory : C("805866"), 5);
                        g.Ball(start, new Vector3(.011f, .009f, .008f), C("905B66"), sides: 7, rows: 5);
                    }
                }

                g.Ball(new Vector3(0, -.145f, .262f), new Vector3(.104f, .064f, .069f), Ivory);
                g.Ball(new Vector3(0, -.131f, .322f), new Vector3(.043f, .026f, .014f), C("563246"));
                g.Ball(new Vector3(0, -.141f, .331f), new Vector3(.019f, .008f, .007f), C("DB857F"));
                g.Crystal(new Vector3(-.052f, -.067f, .332f), new Vector3(.052f, -.067f, .332f),
                    new Vector3(0, -.117f, .352f), .017f, C("9A5061"));
                g.Ball(new Vector3(-.010f, -.073f, .350f), new Vector3(.022f, .007f, .009f), C("DF9690"));
                if (look is 0 or 8)
                {
                    for (int strand = 0; strand < 3; strand++)
                    {
                        float x = -.112f + .079f * strand;
                        g.Crystal(new Vector3(x - .063f, .167f, .142f), new Vector3(x + .057f, .221f, .167f),
                            new Vector3(x + .135f, .180f + .034f * strand, .250f), .035f,
                            strand == 2 ? Ivory : marking);
                    }
                }
                AddHat(g);
                return g.Finish(Name + " head");
            }

            void AddHat(Geometry g)
            {
                switch (look)
                {
                    case 1:
                        g.Ball(new Vector3(0, .241f, -.012f), new Vector3(.389f, .047f, .284f), boots, -11);
                        g.Ball(new Vector3(-.035f, .307f, -.014f), new Vector3(.248f, .112f, .206f), Shade(coat, .80f), -11);
                        g.Ball(new Vector3(-.035f, .271f, -.012f), new Vector3(.251f, .040f, .210f), sash, -11);
                        g.Ball(new Vector3(-.203f, .270f, .137f), new Vector3(.053f, .041f, .028f), Gold);
                        break;
                    case 2:
                        g.Ball(new Vector3(0, .186f, -.002f), new Vector3(.276f, .068f, .204f), sash, 7);
                        g.Crystal(new Vector3(.225f, .158f, -.080f), new Vector3(.257f, .240f, -.082f),
                            new Vector3(.385f, .266f, -.168f), .021f, Shade(sash, .85f));
                        g.Crystal(new Vector3(.220f, .179f, -.060f), new Vector3(.276f, .207f, -.081f),
                            new Vector3(.382f, .126f, -.212f), .018f, sash);
                        g.Crystal(new Vector3(-.05f, .224f, .097f), new Vector3(.109f, .217f, .138f),
                            new Vector3(.090f, .358f, .074f), .062f, earDark);
                        break;
                    case 3:
                    case 7:
                        g.Ball(new Vector3(0, .240f, -.041f), new Vector3(.282f, .131f, .226f), coat, 9);
                        g.Ball(new Vector3(0, .185f, -.039f), new Vector3(.284f, .046f, .231f), lining, 9);
                        for (int rib = -2; rib <= 2; rib++)
                            g.Bar(new Vector3(rib * .077f, .210f, .185f - Mathf.Abs(rib) * .010f),
                                new Vector3(rib * .072f, .288f, .167f - Mathf.Abs(rib) * .010f),
                                .007f, Shade(lining, .74f), 6);
                        g.Ball(new Vector3(.043f, .365f, -.076f), new Vector3(.055f, .052f, .055f), sash);
                        break;
                    case 4:
                        g.Ball(new Vector3(0, .259f, -.032f), new Vector3(.388f, .051f, .258f), Gold);
                        g.Ball(new Vector3(0, .277f, -.028f), new Vector3(.385f, .044f, .254f), boots);
                        g.Ball(new Vector3(0, .329f, -.05f), new Vector3(.250f, .133f, .195f), boots);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector3 corner = new(.386f * side, .373f, -.063f);
                            Vector3 front = new(0, .364f, .230f);
                            g.Crystal(new Vector3(.286f * side, .253f, .077f), corner, front, .028f, coat);
                            g.Bar(corner, front, .011f, Gold);
                        }
                        g.Ball(new Vector3(0, .341f, .229f), new Vector3(.042f, .038f, .013f), Gold);
                        g.Crystal(new Vector3(-.231f, .341f, -.059f), new Vector3(-.258f, .404f, -.036f),
                            new Vector3(-.433f, .504f, -.087f), .024f, Ivory);
                        g.Bar(new Vector3(-.212f, .327f, -.044f), new Vector3(-.398f, .481f, -.078f), .008f, sash, 6);
                        break;
                    case 5:
                    case 6:
                        g.Ball(new Vector3(0, .241f, -.005f), new Vector3(.303f, .101f, .239f), look == 5 ? Ivory : Gold, 9);
                        g.Ball(new Vector3(0, .207f, -.004f), new Vector3(.308f, .047f, .242f), coat, 9);
                        g.Ball(new Vector3(.044f, .197f, .178f), new Vector3(.212f, .034f, .134f), boots, 9);
                        g.Ball(new Vector3(.023f, .225f, .236f), new Vector3(.033f, .043f, .013f), Gold, -14);
                        break;
                }
            }

            Mesh BuildEyes()
            {
                var g = new Geometry();
                g.Ball(Vector3.zero, new Vector3(.106f, .105f, .052f), InkDark, rows: 10, sides: 16);
                g.Ball(new Vector3(.001f, .002f, .020f), new Vector3(.086f, .085f, .040f), C("FFF8DA"), rows: 10, sides: 16);
                g.Ball(new Vector3(0, .001f, .047f), new Vector3(.064f, .073f, .030f), Shade(iris, .56f), rows: 10);
                g.Ball(new Vector3(0, -.001f, .057f), new Vector3(.055f, .064f, .024f), iris, rows: 10);
                g.Ball(new Vector3(.003f, .001f, .075f), new Vector3(.030f, .051f, .014f), InkDark, rows: 10);
                g.Ball(new Vector3(-.023f, .034f, .081f), new Vector3(.021f, .021f, .011f), Color.white);
                g.Ball(new Vector3(.027f, -.026f, .085f), new Vector3(.010f, .009f, .006f), C("FFF3C4"));
                return g.Finish(Name + " eye");
            }

            Mesh BuildEar(int side)
            {
                var g = new Geometry();
                Vector3 outside = new(.114f * side, .012f, -.049f);
                Vector3 inside = new(-.120f * side, -.026f, .048f);
                Vector3 peak = new(.085f * side, look == 3 ? .259f : .320f, -.050f);
                Color32 shell = look == 0 && side < 0 ? marking : earDark;
                g.Crystal(inside, outside, peak, .070f, shell);
                g.Crystal(new Vector3(inside.x * .64f, .007f, .061f),
                    new Vector3(outside.x * .74f, .037f, .033f),
                    new Vector3(peak.x * .83f, peak.y - .068f, .003f), .018f,
                    look == 1 ? C("C5A5AA") : C("E9A09A"));
                g.Crystal(new Vector3(-.036f * side, .018f, .066f),
                    new Vector3(.059f * side, .064f, .032f),
                    new Vector3(.012f * side, .109f, .027f), .014f, Ivory);
                if (look == 0 && side == 1 || look == 4 && side == -1)
                    g.Loop(new Vector3(.094f * side, .047f, .009f), .040f, .010f, Gold);
                return g.Finish(Name + " ear");
            }

            Mesh BuildArm()
            {
                var g = new Geometry();
                g.Ball(new Vector3(0, -.133f, -.007f), new Vector3(.110f * width, .204f, .107f * width), coat, rows: 10);
                g.Ball(new Vector3(0, -.075f, .003f), new Vector3(.120f * width, .113f, .103f), Shade(coat, 1.12f));
                if (look is 1 or 3 or 4)
                {
                    g.Ball(new Vector3(0, -.018f, 0), new Vector3(.135f * width, .092f, .109f), lining);
                    g.Bar(new Vector3(-.084f, -.037f, .078f), new Vector3(.086f, -.037f, .078f), .016f, Gold);
                }
                g.Ball(new Vector3(0, -.292f, -.001f), new Vector3(.103f * width, .055f, .100f), boots);
                g.Ball(new Vector3(0, -.311f, 0), new Vector3(.101f * width, .031f, .098f), lining);
                g.Ball(new Vector3(0, -.366f, .008f), new Vector3(.077f * width, .081f, .071f), fur);
                g.Ball(new Vector3(-.045f, -.354f, .047f), new Vector3(.040f, .048f, .046f), marking);
                for (int finger = -1; finger <= 1; finger++)
                    g.Ball(new Vector3(finger * .037f, -.407f, .041f), new Vector3(.020f, .025f, .039f), fur);
                return g.Finish(Name + " arm");
            }

            Mesh BuildLeg()
            {
                var g = new Geometry();
                g.Ball(new Vector3(0, -.134f, -.007f), new Vector3(.113f * width, .193f, .117f), Shade(coat, .71f));
                g.Ball(new Vector3(0, -.369f, -.012f), new Vector3(.095f * width, .180f, .096f), boots);
                g.Ball(new Vector3(0, -.277f, .007f), new Vector3(.116f * width, .063f, .115f), Shade(boots, 1.30f));
                g.Ball(new Vector3(0, -.498f, .078f), new Vector3(.111f * width, .086f, .170f), boots);
                g.Ball(new Vector3(0, -.548f, .081f), new Vector3(.112f * width, .038f, .173f), InkDark);
                g.Ball(new Vector3(0, -.474f, .163f), new Vector3(.103f * width, .056f, .091f), Shade(boots, 1.31f));
                for (int index = 0; index < 3; index++)
                {
                    g.Bar(new Vector3(-.050f, -.336f - index * .038f, .086f),
                        new Vector3(.050f, -.343f - index * .033f, .087f), .010f, Shade(lining, .87f), 6);
                }
                return g.Finish(Name + " boot");
            }

            Mesh BuildTail(bool end)
            {
                var g = new Geometry();
                if (end)
                {
                    g.Taper(Vector3.zero, new Vector3(.06f, .157f, -.089f), .075f, .088f, marking);
                    g.Taper(new Vector3(.06f, .157f, -.089f), new Vector3(.025f, .290f, -.060f),
                        .088f, .029f, earDark);
                    g.Ball(new Vector3(.025f, .285f, -.058f), new Vector3(.030f, .039f, .034f), earDark);
                }
                else
                {
                    g.Taper(Vector3.zero, new Vector3(.025f, .077f, -.184f), .081f, .072f, earDark);
                    g.Taper(new Vector3(.025f, .077f, -.184f), new Vector3(.12f, .19f, -.29f), .072f, .074f, fur);
                    g.Ball(new Vector3(.12f, .19f, -.291f), new Vector3(.073f, .074f, .073f), marking);
                }
                return g.Finish(Name + " tail");
            }

            Mesh BuildScarf(bool end)
            {
                var g = new Geometry();
                if (end)
                {
                    Vector3 neck = new(.011f, 0, .009f);
                    Vector3 bend = new(-.081f, .025f, -.128f);
                    g.Crystal(neck, bend, new Vector3(-.162f, .139f, -.269f), .016f, sash);
                    g.Crystal(neck, new Vector3(-.101f, -.079f, -.135f), bend, .019f, Shade(sash, .77f));
                    g.Crystal(bend, new Vector3(-.101f, -.079f, -.135f),
                        new Vector3(-.215f, .020f, -.263f), .018f, sash);
                    g.Bar(bend, new Vector3(-.164f, .135f, -.263f), .009f, Shade(sash, 1.19f), 6);
                }
                else
                {
                    g.Crystal(new Vector3(.021f, .034f, .046f), new Vector3(-.09f, .073f, -.09f),
                        new Vector3(-.208f, .032f, -.22f), .021f, sash);
                    g.Crystal(new Vector3(.021f, .034f, .046f), new Vector3(-.116f, -.053f, -.114f),
                        new Vector3(-.211f, -.054f, -.220f), .019f, Shade(sash, .83f));
                    g.Crystal(new Vector3(.021f, .034f, .046f), new Vector3(-.208f, .032f, -.22f),
                        new Vector3(-.211f, -.054f, -.220f), .021f, sash);
                }
                return g.Finish(Name + " scarf");
            }

            Mesh BuildWeapon()
            {
                var g = new Geometry();
                g.Bar(new Vector3(0, 0, -.099f), new Vector3(0, 0, .106f), .029f, boots);
                g.Ball(new Vector3(0, 0, -.110f), new Vector3(.046f, .035f, .035f), Gold);
                if (look == 3)
                {
                    g.Bar(new Vector3(-.103f, 0, .162f), new Vector3(.093f, 0, .162f), .027f, Gold);
                    g.Blade(new[] { new Vector2(0, .16f), new Vector2(0, .43f), new Vector2(-.04f, .64f),
                        new Vector2(-.12f, Reach) }, new[] { .037f, .104f, .126f, 0f }, Silver, .026f);
                }
                else if (look == 2 || look == 1)
                {
                    g.Ball(new Vector3(0, 0, .116f), new Vector3(.096f, .051f, .034f), Gold);
                    g.Blade(new[] { new Vector2(0, .122f), new Vector2(0, .30f), new Vector2(0, Reach) },
                        new[] { .027f, .024f, 0f }, Silver, .016f);
                }
                else
                {
                    float sweep = look == 4 ? .18f : .12f;
                    g.Bar(new Vector3(-.104f, 0, .124f), new Vector3(.103f, 0, .149f), .024f, Gold);
                    g.Bar(new Vector3(.103f, 0, .149f), new Vector3(.126f, 0, .082f), .021f, Gold);
                    g.Bar(new Vector3(.126f, 0, .082f), new Vector3(.104f, 0, -.045f), .018f, Gold);
                    g.Bar(new Vector3(.104f, 0, -.045f), new Vector3(.026f, 0, -.105f), .015f, Gold);
                    g.Blade(new[] { new Vector2(0, .127f), new Vector2(-.015f, .31f),
                        new Vector2(-.058f, Reach - .155f), new Vector2(-sweep, Reach) },
                        new[] { .044f, .056f, .044f, 0f }, Silver, .016f);
                }
                return g.Finish(Name + " weapon");
            }
        }

        sealed class Geometry
        {
            readonly List<Vector3> vertices = new();
            readonly List<Vector3> normals = new();
            readonly List<Color32> colors = new();
            readonly List<int> triangles = new();

            int Vertex(Vector3 at, Vector3 normal, Color32 color)
            {
                int index = vertices.Count;
                vertices.Add(at);
                normals.Add(normal);
                colors.Add(color);
                return index;
            }

            void Tri(int a, int b, int c)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }

            void Facing(int a, int b, int c)
            {
                Vector3 face = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                if (Vector3.Dot(face, normals[a] + normals[b] + normals[c]) < 0)
                    Tri(a, c, b);
                else
                    Tri(a, b, c);
            }

            void Facet(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Color32 color)
            {
                Vector3 cross = Vector3.Cross(b - a, c - a);
                if (cross.sqrMagnitude < 1e-12f)
                    return;
                if (Vector3.Dot(cross, outward) < 0)
                {
                    (b, c) = (c, b);
                    cross = -cross;
                }
                Vector3 normal = cross.normalized;
                Tri(Vertex(a, normal, color), Vertex(b, normal, color), Vertex(c, normal, color));
            }

            public void Ball(Vector3 center, Vector3 radius, Color32 color, float roll = 0,
                int rows = 8, int sides = 12)
            {
                if (Mathf.Max(radius.x, radius.y, radius.z) < .058f)
                {
                    rows = Mathf.Min(rows, 5);
                    sides = Mathf.Min(sides, 8);
                }
                Quaternion tilt = Quaternion.Euler(0, 0, roll);
                int lower = Vertex(center + tilt * new Vector3(0, -radius.y, 0), tilt * Vector3.down, color);
                int ring = vertices.Count;
                for (int row = 1; row < rows; row++)
                {
                    float elevation = Mathf.PI * (row / (float)rows - .5f);
                    float height = Mathf.Sin(elevation);
                    float shoulder = Mathf.Cos(elevation);
                    for (int side = 0; side < sides; side++)
                    {
                        float around = 2 * Mathf.PI * side / sides;
                        Vector3 point = new(Mathf.Cos(around) * shoulder, height, Mathf.Sin(around) * shoulder);
                        Vector3 normal = new Vector3(point.x / radius.x, point.y / radius.y, point.z / radius.z).normalized;
                        Vertex(center + tilt * Vector3.Scale(point, radius), tilt * normal, color);
                    }
                }

                int upper = Vertex(center + tilt * new Vector3(0, radius.y, 0), tilt * VUp, color);
                for (int side = 0; side < sides; side++)
                {
                    int next = (side + 1) % sides;
                    Tri(lower, ring + side, ring + next);
                    for (int row = 0; row < rows - 2; row++)
                    {
                        int band = ring + row * sides;
                        Tri(band + side, band + sides + side, band + sides + next);
                        Tri(band + side, band + sides + next, band + next);
                    }
                    int last = ring + (rows - 2) * sides;
                    Tri(last + side, upper, last + next);
                }
            }

            public void Bar(Vector3 a, Vector3 b, float radius, Color32 color, int sides = 8)
            {
                Taper(a, b, radius, radius, color, sides);
            }

            public void Taper(Vector3 a, Vector3 b, float startRadius, float endRadius,
                Color32 color, int sides = 10)
            {
                Vector3 axis = (b - a).normalized;
                Vector3 reference = Mathf.Abs(axis.y) > .8f ? VForward : VUp;
                Vector3 first = Vector3.Cross(axis, reference).normalized;
                Vector3 second = Vector3.Cross(first, axis);
                float slope = (startRadius - endRadius) / Vector3.Distance(a, b);
                int start = vertices.Count;
                for (int cap = 0; cap < 2; cap++)
                {
                    Vector3 center = cap == 0 ? a : b;
                    float radius = cap == 0 ? startRadius : endRadius;
                    for (int side = 0; side < sides; side++)
                    {
                        float polar = 2 * Mathf.PI * side / sides;
                        Vector3 outward = first * Mathf.Cos(polar) + second * Mathf.Sin(polar);
                        Vertex(center + outward * radius, (outward + axis * slope).normalized, color);
                    }
                }

                for (int side = 0; side < sides; side++)
                {
                    int next = (side + 1) % sides;
                    Tri(start + side, start + sides + side, start + sides + next);
                    Tri(start + side, start + sides + next, start + next);
                    Facet(a, vertices[start + side], vertices[start + next], -axis, color);
                    Facet(b, vertices[start + sides + side], vertices[start + sides + next], axis, color);
                }
            }

            public void Crystal(Vector3 a, Vector3 b, Vector3 c, float belly, Color32 color)
            {
                Vector3 center = (a + b + c) / 3f;
                Vector3 raised = Vector3.Cross(b - a, c - a).normalized * belly;
                Vector3 front = center + raised;
                Vector3 back = center - raised * .65f;
                Facet(a, b, front, front - c, color);
                Facet(b, c, front, front - a, color);
                Facet(c, a, front, front - b, color);
                Facet(b, a, back, back - c, color);
                Facet(c, b, back, back - a, color);
                Facet(a, c, back, back - b, color);
            }

            public void Box(Vector3 center, Vector3 size, Color32 color)
            {
                Vector3 half = size / 2f;
                BoxSide(center, new Vector3(half.x, 0, 0), new Vector3(0, half.y, 0), new Vector3(0, 0, half.z), color);
                BoxSide(center, new Vector3(0, 0, half.z), new Vector3(0, half.y, 0), new Vector3(half.x, 0, 0), color);
                BoxSide(center, new Vector3(half.x, 0, 0), new Vector3(0, 0, half.z), new Vector3(0, half.y, 0), color);
            }

            void BoxSide(Vector3 center, Vector3 a, Vector3 b, Vector3 push, Color32 color)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 middle = center + push * side;
                    Facet(middle - a - b, middle + a - b, middle + a + b, push * side, color);
                    Facet(middle - a - b, middle + a + b, middle - a + b, push * side, color);
                }
            }

            public void Loop(Vector3 center, float circle, float wire, Color32 color)
            {
                const int steps = 16;
                Vector3 previous = center + Vector3.right * circle;
                for (int step = 1; step <= steps; step++)
                {
                    float a = 2 * Mathf.PI * step / steps;
                    Vector3 next = center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * circle;
                    Bar(previous, next, wire, color, 6);
                    previous = next;
                }
            }

            public void Patch(Vector3 center, Vector3 radius, float yaw, float pitch,
                float spreadYaw, float spreadPitch, Color32 color)
            {
                const int edges = 20;
                const int rows = 5;
                int core = PatchPoint(center, radius, yaw, pitch, color);
                int start = vertices.Count;
                for (int row = 1; row <= rows; row++)
                {
                    float weight = row / (float)rows;
                    for (int step = 0; step < edges; step++)
                    {
                        float a = 2 * Mathf.PI * step / edges;
                        float scallop = 1 + .14f * Mathf.Sin(a * 3 + .6f) + .09f * Mathf.Sin(a * 5);
                        PatchPoint(center, radius, yaw + spreadYaw * weight * Mathf.Cos(a) * scallop,
                            Mathf.Clamp(pitch + spreadPitch * weight * Mathf.Sin(a) * scallop, -83, 83), color);
                    }
                }

                for (int side = 0; side < edges; side++)
                {
                    int next = (side + 1) % edges;
                    Facing(core, start + side, start + next);
                    for (int row = 0; row < rows - 1; row++)
                    {
                        int band = start + row * edges;
                        Facing(band + side, band + edges + side, band + edges + next);
                        Facing(band + side, band + edges + next, band + next);
                    }
                }
            }

            int PatchPoint(Vector3 center, Vector3 radius, float yaw, float pitch, Color32 color)
            {
                Vector3 sphere = Direction(yaw, pitch);
                Vector3 normal = new Vector3(sphere.x / radius.x, sphere.y / radius.y, sphere.z / radius.z).normalized;
                return Vertex(center + Vector3.Scale(sphere, radius) + normal * .0045f, normal, color);
            }

            public void Blade(Vector2[] profile, float[] widths, Color32 color, float ridge)
            {
                for (int step = 0; step < profile.Length - 1; step++)
                {
                    Vector2 a = profile[step];
                    Vector2 b = profile[step + 1];
                    Vector3 leftA = new(a.x - widths[step], 0, a.y);
                    Vector3 rightA = new(a.x + widths[step], 0, a.y);
                    Vector3 leftB = new(b.x - widths[step + 1], 0, b.y);
                    Vector3 rightB = new(b.x + widths[step + 1], 0, b.y);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 crownA = new(a.x, ridge * side, a.y);
                        Vector3 crownB = new(b.x, widths[step + 1] == 0 ? 0 : ridge * side, b.y);
                        Vector3 outward = VUp * side;
                        Color32 polish = C("F9F7E0");
                        Facet(leftA, crownA, crownB, outward, color);
                        Facet(leftA, crownB, leftB, outward, color);
                        Facet(rightA, crownB, crownA, outward, polish);
                        Facet(rightA, rightB, crownB, outward, polish);
                    }
                }
            }

            public Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0, true);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
