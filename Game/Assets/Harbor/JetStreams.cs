using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // Each pilot builds its own world-space history from the animated outlets.
    // The remote pilot uses the interpolated pose, so no trail packets are needed.
    sealed class JetStreams
    {
        readonly JetHistory history;
        readonly float[] credit=new float[4];
        readonly Material steam=new(Resources.Load<Shader>("Harbor/JetSteam"));
        readonly ParticleSystem bubbles;
        readonly System.Random rng=new(391);
        float Unit()=>(float)rng.NextDouble();
        internal JetStreams(Transform root,bool peer)
        {
            var cloud=new GameObject("Water vapour");
            cloud.transform.SetParent(root,false);
            bubbles=cloud.AddComponent<ParticleSystem>();
            bubbles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=bubbles.main;
            main.playOnAwake=false;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=760;
            main.gravityModifier=-.69f;
            var shape=bubbles.shape;shape.enabled=false;
            var emission=bubbles.emission;emission.enabled=false;
            var fog=cloud.GetComponent<ParticleSystemRenderer>();
            fog.sharedMaterial=steam;
            fog.shadowCastingMode=ShadowCastingMode.Off;
            fog.receiveShadows=false;
            var fade=bubbles.colorOverLifetime;
            fade.enabled=true;
            var curve=new Gradient();
            curve.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.73f,.36f),new GradientAlphaKey(0,1)});
            fade.color=curve;
            history=new GameObject("Dispersing jet trails").AddComponent<JetHistory>();
            history.Setup(peer);
        }

        internal void Submit(int port,Transform camera,Vector3 origin,Vector3 axis,float length,float speed,float strength,bool wet)
        {
            bool boot=port<2;
            float power=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,1,speed));
            history.Emit(port,camera,origin,axis,length,wet?0:power);
            if(!wet)return;
            credit[port]+=Mathf.Min(.05f,Time.deltaTime)*(boot?180:121)*(.54f+strength);
            while(credit[port]>=1)
            {
                credit[port]--;
                Vector3 scatter=new(Unit()-.5f,Unit()-.5f,Unit()-.5f);
                bool mist=Unit()<.44f;
                float diameter=(mist?.18f+.3f*Unit():.024f+.078f*Unit())*(boot?1:.72f);
                bubbles.Emit(new ParticleSystem.EmitParams{
                    position=origin+scatter*.045f,
                    velocity=axis*(1.15f+Unit()*2.65f)+scatter*1.38f,
                    startLifetime=mist?.35f+.28f*Unit():.85f+Unit()*.35f,
                    startColor=new Color(mist?0:1,1,1,mist?.31f:.92f),
                    startSize=diameter},1);
            }
        }
        internal void Hide()=>history.Cut();
        internal void Release()
        {
            if(history)Object.Destroy(history.gameObject);
            Object.Destroy(steam);
        }
    }
}
