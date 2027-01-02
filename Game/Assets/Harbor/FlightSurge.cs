using UnityEngine;

namespace Titanium.Harbor
{
    // One stroke per sustained press. Gather first, then open the speed
    // limit with the arm drive. Don't store an impulse behind an obstacle.
    sealed class FlightSurge
    {
        public const float TopSpeed=81;
        const float BreakSpeed=45;
        float age, cooldown, weight, pulseTime;
        bool crossed;
        internal bool Driving=>driving;
        internal int ShockId {get;private set;}
        internal float Power {get;private set;}
        bool driving;
        public float Flow { get; private set; }
        public float Pulse { get; private set; }
        public float Wave => crossed ? Ease(0,.43f,pulseTime) : 0;
        public Vector3 Rumble { get; private set; }
        public float Limit => driving ? 7*Ease(.22f,.66f,age)
            +(TopSpeed-26)*Ease(.7f,6.3f,age) : 0;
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
            crossed=false;
            age = cooldown = weight = Flow = Power = Pulse = pulseTime = 0;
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
            age = weight > 0 ? Mathf.Min(7,age+dt) : 0;
        }

        public void Measure(Vector3 motion, float dt, float time)
        {
            float speed=motion.magnitude;
            float lag=1-Mathf.Exp(-10*dt);
            Flow=Mathf.Lerp(Flow,Ease(17,25,speed),lag);
            Power=Mathf.Lerp(Power,Mathf.Clamp01(speed/TopSpeed),lag);
            // A stylised pressure break at gameplay speed, once per pass.
            // Rearm below cruise to prevent chatter at the threshold.
            if(speed<23) crossed=false;
            if(!crossed && driving && speed>=BreakSpeed)
            {
                crossed=true;
                pulseTime=0;
                ShockId++;
            }
            if(crossed) pulseTime+=dt;
            Pulse=crossed ? Ease(0,.083f,pulseTime)*(1-Ease(.09f,.44f,pulseTime)) : 0;
            // Band-limited angular vibration. No noise accumulates in player aim.
            Rumble = new Vector3(.49f*Mathf.Sin(time*61)+.19f*Mathf.Sin(time*38),
                .33f*Mathf.Sin(time*53), .45f*Mathf.Cos(time*46)) * Pulse;
        }
    }
}
