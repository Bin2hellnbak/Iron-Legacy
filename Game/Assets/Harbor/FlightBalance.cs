using UnityEngine;

namespace Titanium.Harbor
{
    // Visual suspension only. Sample actual travel so steering the camera
    // with forward held and changing the stick both produce a bank.
    sealed class FlightBalance
    {
        Vector3 previous;
        bool tracking;
        float rollVelocity, trail;
        public float Forearm { get; private set; }
        public float Shin { get; private set; }
        public float Bank { get; private set; }
        public float Lead { get; private set; }
        public float Trail => trail;
        public float Drive { get; private set; }
        public float Lift { get; private set; }
        public float Brake => Mathf.Max(0,-Drive);

        public void Reset()
        {
            tracking = false;
            Forearm = Shin = rollVelocity = Bank = Lead = trail = Drive = Lift = 0;
        }

        public void Step(Vector3 motion, float steer, float dt)
        {
            if (dt<=0) return;
            Vector3 horizontal = new Vector3(motion.x,0,motion.z);
            float speed = horizontal.magnitude;
            var last = tracking ? previous : motion;
            tracking = true;
            previous = motion;
            float rise = (motion.y-last.y)/dt;
            last.y = 0;
            float approach = 1-Mathf.Exp(-10*dt);
            float accel = (speed-last.magnitude)/dt;
            Drive = Mathf.Lerp(Drive,Mathf.Clamp(accel / (accel>0 ? 28 : 15),-1,1),approach);
            Lift = Mathf.Lerp(Lift,Mathf.Clamp(rise/16,-1,1),approach);

            // Signed centripetal acceleration. Suppress unstable headings
            // when turning on the spot or crossing zero during a reversal.
            float lateral = Vector3.Cross(last,horizontal).y / (Mathf.Max(1,Mathf.Max(speed,last.magnitude))*dt);
            float authority = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,9,speed));
            float arc = -Mathf.Atan2(lateral,16)*Mathf.Rad2Deg;
            float demand = Mathf.Clamp(1.06f*steer + authority*.91f*arc,-54,54);
            Lead = Mathf.Lerp(Lead,demand,1-Mathf.Exp(-12*dt));
            Bank = Mathf.SmoothDamp(Bank,demand,ref rollVelocity,.21f,245,dt);
            Forearm = Mathf.Lerp(Forearm,Lead,1-Mathf.Exp(-10*dt));
            trail = Mathf.Lerp(trail,Bank,1-Mathf.Exp(-7*dt));
            Shin = Mathf.Lerp(Shin,trail,1-Mathf.Exp(-9*dt));
        }
    }
}
