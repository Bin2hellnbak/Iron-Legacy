using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Lens positions are in screen-height units. The same bead survives head
    // movement and leaves a short history in glass space when it breaks loose.
    sealed class VisorRain
    {
        struct Bead
        {
            internal Vector2 p,velocity;
            internal float radius,age,life,pin,phase,impact;
        }
        struct Trace
        {
            internal Vector2 a,b;
            internal float radius,remaining;
        }
        const int MaxDrops=10,History=192,Capacity=History+14*MaxDrops;
        readonly Bead[] beads=new Bead[MaxDrops];
        readonly Trace[] tracks=new Trace[History];
        readonly Vector3[] vertices=new Vector3[4*Capacity];
        readonly Vector4[] data=new Vector4[4*Capacity];
        readonly int[] indices=new int[6*Capacity];
        readonly System.Random random=new(9313);
        readonly Mesh mesh=new(){name="Water on the faceplate"};
        readonly Material lens=new(Resources.Load<Shader>("Harbor/RainGlass"));
        int count,cursor;
        float delay;
        internal bool Visible=>count>0;
        float Unit()=>(float)random.NextDouble();

        internal VisorRain()
        {
            mesh.MarkDynamic();
            for(int i=0;i<Capacity;i++)
            {
                int j=i*6,k=i*4;
                indices[j]=k;indices[j+1]=indices[j+4]=k+1;
                indices[j+2]=indices[j+3]=k+3;indices[j+5]=k+2;
            }
        }

        internal void Clear()
        {
            if(count>0)
            {
                System.Array.Clear(beads,0,beads.Length);
                System.Array.Clear(tracks,0,tracks.Length);
            }
            count=0;
            delay=.14f;
        }

        internal void Step(Camera camera,float rain,float speed,float dt)
        {
            count=0;
            float up=camera.transform.forward.y;
            float sky=SmoothStep(0,1,InverseLerp(.03f,.87f,up));
            float pull=1-sky;
            float aspect=camera.aspect;
            // Occasional direct hits. Looking down leaves only the old water.
            float flux=rain*Lerp((.41f+sky*2.45f)*Clamp01(1.2f+up*2.6f),1.03f,speed);
            delay-=dt*flux;
            if(delay<=0 && flux>.01f)
            {
                delay=.49f+.88f*Unit();
                for(int i=0;i<MaxDrops;i++)
                {
                    if(beads[i].life>0)continue;
                    beads[i]=new Bead{p=new Vector2((Unit()-.5f)*aspect*.9f,Unit()*.76f-.29f),
                        radius=.011f+Unit()*.013f,impact=speed,life=Lerp(2.2f+Unit()*1.65f,.175f+.044f*Unit(),speed),
                        phase=6.28f*Unit(),pin=.28f+Unit()*.69f};
                    break;
                }
            }
            for(int i=0;i<History;i++)
            {
                ref Trace mark=ref tracks[i];
                if(mark.remaining<=0)continue;
                mark.remaining=Max(0,mark.remaining-dt*(1+2.5f*speed));
                float age=mark.remaining/.62f;
                Quad(mark.a,mark.b,mark.radius*(.42f+.58f*age),age*.42f,true);
            }
            for(int i=0;i<MaxDrops;i++)
            {
                ref Bead b=ref beads[i];
                if(b.life<=0)continue;
                b.age+=dt;
                if(speed>.02f)b.life=Min(b.life,Lerp(3.4f,.285f,speed));
                b.pin-=dt*(pull+speed*2.7f);
                float run=SmoothStep(0,1,InverseLerp(0,.19f,-b.pin));
                float slide=(.023f+run*(.27f+.66f*Pow(Abs(Sin(b.age*4+b.phase)),5)))*pull;
                float side=b.p.x<0?-1:1;
                var flow=new Vector2(.023f*Sin(b.age*19+b.phase)*run, -slide);
                flow+=speed*new Vector2(side*(.62f+1.95f*speed+Abs(b.p.x)*2.8f),b.p.y*1.21f+slide*.7f);
                b.velocity=Vector2.Lerp(b.velocity,flow,1-Exp(-dt*10));
                var old=b.p;
                b.p+=b.velocity*dt;
                if(b.age>=b.life || Abs(b.p.x)>aspect*.5f+.04f || Abs(b.p.y)>.55f){b.life=0;continue;}
                float fade=Clamp01((b.life-b.age)*(2+9*speed))*Clamp01((.52f-Abs(b.p.y))*13)*Clamp01((aspect*.51f-Abs(b.p.x))*10);
                float radius=b.radius*(1+.36f*Exp(-b.age*16)*Sin(b.age*55))*(1-.21f*run);
                if((old-b.p).sqrMagnitude>.00000004f && b.velocity.sqrMagnitude>.003f)
                    tracks[cursor++%History]=new Trace{a=old,b=b.p,radius=radius*(.23f+.12f*Sin(b.age*40)),remaining=.62f};
                if(b.impact>.39f)
                {
                    // A short irregular corona separates into much smaller drops.
                    float age=Clamp01(b.age/Min(.24f,b.life));
                    float expand=1-Exp(-14*age);
                    float extent=radius*Lerp(.9f,2.23f,b.impact)*expand;
                    for(int k=0;k<11;k++)
                    {
                        float a=b.phase+.5712f*k+.16f*Sin(k*17.5f);
                        float bias=.74f+.29f*Sin(7.16f*k+b.phase);
                        Vector2 ray=new Vector2(1.16f*Cos(a),Sin(a))*(extent*bias);
                        Vector2 head=b.p+ray*(.56f+age);
                        float bead=radius*(.14f+.086f*Cos(k*7.8f))*(1-.51f*age);
                        Quad(head,head-ray*(.52f-.41f*age)-b.velocity*.008f,bead,fade*.74f*(1-age),false);
                    }
                    radius*=.62f*(1-.86f*expand);
                    fade*=.83f;
                }
                else if(b.age<.5f)
                {
                    for(int k=0;k<3;k++)
                    {
                        float a=b.phase+k*2.08f;
                        Vector2 spot=b.p+new Vector2(Cos(a),Sin(a))*radius*(1+1.4f*(1-Exp(-19*b.age)));
                        Quad(spot,spot,radius*(.15f+.039f*k),fade*(1-b.age*2),false);
                    }
                }
                Quad(b.p,b.p-b.velocity*Min(.021f,.019f/Max(.05f,b.velocity.magnitude)),radius,fade,false);
            }
            if(count==0)return;
            // Drop count can shrink. Retire old triangle references before resizing.
            mesh.Clear();
            mesh.SetVertices(vertices,0,count*4);
            mesh.SetUVs(0,data,0,count*4);
            mesh.SetTriangles(indices,0,count*6,0,false);
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(8,4,1));
            var pass=new RenderParams(lens){camera=camera,shadowCastingMode=ShadowCastingMode.Off,
                receiveShadows=false,lightProbeUsage=LightProbeUsage.Off};
            var eye=camera.transform;
            float scale=2*Tan(camera.fieldOfView*Deg2Rad*.5f);
            Graphics.RenderMesh(pass,mesh,0,Matrix4x4.TRS(eye.position+eye.forward,eye.rotation,Vector3.one*scale));
        }

        void Quad(Vector2 a,Vector2 b,float radius,float opacity,bool trail)
        {
            Vector2 delta=b-a;
            float len=delta.magnitude;
            Vector2 along=len>.00001f?delta/len:Vector2.up;
            Vector2 right=new(along.y,-along.x);
            float tail=len/Max(.00001f,radius);
            for(int k=0;k<4;k++)
            {
                float u=k<2?-1:1, v=k==0 || k==3?-1:1+tail;
                int n=count*4+k;
                vertices[n]=a+radius*(right*u+along*v);
                data[n]=new Vector4(u,v,tail,trail?-opacity:opacity);
            }
            count++;
        }
        internal void Release(){Object.Destroy(mesh);Object.Destroy(lens);}
    }
}
