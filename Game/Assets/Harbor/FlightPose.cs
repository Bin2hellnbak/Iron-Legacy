using UnityEngine;

namespace Titanium.Harbor
{
    // Apply after foot IK. The jump still runs underneath, so cutting power
    // returns smoothly to the correct rise, fall or landing for this frame.
    sealed class FlightPose
    {
        float blend, cruise, roll, climb;
        public float Weight => Mathf.SmoothStep(0, 1, blend);
        public float Speed => cruise;

        public void Reset() => blend = cruise = roll = climb = 0;

        public void Apply(Transform[] bones, Vector3 motion, bool powered, float bank,
            bool grounded, float dt, float time)
        {
            float response = 1 - Mathf.Exp(-8 * dt);
            float speed = new Vector2(motion.x, motion.z).magnitude;
            float target = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1, 16, speed));
            if (powered)
            {
                cruise = Mathf.Lerp(cruise, target, response);
                climb = Mathf.Lerp(climb, Mathf.Clamp(motion.y / 10, -1, 1), response);
                roll = Mathf.Lerp(roll, bank, 1 - Mathf.Exp(-14 * dt));
            }
            blend = Mathf.MoveTowards(blend, powered ? 1 : 0, dt * (grounded ? 10 : 4.5f));
            if (blend <= 0) { Reset(); return; }

            float w = Weight;
            float pitch = 5 + cruise * (58 - 23 * climb);
            float hover = Mathf.Sin(3.6f * time) * (1 - cruise);
            float look = Mathf.Min(54, .86f * pitch);
            bones[0].localPosition = Vector3.Lerp(bones[0].localPosition,
                new Vector3(0, .96f + .014f * hover, -.055f * cruise), w);
            // Roll about the suit's long axis, even when nearly horizontal.
            Pose(0, pitch, 0, roll);
            Pose(1, 3, 0, .12f * roll);
            Pose(2, -3, -.12f * roll, 0);
            Pose(3, -.48f * look, -.14f * roll, 0);
            Pose(4, -.52f * look, -.18f * roll, -.42f * roll);
            for (int i=0; i<2; i++)
            {
                int s = i*2-1, k = 5+i*8;
                float inside = -s * roll / 30;
                float stagger = s * (1-cruise);
                Pose(k, 0, -s*5, s*2);
                Pose(k+1, 14 - 7*cruise + 5*inside, s*6, s*(22 - 12*cruise - 7*inside + hover));
                Pose(k+2, -13 + 7*cruise, 0, 0);
                Pose(k+3, 8, -s*6, s*6);
                Pose(k+4, -13 + 12*cruise + 7*stagger - 3*inside, 0, s*(4 - 2*cruise));
                Pose(k+5, 26 - 20*cruise - 5*stagger, 0, 0);
                Pose(k+6, 4 + 14*cruise, s*3, 0);
                Pose(k+7, 0, 0, 0);
            }

            void Pose(int index, float x, float y, float z)
            {
                var t = bones[index];
                t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(x,y,z), w);
            }
        }
    }
}
