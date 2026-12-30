using UnityEngine;

namespace Titanium.Harbor
{
    public sealed class HarborAudio : MonoBehaviour
    {
        AudioSource steps;
        AudioClip sole;
        readonly System.Random noise=new(75);

        void Awake()
        {
            steps=gameObject.AddComponent<AudioSource>();
            steps.playOnAwake=false;
            sole=Clip("Heel and sole",.22f,false);
            AudioSource surf=gameObject.AddComponent<AudioSource>();
            surf.clip=Clip("Shore wind",9,true);
            surf.volume=.17f;
            surf.loop=true;
            surf.Play();
        }

        AudioClip Clip(string title,float seconds,bool wind)
        {
            const int rate=24000;
            var samples=new float[(int)(seconds*rate)];
            float low=0,deep=0;
            for (int i=0;i<samples.Length;i++)
            {
                float t=(float)i/rate;
                float n=(float)noise.NextDouble()*2-1;
                low+=.16f*(n-low);
                deep+=.047f*(low-deep);
                float wave=Mathf.Sin(4*Mathf.PI*t/seconds);
                samples[i]=wind ? (.25f*deep+.055f*low)*(.70f+.3f*wave)*Mathf.Clamp01(Mathf.Min(t,seconds-t)*5) :
                    Mathf.Sin(528*t)*.29f*Mathf.Exp(-35*t)+low*.55f*Mathf.Exp(-26*t)+n*.09f*Mathf.Exp(-65*Mathf.Abs(t-.078f));
            }
            var clip=AudioClip.Create(title,samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        public void Step(float force)
        {
            steps.pitch=.91f+(float)noise.NextDouble()*.18f;
            steps.PlayOneShot(sole,.27f+force*.33f);
        }
    }
}
