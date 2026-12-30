using UnityEngine;

namespace Titanium.Harbor
{
    // Use the physical flight to time the pose. Both feet extend before impact,
    // even on a short jump onto a ramp or a long fall off the deck.
    public sealed class JumpMotion
    {
        public float Load { get; private set; }
        public float Flight { get; private set; }
        public float Tuck { get; private set; }
        public float Impact { get; private set; }
        public float Lead { get; private set; }
        public float Forward { get; private set; }
        public float Rise { get; private set; }
        float launch, airborne, recovery, force;
        bool wasGrounded;

        static float Ease(float f) => Mathf.SmoothStep(0,1,f);

        public void Reset()
        {
            launch=airborne=recovery=force=Load=Flight=Tuck=Impact=Forward=Rise=0;
            Lead=1;
            wasGrounded=true;
        }

        public bool PushOff(bool ready, bool grounded, bool powered, float dt)
        {
            if (launch==0 && !ready) return false;
            float delay=powered ? .09f : .067f;
            launch+=dt;
            if (grounded && launch<delay)
            {
                Load=Ease(launch/delay);
                return false;
            }
            launch=0;
            return true;
        }

        public void Step(Transform root, bool grounded, float vertical, float phase,
            float speed, float power, float dt)
        {
            if (launch==0) Load=Mathf.MoveTowards(Load,0,dt*11);
            if (!grounded)
            {
                if (wasGrounded)
                {
                    Lead=phase>.27f && phase<.77f ? 1 : -1;
                    Forward=Ease(speed/4);
                    force=0;
                }
                airborne+=dt;
                Rise=Mathf.InverseLerp(-4,5,vertical);
                float distance=2;
                if (vertical<0 && Physics.Raycast(root.position+Vector3.up*.14f, Vector3.down,
                    out var hit,2.2f,1,QueryTriggerInteraction.Ignore))
                    distance=hit.distance-.14f;
                float extend=Ease(distance/Mathf.Max(.27f,-vertical*.11f));
                Flight=Ease(airborne/.135f)*extend;
                Tuck=Ease(airborne/.25f)*Ease(distance/Mathf.Max(.4f,-vertical*.18f));
            }
            else
            {
                if (!wasGrounded)
                {
                    force=Mathf.InverseLerp(2.2f,6.4f,-vertical);
                    recovery=0;
                }
                airborne=Flight=Tuck=0;
                recovery+=dt;
            }
            float peak=.077f+.019f*power;
            Impact=force*Ease(recovery/peak)*(1-Ease((recovery-peak)/(.21f+.08f*power)));
            wasGrounded=grounded;
        }

        public Vector3 Ankle(int side)
        {
            bool front=side==Lead;
            float stride=front ? .217f : -.288f;
            float clearance=front ? .18f+.077f*Forward : .115f;
            float z=Mathf.Lerp(-.08f, stride, Forward) + (front ? .044f : -.056f)*Tuck;
            float y=.111f+clearance*Tuck+.035f*Rise;
            return new Vector3(side*Mathf.Lerp(.145f,.105f,Forward),y,z);
        }

        public float Pitch(int side) => 8+Rise*14+Tuck*(side==Lead ? 2 : 19);
    }
}
