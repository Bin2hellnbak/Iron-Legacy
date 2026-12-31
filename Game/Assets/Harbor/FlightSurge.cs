using UnityEngine;

namespace Titanium.Harbor
{
    // One stroke per sustained press. Gather first, then open the speed
    // limit with the arm drive. Don't store an impulse behind an obstacle.
    sealed class FlightSurge
    {
        float age, cooldown, weight;
        bool driving;
        public float Flow { get; private set; }
        public float Pulse { get; private set; }
        public float Wave => driving ? Ease(.23f,.66f,age) : 0;
        public Vector3 Rumble { get; private set; }
        public float Limit => driving ? 7 * Ease(.22f,.53f,age) : 0;
        public float Arm => Fold(0);
        public float Elbow => Fold(.042f);
        public float Hip => Fold(.065f);
        public float Knee => Fold(.098f);
        public float Push => Stroke(0);
        public float Kick => Stroke(.075f);

        static float Ease(float start, float end, float t) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));
        float Fold(float lag) => weight*Ease(lag,.18f+lag,age)*(1-Ease(.19f+lag,.37f+lag,age));
        float Stroke(float lag) => weight*Ease(.20f+lag,.36f+lag,age)*(1-Ease(.39f+lag,.77f+lag,age));

        public void Reset()
        {
            age = cooldown = weight = Flow = Pulse = 0;
            Rumble = Vector3.zero;
            driving = false;
        }

        public void Step(bool forward, float approach, float dt)
        {
            cooldown = Mathf.Max(0,cooldown-dt);
            if (!forward || approach < 4) driving = false;
            if (!driving && forward && approach >= 8 && cooldown <= 0 && age <= 0)
            {
                driving = true;
                cooldown = 1.05f;
            }
            weight = Mathf.MoveTowards(weight,driving ? 1 : 0,dt*8);
            age = weight > 0 ? Mathf.Min(1,age+dt) : 0;
        }

        public void Measure(Vector3 motion, float dt, float time)
        {
            float speed = new Vector2(motion.x,motion.z).magnitude;
            Flow = Mathf.Lerp(Flow,Ease(17,25,speed),1-Mathf.Exp(-10*dt));
            Pulse = driving ? Ease(9,16,speed)*Ease(.23f,.32f,age)*(1-Ease(.32f,.69f,age)) : 0;
            // Band-limited angular vibration. No noise accumulates in player aim.
            Rumble = new Vector3(.49f*Mathf.Sin(time*61)+.19f*Mathf.Sin(time*38),
                .33f*Mathf.Sin(time*53), .45f*Mathf.Cos(time*46)) * Pulse;
        }
    }
}
