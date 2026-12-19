using UnityEngine;
using static UnityEngine.Mathf;

namespace Mare
{
    public sealed partial class CatRig
    {
        readonly struct Cut
        {
            public readonly float Side, Power, Load, Drive, Turn, Spin, Aim, Extension, Step, FootYaw, Pivot;
            public readonly Vector3 Axis;
            readonly float wind, release, follow, settle, windYaw, windPitch, endYaw, endPitch, bladeTurn;
            readonly Vector3 target;
            readonly bool thrust, whirl;

            public Cut(Act action, float p, float thrustAim, Vector3 goal, bool striking)
            {
                this = default;
                Axis = Vector3.forward;
                if (!striking) return;
                thrust = action == Act.Thrust;
                whirl = action == Act.Spin;
                Side = action is Act.Reverse or Act.Counter ? -1 : 1;
                (windYaw, windPitch, endYaw, endPitch) = action switch
                {
                    Act.Reverse => (-65, 54, 107, -20),
                    Act.Counter => (-28, 74, 80, -29),
                    Act.Thrust => (2, 5, -8, -6),
                    Act.Spin => (91, 20, 0, 0),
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
                float limit = whirl ? 180 : thrust ? thrustAim : Side < 0 ? 115 : 75;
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
    }
}
