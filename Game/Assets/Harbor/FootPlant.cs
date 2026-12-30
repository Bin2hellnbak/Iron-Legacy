using UnityEngine;

namespace Titanium.Harbor
{
    // Positions are measured from the sole below the ankle. Both the heel roll and
    // the slope rotate about the contact patch, keeping the shoe above the surface.
    public sealed class FootPlant
    {
        Vector3 anchor;
        Quaternion facing;
        bool planted;

        public void Release() => planted = false;

        static float Ease(float value) => Mathf.SmoothStep(0, 1, value);

        Vector3 target;
        Quaternion rotation;
        float toeBend;
        public float Pose(Transform root, Transform thigh, Transform shin, Transform foot,
            int side, float phase, float weight, float drive, float stride, float run, float air,
            float vertical, bool grounded, float pivot)
        {
            float stance = Mathf.Lerp(.53f, .25f, run);
            float travel = stance * stride;
            float contact = Mathf.Lerp(.347f, .317f, run);
            float lift = 0, roll, z;
            float progress = phase / stance;
            if (phase < stance)
            {
                z = contact - phase * stride;
                roll = Mathf.Lerp(-12, -5, run) * (1 - Ease(progress / .2f))
                    + (37 + 10 * run) * Ease((progress - .63f) / .37f);
            }
            else
            {
                float t = (phase - stance) / (1 - stance);
                // Recover the heel first, then drive the knee through and reach out.
                float arc = Mathf.Sin(t * Mathf.PI);
                float toeOff = contact - travel;
                z = Mathf.Lerp(toeOff, contact, Ease(t)) - (.045f + .114f * run) * Mathf.Sin(t * Mathf.PI * 2);
                lift = arc * (.095f + .22f * run) * (1.32f - .68f * t);
                roll = Mathf.Lerp(37 + 10 * run, -12 + 7 * run, Ease((t - .28f) / .66f))
                    + (8 + 18 * run) * arc;
            }
            Vector3 local = new(side * Mathf.Lerp(.178f, .092f - .03f * run, weight),
                0, -.054f + z * drive);
            Vector3 sole = root.TransformPoint(local);
            Quaternion yaw = root.rotation * Quaternion.Euler(0, -side * (9 + 6 * run) * weight, 0);
            if (grounded && air < .1f && phase < stance && weight > .36f && pivot < .72f)
            {
                if (!planted)
                {
                    anchor = sole;
                    facing = yaw;
                    planted = true;
                }
                // Fade out before toe-off and release early if turning or stopping.
                float hold = (1 - Ease((progress - .74f) / .26f)) *
                    (1 - Ease((Vector3.Distance(anchor, sole) - .035f) / .12f)) *
                    Ease((weight - .36f) / .47f) * (1 - Ease(pivot / .72f));
                sole = Vector3.Lerp(sole, anchor, hold);
                yaw = Quaternion.Slerp(yaw, facing, hold);
            }
            else Release();

            Vector3 normal = Vector3.up;
            if (grounded && Physics.Raycast(sole + Vector3.up * .42f, Vector3.down, out var hit,
                .87f, 1, QueryTriggerInteraction.Ignore) && hit.normal.y > .64f)
            {
                sole.y = Mathf.Clamp(hit.point.y, root.position.y - .22f, root.position.y + .26f);
                normal = hit.normal;
            }
            else sole.y = root.position.y;
            Quaternion plane = Quaternion.FromToRotation(Vector3.up, normal) * yaw;
            float pitch = roll * drive;
            float pivotZ = pitch < 0 ? -.062f : .174f;
            var pivotPoint = new Vector3(0, 0, pivotZ);
            var rock = Quaternion.Euler(pitch, 0, 0);
            Vector3 ankle = sole + plane * (pivotPoint + rock * (Vector3.up * .098f - pivotPoint));
            ankle.y += lift * weight;
            Vector3 tucked = root.TransformPoint(new Vector3(.13f * side, side > 0 ? .31f : .22f,
                side > 0 ? .23f : -.34f));
            target = Vector3.Lerp(ankle, tucked, air);
            rotation = Quaternion.Slerp(plane * rock,
                yaw * Quaternion.Euler(Mathf.Clamp(25 - vertical, 12, 39), 0, 0), air);
            toeBend = -Mathf.Max(0, pitch) * .53f * (1 - air);
            if (!grounded || progress > 1.25f) return 0;
            float reach = shin.localPosition.magnitude + foot.localPosition.magnitude - .005f;
            Vector3 diff = thigh.position - target;
            float available = Mathf.Sqrt(Mathf.Max(0, reach * reach - diff.x * diff.x - diff.z * diff.z));
            return Mathf.Clamp(diff.y - available, 0, .13f) * (1 - Ease((progress - 1) * 4));
        }

        public void Apply(Transform root, Transform thigh, Transform shin, Transform foot, Transform toe)
        {
            Solve(root, thigh, shin, foot, target);
            foot.rotation = rotation;
            toe.localRotation = Quaternion.Euler(toeBend, 0, 0);
        }

        static void Solve(Transform root, Transform hip, Transform knee, Transform foot, Vector3 target)
        {
            float a = knee.localPosition.magnitude, b = foot.localPosition.magnitude;
            Vector3 dir = (target - hip.position).normalized;
            float d = Mathf.Clamp(Vector3.Distance(hip.position, target), .16f, a + b - .0002f);
            float along = (a * a - b * b + d * d) / (2 * d);
            Vector3 bend = Vector3.ProjectOnPlane(root.forward, dir).normalized;
            Vector3 mid = dir * along + bend * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            hip.rotation = Quaternion.FromToRotation(root.rotation * knee.localPosition, mid) * root.rotation;
            knee.rotation = Quaternion.FromToRotation(root.rotation * foot.localPosition, dir * d - mid) * root.rotation;
        }
    }
}
