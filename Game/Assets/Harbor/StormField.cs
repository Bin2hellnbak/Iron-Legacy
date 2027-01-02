using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // The mesh stores seeds. A drop moves in world metres. Crossing the outside
    // of a local volume wraps it to the far side, beyond the visible fade.
    sealed class StormField
    {
        const int Close=2950, Count=11900;
        readonly Mesh volume;
        readonly Material rain;
        readonly System.Random rng=new(729);
        float Rand()=>(float)rng.NextDouble();
        Vector3 drift;
        float clock;

        internal StormField()
        {
            volume=new Mesh{name="Wind and rain cells"};
            var seeds=new Vector3[4*Count];
            var uv=new Vector4[4*Count];
            var triangles=new int[6*Count];
            for(int i=0;i<Count;i++)
            {
                var seed=new Vector3(Rand(),Rand(),Rand());
                float size=i<Close?12:46;
                float v=Rand();
                for(int k=0;k<4;k++)
                {
                    seeds[4*i+k]=seed;
                    uv[4*i+k]=new Vector4(k<2?-1:1,k==0 || k==3?-1:1,size,v);
                }
                int j=6*i,b=i*4;
                triangles[j]=b;triangles[j+1]=triangles[j+4]=b+1;
                triangles[j+2]=triangles[j+3]=b+3;triangles[j+5]=b+2;
            }
            volume.vertices=seeds;volume.SetUVs(0,uv);volume.triangles=triangles;
            volume.bounds=new Bounds(Vector3.zero,Vector3.one*54);
            volume.UploadMeshData(true);
            rain=new Material(Resources.Load<Shader>("Harbor/StormField"));
        }

        internal void Frame(HarborWalk pilot,float air,float dt)
        {
            var camera=pilot.View;
            float gust=pilot.Clock.Storm;
            clock+=dt;
            Vector3 wind=new(1.14f+gust*2.6f+.46f*Mathf.Sin(clock*1.51f),0,
                .26f+gust*1.15f+.29f*Mathf.Sin(clock*.87f));
            drift+=wind*dt;
            var velocity=pilot.Rig.Motion;
            velocity.y=pilot.Rig.Vertical;
            rain.SetVector("_Drift",new Vector4(drift.x,clock,drift.z,air));
            Vector3 relative=wind-Vector3.ClampMagnitude(velocity,85);
            rain.SetVector("_WindRelative",new Vector4(relative.x,relative.y,relative.z,gust));
            var draw=new RenderParams(rain) {camera=camera,shadowCastingMode=ShadowCastingMode.Off,
                receiveShadows=false,lightProbeUsage=LightProbeUsage.Off};
            Graphics.RenderMesh(draw,volume,0,Matrix4x4.Translate(camera.transform.position));
        }

        internal void Release(){Object.Destroy(rain);Object.Destroy(volume);}
    }
}
