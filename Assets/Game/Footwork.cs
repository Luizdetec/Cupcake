using UnityEngine;
using static UnityEngine.Mathf;

namespace Mare
{
    public static class Footwork
    {
        public const float RunSpeed = 5.85f, DuelSpeed = 4.45f;

        public static Vector2 Run(Vector2 velocity, Vector2 input, float dt, bool airborne)
        {
            Vector2 target = Vector2.ClampMagnitude(input, 1) * RunSpeed;
            // A standing jump still needs to clear the gaps between the awnings.
            if (airborne && input.sqrMagnitude > 0)
                return Vector2.MoveTowards(velocity, target, 62 * dt);
            return Steer(velocity, target, dt, RunSpeed, 26, 40);
        }

        public static Vector2 Duel(Vector2 velocity, Vector2 target, float dt) =>
            Steer(velocity, target, dt, DuelSpeed, 31, 43);

        static Vector2 Steer(Vector2 velocity, Vector2 target, float dt, float top, float drive, float brake)
        {
            Vector2 change = target - velocity;
            float distance = change.magnitude;
            if (distance < .0001f) return target;

            // Push off immediately, build force through the first stride and ease
            // into the requested speed. A short tap never commits to a full step.
            float speed = velocity.magnitude;
            float push = drive * SmoothStep(.63f, 1, speed / (.45f * top));
            float ease = SmoothStep(.36f, 1, distance / (.38f * top));

            // Preserve tangential motion through a corner. Actively pushing back
            // against the old heading bites harder than just releasing the stick.
            float opposing = Clamp01(-Vector2.Dot(velocity, change) / (Max(speed, .12f * top) * distance));
            float counter = Clamp01((distance - speed) / top);
            float force = Lerp(push, brake * (1 + .35f * counter), opposing);
            return velocity + change * Min(1, force * ease * dt / distance);
        }
    }
}
