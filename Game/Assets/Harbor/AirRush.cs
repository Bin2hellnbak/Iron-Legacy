using UnityEngine;

namespace Titanium.Harbor
{
    // Listener-relative airflow, independent of the suit and the port loops.
    sealed class AirRush
    {
        readonly AudioSource source;
        float pressure,phase;
        internal Vector3 Shake {get;private set;}
        internal AirRush(Transform listener)
        {
            source=new GameObject("Airflow").AddComponent<AudioSource>();
            source.transform.SetParent(listener,false);
            HelmetAudio.Route(source);
            source.playOnAwake=false;
            source.volume=0;
            source.loop=true;
            source.clip=Make();
        }

        internal static float Strength(float speed)=>Mathf.Pow(Mathf.InverseLerp(6,81,speed),.78f);
        internal void Step(float speed,float dt,bool paused)
        {
            float target=paused?0:Strength(speed);
            pressure=paused?0:Mathf.Lerp(pressure,target,1-Mathf.Exp(-dt*(target>pressure?3.9f:7.2f)));
            phase+=dt*(6+10*pressure);
            float Gust(float seed)=>Mathf.PerlinNoise(seed,phase)*2-1;
            float flutter=Gust(51.4f);
            Shake=new Vector3(Gust(21.1f),Gust(73.6f),.62f*flutter)*(.42f*pressure);
            source.volume=GameMix.Effects*pressure*(.65f+.10f*flutter);
            source.pitch=.73f+.39f*pressure+.025f*flutter;
            if(pressure>.003f && !source.isPlaying) source.Play();
            if(pressure<=.003f && source.isPlaying) source.Stop();
        }
        internal void Release()
        {
            if(source) Object.Destroy(source.clip);
        }

        // Stereo turbulent flow. Shared low frequencies with independent
        // ribbons of air in each ear and a seamless, equal-power loop join.
        static AudioClip Make()
        {
            const int rate=32000,count=rate*13,overlap=rate;
            var data=new float[count*2];
            var noise=new System.Random(7021);
            float rumble=0,body=0,dc=0,left=0,right=0;
            for(int i=0;i<count+overlap;i++)
            {
                float n=(float)noise.NextDouble()*2-1;
                rumble+=.023f*(n-rumble);
                body+=.103f*(n-body);
                dc+=.0062f*(rumble-dc);
                left+=.31f*((float)noise.NextDouble()*2-1-left);
                right+=.31f*((float)noise.NextDouble()*2-1-right);
                float t=i/(float)rate;
                float swell=.84f+.10f*Mathf.Sin(t*2.32f+Mathf.Sin(4*t))+.083f*Mathf.Cos(t*6.32f+.48f*Mathf.Sin(13*t));
                float bed=((rumble-dc)*.99f+body*.24f)*swell;
                float gain=i<overlap?Mathf.Sin(i*(1.570796f/overlap)):i>=count?Mathf.Cos((i-count)*(1.570796f/overlap)):1;
                int k=2*(i%count);
                data[k]+=gain*(bed+left*(.071f+.023f*Mathf.Sin(t*4.13f)));
                data[k+1]+=gain*(bed+right*(.071f+.021f*Mathf.Sin(t*3.47f)));
            }
            var clip=AudioClip.Create("Air shear",count,2,rate,false);
            clip.SetData(data,0);
            return clip;
        }
    }
}
