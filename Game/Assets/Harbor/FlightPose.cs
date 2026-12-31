using UnityEngine;

namespace Titanium.Harbor
{
    // Apply after foot IK. The jump still runs underneath, so cutting power
    // returns smoothly to the correct rise, fall or landing for this frame.
    sealed class FlightPose
    {
        float blend, cruise, roll, climb, load;
        public float Throttle => load;

        // The fingers hang down in bind pose. The pads face inward and slightly aft.
        static Quaternion Glove(int side) => Quaternion.Euler(0, 18 * side, 0);
        public static Vector3 PalmNormal(int side) => Quaternion.Inverse(Glove(side)) * (Vector3.left * side);
        public static Vector3 Wrist(int side) => new Vector3(.077f * side, .034f, -.008f);
        public float Weight => Mathf.SmoothStep(0, 1, blend);
        public float Speed => cruise;

        // The supplied gloves have no finger bones. Open their curled tips in
        // bind space so normal skinning carries the knuckles with each wrist.
        public static void FitGloves(Mesh suit)
        {
            var rest = suit.vertices;
            var normals = suit.normals;
            var skin = suit.boneWeights;
            var delta = new Vector3[rest.Length];
            var tilt = new Vector3[rest.Length];
            for (int i = 0; i < rest.Length; i++)
            {
                int hand = skin[i].boneIndex0;
                if (hand != 8 && hand != 16) continue;
                int s = hand == 8 ? -1 : 1;
                var frame = Glove(s);
                var p = frame * (rest[i] - new Vector3(.241f*s, .924f, .06f));
                float knuckle = s < 0 ? -.038f : -.056f;
                float curl = knuckle - p.y;
                if (curl <= 0) continue;
                float thumb = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.02f, .055f, p.z));
                float reach = curl + .5f * (.075f - s*p.x);
                float mid = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.025f, .069f, reach));
                float baseBend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .043f, curl));
                var a = Quaternion.AngleAxis(s * (23 - 12*thumb) * baseBend, Vector3.forward);
                var b = Quaternion.AngleAxis(s * (46 - 28*thumb) * mid * baseBend, Vector3.forward);
                var hinge = new Vector3(.085f*s, knuckle, 0);
                var tip = new Vector3(.062f*s, knuckle - .047f, 0);
                var opened = hinge + a * (tip - hinge + b * (p - tip));
                delta[i] = Quaternion.Inverse(frame) * (opened - p);
                var rot = Quaternion.Inverse(frame) * a * b * frame;
                tilt[i] = rot * normals[i] - normals[i];
            }
            suit.AddBlendShapeFrame("Open gloves", 100, delta, tilt, null);
        }

        public void Reset() => blend = cruise = roll = climb = load = 0;

        public void Apply(Transform[] bones, Vector3 motion, bool powered, float bank,
            bool grounded, float dt, float time)
        {
            float response = 1 - Mathf.Exp(-8 * dt);
            float speed = new Vector2(motion.x, motion.z).magnitude;
            float target = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1, 16, speed));
            if (powered)
            {
                // Lift and acceleration open the jets before the torso catches up.
                float drive = Mathf.Clamp01(.72f * target + Mathf.Max(0, motion.y) * .09f +
                    Mathf.Max(0, target - cruise) + Mathf.Abs(bank) * .005f);
                load = Mathf.Lerp(load, drive, 1 - Mathf.Exp(-13 * dt));
                cruise = Mathf.Lerp(cruise, target, response);
                climb = Mathf.Lerp(climb, Mathf.Clamp(motion.y / 10, -1, 1), response);
                roll = Mathf.Lerp(roll, bank, 1 - Mathf.Exp(-14 * dt));
            }
            blend = Mathf.MoveTowards(blend, powered ? 1 : 0, dt * (grounded ? 10 : 4.5f));
            if (blend <= 0) { Reset(); return; }

            float w = Weight;
            float pitch = 4 + cruise * (58 - (climb > 0 ? 23 : 9) * climb);
            // Keep a downward component even in a dive. Roll the thrust with the turn.
            float tilt = cruise * (38 - 16 * climb);
            var thrust = bones[0].parent.rotation * Quaternion.Euler(tilt, 0, .66f * roll);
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
                Pose(k+1, 17 - 6*cruise + 4*inside, s*5, s*(25 - 10*cruise - 5*inside + hover));
                Pose(k+2, -15 + 8*cruise, 0, s*4);

                // Turn the palm, not the fingertips, into the lift direction.
                // The armour cuff sits outboard of the bare skeleton's wrist.
                var hand = bones[k+3];
                var palm = thrust * Quaternion.Euler(0, s*(9 + 20*cruise), s*90) * Glove(s);
                var bend = Quaternion.Inverse(hand.parent.rotation) * palm;
                hand.localRotation = Quaternion.Slerp(hand.localRotation, bend, w);
                var pivot = Wrist(s);
                hand.localPosition += w * (pivot - bend * pivot);

                Pose(k+4, -14 + 7*cruise + 6*stagger - 3*inside, 0, s*(4 - 2*cruise));
                Pose(k+5, 25 - 18*cruise - 5*stagger, 0, 0);
                var ankle = bones[k+6];
                var sole = thrust * Quaternion.Euler(4*cruise, s*4, 0);
                ankle.localRotation = Quaternion.Slerp(ankle.localRotation,
                    Quaternion.Inverse(ankle.parent.rotation) * sole, w);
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
