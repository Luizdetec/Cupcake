using UnityEngine;
using static UnityEngine.Mathf;

namespace Mare
{
    public sealed partial class CatRig
    {
        struct Support
        {
            public bool planted;
            public Vector3 point;
            public Quaternion rotation;
            public float twist;
        }

        Support leftSupport, rightSupport;
        Vector3 previousPosition;
        float yawSpeed, lead, legAngle, pivot, swingWidth, neckYaw, bracing;
        float supportTime = .6f;
        bool independentAim, backpedal;

        public bool Footfall { get; private set; }

        // Starts the rig over at a new spot, as if it had just been built there.
        public void Place(Vector3 position, float yaw)
        {
            Root.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].SetLocalPositionAndRotation(suit.Rig[i].Offset, Quaternion.identity);
                bones[i].localScale = Vector3.one;
            }
            // Cats that share a costume should not blink and breathe in step.
            clock = idleClock + Repeat(1.31f * position.x + 2.17f * position.z, 4);
            previousPosition = position;
            previousHeading = Root.forward;
            yawSpeed = lead = legAngle = pivot = stride = walking = bank = landing = gaitSpeed = neckYaw = 0;
            tailDrag = tailTurn = scarfDrag = scarfTurn = talking = applause = stagger = 0;
            worldAcceleration = lastVelocity = dodgeAxis = Vector3.zero;
            bracing = guard = fading = 0;
            course = Vector3.forward;
            leftSupport = rightSupport = default;
            independentAim = airborne = backpedal = false;
            lastAction = null;
            actionTime = 1;
        }

        // Gameplay keeps its exact facing. Only the rendered body eases around the turn.
        public void Turn(Vector3 heading, float dt, bool aiming = false, bool striking = false)
        {
            independentAim = aiming;
            if (dt <= 0) return;
            var forward = Root.forward;
            float yaw = Atan2(forward.x, forward.z) * Rad2Deg;
            float delta = heading.sqrMagnitude > .001f
                ? DeltaAngle(yaw, Atan2(heading.x, heading.z) * Rad2Deg) : yawSpeed * .035f;
            // At a dead reversal, finish an existing pivot or turn towards the camera.
            if (Abs(delta) > 176)
                delta = Sign(Abs(yawSpeed) > 90 ? yawSpeed : forward.x) * 180;
            float damping = striking ? .052f : aiming ? .09f : .11f + .028f * Ramp(1, 5, gaitSpeed);
            float next = SmoothDamp(yaw, yaw + delta, ref yawSpeed, damping, striking ? 2600 : 1440, dt);
            Root.rotation = Quaternion.Euler(0, next, 0);
            lead = Lerp(lead, Clamp(delta * .35f, -25, 25), 1 - Exp(-24 * dt));
        }

        void AdvanceStride(float dt, float speed, bool grounded)
        {
            Footfall = false;
            Vector3 position = Root.position;
            var delta = position - previousPosition;
            previousPosition = position;
            delta.y = 0;
            if (dt <= 0) return;

            // Use the displayed displacement, including interpolation between combat ticks.
            float distance = Min(delta.magnitude, Footwork.RunSpeed * dt);
            float rate = grounded ? distance / dt : 0;
            gaitSpeed = Lerp(gaitSpeed, rate, 1 - Exp(-21 * dt));
            float moving = grounded ? Ramp(.05f, .74f, rate) : 0;
            walking = MoveTowards(walking, moving, dt * (moving > walking ? 11 : 7));
            pivot = Lerp(pivot, grounded ? Ramp(95, 545, Abs(yawSpeed)) : 0, 1 - Exp(-20 * dt));

            // A walking cat has double support. In a run each planted interval gets
            // shorter so the ankle never has to reach beyond the leg to keep up.
            float cadence = 1.02f + .295f * gaitSpeed;
            supportTime = Min(.60f, .46f * cadence / Max(.01f, gaitSpeed));
            swingWidth = gaitSpeed * supportTime / (2 * cadence);
            float cycles = grounded ? distance * cadence / Max(.86f, Max(gaitSpeed, rate)) : 0;
            // Even if linear speed hits zero, a U-turn still needs a change of support.
            stride = Repeat(stride + Max(cycles, dt * 2.65f * pivot), 1);

            // Aim stays on target. Turn the hips into a sidestep, then backpedal
            // only after crossing a dead band just behind the shoulder.
            float angle = 0;
            if (independentAim && speed > .05f)
            {
                if (course.z < -.36f) backpedal = true;
                if (course.z > -.12f) backpedal = false;
                angle = Atan2(course.x, course.z) * Rad2Deg;
                if (backpedal) angle -= Sign(angle) * 180;
                angle = Clamp(angle, -62, 62);
            }
            float desired = angle * walking - Clamp(yawSpeed * .025f, -22, 22);
            legAngle = MoveTowards(legAngle, Lerp(legAngle, desired, 1 - Exp(-17 * dt)), 510 * dt);
            // Carry the twist into the first part of the swing, instead of
            // snapping the boot from its ground orientation to the new heading.
            leftSupport.twist = MoveTowards(leftSupport.twist, 0, dt * 365);
            rightSupport.twist = MoveTowards(rightSupport.twist, 0, dt * 365);
        }

        // A stance is anchored in world space, not in the rotating character frame.
        // Release the anchor on lift-off, or earlier if a fast reversal would drag the leg.
        void Plant(ref Support support, ref Vector3 foot, ref Quaternion shoe, bool contact, float weight, float swing)
        {
            if (contact && !support.planted)
            {
                support.point = Root.TransformPoint(foot);
                support.rotation = Root.rotation * shoe;
                Footfall |= gaitSpeed > .55f && walking > .55f;
            }
            // The heel rises before the toe leaves its mark. Ease out of the same
            // world anchor, including when the character turns during takeoff.
            float toeOff = !contact && support.planted && swing > 0 ? 1 - Ramp(0, .12f, swing) : 0;
            support.planted = contact || toeOff > 0;
            if (!support.planted)
            {
                if (support.twist != 0) shoe = Quaternion.AngleAxis(support.twist, Vector3.up) * shoe;
                return;
            }
            Vector3 fixedFoot = Root.InverseTransformPoint(support.point);
            fixedFoot.y = foot.y;
            float slip = (fixedFoot - foot).magnitude;
            float release = Ramp(.18f, .37f, slip);
            float hold = weight * (1 - release) * (contact ? 1 : toeOff);
            foot = Vector3.Lerp(foot, fixedFoot, hold);
            foot.y += .035f * release * (contact ? 1 : toeOff);
            var sole = Quaternion.Inverse(Root.rotation) * support.rotation;
            float yaw = Vector3.SignedAngle(shoe * Vector3.forward, sole * Vector3.forward, Vector3.up);
            if (contact) support.twist = Clamp(yaw, -21, 21) * hold;
            shoe = Quaternion.AngleAxis(support.twist, Vector3.up) * shoe;
        }

        // Constrain the ankle in the pelvis frame before solving the two-bone chain.
        // Keeping the knees slightly bent avoids a sudden straight-leg snap at full reach.
        static Vector3 ReachableFoot(Vector3 socket, Vector3 foot, Quaternion pelvis, int side)
        {
            var leg = Quaternion.Inverse(pelvis) * (foot - socket);
            const float reach = 2 * Leg - .008f;
            float extent = Sqrt(Max(0, reach * reach - leg.y * leg.y));
            var flat = Vector2.ClampMagnitude(new Vector2(leg.x, leg.z), extent);
            leg.x = side * Max(-.088f, flat.x * side);
            leg.z = flat.y;
            return socket + pelvis * leg;
        }

        void SeparateBoots(Quaternion pelvis)
        {
            // During a strafe the free foot goes around the supporting boot.
            const float gap = .232f;
            var between = Quaternion.Inverse(pelvis) * (rightFoot - leftFoot);
            if (between.sqrMagnitude >= gap * gap) return;
            var shift = pelvis * Vector3.right * (Sqrt(gap * gap - between.y * between.y - between.z * between.z) - between.x);
            float share = leftSupport.planted == rightSupport.planted ? .5f : leftSupport.planted ? 0 : 1;
            leftFoot -= share * shift;
            rightFoot += (1 - share) * shift;
        }
    }
}
