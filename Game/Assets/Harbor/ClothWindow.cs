using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Both temporary openings cut the visible fabric at the moving metal
    // edges. Share the polygon interpolation, vertex buffers and lifetime.
    abstract class ClothWindow
    {
        protected enum Boundary { Wrist, Sleeve, Palm, Thumb, Bank }
        protected struct Point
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

        readonly Mesh mesh=new(){indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        protected readonly MeshRenderer renderer;
        protected readonly Point[] a=new Point[10],b=new Point[10];
        readonly List<Vector3> pos=new(),normal=new();
        readonly List<Vector2> uv=new();
        readonly List<Vector4> tangent=new();
        readonly List<int> indices=new();

        protected ClothWindow(SkinnedMeshRenderer pilot,string label)
        {
            mesh.name=label;
            var obj=new GameObject(label);
            obj.transform.SetParent(pilot.transform,false);
            obj.layer=pilot.gameObject.layer;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=pilot.sharedMaterial;
            renderer.enabled=false;
            mesh.MarkDynamic();
        }

        protected static int Clip(Point[] input,int count,Point[] output,Boundary plane,float stop,float sign=1)
        {
            if(count==0)return 0;
            float Distance(Point v)
            {
                if(plane==Boundary.Bank)return sign*(v.distances.x-stop);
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
                    value-=sign*(.014f*shoulder+.008f*elbow);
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

        protected void Emit(Point[] polygon,int n)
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

        protected void Begin()
        {
            pos.Clear();normal.Clear();uv.Clear();tangent.Clear();indices.Clear();
        }

        protected void Commit()
        {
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
