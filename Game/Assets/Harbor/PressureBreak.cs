using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // An original two-front pressure crack and a decaying low-frequency tail.
    // Render once per rig. No noise generation or allocations in the audio callback.
    internal static class PressureBreak
    {
        internal const int Rate=44100;
        internal static AudioClip Clip()
        {
            var clip=AudioClip.Create("Pressure break",Rate*3/2,1,Rate,false);
            var samples=new float[clip.samples];
            var random=new System.Random(186);
            float low=0, body=0, previous=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/Rate;
                float white=(float)random.NextDouble()*2-1;
                body+=(white-body)*.128f;
                low+=(body-low)*.022f;
                float snap=white-previous;
                previous=white;
                float Front(float a)
                {
                    if(a<0)return 0;
                    float attack=Min(1,a*1150);
                    float phase=2*PI*(37*a+.94f*(1-Exp(-94*a))+.62f*(1-Exp(-12*a)));
                    return attack*(.68f*Sin(phase)*Exp(-8*a)+
                        (.25f*snap+2.12f*(body-low))*Exp(-51*a)+1.53f*low*Exp(-6*a));
                }
                float air=low*(1-Exp(-26*t))*Exp(-4.7f*t);
                float wave=Front(t)+.74f*Front(t-.094f)+.22f*Front(t-.224f)+2.6f*air;
                samples[i]=.91f*wave/Sqrt(.76f+wave*wave)*Clamp01((1.5f-t)*12);
            }
            clip.SetData(samples,0);
            return clip;
        }
    }
}
