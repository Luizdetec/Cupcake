using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Mare
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class CatRig
    {
        static readonly Dictionary<Cat, Costume> Wardrobe = new();
        static readonly int FlashId = Shader.PropertyToID("_Flash");

        readonly Costume suit;
        readonly Transform[] bones = new Transform[(int)Bone.Count];
        readonly Transform weapon;
        readonly SkinnedMeshRenderer body;
        readonly MeshRenderer steel;
        readonly MaterialPropertyBlock flashBlock = new();
        readonly float idleClock;
        float clock, stride, walking, bank, landing, applause, lastFlash = -1;
        bool airborne;
        Vector3 previousHeading, course = Vector3.forward;

        public Transform Root { get; }
        public Transform Tip { get; }
        public bool ReduceFlashes { get; set; }

        Transform Joint(Bone id) => bones[(int)id];

        public CatRig(Transform parent, Cat role)
        {
            if (!Wardrobe.TryGetValue(role, out suit))
            {
                suit = new Costume(Looks.Of(role));
                Wardrobe.Add(role, suit);
            }

            Root = Pivot(parent, suit.Name, Vector3.zero);
            for (int i = 0; i < bones.Length; ++i)
            {
                var anchor = suit.Rig[i];
                var origin = anchor.Parent == Bone.Count ? Root : Joint(anchor.Parent);
                bones[i] = Pivot(origin, anchor.Name, anchor.Offset);
            }
            var paint = Ink.Outlined("FFFFFF");
            body = Root.gameObject.AddComponent<SkinnedMeshRenderer>();
            body.sharedMesh = suit.Body;
            body.bones = bones;
            body.rootBone = Root;
            body.quality = SkinQuality.Bone2;
            body.localBounds = new Bounds(new Vector3(0, 1, 0), new Vector3(3.8f, 3.1f, 3.8f));
            body.sharedMaterial = paint;
            if (suit.Look.Armed)
            {
                weapon = Pivot(Joint(Bone.CuffR), "Weapon", new Vector3(0, -Arm, .012f));
                weapon.gameObject.AddComponent<MeshFilter>().sharedMesh = suit.Weapon;
                steel = weapon.gameObject.AddComponent<MeshRenderer>();
                steel.sharedMaterial = paint;
                Tip = Pivot(weapon, "Blade tip", suit.Point);
            }
            clock = idleClock = .271f * (((int)role * 5) % 13);
            previousHeading = Root.forward;
            Pose(0, Vector3.zero, false, Act.Idle, 0, 0);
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
        float gaitSpeed, guard, stagger, actionTime = 1, fading, tailDrag, tailTurn, scarfDrag, scarfTurn, talking;
        // Null right after Place: there is no earlier pose to blend from.
        Act? lastAction;

        public void Pose(float dt, Vector3 worldVelocity, bool armed, Act action, float phase, float flash,
            Vector3? targetWorld = null)
        {
            bool hold = dt <= 0 && lastFlash >= 0;
            float light = ReduceFlashes ? 0 : Clamp01(flash);
            if (lastFlash != light)
            {
                lastFlash = light;
                flashBlock.SetFloat(FlashId, light);
                body.SetPropertyBlock(flashBlock);
                if (steel != null) steel.SetPropertyBlock(flashBlock);
            }
            if (hold) return;
            // A cat whose look carries no sabre always stands unarmed.
            armed &= weapon != null;
            clock += dt;
            float p = Clamp01(phase);
            bool dodging = action == Act.Dodge;
            bool striking = action.IsStrike();
            bool changed = lastAction != null && action != lastAction;
            lastAction = action;
            actionTime = changed ? dt : Min(1, actionTime + dt);
            // Blend only the entrance. A strike must reach its authored pose on the contact tick.
            // The share of the old pose is a function of time, and each frame keeps its ratio to the last frame's share.
            float share = (1 - Ramp(0, .091f, actionTime)) * Exp(-31 * actionTime);
            if (striking) share *= 1 - Ramp(.10f, .27f, p);
            if (action == Act.Hurt || action == Act.Down) share *= Pow(.52f, 60 * actionTime);
            float carry = changed ? share : fading > 0 ? Min(1, share / fading) : 0;
            fading = share;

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
                float load = action == Act.Idle ? Ramp(6, 38, slowing) * Ramp(.6f, 3, lastVelocity.magnitude) : 0;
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

            bool landed = airborne && action == Act.Idle;
            airborne = action == Act.Jump;
            landing = landed ? 1 : MoveTowards(landing, 0, 5.7f * dt);
            float compression = landing * landing;
            float tuck = airborne ? Ramp(.035f, .39f, p) * (1 - Ramp(.54f, .94f, p)) : 0;
            float rise = airborne ? Ramp(0, .12f, p) * (1 - Ramp(.14f, .39f, p)) : 0;
            float reach = airborne ? Ramp(.58f, .93f, p) : 0;
            float brake = dodging ? Ramp(0, .105f, p) * (1 - Ramp(.13f, .37f, p)) : 0;
            float dart = dodging ? Ramp(.035f, .26f, p) * (1 - Ramp(.55f, .97f, p)) : 0;
            float recover = dodging ? Ramp(.53f, .72f, p) * (1 - Ramp(.76f, 1, p)) : 0;
            float hurt = action == Act.Hurt ? Ramp(0, .13f, p) * (1 - Ramp(.19f, .95f, p)) : 0;
            float fall = action == Act.Down ? Ramp(.025f, .62f, p) : 0;
            stagger = Max(hurt, stagger * Exp(-15 * dt));
            float recoil = Max(stagger, Clamp01(flash * 1.17f)) * (1 - fall);
            guard = MoveTowards(guard, armed ? 1 : 0, 9 * dt);
            applause = MoveTowards(applause, action == Act.Cheer ? 1 : 0, dt * 6.4f);
            float cheer = applause * (.52f + .48f * Sin(clock * 8.5f));
            float breath = Sin(clock * 2.95f);
            talking = MoveTowards(talking, action == Act.Talk ? 1 : 0, dt * 6);
            float gesture = talking * (.68f + .32f * Sin(clock * 5.7f));
            float syllable = talking * Ramp(-.85f, -.34f, Sin(clock * 4.7f))
                * (.53f + .47f * Sin(clock * 23 + .8f * Sin(clock * 7)));

            Vector3 goal = targetWorld.HasValue ? Root.InverseTransformPoint(targetWorld.Value) : new Vector3(0, 1, 1.58f);
            var cut = new Cut(action, p, suit.Look.ThrustAim, goal, striking);
            bool groundMotion = striking || action is Act.Idle or Act.Talk;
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

            float look = targetWorld.HasValue && action != Act.Cheer ? Clamp(Atan2(goal.x, goal.z) * Rad2Deg, -53, 53)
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

            if (suit.Look.Pendant)
            {
                var jewel = Joint(Bone.Pendant);
                var swing = Quaternion.Euler(24 * acceleration.z + 6 * gait, 0, -18 * acceleration.x + 6 * breath);
                var upright = Quaternion.Inverse(face * Joint(Bone.EarL).localRotation) * swing;
                jewel.localRotation = Quaternion.Slerp(jewel.localRotation, upright, 1 - Exp(-13 * dt));
            }
            Flow(dt, breath, gait, exertion + .79f * dart + .32f * tuck, cut, recoil, fall);
            if (weapon != null && weapon.gameObject.activeSelf != armed) weapon.gameObject.SetActive(armed);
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
            if (suit.Look.Smiling) jaw = Max(jaw, .84f * (1 - talking));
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

                if (left && suit.Look.Scar) continue;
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
            bool plant = t < supportTime && run > .22f && cut.Power < .08f && !airborne && lastAction != Act.Dodge;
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
    }
}
