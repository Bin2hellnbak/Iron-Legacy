using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Swept contact against the visible waterline. Each pilot owns one
    // independent ring and one pooled, world-space spray emitter.
    sealed class SurfaceWake
    {
        readonly int ring,trail,direction;
        readonly System.Random noise=new(511);
        Vector3 last,forward;
        float wash,budget;
        bool primed,armed;
        float lockout;
        AudioSource waterLoop;
        ParticleSystem spray;
        Material film;
        AudioSource splash;
        float Unit()=>(float)noise.NextDouble();

        internal SurfaceWake(bool peer)
        {
            ring=Shader.PropertyToID(peer?"_EntryB":"_EntryA");
            trail=Shader.PropertyToID(peer?"_WakeB":"_WakeA");
            direction=Shader.PropertyToID(peer?"_HeadingB":"_HeadingA");
        }

        internal static float Entry(float down,float speed,bool suit)=>
            Clamp01((suit?.28f:.12f)+down*(suit?.031f:.019f)+speed*.004f);

        internal static float Skim(float height,float speed)=>
            SmoothStep(0,1,InverseLerp(3.6f,.21f,height))*SmoothStep(0,1,InverseLerp(3,39,speed));

        internal void Step(Vector3 where,bool armour,bool flying,float dt)
        {
            var from=last;
            last=where;
            if(!primed || dt<=0 || (where-from).sqrMagnitude>100)
            {
                primed=true;
                Clear();
                armed=where.y>HarborWalk.Sea+.3f;
                return;
            }
            float h=where.y-HarborWalk.Sea;
            lockout=Max(0,lockout-dt);
            if(h>.58f && lockout==0)armed=true;
            bool crosses=armed && from.y>HarborWalk.Sea && h<=0;
            if(!crosses && (h>3.6f || h<0 || !flying) && wash==0) return;
            var v=(where-from)/dt;
            Vector3 flat=new(v.x,0,v.z);
            float speed=flat.magnitude;
            if(crosses)
            {
                armed=false;
                lockout=.72f;
                var at=Vector3.Lerp(from,where,InverseLerp(from.y,where.y,HarborWalk.Sea));
                float power=Entry(Max(0,-v.y),speed,armour);
                Shader.SetGlobalVector(ring,new Vector4(at.x,at.z,Time.time,power));
                Prepare();
                splash.transform.position=at;
                splash.pitch=armour?.78f:.99f;
                splash.PlayOneShot(splash.clip,.32f+.58f*power);
                for(int i=0;i<42+(int)(power*246);i++)
                {
                    float a=Unit()*PI*2;
                    Vector3 radial=new(Cos(a),0,Sin(a));
                    float lift=(.26f+.78f*Unit())*(2.8f+7.2f*power);
                    Emit(at+radial*(.11f+.3f*Unit()),radial*(.62f+Unit()*4.6f*power)+Vector3.up*lift+
                        Vector3.ClampMagnitude(flat*.075f,3),power,lift);
                }
            }
            float target=flying?Skim(h,speed)*SmoothStep(0,1,InverseLerp(-.51f,-.03f,h)):0;
            bool dry=target>0 && Physics.Raycast(where+Vector3.up*(.08f+Max(0,-h)),Vector3.down,Max(0,h)+.09f,1,QueryTriggerInteraction.Ignore);
            if(dry)target=0;
            if(target>0) forward=flat.normalized;
            wash=Lerp(wash,target,1-Exp(-dt*(target>wash?6:3.5f)));
            if(wash<.002f && target==0)wash=0;
            if(wash>0)
            {
                Prepare();
                waterLoop.transform.position=new Vector3(where.x,HarborWalk.Sea,where.z)-forward*1.2f;
                waterLoop.volume=.52f*GameMix.Effects*wash;
                waterLoop.pitch=Lerp(waterLoop.pitch,.87f+.21f*Clamp01(speed/81),1-Exp(-3*dt));
                if(!waterLoop.isPlaying)waterLoop.Play();
            }
            else if(waterLoop && waterLoop.isPlaying)waterLoop.Stop();
            if(wash<=0) { Shader.SetGlobalVector(trail,Vector4.zero); return; }
            Vector3 wake=where-forward*Min(3,speed*.056f);
            Shader.SetGlobalVector(trail,new Vector4(wake.x,wake.z,wash,Clamp(speed*.62f,5,36)));
            Shader.SetGlobalVector(direction,new Vector4(forward.x,forward.z,0,0));
            if(dry || h<-.5f) return;
            budget+=dt*wash*(95+speed*6.8f);
            Vector3 side=Vector3.Cross(Vector3.up,forward);
            while(budget>=1)
            {
                budget--;
                Vector3 origin=Vector3.Lerp(from,where,Unit())-forward*Min(3,speed*.056f);
                origin.y=HarborWalk.Sea+.04f;
                Vector3 axis=side*(Unit()>.5f?1:-1);
                float lift=1.25f+Unit()*4.6f*wash;
                Emit(origin+axis*Unit()*.56f,axis*(1.4f+Unit()*4*wash)-forward*Unit()*4+
                    Vector3.up*lift,wash,lift);
            }
        }

        void Emit(Vector3 p,Vector3 v,float amount,float lift)
        {
            bool mist=Unit()<.34f;
            float width=mist?(.37f+.79f*Unit())*(.56f+amount):.048f+.122f*Unit();
            spray.Emit(new ParticleSystem.EmitParams { position=p,velocity=v,
                rotation=Unit()*360,startSize=width,startColor=new Color(.68f,.91f,1,mist?.54f:.94f),
                startLifetime=Min(1.62f,lift*.19f+.035f) },1);
        }

        void Prepare()
        {
            if(spray) return;
            var go=new GameObject("Sea spray");
            spray=go.AddComponent<ParticleSystem>();
            spray.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=spray.main;
            main.playOnAwake=false;
            main.gravityModifier=1;
            main.maxParticles=780;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=spray.shape; shape.enabled=false;
            var emission=spray.emission; emission.enabled=false;
            var fade=spray.colorOverLifetime;
            fade.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.81f,.5f),new GradientAlphaKey(0,1)});
            fade.color=gradient;
            film=new Material(Resources.Load<Shader>("Harbor/ImpactDust"));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial=film;
            waterLoop=WaterNoise.Source(go.transform,"Breaking wash",true);
            splash=go.AddComponent<AudioSource>();
            GameMix.Level(splash,1);
            splash.spatialBlend=1;
            splash.minDistance=5;
            splash.dopplerLevel=0;
            splash.playOnAwake=false;
            HelmetAudio.Route(splash);
            var clip=AudioClip.Create("Water displacement",54000,1,36000,false);
            var samples=new float[clip.samples];
            float low=0,high=0,bass=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/36000f,n=2*Unit()-1;
                high+=.54f*(n-high); low+=.061f*(n-low);bass+=.018f*(n-bass);
                float hiss=(.72f+.28f*Sin(42*t+Sin(73*t)))*Exp(-3.8f*t);
                samples[i]=Clamp((bass*3.27f*Exp(-8*t)+low*1.32f*Exp(-4.4f*t)+
                    high*.53f*hiss)*Min(1,650*t)*Min(1,10*(1.5f-t)),-.94f,.94f);
            }
            clip.SetData(samples,0);splash.clip=clip;
        }

        internal void Clear()
        {
            armed=false;
            lockout=wash=budget=0;
            if(waterLoop)waterLoop.Stop();
            Shader.SetGlobalVector(trail,Vector4.zero);
            Shader.SetGlobalVector(ring,Vector4.zero);
        }
        internal void Release()
        {
            Clear();
            if(waterLoop)Object.Destroy(waterLoop.clip);
            if(splash) Object.Destroy(splash.clip);
            if(spray) Object.Destroy(spray.gameObject);
            if(film) Object.Destroy(film);
        }
    }
}
