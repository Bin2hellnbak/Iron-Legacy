using UnityEngine;

namespace Titanium.Harbor
{
    // Pool one radial impact and a short metal transient at the contact point.
    internal sealed class MetalImpact : MonoBehaviour
    {
        ParticleSystem dust;
        Material material;
        AudioSource hit;
        AudioClip thud, clang, plate;

        void Start() { if(!dust) Init(); }

        void Init()
        {
            var node=new GameObject("Impact at ground contact");
            dust=node.AddComponent<ParticleSystem>();
            dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=dust.main;
            main.playOnAwake=false;
            main.duration=1.6f;
            main.loop=false;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=96;
            var emission=dust.emission;
            emission.enabled=false;
            var size=dust.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.34f,1,1));
            var fade=dust.colorOverLifetime;
            fade.enabled=true;
            var curve=new Gradient();
            curve.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(.66f,0),new GradientAlphaKey(.40f,.24f),new GradientAlphaKey(0,1)});
            fade.color=curve;
            var drag=dust.limitVelocityOverLifetime;
            drag.enabled=true;
            drag.drag=2.5f;
            var renderer=node.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Billboard;
            material=new Material(Resources.Load<Shader>("Harbor/ImpactDust"));
            renderer.sharedMaterial=material;
            hit=node.AddComponent<AudioSource>();
            HelmetAudio.Route(hit);
            hit.playOnAwake=false;
            hit.spatialBlend=GetComponent<HarborWalk>() ? .89f : 1;
            hit.minDistance=4.8f;
            if(hit.spatialBlend==1)
            {
                hit.rolloffMode=AudioRolloffMode.Linear;
                hit.maxDistance=38;
            }
            hit.priority=36;
            hit.dopplerLevel=0;
            thud=Impact();
            clang=Resources.Load<AudioClip>("Harbor/Steel5");
            plate=Resources.Load<AudioClip>("Harbor/Boot5");
        }

        static AudioClip Impact()
        {
            const int rate=44100;
            var signal=new float[rate];
            var random=new System.Random(42);
            float low=0;
            for(int i=0;i<signal.Length;i++)
            {
                float t=i/(float)rate, a=2*Mathf.PI*t;
                float noise=(float)random.NextDouble()*2-1;
                low+=.09f*(noise-low);
                float body=Mathf.Sin(52*a+7*(1-Mathf.Exp(-52*t)))*Mathf.Exp(-11*t);
                float steel=(Mathf.Sin(306*a)+.62f*Mathf.Sin(684*a)+.23f*Mathf.Sin(1173*a))*Mathf.Exp(-8*t);
                float contact=(.23f*noise+low)*Mathf.Exp(-35*t);
                // A second, lower resonance trails the sharp boot attack as the
                // suspension bottoms out. Soft saturation leaves room for the samples.
                float delay=Mathf.Max(0,t-.046f);
                float load=Mathf.Sin(2*Mathf.PI*78*delay)*Mathf.Exp(-8*delay);
                float mixed=.89f*body+.54f*load+.22f*steel+.61f*contact;
                signal[i]=Mathf.Min(1,t*760)*mixed/Mathf.Sqrt(1+1.65f*mixed*mixed);
            }
            var clip=AudioClip.Create("Plate compression",rate,1,rate,false);
            clip.SetData(signal,0);
            return clip;
        }

        internal void Strike(Vector3 pos,float force)
        {
            if(!dust) Init();
            var point=pos+Vector3.up*.06f;
            dust.transform.position=point;
            GameMix.Level(hit,.94f+.06f*force);
            hit.pitch=1-.105f*force;
            hit.PlayOneShot(thud);
            hit.PlayOneShot(clang,.69f);
            hit.PlayOneShot(plate,.79f);
            var random=new System.Random(Time.frameCount);
            float Rand() => (float)random.NextDouble();
            dust.Play();
            for(int i=0;i<62;i++)
            {
                float a=2*Mathf.PI*(i+Rand())/62;
                Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var p=new ParticleSystem.EmitParams
                {
                    position=point+dir*(.08f+.27f*Rand()),
                    velocity=dir*(1+Rand()*4+force)+Vector3.up*(.6f+Rand()*1.4f),
                    rotation=Rand()*360,
                    angularVelocity=Rand()*100-50,
                    startLifetime=.49f+.86f*Rand(),
                    startSize=.52f+Rand()*.78f,
                    startColor=Color.Lerp(new Color(.39f,.36f,.32f,.62f),new Color(.84f,.81f,.74f,.56f),Rand())
                };
                dust.Emit(p,1);
            }
        }

        void OnDisable()
        {
            if(hit) hit.Stop();
            if(dust) dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        void OnDestroy()
        {
            if(dust) Destroy(dust.gameObject);
            if(thud) Destroy(thud);
            if(material) Destroy(material);
        }
    }
}
