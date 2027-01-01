using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // The mechanism clock is held with both rams withdrawn during the lift.
    // All times here are real seconds since the pilot finished turning.
    static class BayPose
    {
        // Two bars per station at 120 BPM. Share the sixth shot between
        // the existing arm lift and the faster gauntlet feed that follows.
        public const float Shot=4, Raise=5*Shot, Ready=Raise+1.44f, Duration=8*Shot;

        public static float Clock(float elapsed)
        {
            if(elapsed<=0) return 0;
            if(elapsed>=Duration) return 8*BayTools.Beat;
            if(elapsed>=Raise && elapsed<Ready) return 5*BayTools.Beat-.001f;
            int station=FloorToInt(elapsed/Shot);
            float t=station==5 ? Shot*InverseLerp(Ready,6*Shot,elapsed) : elapsed-station*Shot;
            float phase;
            if(station==7)
            {
                if(t<3.4f) phase=.47f*t/3.4f;
                else if(t<3.94f) phase=Lerp(.47f,.92f,(t-3.4f)/.54f);
                else phase=Lerp(.92f,BayTools.Beat,(t-3.94f)/.06f);
            }
            else if(t<2.5f) phase=.62f*t/2.5f;
            else if(t<3.25f) phase=Lerp(.62f,.94f,(t-2.5f)/.75f);
            else phase=Lerp(.94f,BayTools.Beat,(t-3.25f)/.75f);
            return station*BayTools.Beat+phase;
        }

        static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        public static void Arms(Transform[] bones,float t,float strength)
        {
            for(int i=0;i<2;i++)
            {
                int k=5+8*i, side=2*i-1;
                float u=t-Raise-.082f*i;
                float shoulder=S(0,.81f,u);
                float lift=S(.08f,1.12f,u);
                float flex=S(.025f,.5f,u)-S(.5f,1.24f,u);
                float settle=S(.82f,1.09f,u)-S(1.09f,1.32f,u);
                float wrist=S(.53f,1.34f,u);
                void Turn(int index,float x,float y,float z)
                {
                    var b=bones[k+index];
                    b.localRotation=Quaternion.Slerp(b.localRotation,Quaternion.Euler(x,y*side,z*side),strength);
                }
                Turn(0,0,-3*shoulder,6*shoulder);
                // Make room for the breastplate first, then finish the
                // existing presentation without changing the glove targets.
                float clear=S(-3.44f,-1.61f,u)*(1-lift);
                Turn(1,-3-6*flex-15*(1-lift)+11*clear,0,17+46*lift+2*settle+29*clear);
                Turn(2,-9-24*flex+17*lift,6*lift,5*lift);
                Turn(3,3-8*wrist,-18*wrist,3*settle);
            }
        }
    }
}
