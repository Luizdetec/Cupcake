using UnityEngine;

namespace Mare
{
    public enum Shot { Walk, Talk, Duel, Sail }

    public sealed class CameraRig
    {
        readonly Camera cam;
        readonly CatRig hero;
        readonly Promenade city;
        readonly Swordplay combat;
        readonly Settings settings;
        readonly Transform boat;
        float camSpeed, pitchSpeed, size, headingSpeed, sideOfAction;
        Vector3 focus, velocity, lookAhead;
        bool snap, cursorNearHero;

        public CameraRig(Camera view, CatRig actor, Promenade promenade, Swordplay swordplay, Settings options, Transform ship)
        {
            cam = view; hero = actor; city = promenade; combat = swordplay; settings = options; boat = ship;
        }

        public void Cut()
        {
            snap = true;
            lookAhead = Vector3.zero;
            cursorNearHero = false;
            sideOfAction = 0;
        }

        public Vector2 PointerDirection(Shot shot, Vector2 pointer)
        {
            // A ray through the rival's head or feet still targets their position on the ring.
            if (shot == Shot.Duel)
            {
                var duel = combat.Fight;
                Vector3 rival = combat.Center + duel.Rival.Position.XZ();
                Vector2 feet = cam.WorldToScreenPoint(rival);
                Vector2 head = cam.WorldToScreenPoint(rival + Vector3.up * 1.95f);
                Vector2 axis = head - feet;
                float along = Mathf.Clamp(Vector2.Dot(pointer - feet, axis) / axis.sqrMagnitude, .15f, .85f);
                if ((pointer - feet - along * axis).sqrMagnitude <= .04f * axis.sqrMagnitude)
                    return (duel.Rival.Position - duel.Hero.Position).normalized;
            }

            // Elsewhere, project the pointer at sword height.
            Vector3 origin = hero.Root.position + Vector3.up * 1.02f;
            if (shot == Shot.Walk)
            {
                Vector2 center = cam.WorldToScreenPoint(origin);
                float radius = cam.pixelHeight * (cursorNearHero ? .071f : .044f);
                cursorNearHero = (center - pointer).sqrMagnitude < radius * radius;
                if (cursorNearHero) return Vector2.zero;
            }
            Ray ray = cam.ScreenPointToRay(pointer);
            var plane = new Plane(Vector3.up, origin);
            if (!plane.Raycast(ray, out float distance)) return Vector2.zero;
            Vector2 delta = (ray.GetPoint(distance) - origin).Flat();
            return delta.sqrMagnitude < .01f ? hero.Root.forward.Flat() : delta.normalized;
        }

        public Vector2 RotateInput(Vector2 move)
        {
            Vector2 right = cam.transform.right.Flat();
            return right * move.x + Vector2.Perpendicular(right) * move.y;
        }

        public void Follow(Shot shot, float seaTime, float dt)
        {
            bool fight = shot == Shot.Duel;
            bool sailing = shot == Shot.Sail;
            float angle = 22.5f, zoom = 4.32f, yaw = 0;
            Vector3 goal = hero.Root.position + Vector3.up * 1.65f;
            if (fight)
            {
                var separation = combat.Fight.Rival.Position - combat.Fight.Hero.Position;
                var axis = separation.normalized;
                float depth = Mathf.Abs(axis.y);
                if (depth < .55f) sideOfAction = 0;
                if (depth > .73f && sideOfAction == 0) sideOfAction = -Mathf.Sign(axis.x * axis.y);
                float overlap = Mathf.SmoothStep(0, 1, (depth - .66f) / .32f);
                yaw = sideOfAction * overlap * 23;
                angle = 24.5f + 14f * overlap;
                goal = combat.Target + Vector3.up * 1.18f;
                zoom = 3.35f + Mathf.Max(0, combat.Distance - 2.55f) * .35f;
                if (!settings.ReduceMotion && (combat.Fight.Won || combat.Fight.Lost))
                {
                    zoom = Mathf.Max(2.75f, zoom - .55f);
                    float victory = combat.VictoryPose;
                    zoom = Mathf.Lerp(zoom, 1.84f, victory);
                    angle = Mathf.Lerp(angle, 12, victory);
                    yaw *= 1 - victory;
                    goal = Vector3.Lerp(goal, hero.Root.position + Vector3.up * .92f, victory);
                }
            }
            else if (sailing)
            {
                goal = boat.position + new Vector3(Mathf.Lerp(-1.45f, 1.45f, seaTime / 3), 2.13f, 0);
                angle = Mathf.Lerp(15, 9, seaTime / 7);
                yaw = -9 + seaTime;
                zoom = 4.66f + seaTime * .19f;
            }
            else if (shot == Shot.Talk)
            {
                var other = city.Partner;
                angle = 13;
                goal = (other + hero.Root.position) * .5f + Vector3.up * .32f;
                var delta = (other - hero.Root.position).Flat().normalized;
                yaw = Mathf.Clamp(-Mathf.Atan2(delta.y * Mathf.Sign(delta.x), Mathf.Abs(delta.x)) * Mathf.Rad2Deg, -52, 52);
                zoom = 2.39f;
            }
            else
            {
                var ahead = Vector3.ClampMagnitude(city.Velocity, Footwork.RunSpeed) * (settings.ReduceMotion ? .05f : .115f);
                lookAhead = Vector3.Lerp(lookAhead, ahead, 1 - Mathf.Exp(-10 * dt));
                goal += lookAhead;
                goal.y -= city.Position.y * .49f;
                float coast = Mathf.SmoothStep(0, 1, (city.Position.x - 20) / 10);
                goal.x += coast * 1.38f;
                goal.y += coast * .28f;
                angle -= coast * 3;
            }
            zoom *= Mathf.Max(1, 1.39f / cam.aspect);
            if (snap)
            {
                focus = goal; velocity = Vector3.zero;
                pitchSpeed = camSpeed = headingSpeed = 0;
                size = zoom;
                cam.transform.rotation = Quaternion.Euler(angle, yaw, 0);
                snap = false;
            }
            focus = Vector3.SmoothDamp(focus, goal, ref velocity, fight ? .105f : .155f, 1000, dt);
            float pitch = Mathf.SmoothDampAngle(cam.transform.eulerAngles.x, angle, ref pitchSpeed, .24f, 500, dt);
            float heading = Mathf.SmoothDampAngle(cam.transform.eulerAngles.y, yaw, ref headingSpeed, fight ? .20f : .27f, fight ? 96 : 240, dt);
            cam.transform.rotation = Quaternion.Euler(pitch, heading, 0);
            size = Mathf.SmoothDamp(size, zoom - (fight && !settings.ReduceMotion ? combat.Zoom : 0), ref camSpeed, fight ? .13f : .22f, 200, dt);
            var tremor = fight ? combat.Impulse : Vector3.zero;
            cam.transform.position = focus + tremor - cam.transform.forward * (size / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * .5f));
        }
    }
}
