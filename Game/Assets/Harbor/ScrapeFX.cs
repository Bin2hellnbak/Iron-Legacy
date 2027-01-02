using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Titanium.Harbor
{
    // Sources stay on the contact patch. Expelled debris remains behind.
    sealed class ScrapeFX
    {
        readonly ParticleSystem sparks,dust;
        readonly Material film;
        readonly AudioSource slide;
        readonly GameObject root=new("Armour contact");
        float amount,carry;
        uint seed=7139;
        float Unit() { seed=1664525*seed+1013904223;return (seed>>8)/16777216f; }
        internal ScrapeFX()
        {
            film=new Material(Resources.Load<Shader>("Harbor/ImpactDust"));
            sparks=Emitter(true);
            dust=Emitter(false);
            slide=root.AddComponent<AudioSource>();
            slide.playOnAwake=false;
            slide.spatialBlend=1;
            slide.dopplerLevel=0;
            slide.minDistance=4;
            slide.maxDistance=42;
            slide.volume=0;
            slide.loop=true;
            HelmetAudio.Route(slide);
            const int rate=32000;
            float[] samples=new float[rate*2];
            float wall=0,grain=0,metal=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                float x=Unit()*2-1;
                wall+=.052f*(x-wall);
                grain+=.51f*(x-grain);
                metal=metal*.979f+(Unit()>.982f?.62f*Unit():0);
                float stress=Sin(t*3352+Sin(137*t)*2)+.47f*Sin(t*8040+wall*.8f)+.21f*Sin(14967*t);
                samples[i]=Clamp((.39f*(grain-wall)+wall*.38f+metal*(.42f*stress+.28f*x))*
                    Min(1,Min(i,samples.Length-1-i)/75f),-1,1);
            }
            slide.clip=AudioClip.Create("Contact grind",samples.Length,1,rate,false);
            slide.clip.SetData(samples,0);
        }

        ParticleSystem Emitter(bool hot)
        {
            var go=new GameObject(hot?"Hot filings":"Scattered soil");
            go.transform.SetParent(root.transform,false);
            var system=go.AddComponent<ParticleSystem>();
            system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=system.main;
            main.playOnAwake=false;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.gravityModifier=hot?1.83f:.3f;
            main.maxParticles=260;
            var shape=system.shape; shape.enabled=false;
            var emission=system.emission; emission.enabled=false;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(hot?
                new Color(1,.22f,.02f):Color.white,.91f)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.84f,.33f),new GradientAlphaKey(0,1)});
            var fade=system.colorOverLifetime;
            fade.enabled=true;
            fade.color=gradient;
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=film;
            if(hot)
            {
                renderer.renderMode=ParticleSystemRenderMode.Stretch;
                renderer.lengthScale=2;
                renderer.velocityScale=.035f;
            }
            system.Play();
            return system;
        }

        internal void Frame(byte kind,Vector3 at,Vector3 v)
        {
            float dt=Min(Time.deltaTime,.05f);
            float speed=Clamp01(v.magnitude/80);
            bool hot=kind==1;
            amount=MoveTowards(amount,kind==0?0:.23f+.77f*speed,dt*(kind==0?7:28));
            slide.volume=GameMix.Effects*amount*(hot || kind==0?.53f:.34f);
            if(amount<=0) {if(slide.isPlaying)slide.Stop();return;}
            if(kind==0)return;
            root.transform.position=at;
            slide.pitch=(hot?.85f:.51f)+speed*.32f;
            if(!slide.isPlaying)slide.Play();
            var behind=-v.normalized;
            var across=Vector3.Cross(behind,Vector3.up);
            carry+=dt*(hot?520:195)*(.35f+.65f*speed);
            while(carry>=1)
            {
                carry--;
                bool fleck=hot && Unit()>.13f;
                float lift=.5f+Unit()*(fleck?4.7f:1.8f);
                Color color=fleck?new Color(1,.84f,.37f,1):kind==2?new Color(.81f,.64f,.42f,.65f):
                    kind==3?new Color(.31f,.22f,.16f,.85f):new Color(.64f,.56f,.48f,.4f);
                var system=fleck?sparks:dust;
                system.Emit(new ParticleSystem.EmitParams{
                    position=at+Vector3.up*.016f+behind*(Unit()*Min(1.35f,dt*v.magnitude)),
                    velocity=behind*(1+Unit()*9)+across*(Unit()-.5f)*7+Vector3.up*lift,
                    startLifetime=fleck?.08f+.21f*Unit():.22f+.4f*Unit(),
                    startSize=fleck?.026f+.058f*Unit():.18f+.46f*Unit(),
                    startColor=color
                },1);
            }
        }

        internal void Release()
        {
            if(slide)Object.Destroy(slide.clip);
            Object.Destroy(film);
            Object.Destroy(root);
        }
    }
}
