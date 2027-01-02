using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // Paired breathing ports. Released air is independent of the head.
    // A fixed pool shares a single dynamic mesh and one material per pilot.
    internal sealed class HelmetBubbles
    {
        const int Capacity=112;
        struct Air { internal Vector3 at; internal float radius,age,seed,lift; }
        readonly Air[] pool=new Air[Capacity];
        readonly Vector3[] vertices=new Vector3[Capacity*4];
        readonly Vector2[] uv=new Vector2[Capacity*4];
        readonly int[] indices=new int[Capacity*6];
        readonly Mesh mesh=new Mesh {name="Breathing trail"};
        readonly Material film=new Material(Resources.Load<Shader>("Harbor/Breath"));
        readonly System.Random random=new(8197);
        readonly MeshRenderer render;
        float pause;
        AudioSource regulator;
        int remaining,cursor;
        float Unit()=>(float)random.NextDouble();

        internal HelmetBubbles()
        {
            var stream=new GameObject("Air from helmet");
            stream.AddComponent<MeshFilter>().sharedMesh=mesh;
            render=stream.AddComponent<MeshRenderer>();
            render.allowOcclusionWhenDynamic=false;
            render.sharedMaterial=film;
            render.shadowCastingMode=ShadowCastingMode.Off;
            render.receiveShadows=false;
            mesh.MarkDynamic();
            for(int i=0;i<Capacity;i++)
            {
                int k=i*4,t=i*6;
                uv[k]=new(-1,-1);uv[k+1]=new(1,-1);uv[k+2]=new(1,1);uv[k+3]=new(-1,1);
                indices[t]=indices[t+3]=k;
                indices[t+1]=k+2;indices[t+2]=k+1;
                indices[t+4]=k+3;indices[t+5]=k+2;
            }
            mesh.vertices=vertices;
            mesh.uv=uv;
        }

        internal void Draw(Transform camera,Transform head,bool vent,float dt,bool inside=false)
        {
            if(!regulator)
            {
                regulator=new GameObject("Helmet exhaust valve").AddComponent<AudioSource>();
                regulator.transform.SetParent(head,false);
                regulator.playOnAwake=false;
                regulator.clip=Resources.Load<AudioClip>("Harbor/Regulator");
                regulator.dopplerLevel=0;
                regulator.minDistance=1.95f;
                regulator.maxDistance=16;
                regulator.rolloffMode=AudioRolloffMode.Linear;
                regulator.spread=18;
            }
            regulator.spatialBlend=inside?0:1;
            regulator.volume=GameMix.Effects*(inside?.35f:.21f);
            if(vent)
            {
                pause-=dt;
                if(pause<=0)
                {
                    if(remaining==0)
                    {
                        remaining=8+random.Next(5);
                        regulator.pitch=.94f+.1f*Unit();
                        regulator.Play();
                    }
                    for(int side=-1;side<=1;side+=2)
                    {
                        pool[cursor++%Capacity]=new Air {
                            at=head.TransformPoint(side*(.106f+.016f*Unit()),-.017f+.03f*Unit(),-.018f),
                            radius=.013f+.028f*Unit()*Unit(),seed=Unit()*6.28f,lift=.54f+.45f*Unit()
                        };
                    }
                    pause=--remaining==0?1.45f+.68f*Unit():.025f+.052f*Unit();
                }
            }
            else { remaining=0; pause=0; if(regulator.isPlaying)regulator.Stop(); }

            int count=0;
            var bounds=new Bounds(head.position,Vector3.one*.5f);
            Vector3 right=camera.right,up=camera.up;
            for(int i=0;i<Capacity;i++)
            {
                ref Air b=ref pool[i];
                if(b.radius<=0) continue;
                b.age+=dt;
                float phase=b.seed+b.age*6.4f;
                b.at+=new Vector3(.09f+.095f*Mathf.Sin(phase),b.lift,.069f*Mathf.Cos(phase*.77f))*dt;
                float depth=HarborWalk.Sea-b.at.y;
                float distance=(camera.position-b.at).sqrMagnitude;
                if(depth<=0 || b.age>=7 || distance>1024) {b.radius=0; continue;}
                if(distance<.0625f) continue;
                float radius=b.radius*(1+.12f*b.age)*Mathf.Clamp01(b.age*15)*
                    Mathf.Clamp01(depth*10)*Mathf.Clamp01(7-b.age);
                var x=right*(radius*(1.06f+.115f*Mathf.Sin(phase)));
                var y=up*(radius*(.88f+.075f*Mathf.Cos(phase)));
                bounds.Encapsulate(b.at);
                vertices[count++]=b.at-x-y; vertices[count++]=b.at+x-y;
                vertices[count++]=b.at+x+y; vertices[count++]=b.at-x+y;
            }
            if(render.enabled!=(count>0)) render.enabled=count>0;
            if(count==0) return;
            mesh.vertices=vertices;
            mesh.SetTriangles(indices,0,count/4*6,0,false);
            bounds.Expand(.22f);
            mesh.bounds=bounds;
            render.localBounds=bounds;
        }

        internal void Release()
        {
            if(regulator) Object.Destroy(regulator.gameObject);
            if(render) Object.Destroy(render.gameObject);
            Object.Destroy(mesh);
            Object.Destroy(film);
        }
    }
}
