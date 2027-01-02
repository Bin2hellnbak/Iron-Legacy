using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Different resonances for the crown and shoulder shells. Drops arrive
    // independently of the long outdoor ambience and die out in milliseconds.
    sealed class ShellRain
    {
        readonly AudioSource[] impacts=new AudioSource[3];
        readonly System.Random rand=new(3419);
        float wait;
        float Unit()=>(float)rand.NextDouble();

        internal ShellRain(WalkerRig rig)
        {
            for(int i=0;i<impacts.Length;i++)
            {
                var src=new GameObject("Rain on plating").AddComponent<AudioSource>();
                src.transform.SetParent(rig.Bones[i==0?4:i==1?5:13],false);
                src.playOnAwake=false;src.dopplerLevel=0;src.spatialBlend=.82f;
                src.minDistance=1.4f;src.maxDistance=10;
                impacts[i]=src;
                const int rate=32000;
                var wave=new float[5200];
                float f=448+132*i;
                for(int n=0;n<wave.Length;n++)
                {
                    float t=n/(float)rate;
                    float phase=2*PI*f*t;
                    float attack=Min(1,t*4500);
                    float drop=(Unit()-.5f)*Exp(-690*t);
                    float ring=.22f*Sin(phase)*Exp(-42*t)+.17f*Sin(phase*2.29f)*Exp(-65*t)+
                        .095f*Sin(phase*3.93f)*Exp(-99*t);
                    wave[n]=attack*(drop+ring);
                }
                src.clip=AudioClip.Create("Plate resonance",wave.Length,1,rate,false);
                src.clip.SetData(wave,0);
            }
        }
        internal void Step(bool helmet,float rain,float dt)
        {
            wait-=dt*rain;
            if(wait>0 || rain<.01f || dt==0)return;
            var src=impacts[rand.Next(3)];
            src.pitch=.68f+.75f*Unit();
            src.volume=GameMix.Effects*(helmet?.19f:.12f)*(.19f+.81f*Unit())*rain;
            src.Play();
            wait=.014f-.061f*Log(Max(.001f,Unit()));
        }
        internal void Release()
        {
            foreach(var src in impacts)
                if(src){Object.Destroy(src.clip);Object.Destroy(src.gameObject);}
        }
    }
}
