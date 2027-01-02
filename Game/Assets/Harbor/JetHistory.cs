using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // Keep the vapour independent of the outlet, including after flight ends.
    // One dynamic mesh per pilot. Only record a point after meaningful travel.
    [DefaultExecutionOrder(205)]
    internal sealed class JetHistory : MonoBehaviour
    {
        const int Max=184, Row=Max+5;
        internal const float Life=2.25f;
        struct Sample
        {
            internal Vector3 position,impulse;
            internal float stamp,pressure;
            internal bool cut;
        }
        readonly Sample[] history=new Sample[Max*4], tip=new Sample[4];
        readonly int[] count=new int[4],start=new int[4];
        readonly bool[] lit=new bool[4];
        readonly Vector3[] points=new Vector3[Row*8], axes=new Vector3[4];
        readonly Vector4[] data=new Vector4[Row*8];
        readonly int[] indices=new int[Row*24];
        Transform observer;
        Mesh mesh;
        Material vapour;
        MeshRenderer view;
        int vertices,triangles;
        internal void Setup(bool peer)
        {
            mesh=new Mesh{name="Four exhaust histories"};
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            view=gameObject.AddComponent<MeshRenderer>();
            vapour=new Material(Resources.Load<Shader>("Harbor/JetTrail"));
            vapour.SetFloat("_Chase",peer?0:1);
            view.sharedMaterial=vapour;
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.receiveShadows=false;
            view.enabled=false;
            enabled=false;
        }

        int Index(int port,int offset)=>port*Max+(start[port]+offset)%Max;
        internal void Emit(int port,Transform camera,Vector3 nozzle,Vector3 axis,float length,float power)
        {
            if(power<.02f){lit[port]=false;return;}
            enabled=true;
            observer=camera;
            Vector3 source=nozzle+axis*(length*.48f);
            axes[port]=axis*length;
            float now=Time.time;
            var sample=new Sample{position=source,stamp=now,pressure=power,
                impulse=axis*((port<2?5.6f:4.25f)*power)};
            if(count[port]>0)
            {
                var last=history[Index(port,count[port]-1)];
                float step=(source-last.position).sqrMagnitude;
                sample.cut=!lit[port] || step>144 || now-last.stamp>.19f;
                if(!sample.cut && step<1.21f)
                {
                    tip[port]=sample;
                    return;
                }
            }
            lit[port]=true;
            tip[port]=sample;
            if(count[port]==Max)
            {
                start[port]=(start[port]+1)%Max;
                count[port]--;
            }
            history[Index(port,count[port]++)]=sample;
        }

        internal static Vector3 Drift(Vector3 start,Vector3 impulse,float age)=>
            start+impulse*(1-Mathf.Exp(-9*age));

        internal void Cut(){for(int i=0;i<4;i++)lit[i]=false;}

        void LateUpdate()
        {
            float now=Time.time;
            vertices=triangles=0;
            bool active=false;
            for(int port=0;port<4;port++)
            {
                while(count[port]>0 && now-history[Index(port,0)].stamp>Life)
                {
                    start[port]=(start[port]+1)%Max;
                    count[port]--;
                }
                if(count[port]==0 || !observer)continue;
                active=true;
                bool emitting=lit[port] && now-tip[port].stamp<.09f;
                Vector3 last=default,side=default;
                bool link=false;
                for(int j=0;j<count[port];j++)
                {
                    Sample s=history[Index(port,j)];
                    if(s.cut)link=false;
                    float age=now-s.stamp;
                    // A parcel leaves along its own nozzle normal and slows
                    // in the surrounding air. Never re-aim old vapour.
                    if(emitting && age<.0001f)continue;
                    s.position=Drift(s.position,s.impulse,age);
                    Add(s,age,1);
                }
                if(emitting)
                {
                    Sample head=tip[port];
                    if(head.cut)link=false;
                    // Overlap the hot core without extending a rigid beam
                    // past a neighbouring sample at high frame rates.
                    float run=link?Mathf.Min(.43f,Vector3.Distance(last,head.position)*.6f/
                        Mathf.Max(.05f,axes[port].magnitude)):0;
                    for(int j=2;j>=0;j--)
                    {
                        var s=head;
                        s.position+=axes[port]*(j*run*.5f);
                        Add(s,.0019f*j,j*.5f);
                    }
                }

                void Add(Sample s,float age,float join)
                {
                    var p=s.position;
                    Vector3 tangent=link?last-p:axes[port];
                    Vector3 across=Vector3.Cross(tangent,observer.position-p).normalized;
                    if(across.sqrMagnitude<.5f)across=link?side:observer.right;
                    if(link && Vector3.Dot(across,side)<0)across=-across;
                    if(link)across=(across+side*.32f).normalized;
                    float radius=(port<2?1:.68f)*(.07f+.135f*join+.92f*Mathf.Sqrt(age))*
                        Mathf.Lerp(.62f,1,s.pressure);
                    int k=vertices;
                    points[k]=p-across*radius;points[k+1]=p+across*radius;
                    data[k]=new Vector4(-1,age/Life,s.pressure*join,port);
                    data[k+1]=new Vector4(1,age/Life,s.pressure*join,port);
                    if(link)
                    {
                        indices[triangles++]=k-2;indices[triangles++]=k-1;indices[triangles++]=k;
                        indices[triangles++]=k;indices[triangles++]=k-1;indices[triangles++]=k+1;
                    }
                    vertices+=2;
                    last=p;side=across;link=true;
                }
            }
            if(!active)enabled=false;
            view.enabled=triangles!=0;
            if(triangles==0)return;
            mesh.Clear();
            mesh.SetVertices(points,0,vertices);
            mesh.SetUVs(0,data,0,vertices);
            mesh.SetTriangles(indices,0,triangles,0,true);
        }

        void OnDestroy()
        {
            if(mesh)Destroy(mesh);
            if(vapour)Destroy(vapour);
        }
    }
}
