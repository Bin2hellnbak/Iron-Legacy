using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    static class WaterNoise
    {
        // Render a continuous noise bed once. Crossfade the extra half-second
        // into the beginning at equal power so the wrap has no volume dip.
        internal static AudioSource Source(Transform parent,string name,bool wash)
        {
            var source=new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(parent,false);
            source.playOnAwake=false;
            source.loop=true;
            source.volume=0;
            source.dopplerLevel=0;
            source.spatialBlend=wash?1:0;
            source.minDistance=6;
            HelmetAudio.Route(source);
            const int rate=24000,n=rate*7,overlap=rate/2;
            var noise=new System.Random(wash?322:144);
            var data=new float[n];
            float low=0,mid=0,high=0,swell=0;
            for(int i=0;i<n+overlap;i++)
            {
                float t=(float)i/rate,r=2*(float)noise.NextDouble()-1;
                low+=.038f*(r-low);
                mid+=.19f*(r-mid);
                high+=.69f*(r-high);
                swell+=.00073f*(r-swell);
                float foam=(high-mid)*(.27f+.044f*Sin(6*t)+Clamp(2*swell,-.09f,.12f));
                float s=Clamp(foam+(mid-low)*(wash?.68f:.32f)+low*(wash?1.15f:.45f),-.98f,.98f);
                if(i<n)data[i]=s;
                else
                {
                    float a=(i-n)*PI/(2*overlap);
                    data[i-n]=Sin(a)*data[i-n]+Cos(a)*s;
                }
            }
            source.clip=AudioClip.Create(name,n,1,rate,false);
            source.clip.SetData(data,0);
            return source;
        }
    }
}
