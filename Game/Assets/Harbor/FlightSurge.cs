using UnityEngine;

namespace Titanium.Harbor
{
    // One burst at the start of directional boost, then a short run-up.
    sealed class FlightSurge
    {
        public const float TopSpeed=81;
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
        public float Limit => driving ? 36+(TopSpeed-55)*Ease(0,2.45f,age) : 0;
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

        public bool Step(bool intent,float dt)
        {
            cooldown=Mathf.Max(0,cooldown-dt);
            bool burst=intent && !driving && cooldown<=0;
            if(burst)
            {
                cooldown=.66f;
                age=weight=pulseTime=0;
                crossed=true;
                ShockId++;
            }
            driving=intent && (driving || burst);
            weight=Mathf.MoveTowards(weight,driving ? 1 : 0,dt*8);
            age=weight>0 ? Mathf.Min(3,age+dt) : 0;
            return burst;
        }

        public void Measure(Vector3 motion, float dt, float time)
        {
            float speed=motion.magnitude;
            float lag=1-Mathf.Exp(-10*dt);
            Flow=Mathf.Lerp(Flow,Ease(17,25,speed),lag);
            Power=Mathf.Lerp(Power,Mathf.Clamp01(speed/TopSpeed),lag);
            if(crossed)
            {
                pulseTime+=dt;
                if(pulseTime>.48f)crossed=false;
            }
            Pulse=crossed ? Ease(0,.083f,pulseTime)*(1-Ease(.09f,.44f,pulseTime)) : 0;
            // Band-limited angular vibration. No noise accumulates in player aim.
            Rumble = new Vector3(.49f*Mathf.Sin(time*61)+.19f*Mathf.Sin(time*38),
                .33f*Mathf.Sin(time*53), .45f*Mathf.Cos(time*46)) * Pulse;
        }
    }
}
