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
            Tail, Bend, Curl, Knot, Scarf, Fringe,
            BrowL, BrowR, PupilL, PupilR, Lids, Mouth, Chin, Pendant, Count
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
        public bool ReduceFlashes { get; set; }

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

        Vector3 lastVelocity, worldAcceleration, dodgeAxis, leftFoot, rightFoot, leftHand, rightHand;
        Quaternion lastSword = Quaternion.identity;
        float gaitSpeed, guard, stagger, actionTime = 1, tailDrag, tailTurn, scarfDrag, scarfTurn, talking;
        string lastAction = "idle";

        public void Pose(float dt, Vector3 worldVelocity, bool armed, string action, float phase, float flash,
            Vector3? targetWorld = null)
        {
            bool hold = dt <= 0 && lastFlash >= 0;
            float light = ReduceFlashes ? 0 : Clamp01(flash);
            if (lastFlash != light)
            {
                lastFlash = light;
                flashBlock.SetFloat(FlashId, light);
                body.SetPropertyBlock(flashBlock);
                steel.SetPropertyBlock(flashBlock);
            }
            if (hold) return;
            clock += dt;
            float p = Clamp01(phase);
            bool dodging = action == "dodge";
            bool striking = action is "attack" or "reverse" or "thrust" or "counter" or "spin";
            bool changed = action != lastAction;
            lastAction = action;
            actionTime = changed ? dt : Min(1, actionTime + dt);
            // Blend only the entrance. A strike must reach its authored pose on the contact tick.
            float carry = (1 - Ramp(0, .091f, actionTime)) * Exp(-31 * dt);
            if (striking) carry *= 1 - Ramp(.10f, .27f, p);
            if (action == "hurt" || action == "down") carry *= .52f;

            Vector3 v = Root.InverseTransformDirection(worldVelocity);
            v.y = 0;
            float speed = v.magnitude;
            Vector3 travel = speed > .05f ? v / speed : course;
            Vector3 heading = Root.forward;
            if (dt > 0)
            {
                float turn = Vector3.Cross(previousHeading, heading).y / dt;
                bank = Lerp(bank, Clamp(turn / 6, -1, 1), 1 - Exp(-12 * dt));
                // Filter in world space so a pivot doesn't rotate the stored momentum.
                var force = Vector3.ClampMagnitude((worldVelocity - lastVelocity) / (dt * 32), 1);
                worldAcceleration = Vector3.Lerp(worldAcceleration, force, 1 - Exp(-17 * dt));
                float slowing = (lastVelocity.magnitude - speed) / dt;
                float load = action == "idle" ? Ramp(6, 38, slowing) * Ramp(.6f, 3, lastVelocity.magnitude) : 0;
                bracing = Lerp(bracing, load, 1 - Exp(-dt * (load > bracing ? 23 : 10)));
            }
            Vector3 acceleration = Root.InverseTransformDirection(worldAcceleration);
            acceleration.y = 0;
            previousHeading = heading;
            lastVelocity = worldVelocity;
            course = Vector3.Lerp(course, travel, 1 - Exp(-25 * dt));
            if (dodging)
                dodgeAxis = changed ? travel : Vector3.Lerp(dodgeAxis, travel, 1 - Exp(-24 * dt));
            else
                dodgeAxis = Vector3.Lerp(dodgeAxis, travel, 1 - Exp(-16 * dt));

            bool landed = airborne && action == "idle";
            airborne = action == "jump";
            landing = landed ? 1 : MoveTowards(landing, 0, 5.7f * dt);
            float compression = landing * landing;
            float tuck = airborne ? Ramp(.035f, .39f, p) * (1 - Ramp(.54f, .94f, p)) : 0;
            float rise = airborne ? Ramp(0, .12f, p) * (1 - Ramp(.14f, .39f, p)) : 0;
            float reach = airborne ? Ramp(.58f, .93f, p) : 0;
            float brake = dodging ? Ramp(0, .105f, p) * (1 - Ramp(.13f, .37f, p)) : 0;
            float dart = dodging ? Ramp(.035f, .26f, p) * (1 - Ramp(.55f, .97f, p)) : 0;
            float recover = dodging ? Ramp(.53f, .72f, p) * (1 - Ramp(.76f, 1, p)) : 0;
            float hurt = action == "hurt" ? Ramp(0, .13f, p) * (1 - Ramp(.19f, .95f, p)) : 0;
            float fall = action == "down" ? Ramp(.025f, .62f, p) : 0;
            stagger = Max(hurt, stagger * Exp(-15 * dt));
            float recoil = Max(stagger, Clamp01(flash * 1.17f)) * (1 - fall);
            guard = MoveTowards(guard, armed ? 1 : 0, 9 * dt);
            applause = MoveTowards(applause, action == "cheer" ? 1 : 0, dt * 6.4f);
            float cheer = applause * (.52f + .48f * Sin(clock * 8.5f));
            float breath = Sin(clock * 2.95f);
            talking = MoveTowards(talking, action == "talk" ? 1 : 0, dt * 6);
            float gesture = talking * (.68f + .32f * Sin(clock * 5.7f));
            float syllable = talking * Ramp(-.85f, -.34f, Sin(clock * 4.7f))
                * (.53f + .47f * Sin(clock * 23 + .8f * Sin(clock * 7)));

            Vector3 goal = targetWorld.HasValue ? Root.InverseTransformPoint(targetWorld.Value) : new Vector3(0, 1, 1.58f);
            var cut = new Cut(action, p, suit.Role, goal, striking);
            bool groundMotion = action is "idle" or "attack" or "reverse" or "thrust" or "counter" or "spin" or "talk";
            AdvanceStride(dt, speed, groundMotion);
            float run = Max(walking, .70f * pivot) * (1 - Max(Max(brake, Max(dart, recover)), Max(fall, recoil)))
                * (1 - .88f * cut.Power) * (airborne ? 0 : 1);
            float gait = -Sin(2 * PI * stride) * run;
            float shift = -Cos(2 * PI * stride) * run;
            float exertion = run * Clamp01(gaitSpeed / Footwork.DuelSpeed);
            float brace = bracing * (1 - cut.Power) * (1 - Max(dart, recoil));
            float effort = Max(run, brace) * (armed ? .68f : 1);
            float lowerTurn = legAngle * (1 - cut.Power) * (1 - Max(dart, recoil));
            var track = Quaternion.Euler(0, lowerTurn, 0);
            var travelAxis = Quaternion.Inverse(track) * course;
            float pace = gait * travelAxis.z;
            float idleShift = Sin(clock * 1.63f);
            float stance = guard * (1 - .67f * run) * (1 - fall);

            float y = HipHeight + .009f * breath - .038f * stance
                - run * (.025f + .018f * Cos(4 * PI * stride)) - .033f * exertion - .046f * brace
                - .073f * compression - .085f * brake - .126f * dart - .021f * recover - .067f * recoil
                - .306f * fall - .054f * cut.Load - cut.Drive * (.024f + .050f * cut.Extension)
                + .049f * cheer * cheer + .021f * rise - .021f * tuck;
            var hips = new Vector3(.022f * shift + .012f * idleShift * (1 - run)
                + .033f * cut.Side * cut.Load + .132f * fall, y, -.067f * recoil - .158f * fall);
            hips += cut.Axis * (cut.Drive * (.034f + .168f * cut.Extension) - .074f * cut.Load)
                + dodgeAxis * (.068f * dart - .040f * brake) + acceleration * (.043f * effort);
            float hipYaw = lowerTurn + 9 * pace + cut.Turn * .44f
                + cut.Spin + cut.Aim * .51f - 16 * dodgeAxis.x * dart + 23 * fall;
            Quaternion pelvis = Quaternion.Euler(0, hipYaw, 0);
            float pitch = 1.7f * breath + 12 * exertion * course.z + 11 * acceleration.z * effort
                + 34 * dart * dodgeAxis.z + 13 * dart + 15 * tuck - 10 * rise + 12 * compression
                - 24 * recoil - 70 * fall - 8 * cheer - 11 * cut.Load + (7 + 14 * cut.Extension) * cut.Drive;
            float twist = cut.Turn + cut.Spin + cut.Aim - 8 * pace + .35f * lowerTurn
                + lead * .36f * (1 - cut.Power) + 12 * recoil + 24 * fall;
            float roll = -bank * (4 + 5 * run) - 2.6f * shift - 8 * exertion * course.x
                - 8 * acceleration.x * effort - 38 * dart * dodgeAxis.x - 10 * dart + 14 * recoil + 30 * fall
                + 12 * cut.Side * cut.Load - 9 * cut.Side * cut.Drive;
            Quaternion coat = Quaternion.Euler(pitch, twist, roll);

            float look = targetWorld.HasValue && action != "cheer" ? Clamp(Atan2(goal.x, goal.z) * Rad2Deg, -53, 53)
                : lead + 4 * idleShift;
            neckYaw = MoveTowards(neckYaw, look, 505 * dt);
            float gaze = neckYaw;
            // Keep both ears and the near eye readable in the side-on duel camera.
            gaze += heading.x * (armed ? 16 : 20) * (1 - .75f * cut.Power);
            // The head leads the preparation, then follows the body through the turn.
            gaze = gaze * (1 - .82f * Abs(Sin(cut.Spin * .5f * Deg2Rad))) + cut.Spin
                + cut.Turn * .14f + bank * 3;
            Quaternion face = Quaternion.Euler(2 + pitch * .31f - 6 * cheer - 10 * recoil + 7 * hurt - 16 * fall
                + 5 * gesture * Sin(clock * 8) - 3 * syllable + 6 * cut.Load,
                gaze, 2.8f * Sin(clock * 2.15f + .6f) + roll * .39f + 9 * recoil
                + 6 * gesture * Sin(clock * 3) - 8 * cheer);
            if (carry > 0)
            {
                var hip = Joint(Bone.Hip);
                Quaternion oldPelvis = hip.localRotation;
                Quaternion oldCoat = oldPelvis * Joint(Bone.Coat).localRotation;
                hips = Vector3.Lerp(hips, hip.localPosition, carry);
                pelvis = Quaternion.Slerp(pelvis, oldPelvis, carry);
                coat = Quaternion.Slerp(coat, oldCoat, carry);
                face = Quaternion.Slerp(face, oldCoat * Joint(Bone.Head).localRotation, carry);
            }

            Vector3 footL = Foot(-1, stride, track, run, stance, cut, dart, brake, recover,
                rise, tuck, reach, recoil, fall, cheer, out Quaternion shoeL);
            Vector3 footR = Foot(1, Repeat(stride + .5f, 1), track, run, stance, cut, dart, brake, recover,
                rise, tuck, reach, recoil, fall, cheer, out Quaternion shoeR);
            leftFoot = carry > 0 ? Vector3.Lerp(footL, leftFoot, carry) : footL;
            rightFoot = carry > 0 ? Vector3.Lerp(footR, rightFoot, carry) : footR;
            Vector3 socketL = pelvis * new Vector3(-.136f * suit.Width, 0, 0);
            Vector3 socketR = -socketL;
            if (groundMotion)
            {
                if (cut.Power > 0)
                {
                    float limit = Min(HipLimit(hips + socketL, leftFoot), HipLimit(hips + socketR, rightFoot));
                    hips.y -= Clamp(hips.y - limit, 0, .04f) * cut.Power;
                }
                leftFoot = ReachableFoot(hips + socketL, leftFoot, pelvis, -1);
                rightFoot = ReachableFoot(hips + socketR, rightFoot, pelvis, 1);
                SeparateBoots(pelvis);
            }
            else
            {
                float limit = Min(HipLimit(hips + socketL, leftFoot), HipLimit(hips + socketR, rightFoot));
                hips.y = Min(hips.y, limit);
            }

            Joint(Bone.Hip).localPosition = hips;
            Joint(Bone.Hip).localRotation = pelvis;
            Joint(Bone.Coat).localRotation = Quaternion.Inverse(pelvis) * coat;
            Joint(Bone.Head).localRotation = Quaternion.Inverse(coat) * face;
            Legs(-1, leftFoot, shoeL, hips + socketL, pelvis);
            Legs(1, rightFoot, shoeR, hips + socketR, pelvis);

            Express(dt, cut, dart, rise, compression, recoil, fall, cheer, syllable);
            for (int side = -1; side <= 1; side += 2)
            {
                bool left = side < 0;
                float flick = Ramp(.90f, .998f, Cos(clock * 2.09f + 2.1f * side)) * Sin(clock * 24);
                var ear = Joint(left ? Bone.EarL : Bone.EarR);
                Quaternion ears = Quaternion.Euler(-9 * exertion + 5 * gait * side - 28 * dart - 27 * recoil
                    + 9 * rise - 11 * cut.Load - 14 * compression + 9 * cheer,
                    side * (2 + 4 * breath + 8 * flick) - 8 * bank,
                    side * (-3 * breath - 11 * flick - 20 * recoil - 16 * fall + 7 * cut.Load + 8 * cheer)
                    + 10 * syllable);
                ear.localRotation = Quaternion.Slerp(ear.localRotation, ears, 1 - Exp(-23 * dt));

                Vector3 shoulder = hips + coat * new Vector3(suit.Shoulder * side, .409f, 0);
                float swing = side * pace;
                var hand = new Vector3(side * (.084f + .016f * run) - .055f * gait * course.x,
                    -.421f + .113f * exertion + .081f * Max(0, swing) + .058f * brace,
                    .052f + swing * (.183f + .084f * exertion) - .104f * acceleration.z * effort);
                var ready = left ? new Vector3(-.149f, -.315f, -.043f - .103f * pace)
                    : new Vector3(.074f, -.218f + .018f * breath, .285f + .055f * pace);
                hand = Vector3.Lerp(hand, ready, guard);
                if (talking > 0 && side * heading.x >= 0)
                    hand = Vector3.Lerp(hand, new Vector3(side * .12f, -.03f, .35f), gesture);
                hand += new Vector3(.168f * side, .275f, -.14f * side) * tuck
                    + new Vector3(.079f * side, .183f, .19f) * rise
                    + new Vector3(.094f * side, .063f, .14f) * reach;
                hand = Vector3.Lerp(hand, new Vector3(.148f * side, -.131f, -.245f * side), Max(dart, .62f * brake));
                hand = Vector3.Lerp(hand, new Vector3(.299f * side, -.098f, .237f), recoil);
                hand = Vector3.Lerp(hand, new Vector3(.256f * side, -.109f, .226f), fall);
                if (applause > 0)
                    hand = Vector3.Lerp(hand, new Vector3(side * (.319f - .089f * cheer),
                        .235f + .147f * cheer + .032f * side * Sin(clock * 8.5f + .8f), .116f), applause);
                hand = coat * hand;
                if (striking) hand = cut.Swing(shoulder, hand, coat, side);
                if (carry > 0) hand = Vector3.Lerp(hand, left ? leftHand : rightHand, carry);
                if (left) leftHand = hand;
                else rightHand = hand;

                Bone sleeve = left ? Bone.SleeveL : Bone.SleeveR;
                Quaternion cuff = Bend(sleeve, coat, hand, coat * new Vector3(.76f * side, -.67f, -.76f), Arm);
                if (!left && armed)
                {
                    Vector3 grip = Root.InverseTransformPoint(weapon.position);
                    Quaternion sword = cut.Blade(grip, breath, dart, recoil, fall, cheer, suit.Point);
                    lastSword = carry > 0 && weapon.gameObject.activeSelf
                        ? Quaternion.Slerp(sword, lastSword, carry) : sword;
                    weapon.localRotation = Quaternion.Inverse(cuff) * lastSword;
                }
            }

            if (suit.Role == Cat.Cupcake)
            {
                var jewel = Joint(Bone.Pendant);
                var swing = Quaternion.Euler(24 * acceleration.z + 6 * gait, 0, -18 * acceleration.x + 6 * breath);
                var upright = Quaternion.Inverse(face * Joint(Bone.EarL).localRotation) * swing;
                jewel.localRotation = Quaternion.Slerp(jewel.localRotation, upright, 1 - Exp(-13 * dt));
            }
            Flow(dt, breath, gait, exertion + .79f * dart + .32f * tuck, cut, recoil, fall);
            if (weapon.gameObject.activeSelf != armed) weapon.gameObject.SetActive(armed);
        }

        void Express(float dt, Cut cut, float dart, float rise, float compression, float recoil,
            float fall, float cheer, float syllable)
        {
            float focus = Max(.28f * guard, Max(cut.Power, dart)) * (1 - Max(fall, applause));
            float joy = Ramp(.56f, .89f, cheer);
            float blink = Abs(Repeat(clock + .11f, 3.65f) - 1.825f);
            float close = (1 - Ramp(.018f, .098f, blink)) * (1 - focus);
            close = Max(close, Max(fall, Max(joy, Ramp(.32f, .88f, recoil))));
            float lid = (1 - .42f * focus - .32f * compression + .11f * rise) * (1 - close);
            // A curved, inked lid replaces the iris on the last frames of a blink.
            Joint(Bone.Lids).localPosition = Vector3.back * (.046f * (1 - Ramp(.58f, .87f, close)));

            float jaw = Max(syllable, Max(.66f * applause + .34f * cheer, .59f * cut.Drive));
            jaw = Max(jaw, Max(.55f * recoil, .32f * rise)) * (1 - fall);
            if (suit.Smiling) jaw = Max(jaw, .84f * (1 - talking));
            var mouth = Joint(Bone.Mouth);
            mouth.localScale = new Vector3(.78f + .22f * jaw, Max(.02f, jaw), 1);
            mouth.localPosition = suit.Rig[(int)Bone.Mouth].Offset - Vector3.forward * (.047f * (1 - Ramp(0, .47f, jaw)));
            Joint(Bone.Chin).localPosition = Vector3.down * (.035f * jaw);

            float ease = 1 - Exp(-32 * dt);
            float width = 1.29f - .66f * focus + .31f * rise + .18f * talking;
            float browLift = .022f * (rise + cheer) + .028f * recoil - .037f * focus + .012f * talking + .01f * syllable;
            float accent = .013f * talking * Sin(clock * 4);
            for (int side = -1; side <= 1; side += 2)
            {
                bool left = side < 0;
                var browId = left ? Bone.BrowL : Bone.BrowR;
                var brow = Joint(browId);
                float lift = browLift + side * accent;
                float tilt = side * (25 * focus - 18 * recoil - 10 * fall - 9 * cheer);
                // Move and rotate along the rounded forehead instead of lifting the brow off the face.
                var axis = new Vector3(side * .36f, .53f, 1).normalized;
                var pos = suit.Rig[(int)browId].Offset + new Vector3(0, lift, -.56f * lift);
                brow.SetLocalPositionAndRotation(Vector3.Lerp(brow.localPosition, pos, ease),
                    Quaternion.Slerp(brow.localRotation, Quaternion.AngleAxis(tilt, axis), ease));

                if (left && suit.Role == Cat.Bruma) continue;
                var eye = Joint(left ? Bone.EyeL : Bone.EyeR);
                eye.localScale = new Vector3(1, Max(.04f, lid), 1);
                // Keep the upper liner above the curved cheek as the eyes narrow.
                eye.localPosition = new Vector3(0, .032f, .034f * (1 - lid) - .076f * Ramp(.68f, .92f, close));
                var pupil = Joint(left ? Bone.PupilL : Bone.PupilR);
                pupil.localScale = new Vector3(Lerp(pupil.localScale.x, width, ease), 1, 1);
            }
        }

        Vector3 Foot(int side, float cycle, Quaternion track, float run, float stance, Cut cut, float dart, float brake,
            float recover, float rise, float tuck, float reach, float recoil, float fall, float cheer, out Quaternion shoe)
        {
            // Zero phase is mid-stance, when the pelvis passes over the supporting ankle.
            float t = Repeat(cycle + supportTime * .5f, 1);
            float swing = Clamp01((t - supportTime) / (1 - supportTime));
            float lift = Max(0, Sin(PI * swing));
            // Match ground speed on either side of contact. Roll through the toe,
            // take the boot under the body, then open the knee for the next step.
            float endSpeed = (1 - supportTime) / (PI * supportTime);
            float travel = t < supportTime ? 1 - 2 * t / supportTime
                : -Cos(PI * swing) - Lerp(endSpeed, .19f, Ramp(0, .12f, Min(swing, 1 - swing))) * Sin(2 * PI * swing);
            float toe = lift * Lerp(36, -17, Ramp(.22f, .77f, swing)) * run;
            float riseHeight = (.066f + .048f * Clamp01(gaitSpeed / 4)) * lift * run
                + cut.Pivot * (side > 0 ? .082f : .011f);
            float dodgeLead = side * (.103f * dodgeAxis.x + .117f * dodgeAxis.z);
            float step = cut.Step * (side < 0 ? -.061f : .135f + .083f * cut.Extension);
            float width = .148f * suit.Width + .018f + .026f * brake + .036f * fall;
            width += .032f * run * Abs(course.x);
            var foot = new Vector3(side * width,
                Ankle + riseHeight + tuck * (side < 0 ? .156f : .096f) + .026f * cheer * cheer,
                side * (.019f + .088f * stance) + side * .105f * tuck + .138f * fall + .049f * reach);
            foot = track * foot + course * (swingWidth * travel * run)
                + dodgeAxis * (dodgeLead * (dart + .55f * recover) - .044f * brake);
            foot.y += .126f * dart * Ramp(.01f, .16f, -dodgeLead) + side * .020f * rise;
            foot.z -= recoil * (side < 0 ? .076f : .017f);
            float turn = cut.FootYaw + cut.Aim * .43f;
            foot = Quaternion.Euler(0, turn, 0) * foot + cut.Axis * step;
            float toeAngle = toe + tuck * (14 - 19 * side) + rise * (10 + 7 * side) - 10 * reach
                + 16 * dart * Ramp(.01f, .14f, -dodgeLead) - 15 * fall;
            // Offset the ankle for the toe or heel below the neutral sole when the boot tilts.
            foot.y += (Max(0, toeAngle) * .200f - Min(0, toeAngle) * .102f) * Deg2Rad * (1 - fall);
            shoe = track * Quaternion.Euler(toeAngle, (8 - 4 * run) * side + turn, 8 * fall);
            ref Support support = ref (side < 0 ? ref leftSupport : ref rightSupport);
            bool plant = t < supportTime && run > .22f && cut.Power < .08f && !airborne && lastAction != "dodge";
            Plant(ref support, ref foot, ref shoe, plant, Ramp(.22f, .68f, run), swing);
            return foot;
        }

        static float HipLimit(Vector3 socket, Vector3 foot)
        {
            float x = socket.x - foot.x, z = socket.z - foot.z;
            const float length = 2 * Leg - .005f;
            return foot.y + Sqrt(Max(.020f, length * length - x * x - z * z));
        }

        void Legs(int side, Vector3 foot, Quaternion shoe, Vector3 socket, Quaternion pelvis)
        {
            Bone thigh = side < 0 ? Bone.ThighL : Bone.ThighR;
            Quaternion shin = Bend(thigh, pelvis, foot - socket, pelvis * new Vector3(.31f * side, 0, 1), Leg);
            Joint(side < 0 ? Bone.BootL : Bone.BootR).localRotation = Quaternion.Inverse(shin) * shoe;
        }

        Quaternion Bend(Bone first, Quaternion parent, Vector3 reach, Vector3 pole, float length)
        {
            float distance = reach.magnitude;
            Vector3 direct = distance > .0001f ? reach / distance : Vector3.down;
            float half = Min(length, distance * .5f);
            Vector3 bend = Vector3.ProjectOnPlane(pole, direct).normalized * Sqrt(Max(0, length * length - half * half));
            var upper = Quaternion.FromToRotation(Vector3.down, direct * half + bend);
            var lower = Quaternion.FromToRotation(Vector3.down, direct * half - bend);
            Joint(first).localRotation = Quaternion.Inverse(parent) * upper;
            bones[(int)first + 1].localRotation = Quaternion.Inverse(upper) * lower;
            return lower;
        }

        void Flow(float dt, float breath, float gait, float rush, Cut cut, float recoil, float fall)
        {
            float motion = rush + .57f * cut.Drive - .28f * recoil - .58f * bracing;
            float turn = bank + .026f * cut.Turn + .44f * dodgeAxis.x * rush;
            tailDrag = Lerp(tailDrag, motion, 1 - Exp(-15 * dt));
            tailTurn = Lerp(tailTurn, turn, 1 - Exp(-11 * dt));
            scarfDrag = Lerp(scarfDrag, tailDrag, 1 - Exp(-11 * dt));
            scarfTurn = Lerp(scarfTurn, tailTurn, 1 - Exp(-8 * dt));
            float t = clock * 3.52f;
            Joint(Bone.Tail).localRotation = Quaternion.Euler(6 * breath - 18 * tailDrag + 8 * recoil - 9 * fall,
                13 * Sin(t) - 19 * tailTurn - 8 * gait + 28 * fall, 5 * gait);
            Joint(Bone.Bend).localRotation = Quaternion.Euler(12 * Sin(t - .82f) - 16 * scarfDrag,
                15 * Cos(t - .55f) - 10 * scarfTurn, 14 * Sin(t - .94f) - 10 * recoil);
            Joint(Bone.Curl).localRotation = Quaternion.Euler(15 * Sin(t - 1.62f) + 9 * tailDrag,
                17 * Cos(t - 1.12f) - 13 * scarfTurn, 19 * Cos(t - 1.45f));
            float wave = clock * 5.9f;
            Joint(Bone.Knot).localRotation = Quaternion.Euler(5 * Sin(wave) + 13 * tailDrag + 70 * fall,
                -16 * tailTurn + 8 * gait, 5 * breath);
            Joint(Bone.Scarf).localRotation = Quaternion.Euler(9 * Sin(wave - .87f) + 14 * scarfDrag,
                9 * Cos(t) - 13 * scarfTurn, 8 * gait);
            Joint(Bone.Fringe).localRotation = Quaternion.Euler(12 * Sin(wave - 1.66f) + 9 * scarfDrag,
                12 * Cos(t - .8f) - 13 * scarfTurn, 11 * breath);
        }

        static float Ramp(float a, float b, float value)
        {
            float t = Clamp01((value - a) / (b - a));
            return t * t * (3 - 2 * t);
        }

        readonly struct Cut
        {
            public readonly float Side, Power, Load, Drive, Turn, Spin, Aim, Extension, Step, FootYaw, Pivot;
            public readonly Vector3 Axis;
            readonly float wind, release, follow, settle, windYaw, windPitch, endYaw, endPitch, bladeTurn;
            readonly Vector3 target;
            readonly bool thrust, whirl;

            public Cut(string action, float p, Cat role, Vector3 goal, bool striking)
            {
                this = default;
                Axis = Vector3.forward;
                if (!striking) return;
                thrust = action == "thrust";
                whirl = action == "spin";
                Side = action is "reverse" or "counter" ? -1 : 1;
                (windYaw, windPitch, endYaw, endPitch) = action switch
                {
                    "reverse" => (-65, 54, 107, -20),
                    "counter" => (-28, 74, 80, -29),
                    "thrust" => (2, 5, -8, -6),
                    "spin" => (91, 20, 0, 0),
                    _ => (82, 65, -101, -20)
                };
                // Duel's warning reaches .38 and the strike resolves at .42 for every pattern.
                wind = Ramp(0, whirl ? .217f : .246f, p);
                release = Ramp(thrust ? .343f : .320f, .42f, p);
                follow = Ramp(thrust ? .467f : .42f, thrust ? .656f : .598f, p);
                settle = Ramp(whirl ? .69f : .62f, 1, p);
                Power = wind * (1 - settle);
                Load = Power * (1 - release);
                Drive = release * (1 - Ramp(thrust ? .49f : .44f, .90f, p));
                Step = Ramp(.253f, .42f, p) * (1 - Ramp(.59f, .98f, p)) * (thrust ? 1 : .7f);
                Turn = (thrust ? -24 : 37 * Side) * Load
                    - (thrust ? -16 : Side * 38) * follow * (1 - settle) - 23 * Side * release * (1 - follow);
                Spin = whirl ? -360 * Ramp(.22f, .67f, p) : 0;
                FootYaw = whirl ? -360 * Ramp(.28f, .65f, p) : Turn * .27f;
                Pivot = whirl ? Ramp(.22f, .34f, p) * (1 - Ramp(.46f, .65f, p)) : 0;
                bladeTurn = whirl ? -360 * Ramp(.42f, .689f, p) : 0;
                float limit = whirl ? 180 : thrust ? (role == Cat.Bento ? 27 : 44) : Side < 0 ? 115 : 75;
                float distance = new Vector2(goal.x, goal.z).magnitude;
                float angle = Clamp(Atan2(goal.x, goal.z) * Rad2Deg, -limit, limit);
                Aim = angle * Ramp(.13f, .42f, p) * (1 - settle);
                Axis = Quaternion.Euler(0, Aim, 0) * Vector3.forward;
                target = Axis * Max(.55f, distance) + Vector3.up * Clamp(goal.y, .86f, 1.08f);
                Extension = Ramp(.87f, 1.94f, distance);
            }

            public Vector3 Swing(Vector3 shoulder, Vector3 rest, Quaternion coat, int side)
            {
                Vector3 draw = thrust ? new(-.032f, -.183f, .159f)
                    : new(.228f * Side, .055f, .185f);
                Vector3 arc = thrust ? new(.032f, -.186f, .372f)
                    : new(-.325f * Side, -.205f, .16f);
                if (side < 0)
                {
                    draw = new Vector3(-.157f, -.231f + .074f * Load, .193f);
                    arc = new Vector3(-.219f, -.161f, -.321f);
                }
                Vector3 pulled = Vector3.Lerp(rest, coat * draw, wind);
                Vector3 hand = Axis * (.285f + .755f * Extension)
                    + Vector3.up * (.880f + .071f * Extension) + Vector3.Cross(Vector3.up, Axis) * .135f;
                Vector3 impact = side > 0 ? hand - shoulder : coat * arc;
                Vector3 slash = Vector3.Lerp(pulled, impact, release);
                return Vector3.Lerp(Vector3.Lerp(slash, coat * arc, follow), rest, settle);
            }

            public Quaternion Blade(Vector3 grip, float breath, float dart, float recoil, float fall, float cheer, Vector3 point)
            {
                float yaw = 21 + 4 * breath + 87 * dart + 48 * recoil + 36 * fall;
                float pitch = 43 + 3 * breath - 45 * dart + 14 * recoil - 49 * fall + 15 * cheer;
                Quaternion guard = Quaternion.Euler(-pitch, yaw, 80);
                if (wind == 0) return guard;
                var raised = Quaternion.Euler(-windPitch, Spin + Aim + windYaw, 71 * Side);
                var blade = Quaternion.Slerp(guard, raised, wind);
                if (release > 0)
                {
                    Vector3 aim = target - grip;
                    if (aim.sqrMagnitude < .0001f) aim = Axis;
                    var strike = Quaternion.LookRotation(aim) * Quaternion.Euler(0, 0, 78 * Side)
                        * Quaternion.Inverse(Quaternion.LookRotation(point));
                    blade = Quaternion.Slerp(blade, strike, release);
                    if (whirl)
                        blade = Quaternion.AngleAxis(bladeTurn, Vector3.up) * blade;
                    else
                        blade = Quaternion.Slerp(blade, Quaternion.Euler(-endPitch, Aim + endYaw, 55 * Side), follow);
                }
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
            readonly float ribbon, cheek, cheekFlare;
            bool Sailor => Role is Cat.Tito or Cat.Pingo or Cat.Sailor;
            bool Officer => Role is Cat.Cupcake or Cat.Bento or Cat.Bruma;
            bool Tabby => Role is Cat.Tito or Cat.Pingo or Cat.Balu or Cat.Farofa or Cat.Ginger or Cat.Beanie;
            bool Beard => Role is Cat.Bruma or Cat.Bento;
            public bool Smiling => Role is Cat.Tito or Cat.Pingo or Cat.Ginger or Cat.Beanie or Cat.Snow;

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
                    _ => ("Cupcake", 0xFFF9F2, 0xBE885C, 0x4A302E, 0x233E64, 0xED9E3D, 0x0DBFB7, 0x522F41, 0x319CFA, 1f)
                };
                var (name, a, b, c, d, e, f, h, i, width) = look;
                Name = name; Width = width;
                (fur, marking, dark, coat, lining, sash, boots, iris) =
                    (C((uint)a), C((uint)b), C((uint)c), C((uint)d), C((uint)e), C((uint)f), C((uint)h), C((uint)i));
                Shoulder = .265f * Width;
                cheek = .398f + .127f * (Width - 1);
                cheekFlare = role switch
                {
                    Cat.Cupcake => .09f, Cat.Bruma => .065f, Cat.Lila => .045f,
                    Cat.Balu => .16f, Cat.Bento => .13f, _ => .06f
                };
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
                    Add(l ? Bone.BrowL : Bone.BrowR, l ? "Left brow" : "Right brow", Bone.Head, Front(side * .15f, .137f));
                    Add(l ? Bone.PupilL : Bone.PupilR, l ? "Left pupil" : "Right pupil",
                        l ? Bone.EyeL : Bone.EyeR, new(side * .136f, 0, 0));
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
                Add(Bone.Lids, "Closed lids", Bone.Head, Vector3.zero);
                Add(Bone.Mouth, "Mouth", Bone.Head, new(0, -.122f, .337f));
                Add(Bone.Chin, "Chin", Bone.Head, Vector3.zero);
                Add(Bone.Pendant, "Pendant", Bone.EarL, new(-.201f, .066f, -.036f));
            }

            void Jacket(Geometry g)
            {
                g.Attach(Bone.Coat);
                float w = Width;
                var thread = Officer ? Gold : lining;
                var seam = Tone(coat, .75f);
                var vest = Sailor ? Ivory : Role == Cat.Balu ? Tone(lining, .91f) : coat;
                var belt = Tone(boots, .83f);
                float skirt = Role switch { Cat.Bento => .313f, Cat.Cupcake => .292f, Cat.Lila => .252f, _ => .282f };
                float waist = Role == Cat.Lila ? .219f : .238f;
                g.Profile(20,
                    new(-.064f, .207f * w, .151f, seam, -.017f),
                    new(-.049f, skirt * w, .175f, seam, -.019f),
                    new(-.033f, skirt * w, .178f, thread, -.017f),
                    new(-.018f, (skirt - .004f) * w, .176f, coat, -.015f),
                    new(.09f, waist * w, .167f, coat),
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
                        var fold = new Vector3(.067f * x, .327f, .213f);
                        g.Quad(a, b, c, fold, new Vector3(side * .26f, .09f, 1).normalized, Tone(coat, 1.3f));
                        g.Bar(a, b, .011f, thread);
                        g.Bar(b, c, .011f, thread);
                        g.Curve(c, new(.048f * x, .399f, .212f), fold, .01f, .003f, thread, .63f);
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
                if (Role is Cat.Bruma or Cat.Bento or Cat.Lila)
                    StandingCollar(g, thread);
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

            void StandingCollar(Geometry g, Color32 braid)
            {
                const int sections = 18;
                float high = Role == Cat.Bento ? .625f : .585f;
                float width = Role == Cat.Bento ? .294f : .264f;
                for (int side = -1; side <= 1; side += 2)
                {
                    int start = g.Count;
                    for (int i = 0; i <= sections; ++i)
                    {
                        float a = Lerp(.68f, 2 * PI - .68f, i / (float)sections);
                        float x = Sin(a), z = Cos(a);
                        float y = high - .055f * Max(0, z);
                        var normal = new Vector3(x, -.19f, z).normalized * side;
                        float shell = .004f * side;
                        g.Add(new(x * (.207f + shell), .426f, z * (.189f + shell)), normal, Tone(coat, .76f));
                        g.Add(new(x * (width + shell - .006f), y - .024f, z * (.249f + shell)), normal, Tone(coat, 1.21f));
                        g.Add(new(x * (width + shell), y - .013f, z * (.251f + shell)), normal, Tone(braid, .82f));
                        g.Add(new(x * (width + shell), y, z * (.252f + shell)), normal, braid);
                    }
                    g.Join(start, sections + 1, 4, false);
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
                    bool captain = Role == Cat.Bento;
                    var pad = captain ? Gold : Tone(coat, 1.3f);
                    float cap = captain ? 1.18f : 1.06f;
                    float offset = (captain ? .024f : .014f) * side;
                    g.Profile(14, new(-.077f, .126f * w, .129f, Tone(braid, .71f), 0, offset, .25f * side),
                        new(-.058f, .131f * w * cap, .135f, braid, 0, offset, .23f * side),
                        new(-.035f, .131f * w * cap, .135f, pad, 0, offset, .22f * side),
                        new(.029f, .12f * w * cap, .124f, pad, 0, offset, .15f * side),
                        new(.071f, .079f, .078f, pad),
                        new(.081f, .02f, .02f, pad));
                    if (captain)
                        for (int k = -3; k <= 3; ++k)
                        {
                            float a = k * .435f;
                            Vector3 edge = new(.166f * Cos(a) * side, -.025f, .128f * Sin(a));
                            g.Curve(edge, edge + new Vector3(.018f * side, -.057f, 0),
                                edge + new Vector3(.003f * side, -.107f, -.007f), .016f, .007f,
                                k % 2 == 0 ? Gold : Brass, .9f, 4, 5);
                        }
                    else
                        g.Diamond(new(0, -.016f, .14f), .023f, .036f, Gold);
                }
                g.Attach(side < 0 ? Bone.CuffL : Bone.CuffR);
                g.Profile(12, new(-.174f, .076f, .073f, boots), new(-.156f, .101f, .096f, braid),
                    new(-.14f, .106f, .101f, braid), new(-.126f, .106f, .103f, boots),
                    new(-.067f, .096f, .094f, Tone(boots, 1.17f)), new(-.052f, .093f, .092f, braid),
                    new(-.044f, .086f, .087f, boots));
                var paw = Tabby ? marking : Role == Cat.Cupcake ? fur : Role == Cat.Lila ? Cream : Ivory;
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
                float toe = Role is Cat.Cupcake or Cat.Lila ? .91f : 1;
                g.Profile(16, new(-Ankle, .102f * w, .147f, InkDark, .056f),
                    new(-.094f, .117f * w * toe, .177f, InkDark, .061f),
                    new(-.078f, .12f * w * toe, .183f, Tone(boots, .84f), .063f),
                    new(-.061f, .117f * w * toe, .178f, boots, .065f),
                    new(-.019f, .112f * w * toe, .169f, boots, .063f),
                    new(.008f, .101f * w, .147f, Tone(boots, 1.27f), .055f),
                    new(.04f, .086f * w, .111f, boots, .022f),
                    new(.078f, .076f * w, .082f, boots));
            }

            float Ruff(float y) => Exp(-Pow((y + .107f) / .141f, 2));

            float Radius(float y) => cheek * (1 - .105f * y - 1.31f * y * y + cheekFlare * Ruff(y));
            Vector3 Front(float x, float y, float raise = 0)
            {
                float u = x / Radius(y), v = (y + .012f) / .315f;
                return new Vector3(x, y, .012f + .327f * Sqrt(Max(0, 1 - u * u - v * v)) + raise);
            }

            Color32 Fur(Vector3 p, float a)
            {
                if (Role == Cat.Cupcake)
                {
                    if (p.z <= 0) return fur;
                    // A small, off-centre patch on her right, above the eye.
                    float u = (p.x - .074f - .13f * (p.y - .215f)) / .041f;
                    float v = (p.y - .215f) / .056f;
                    return Color32.Lerp(marking, fur, InverseLerp(.48f, 1.48f, u * u + v * v));
                }
                float y = p.y + .012f * Sin(13 * a + .35f) + .008f * Cos(19 * a);
                float x = Abs(p.x);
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
                int sides = Role == Cat.Cupcake ? 80 : 48;
                int rows = Role == Cat.Cupcake ? 32 : 22;
                int start = g.Count;
                for (int k = 0; k <= rows; ++k)
                {
                    float t = PI * (k / (float)rows - .5f);
                    float y = .315f * Sin(t) - .012f;
                    float width = Radius(y);
                    float slope = cheek * (-.105f - 2.62f * y - 2 * (y + .107f) / (.141f * .141f) * cheekFlare * Ruff(y));
                    float rise = .315f * Cos(t);
                    for (int j = 0; j < sides; ++j)
                    {
                        float a = 2 * PI * j / sides;
                        float s = Sin(a), c = Cos(a);
                        Vector3 p = new(width * Cos(t) * s, y, .012f + .327f * Cos(t) * c);
                        Vector3 normal = new(.327f * rise * s,
                            .327f * (width * Sin(t) - slope * rise * Cos(t) * s * s), width * rise * c);
                        var pigment = Fur(p, a);
                        g.Add(p, normal.normalized, y < -.21f ? Tone(pigment, .93f) : pigment);
                    }
                }
                g.Join(start, rows + 1, sides, true);
                for (int side = -1; side <= 1; side += 2)
                {
                    CheekRuff(g, side);
                    if (Tabby || Role == Cat.Bruma)
                    {
                        for (int j = 0; j < 2; ++j)
                        {
                            float h = .026f - j * .059f;
                            g.Curve(new(.383f * side, h, .073f), new(.355f * side, h - .029f, .209f),
                                Front((.267f - .018f * j) * side, h - .04f, .005f), .033f, .001f, dark, .65f);
                        }
                    }
                    if (Role != Cat.Bento && Role != Cat.Cupcake)
                    {
                        g.Curve(Front(.117f * side, .264f), Front(.097f * side, .219f, .042f),
                            Front(.061f * side, .151f, .006f), .027f, .001f, dark, .52f);
                    }
                    var bone = side < 0 ? Bone.BrowL : Bone.BrowR;
                    g.Attach(bone);
                    Vector3 Brow(float x, float y, float z) => Front(x * side, y, z) - Rig[(int)bone].Offset;
                    if (Beard || Role == Cat.Lila)
                    {
                        var brow = Beard ? Ivory : dark;
                        g.Curve(Brow(.07f, .108f, .01f), Brow(.147f, .202f, .06f),
                            Brow(.244f, .133f, .01f), .021f, .003f, brow, .68f);
                    }
                    else
                    {
                        var brow = Role == Cat.Cupcake ? Color32.Lerp(fur, dark, .62f) : Tone(fur, .66f);
                        g.Curve(Brow(.084f, .136f, .009f), Brow(.13f, .177f, .024f),
                            Brow(.215f, .142f, .006f), .014f, .004f, brow, .49f);
                    }
                    g.Attach(Bone.Head);
                }
                if (Role is Cat.Cupcake or Cat.Bruma or Cat.Lila or Cat.Tito or Cat.Bento or Cat.Ginger or Cat.Snow)
                {
                    var forelock = Role == Cat.Bruma ? marking : fur;
                    for (int k = 0; k < 3; ++k)
                    {
                        float x = .065f * (k - 1);
                        float sweep = Role == Cat.Cupcake ? .067f : .107f;
                        g.Curve(new(x, .243f, .082f), new(x - .032f, .328f, .09f),
                            new(x - sweep, .357f - .037f * Abs(k - 1), .048f),
                            .048f, .001f, k == 0 ? forelock : fur, .69f, 6, 8);
                    }
                }
                Muzzle(g);
                Millinery(g);
            }

            void CheekRuff(Geometry g, int side)
            {
                float flare = Role switch
                {
                    Cat.Cupcake => .104f, Cat.Bruma => .13f, Cat.Lila => .112f,
                    Cat.Balu => .077f, Cat.Bento => .109f, _ => .072f
                };
                float fall = Role is Cat.Balu or Cat.Bento or Cat.Bruma ? .045f : 0;
                for (int k = 0; k < 3; ++k)
                {
                    float y = -.024f - .065f * k;
                    float width = Radius(y);
                    float reach = flare * (1 - .165f * k);
                    var color = k == 2 && Role != Cat.Cupcake && Role != Cat.Bento ? marking : fur;
                    g.Curve(new((width - .14f) * side, y + .012f, .126f),
                        new((width + .033f) * side, y - .042f - fall * .6f, .146f - .027f * k),
                        new((width + reach) * side, y + .036f - .042f * k - fall, .017f - .021f * k),
                        .086f - .012f * k, .001f, color, .72f, 7, 8);
                }
            }

            void Muzzle(Geometry g)
            {
                var white = Role == Cat.Cupcake ? fur : Role is Cat.Bento or Cat.Bruma ? Ivory : C(0xFFE6C6);
                var lip = C(0x713046);
                float jaw = Role is Cat.Balu or Cat.Bento ? 1.16f : Role == Cat.Lila ? .88f : 1;
                g.Attach(Bone.Mouth);
                g.Blob(new(0, -.032f, 0), .099f, .074f, .027f, lip, 0, 16);
                g.Blob(new(0, -.061f, .021f), .058f, .027f, .009f, C(0xEF806E));
                for (int side = -1; side <= 1; side += 2)
                    g.Curve(new(.06f * side, -.014f, .032f), new(.059f * side, -.027f, .033f),
                        new(.053f * side, -.042f, .029f), .011f, .001f, Ivory);
                g.Attach(Bone.Chin);
                g.Blob(new(0, -.177f, .262f), .146f * jaw, .093f * jaw, .088f, white, 0, 14);
                if (Role == Cat.Bruma)
                {
                    g.Curve(new(0, -.182f, .237f), new(0, -.299f, .291f),
                        new(-.025f, -.377f, .241f), .079f, .002f, white, .63f, 7, 10);
                    g.Curve(new(.032f, -.174f, .262f), new(.092f, -.283f, .28f),
                        new(.064f, -.334f, .226f), .05f, .002f, white, .63f);
                }
                g.Attach(Bone.Head);
                for (int side = -1; side <= 1; side += 2)
                {
                    float pad = Role == Cat.Balu ? 1.16f : Role == Cat.Lila ? .91f : 1;
                    g.Blob(new(.074f * side, -.099f, .306f), .128f * pad, .084f, .071f, white, -9 * side, 16);
                    if (Role == Cat.Bento)
                        g.Curve(new(.034f * side, -.094f, .335f), new(.154f * side, -.171f, .381f),
                            new(.258f * side, -.071f, .285f), .069f, .002f, white, .77f, 9, 10);
                    g.Curve(new(0, -.111f, .376f), new(.059f * side, -.165f, .38f),
                        new(.116f * side, -.118f, .365f), .0065f, .004f, lip, .7f, 9);
                    for (int j = 0; j < 3; ++j)
                    {
                        Vector3 root = new((.116f + .012f * (j % 2)) * side, -.071f - .022f * j, .369f - .004f * j);
                        g.Blob(root, .008f, .006f, .004f, C(0xAB6D52), 0, 6);
                        g.Curve(root + Vector3.right * side * .009f,
                            new(.309f * side, -.036f - .044f * j, .391f - .015f * j),
                            new((.511f - .033f * j) * side, -.015f - .096f * j, .222f - .013f * j),
                            .0048f, .0012f, Ivory, 1, 7, 4);
                    }
                }
                g.Bar(new(0, -.069f, .38f), new(0, -.114f, .376f), .0056f, lip);
                bool darkNose = Role == Cat.Cupcake;
                g.Profile(12, new(-.082f, .006f, .005f, darkNose ? InkDark : lip, .382f),
                    new(-.047f, .044f, .017f, darkNose ? Tone(dark, .7f) : C(0xB04C4D), .382f),
                    new(-.036f, .042f, .019f, darkNose ? dark : C(0xE9886B), .379f),
                    new(-.028f, .024f, .012f, darkNose ? Tone(dark, 1.5f) : C(0xFFAD88), .377f));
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
                g.Attach(Bone.Lids);
                g.Curve(Front(.049f * side, .017f, .01f), Front(.146f * side, .096f, .049f),
                    Front(.267f * side, .025f, .01f), .012f, .006f, InkDark, .67f, 10);
                g.Attach(side < 0 ? Bone.EyeL : Bone.EyeR);
                const float halfWidth = .108f;
                float upper = Role switch { Cat.Cupcake => .086f, Cat.Lila => .052f, Cat.Balu => .046f, _ => Beard ? .05f : .081f };
                float lower = Beard || Role == Cat.Balu ? .035f : .048f;
                float angle = Role == Cat.Lila ? .038f : Beard || Role == Cat.Balu ? .024f : .019f;
                float Base(float x) => .032f + (x - .153f) / halfWidth * angle;
                float Arc(float x) => Pow(Max(0, 1 - Pow((x - .153f) / halfWidth, 2)), .62f);
                Vector3 origin = Vector3.up * .032f;
                Vector3 At(float x, float y, float depth) => Front(x * side, y, depth) - origin;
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
                float lash = Role == Cat.Lila ? .318f : .293f;
                Band(.229f, lash, 10, .016f, liner, liner, x =>
                {
                    float t = (x - .229f) / (lash - .229f);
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
                var reflection = Role == Cat.Cupcake ? C(0xB1F5FF) : Glint;
                Disk(.139f, ey, .062f, .073f, .017f, Color32.Lerp(iris, reflection, .53f), Tone(iris, .56f));
                Disk(.136f + .019f * side, ey + .027f, .015f, .016f, .029f, Ivory, C(0xFFFFFF));
                Disk(.136f - .029f * side, ey - .018f, .007f, .007f, .029f, Ivory, reflection);
                var pupil = side < 0 ? Bone.PupilL : Bone.PupilR;
                g.Attach(pupil);
                origin += Rig[(int)pupil].Offset;
                Disk(.136f, ey + .009f, Beard ? .014f : .02f, .049f, .023f, InkDark, C(0x130F1B));
            }

            void Ear(Geometry g, int side)
            {
                g.Attach(side < 0 ? Bone.EarL : Bone.EarR);
                bool darkEar = Role is Cat.Cupcake or Cat.Sailor || Role == Cat.Patch && side > 0;
                var shell = darkEar ? dark : fur;
                var edge = Tone(shell, .72f);
                var rose = Beard ? C(0xCA8983) : C(0xF6927E);
                var (height, breadth, rake) = Role switch
                {
                    Cat.Cupcake => (.456f, .151f, .112f),
                    Cat.Bruma => (.421f, .156f, .109f),
                    Cat.Lila => (.445f, .132f, .143f),
                    Cat.Balu => (.327f, .167f, .128f),
                    Cat.Bento => (.396f, .173f, .108f),
                    _ => (.408f, .16f, .103f)
                };
                Vector3 EarPoint(float t, float a)
                {
                    float u = Sin(a), z = Cos(a);
                    float width = breadth * Pow(1 - t, .8f) + .001f;
                    float cavity = .078f * Sin(PI * t) * Pow(Max(0, z), 5);
                    return new Vector3(side * (rake * t + .019f * Sin(t * PI) + width * u),
                        -.021f + height * t + .047f * u * (1 - t),
                        .019f - .039f * t + (.13f * (1 - t) + .001f) * z - .44f * width * u - cavity);
                }

                const int rows = 14, cols = 16;
                int start = g.Count;
                for (int k = 0; k <= rows; ++k)
                {
                    float t = k / (float)rows;
                    for (int j = 0; j < cols; ++j)
                    {
                        float a = 2 * PI * j / cols;
                        float cavity = Ramp(darkEar ? .5f : .34f, .9f, Cos(a))
                            * Ramp(.13f, .33f, t) * (1 - Ramp(.84f, .98f, t));
                        var rim = Color32.Lerp(shell, edge, (1 - Abs(Cos(a))) * .8f);
                        var interior = Color32.Lerp(Tone(rose, .79f), Cream, .46f * (1 - t));
                        var pigment = Color32.Lerp(rim, interior, cavity);
                        const float arcStep = .01f;
                        const float heightStep = .005f;
                        float lower = Max(0, t - heightStep), upper = Min(1, t + heightStep);
                        Vector3 tangent = (EarPoint(t, a + arcStep) - EarPoint(t, a - arcStep)) / (2 * arcStep);
                        Vector3 heightwise = (EarPoint(upper, a) - EarPoint(lower, a)) / (upper - lower);
                        var normal = Vector3.Cross(tangent, heightwise) * side;
                        g.Add(EarPoint(t, a), normal.normalized, pigment);
                    }
                }
                g.Join(start, rows + 1, cols, true);
                for (int k = 0; k < 2; ++k)
                {
                    float x = .038f * k * side;
                    g.Curve(new(x, .048f, .116f), new(x + .027f * side, .103f, .113f),
                        new(x + .035f * side, .184f - k * .048f, .047f), .026f, .001f, Cream, .64f);
                }
                if (Role == Cat.Cupcake && side < 0 || Role == Cat.Lila || Role == Cat.Bento && side > 0)
                    g.Hoop(new(.169f * side, .099f, -.036f), .045f, .01f, Gold);
                if (Role == Cat.Cupcake && side < 0)
                {
                    g.Attach(Bone.Pendant);
                    g.Blob(Vector3.zero, .015f, .015f, .015f, Glint, 0, 8);
                    g.Profile(6, new(-.105f, .003f, .003f, Brass), new(-.079f, .032f, .026f, Gold),
                        new(-.072f, .035f, .027f, Glint), new(-.065f, .033f, .026f, sash),
                        new(-.024f, .014f, .012f, Tone(sash, 1.3f)), new(-.019f, .017f, .015f, Gold),
                        new(-.005f, .009f, .009f, Glint));
                }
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
                var mid = Role == Cat.Cupcake ? dark : fur;
                var band = Role == Cat.Cupcake ? fur : dark;
                float w = Role switch { Cat.Balu => 1.28f, Cat.Bento => 1.14f, Cat.Lila => .76f, Cat.Bruma => .9f, _ => 1 };
                float curl = Role == Cat.Cupcake ? .038f : Role == Cat.Lila ? .055f : 0;
                g.Sweep(12, 1,
                    new(new(0, 0, 0), .078f, dark),
                    new(new(.042f, -.011f, -.149f), .076f * w, dark),
                    new(new(.112f, -.012f, -.289f), .075f * w, dark, .09f),
                    new(new(.15f, .003f, -.358f), .077f * w, fur, .32f),
                    new(new(.185f, .025f, -.411f), .078f * w, fur, .55f),
                    new(new(.227f, .061f, -.472f), .081f * w, fur, .77f),
                    new(new(.26f, .101f, -.518f), .083f * w, mid, .95f),
                    new(new(.288f, .163f, -.561f), .087f * w, mid, 1.04f),
                    new(new(.303f, .239f, -.58f), .089f * w, fur, 1.27f),
                    new(new(.315f, .315f, -.581f), .092f * w, fur, 1.58f),
                    new(new(.335f, .381f, -.569f), .094f * w, band, 1.82f),
                    new(new(.368f, .434f, -.541f), .091f * w, band, 1.95f),
                    new(new(.413f, .469f + .55f * curl, -.504f), .084f * w, tip, 2),
                    new(new(.466f + .35f * curl, .478f + .75f * curl, -.469f), .071f * w, tip, 2),
                    new(new(.514f + .65f * curl, .467f + .93f * curl, -.447f), .051f * w, tip, 2),
                    new(new(.545f + curl, .446f + curl, -.438f), .024f * w, tip, 2),
                    new(new(.555f + curl, .434f + curl, -.437f), .001f, tip, 2));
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
                var wrap = new Node[31];
                for (int i = 0; i < wrap.Length; ++i)
                {
                    float t = i / (float)(wrap.Length - 1);
                    float a = 10 * PI * t;
                    wrap[i] = new Node(new Vector3(.03f * Sin(a), .03f * Cos(a), Lerp(-.121f, .091f, t)),
                        .0065f, Tone(boots, 1.53f));
                }
                g.Sweep(5, 1, wrap);
                bool foil = Role == Cat.Lila;
                float guard = Role switch { Cat.Lila => .78f, Cat.Bento => 1.21f, Cat.Balu => 1.12f, _ => 1 };
                g.Blob(new(0, 0, -.145f), .047f * guard, .043f * guard, foil ? .055f : .042f, Gold, 0, 10);
                g.Blob(new(0, 0, .116f), .101f * guard, .069f * guard, .044f, Brass, 0, 12);
                g.Blob(new(0, 0, .143f), .107f * guard, .074f * guard, .024f, Gold, 0, 12);
                g.Curve(new(-.152f * guard, 0, .178f), new(0, 0, .117f), new(.121f * guard, 0, .157f),
                    .024f, .018f, Gold, .8f, 7, 7);
                if (Role is Cat.Cupcake or Cat.Bento)
                {
                    g.Curve(new(.097f * guard, 0, .154f), new(.229f * guard, 0, -.083f), new(0, 0, -.142f),
                        .024f, .017f, Gold, .76f, 12, 8);
                    g.Blob(new(0, .062f, .131f), .038f, .021f, .034f, sash);
                }
                float width = Role switch { Cat.Balu => .097f, Cat.Lila => .033f, Cat.Bruma => .042f, Cat.Bento => .071f, _ => .055f };
                float[] crossSection = { -1, -.64f, .46f, 1 };
                float[] bevel = { 0, .31f, .24f, 0 };
                var flats = Role == Cat.Balu ? C(0x9BB4CD) : C(0xA5DDEF);
                Color32[] steel = { Tone(flats, .9f), flats, C(0xFFFFED) };
                const int slices = 16;
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int facet = 0; facet < steel.Length; ++facet)
                    {
                        int start = g.Count;
                        float slope = (bevel[facet + 1] - bevel[facet]) / (crossSection[facet + 1] - crossSection[facet]);
                        var normal = new Vector3(-slope, side, 0).normalized;
                        var color = side > 0 ? steel[facet] : Tone(steel[facet], .88f);
                        for (int k = 0; k <= slices; ++k)
                        {
                            float t = k / (float)slices;
                            Vector3 center = new(Point.x * t * t * t, 0, Lerp(.15f, Point.z, t));
                            float span = width * (1 - .19f * t + .16f * Sin(PI * t)) * (1 - Ramp(foil ? .68f : .79f, 1, t));
                            for (int edge = facet; edge <= facet + 1; ++edge)
                                g.Add(center + new Vector3(crossSection[edge], bevel[edge] * side, 0) * span, normal, color);
                        }
                        g.Join(start, slices + 1, 2, false);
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
