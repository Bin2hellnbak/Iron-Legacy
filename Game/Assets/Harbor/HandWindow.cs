using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // The fitting pose is stationary during contact. Keep a temporary
    // unscaled copy of the exposed sleeves and palms. Clip against the moving
    // lips, interpolating across triangles to avoid a serrated skin edge.
    sealed class HandWindow
    {
        public const float Start=.532f;
        enum Boundary { Wrist, Sleeve, Palm, Thumb }
        struct Point
        {
            public Vector3 p,n;
            public Vector4 tangent;
            public Vector2 uv;
            public Vector4 distances;

            public static Point Lerp(Point a,Point b,float t)=>new()
            {
                p=Vector3.LerpUnclamped(a.p,b.p,t),
                n=Vector3.LerpUnclamped(a.n,b.n,t),
                tangent=Vector4.LerpUnclamped(a.tangent,b.tangent,t),
                uv=Vector2.LerpUnclamped(a.uv,b.uv,t),
                distances=Vector4.LerpUnclamped(a.distances,b.distances,t)
            };
        }

        readonly Mesh mesh=new(){name="Receiver opening",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        readonly MeshRenderer renderer;
        readonly List<Point> source=new();
        readonly Point[] a=new Point[10],b=new Point[10];
        readonly List<Vector3> pos=new(),normal=new();
        readonly List<Vector2> uv=new();
        readonly List<Vector4> tangent=new();
        readonly List<int> indices=new();

        public HandWindow(SkinnedMeshRenderer pilot,Mesh pose,int[] section,System.Func<int,int,int,bool> gusset)
        {
            var obj=new GameObject("Receiver opening");
            obj.transform.SetParent(pilot.transform,false);
            obj.layer=pilot.gameObject.layer;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=pilot.sharedMaterial;
            renderer.enabled=false;
            mesh.MarkDynamic();
            var points=pose.vertices;
            var normals=pose.normals;
            var tangents=pose.tangents;
            var tex=pilot.sharedMesh.uv;
            var tris=pose.GetTriangles(0);
            for(int i=0;i<tris.Length;i+=3)
            {
                int layer=Max(section[tris[i]],Max(section[tris[i+1]],section[tris[i+2]]));
                if(layer!=5 || gusset(tris[i],tris[i+1],tris[i+2]))continue;
                for(int j=i;j<i+3;j++)
                {
                    int k=tris[j];
                    source.Add(new Point {p=points[k],n=normals[k],uv=tex[k],
                        tangent=tangents.Length>k?tangents[k]:default,distances=new Vector4(
                            FittingHands.Wrist(points[k]),FittingHands.Sleeve(points[k]),
                            FittingHands.Seam(points[k]),FittingHands.Thumb(points[k]))});
                }
            }
        }

        static int Clip(Point[] input,int count,Point[] output,Boundary plane,float stop,float sign=1)
        {
            if(count==0)return 0;
            float Distance(Point v)
            {
                var d=v.distances;
                float value=d[(int)plane];
                if(plane==Boundary.Palm && sign<0)
                {
                    float cuff=SmoothStep(0,1,InverseLerp(.042f,0,Abs(d.x)));
                    value+=.0075f*cuff-.22f*SmoothStep(0,1,InverseLerp(-.013f,-.036f,d.x));
                }
                if(plane==Boundary.Sleeve)
                {
                    // The socket and the elbow have radiused returns.
                    float shoulder=SmoothStep(0,1,InverseLerp(-.49f,-.525f,d.x));
                    float elbow=SmoothStep(0,1,InverseLerp(.041f,0,Abs(d.x+.238f)));
                    value-=sign*(.003f*shoulder+.008f*elbow);
                }
                return sign*(value-stop);
            }
            int write=0;
            Point previous=input[count-1];
            float p=Distance(previous);
            for(int j=0;j<count;j++)
            {
                var v=input[j];
                float q=Distance(v);
                if((p<0)!=(q<0))output[write++]=Point.Lerp(previous,v,p/(p-q));
                if(q>=0)output[write++]=v;
                previous=v;
                p=q;
            }
            return write;
        }

        void Emit(Point[] polygon,int n)
        {
            if(n<3)return;
            int start=pos.Count;
            for(int j=0;j<n;j++)
            {
                var v=polygon[j];
                pos.Add(v.p);normal.Add(v.n);uv.Add(v.uv);tangent.Add(v.tangent);
                if(j<2)continue;
                indices.Add(start);indices.Add(start+j-1);indices.Add(start+j);
            }
        }

        readonly Point[] hand=new Point[10];
        public void Sample(float t)
        {
            bool visible=t>=Start && t<.719f;
            if(renderer.enabled!=visible)renderer.enabled=visible;
            if(!visible)return;
            // Set the skin just inside the machined seam, including the
            // rolled edge of the raised shirt cuff.
            const float overlap=-.0006f;
            float bottom=Gauntlet.Opening(0,t)*.124f+overlap;
            float top=Gauntlet.Opening(1,t)*.132f+overlap;
            // Project the diagonal gate travel onto its own cutting plane.
            float gate=Gauntlet.Opening(2,t)*(.095f+.51f*.116f)+overlap;
            float back=BayPanels.SleeveLimit(-1,t),front=BayPanels.SleeveLimit(1,t);
            pos.Clear();normal.Clear();uv.Clear();tangent.Clear();indices.Clear();
            for(int i=0;i<source.Count;i+=3)
            {
                a[0]=source[i];a[1]=source[i+1];a[2]=source[i+2];
                int m=Clip(a,3,hand,Boundary.Wrist,0);
                if(t<.705f && (a[0].distances.x<0||a[1].distances.x<0||a[2].distances.x<0))
                {
                    int n=Clip(a,3,b,Boundary.Wrist,0,-1);
                    n=Clip(b,n,a,Boundary.Sleeve,-back+.00065f);
                    n=Clip(a,n,b,Boundary.Sleeve,front-.00065f,-1);
                    n=Clip(b,n,a,Boundary.Palm,top,-1);
                    Emit(a,n);
                }
                if(m<3)continue;
                int upper=Clip(hand,m,a,Boundary.Palm,top,-1);
                int palm=Clip(a,upper,b,Boundary.Palm,-bottom);
                Emit(b,palm);
                // The thumb travels through a separate slot in the palm bed.
                float exposed=.092f*SmoothStep(0,1,InverseLerp(.657f,.614f,t));
                if(gate<=bottom || exposed<=0)continue;
                int slot=Clip(a,upper,b,Boundary.Palm,-bottom,-1);
                slot=Clip(b,slot,a,Boundary.Thumb,-bottom-.0012f,-1);
                slot=Clip(a,slot,b,Boundary.Thumb,-gate);
                slot=Clip(b,slot,a,Boundary.Palm,-bottom-exposed);
                Emit(a,slot);
            }
            mesh.Clear();
            mesh.SetVertices(pos);
            mesh.SetNormals(normal);
            mesh.SetTangents(tangent);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
        }

        public void Release()=>Object.Destroy(mesh);
    }
}
