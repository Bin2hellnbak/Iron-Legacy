using UnityEngine;

namespace Titanium.Harbor
{
    public sealed class HarborAudio : MonoBehaviour
    {
        readonly AudioSource[] voices = new AudioSource[4];
        readonly AudioClip[,] takes = new AudioClip[3,6];
        readonly int[] previous = { -1, -1, -1 };
        readonly AudioClip[] boots = new AudioClip[6];
        AudioSource motor;
        bool remote;
        AudioClip open, close;
        int voice;
        float lastImpact=-1;
        readonly System.Random noise=new(75);

        void Awake()
        {
            remote=!GetComponent<HarborWalk>();
            for(int i=0;i<voices.Length;i++)
            {
                var source = voices[i] = new GameObject("Shoe contact " + i).AddComponent<AudioSource>();
                HelmetAudio.Route(source);
                source.playOnAwake = false;
                source.spatialBlend = 1;
                source.dopplerLevel = 0;
                source.minDistance = 2.1f;
                source.maxDistance = 18;
                source.rolloffMode = remote ? AudioRolloffMode.Linear : AudioRolloffMode.Logarithmic;
            }
            for(int i=0;i<3;i++)
            for(int j=0;j<6;j++) takes[i,j]=Take((Surface)i,j);
            for(int i=0;i<boots.Length;i++) boots[i]=Resources.Load<AudioClip>("Harbor/Boot"+i);
            open=Resources.Load<AudioClip>("Harbor/VisorOpen");
            close=Resources.Load<AudioClip>("Harbor/VisorClose");
            // A peer needs independent contact cooldowns and a visor motor,
            // but the shoreline ambience belongs to the listener.
            if(remote) return;
            var surf=new GameObject("Outside wind").AddComponent<AudioSource>();
            surf.transform.SetParent(transform,false);
            HelmetAudio.Route(surf);
            surf.clip=Wind(9);
            GameMix.Level(surf,.17f);
            surf.loop=true;
            surf.Play();
        }

        void OnDisable()
        {
            foreach(var v in voices) if(v) v.Stop();
            if(motor) motor.Stop();
            lastImpact=-1;
        }

        void OnDestroy()
        {
            foreach (var voice in voices) if (voice) Destroy(voice.gameObject);
        }

        public static AudioClip Take(Surface surface,int index) =>
            Resources.Load<AudioClip>("Harbor/"+surface+index);

        AudioClip Wind(float seconds)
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
                samples[i]=(.25f*deep+.055f*low)*(.70f+.3f*wave)*Mathf.Clamp01(Mathf.Min(t,seconds-t)*5);
            }
            var clip=AudioClip.Create("Shore wind",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        public void Servo(Faceplate visor)
        {
            if (!motor)
            {
                motor=new GameObject("Visor drive").AddComponent<AudioSource>();
                motor.transform.SetParent(visor.Head,false);
                motor.transform.localPosition=new Vector3(0,.106f,.053f);
                if(remote) HelmetAudio.Route(motor);
                motor.playOnAwake=false;
                motor.spatialBlend=remote?1:.8f;
                motor.dopplerLevel=0;
                motor.minDistance=2.9f;
                GameMix.Level(motor,.46f);
                if(remote)
                {
                    motor.rolloffMode=AudioRolloffMode.Linear;
                    motor.maxDistance=16;
                }
            }
            motor.clip=visor.Open ? open : close;
            motor.pitch=.94f;
            motor.Play();
        }

        public void StopServo() => motor?.Stop();

        public void Step(Vector3 position,float force,bool landing,bool armoured=false)
        {
            if (!landing && Time.unscaledTime-lastImpact<.14f) return;
            if (!Footing.Contact(position, out var hit, out var kind)) return;
            lastImpact=Time.unscaledTime;
            int surface=(int)kind;
            int start=force>.71f?2:0;
            int index=landing?5:start+noise.Next(3);
            if(!landing && index==previous[surface]) index=start+(index-start+1)%3;
            previous[surface]=index;
            AudioSource source=voices[voice++ % voices.Length];
            source.clip=takes[surface,index];
            GameMix.Level(source,landing ? .36f : Mathf.Lerp(.14f, .29f, force));
            source.pitch=(landing?.93f:.96f+force*.06f)+(float)noise.NextDouble()*.045f;
            source.transform.position = hit.point;
            if (armoured)
            {
                GameMix.Level(source,landing ? .4f : Mathf.Lerp(.19f,.30f,force));
                source.pitch *= .91f;
                source.PlayOneShot(takes[surface,index],.58f);
                source.PlayOneShot(boots[index],.92f);
            }
            else source.Play();
        }
    }
}
