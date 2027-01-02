using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Track the work rather than zooming a wide lens into the pilot.
    static class FitCamera
    {
        public static void Frame(Camera camera,float seconds)
        {
            float pairs=seconds/BayPose.Shot;
            int shot=FloorToInt(pairs);
            float t=pairs-shot;
            float u=SmoothStep(0,1,t)*.65f+t*.35f;
            float x=0, z=0;
            float h, yaw, rise, distance, lens;
            switch(shot)
            {
                case 0: // Arrive between the two rails.
                    h=1.05f; yaw=Lerp(-31,-8,u); rise=.44f-.18f*u;
                    distance=Lerp(4.7f,3.7f,u); lens=34; break;
                case 1:
                    h=.205f; yaw=Lerp(36,14,u); rise=.19f-.11f*u;
                    distance=1.51f-.18f*u; lens=24; z=.04f; break;
                case 2:
                    h=Lerp(.28f,.39f,u); yaw=Lerp(-25,-42,u); rise=.05f;
                    distance=1.66f; lens=25; break;
                case 3:
                    h=Lerp(.61f,.74f,u); yaw=Lerp(17,-8,u); rise=-.035f;
                    distance=1.76f-.19f*u; lens=26; break;
                case 4:
                    h=Lerp(.98f,1.08f,u); yaw=Lerp(-36,-17,u); rise=.18f;
                    distance=1.82f; lens=26; break;
                case 5:
                    h=Lerp(1.31f,1.38f,u); yaw=Lerp(32,6,u); rise=.17f;
                    distance=Lerp(1.73f,1.28f,u); lens=25; z=.088f; break;
                case 6: // Follow the plating from shoulder to gauntlet.
                    if(t<.4f)
                    {
                        h=1.16f; yaw=Lerp(-13,1,t/.4f); rise=.09f;
                        distance=3.25f+.35f*t; lens=30;
                    }
                    else
                    {
                        float feed=SmoothStep(0,1,(t-.4f)/.6f);
                        // Keep the thumb, fingertip stops and cuff in the same close-up.
                        h=Lerp(1.437f,1.408f,feed); yaw=Lerp(20,7,feed); rise=.148f;
                        distance=1.72f-.22f*feed; lens=23;
                        x=Lerp(.692f,.789f,SmoothStep(0,1,Min(1,feed*2))); z=.053f;
                    }
                    break;
                case 7:
                    h=Lerp(1.61f,1.69f,u); yaw=Lerp(-42,-22,u); rise=.075f;
                    distance=1.72f-.23f*u; lens=24; z=.04f; break;
                case 8:
                    h=1.72f+.02f*u; yaw=Lerp(26,5,u); rise=.158f;
                    distance=Lerp(1.62f,1.27f,u); lens=23; z=.062f; break;
                default:
                    h=Lerp(1.46f,1,u); yaw=Lerp(-24,-37,u); rise=-.07f+.37f*u;
                    distance=Lerp(1.98f,4.36f,u); lens=30; break;
            }
            var focus=ServiceBay.Pad+ServiceBay.Turn*new Vector3(x,h,-z);
            var offset=ServiceBay.Turn*Quaternion.Euler(0,-yaw,0)*Vector3.back*distance+Vector3.up*rise;
            camera.fieldOfView=lens;
            camera.transform.SetPositionAndRotation(focus+offset,Quaternion.LookRotation(-offset));
        }
    }
}
