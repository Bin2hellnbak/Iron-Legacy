using UnityEngine;

namespace Titanium.Harbor
{
    // Apply after foot IK. The jump still runs underneath, so cutting power
    // returns smoothly to the correct rise, fall or landing for this frame.
    sealed class FlightPose
    {
        readonly FlightBalance balance = new();
        float blend, cruise, climb, load;
        public float Throttle => load;
        public float Correction => (balance.Bank-balance.Lead)/18;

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
                var a = Quaternion.AngleAxis(s * (30 - 18*thumb) * baseBend, Vector3.forward);
                var b = Quaternion.AngleAxis(s * (57 - 38*thumb) * mid * baseBend, Vector3.forward);
                var hinge = new Vector3(.085f*s, knuckle, 0);
                var tip = new Vector3(.062f*s, knuckle - .047f, 0);
                var opened = hinge + a * (tip - hinge + b * (p - tip));
                delta[i] = Quaternion.Inverse(frame) * (opened - p);
                var rot = Quaternion.Inverse(frame) * a * b * frame;
                tilt[i] = rot * normals[i] - normals[i];
            }
            FlightPorts.Fit(rest,normals,skin,delta,tilt);
            suit.boneWeights = skin;
            suit.AddBlendShapeFrame("Open gloves", 100, delta, tilt, null);
        }

        public void Reset()
        {
            balance.Reset();
            blend = cruise = climb = load = 0;
        }

        public void Apply(Transform[] bones, Vector3 motion, bool powered, float bank,
            bool grounded, float dt, float time)
        {
            float response = 1 - Mathf.Exp(-8 * dt);
            float speed = new Vector2(motion.x, motion.z).magnitude;
            float target = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1, 16, speed));
            if (powered)
            {
                balance.Step(motion,bank,dt);
                // Lift and acceleration open the jets before the torso catches up.
                float power = Mathf.Clamp01(.72f * target + Mathf.Max(0, motion.y) * .09f +
                    Mathf.Max(0, target - cruise) + Mathf.Abs(balance.Lead) * .005f + .22f*balance.Brake);
                load = Mathf.Lerp(load, power, 1 - Mathf.Exp(-13 * dt));
                cruise = Mathf.Lerp(cruise, target, response);
                climb = Mathf.Lerp(climb, Mathf.Clamp(motion.y / 10, -1, 1), response);
            }
            blend = Mathf.MoveTowards(blend, powered ? 1 : 0, dt * (grounded ? 10 : 4.5f));
            if (blend <= 0) { Reset(); return; }

            float w = Weight;
            float hover = 1-cruise;
            float roll = balance.Bank;
            float lead = balance.Lead;
            float brake = balance.Brake;
            float drive = balance.Drive;
            float lift = balance.Lift;
            // Two low frequency corrections with different periods keep
            // opposing limbs out of lockstep while the horizon stays steady.
            float sway = hover*(.68f*Mathf.Sin(2.18f*time)+.32f*Mathf.Sin(3.71f*time+.9f));
            float heave = hover*(.72f*Mathf.Sin(3.05f*time)+.28f*Mathf.Sin(1.34f*time));
            float pitch = 4 + cruise*(61 - (climb>0 ? 23 : 9)*climb) + 9*drive - 8*brake + 1.8f*heave;
            float bankAngle = roll + 2.6f*sway;
            var course = bones[0].parent.rotation;
            bones[0].localPosition = Vector3.Lerp(bones[0].localPosition,
                new Vector3(.021f*sway, .96f+.022f*heave-.022f*brake, -.055f*cruise+.012f*lift), w);

            // Roll around the course, then incline along it. The shoulders
            // turn in before the hips. The neck keeps the eyes on the exit.
            var body = Quaternion.AngleAxis(bankAngle,Vector3.forward) * Quaternion.AngleAxis(pitch,Vector3.right);
            bones[0].localRotation = Quaternion.Slerp(bones[0].localRotation,body,w);
            float twist = Mathf.Clamp((lead-roll)*.26f,-8,8);
            Pose(1, 3+lift, -.07f*lead, twist*.46f);
            Pose(2, -3+2*drive, -.12f*lead-2*sway, twist*.54f+.08f*roll);
            Pose(3, -.45f*pitch, -.1f*lead, -.16f*roll);
            var eyes = course * Quaternion.Euler(.13f*pitch,-.42f*lead,.29f*roll);
            Aim(bones[4],eyes);

            // Vector the entire outlet, never just the flame. The hands
            // anticipate changes in lift and the heavier boots follow.
            float tilt = Mathf.Clamp(cruise*(46-14*climb)+8*drive-9*brake,-16,52);
            for (int i=0; i<2; i++)
            {
                int s = i*2-1, k = 5+i*8;
                float inside = -s*roll/50;
                float reach = -s*lead/50;
                float trim = hover*Mathf.Sin(3.7f*time + 1.8f*s);
                float stagger = s*(hover+.35f*cruise);
                float brace = Mathf.Abs(reach);
                float spread = 9+3*cruise+10*brace+10*reach+11*brake-3*climb;
                Pose(k, 0, -s*(4+4*reach), s*(1.5f+trim+3*reach));
                Pose(k+1, 11-4*cruise+10*reach-12*brake+4*lift+3*trim, s*(4-5*reach),
                    s*(spread+3*trim+3*s*sway));
                Pose(k+2, -13+7*cruise-10*brace+6*reach-14*brake+3*trim, 0, s*(3+2*lift));

                var hand = bones[k+3];
                var palm = course * Quaternion.Euler(tilt+2*trim-2*lift,0,.52f*roll+.09f*(lead-roll)+2*sway)
                    * Quaternion.Euler(0,s*(-8+29*cruise-9*reach+5*trim),s*90) * Glove(s);
                var before = hand.localRotation;
                Aim(hand,palm);
                var pivot = Wrist(s);
                hand.localPosition += Quaternion.Slerp(before,Quaternion.identity,w)*pivot - hand.localRotation*pivot;

                float tuck = 12*brake+9*inside+4*lift+2*heave;
                Pose(k+4, -12+6*cruise+8*stagger-tuck-3*trim, s*(3+inside),
                    s*(2-2*cruise+2*inside+trim)+.15f*(balance.Trail-roll));
                Pose(k+5, Mathf.Max(2,24-15*cruise-6*stagger+1.4f*tuck+4*trim), 0, 0);
                var sole = course * Quaternion.Euler(tilt+2*cruise-1.5f*trim,0,.52f*roll+.08f*(balance.Trail-roll)+sway)
                    * Quaternion.Euler(0,s*5,0);
                Aim(bones[k+6],sole);
                Pose(k+7, 0, 0, 0);
            }

            void Aim(Transform joint, Quaternion target)
            {
                joint.localRotation = Quaternion.Slerp(joint.localRotation,
                    Quaternion.Inverse(joint.parent.rotation)*target,w);
            }

            void Pose(int index, float x, float y, float z)
            {
                var t = bones[index];
                t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(x,y,z), w);
            }
        }
    }
}
