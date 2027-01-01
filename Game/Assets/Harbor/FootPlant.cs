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
            int side, float phase, float weight, float drive, float stride, float run, JumpMotion jump,
            float power, bool grounded, float pivot)
        {
            float air=jump.Flight;
            float stance = Mathf.Lerp(.55f, .266f, run);
            float travel = stance * stride;
            float contact = Mathf.Lerp(.395f+.018f*power, .341f, run);
            float toeAngle = Mathf.Lerp(36-4*power,47,run);
            float heelAngle = Mathf.Lerp(-14+4*power,-5,run);
            float lift = 0, roll, z;
            float progress = phase / stance;
            if (phase < stance)
            {
                z = contact - phase * stride;
                roll = heelAngle * (1 - Ease(progress / (.24f-.07f*power)))
                    + toeAngle * Ease((progress - .63f) / .37f);
            }
            else
            {
                float t = (phase - stance) / (1 - stance);
                // Recover the heel first, then drive the knee through and reach out.
                float arc = Mathf.Sin(t * Mathf.PI);
                float toeOff = contact - travel;
                z = Mathf.Lerp(toeOff, contact, Ease(t)) - (.048f + .069f * run) * Mathf.Sin(t * Mathf.PI * 2);
                lift = arc * (.081f + .157f * run) * (1.41f - .92f * t);
                roll = Mathf.Lerp(toeAngle,heelAngle,Ease((t - .26f) / .69f))
                    + (8 + 13 * run) * arc;
            }
            // Leave room for the whole boot as the heel rolls up, including
            // the offset between the ankle and the toe in the bind pose.
            float track = Mathf.Lerp(.178f, .116f - .009f*run + .024f*power, weight);
            Vector3 local = new(side * track,
                0, -.054f + z * drive);
            if(phase>stance)
            {
                float swing=Mathf.Sin(Mathf.PI*(phase-stance)/(1-stance));
                local.x+=side*swing*swing*drive*(.012f+.014f*power)*(1-run);
                lift+=.013f*swing*power*(1-run);
            }
            Vector3 sole = root.TransformPoint(local);
            Quaternion yaw = root.rotation * Quaternion.Euler(0, -side * (1 + 2.5f * run) * weight, 0);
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

            // A world-space plant from the previous heading cannot cross the other leg.
            Vector3 offset = root.InverseTransformPoint(sole);
            if (offset.x * side < track - .012f)
            {
                offset.x = side * (track - .012f);
                sole = root.TransformPoint(offset);
            }

            Vector3 normal = Vector3.up;
            if (grounded && Physics.Raycast(sole + Vector3.up * .42f, Vector3.down, out var hit,
                .87f, 1, QueryTriggerInteraction.Ignore) && hit.normal.y > .64f)
            {
                sole.y = Mathf.Clamp(hit.point.y, root.position.y - .22f, root.position.y + .26f);
                normal = hit.normal;
            }
            else sole.y = root.position.y;
            Quaternion plane = Quaternion.FromToRotation(Vector3.up, normal) * yaw;
            float pitch = roll * drive * (1-.16f*power);
            lift *= 1-.13f*power;
            float pivotZ = pitch < 0 ? -.062f : .174f;
            var pivotPoint = new Vector3(0, 0, pivotZ);
            var rock = Quaternion.Euler(pitch, 0, 0);
            Vector3 ankle = sole + plane * (pivotPoint + rock * (Vector3.up * .098f - pivotPoint));
            ankle.y += lift * weight;
            target = Vector3.Lerp(ankle,root.TransformPoint(jump.Ankle(side)),air);
            rotation = Quaternion.Slerp(plane * rock,
                yaw * Quaternion.Euler(jump.Pitch(side),0,0),air);
            toeBend = -Mathf.Max(0, pitch) * .53f * (1 - air);
            if (!grounded || progress > 1.25f) return 0;
            float reach = shin.localPosition.magnitude + foot.localPosition.magnitude - .005f;
            Vector3 diff = thigh.position - target;
            float available = Mathf.Sqrt(Mathf.Max(0, reach * reach - diff.x * diff.x - diff.z * diff.z));
            return Mathf.Clamp(diff.y - available, 0, .13f) * (1 - Ease((progress - 1) * 4));
        }

        public void Apply(Transform root, Transform thigh, Transform shin, Transform foot, Transform toe)
        {
            Solve(root, thigh, shin, foot, target, Mathf.Sign(thigh.localPosition.x));
            foot.rotation = rotation;
            toe.localRotation = Quaternion.Euler(toeBend, 0, 0);
        }

        static void Solve(Transform root, Transform hip, Transform knee, Transform foot, Vector3 target, float side)
        {
            float a = knee.localPosition.magnitude, b = foot.localPosition.magnitude;
            Vector3 dir = (target - hip.position).normalized;
            float d = Mathf.Clamp(Vector3.Distance(hip.position, target), .16f, a + b - .0002f);
            float along = (a * a - b * b + d * d) / (2 * d);
            Vector3 bend = Vector3.ProjectOnPlane(root.forward + root.right * (.095f * side), dir).normalized;
            Vector3 mid = dir * along + bend * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            hip.rotation = Quaternion.FromToRotation(root.rotation * knee.localPosition, mid) * root.rotation;
            knee.rotation = Quaternion.FromToRotation(root.rotation * foot.localPosition, dir * d - mid) * root.rotation;
        }
    }
}
