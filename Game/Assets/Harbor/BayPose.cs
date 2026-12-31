using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // The mechanism clock is held with both rams withdrawn during the lift.
    // All times here are real seconds since the pilot finished turning.
    static class BayPose
    {
        const float Stroke=1.65f;
        public const float Raise=5*Stroke, Ready=Raise+1.44f, Duration=8*Stroke+Ready-Raise;
        public static float Clock(float t) => (t-Clamp(t-Raise,0,Ready-Raise))*BayTools.Beat/Stroke;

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
                Turn(1,-3-6*flex-15*(1-lift),0,17+52*lift+2*settle);
                Turn(2,-9-24*flex+17*lift,6*lift,5*lift);
                Turn(3,3-8*wrist,-18*wrist,3*settle);
            }
        }
    }
}
