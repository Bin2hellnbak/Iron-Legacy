using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // The fitting pose is stationary during contact. Keep a temporary
    // unscaled copy of the exposed palms and clip it against the moving
    // lips, interpolating across triangles to avoid a serrated skin edge.
    sealed class HandWindow
    {
        struct Point
        {
            public Vector3 p,n;
            public Vector4 tangent;
            public Vector2 uv;
            public float seam;

            public static Point Lerp(Point a,Point b,float t)=>new()
            {
                p=Vector3.LerpUnclamped(a.p,b.p,t),
                n=Vector3.LerpUnclamped(a.n,b.n,t),
                tangent=Vector4.LerpUnclamped(a.tangent,b.tangent,t),
                uv=Vector2.LerpUnclamped(a.uv,b.uv,t),
                seam=Mathf.LerpUnclamped(a.seam,b.seam,t)
            };
        }

        readonly Mesh mesh=new(){name="Receiver opening"};
        readonly MeshRenderer renderer;
        readonly List<Point> source=new();
        readonly Point[] a=new Point[8],b=new Point[8];
        readonly List<Vector3> pos=new(),normal=new();
        readonly List<Vector2> uv=new();
        readonly List<Vector4> tangent=new();
        readonly List<int> indices=new();

        public HandWindow(SkinnedMeshRenderer pilot,Mesh pose)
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
                if(Abs(points[tris[i]].x)<.75f && Abs(points[tris[i+1]].x)<.75f &&
                    Abs(points[tris[i+2]].x)<.75f)continue;
                for(int j=i;j<i+3;j++)
                {
                    int k=tris[j];
                    source.Add(new Point {p=points[k],n=normals[k],uv=tex[k],
                        tangent=tangents.Length>k?tangents[k]:default,seam=FittingHands.Seam(points[k])});
                }
            }
        }

        static int Clip(Point[] input,int count,Point[] output,int plane,float stop)
        {
            if(count==0)return 0;
            float Distance(Point v)=>plane==0?Abs(v.p.x)-stop:plane==1?v.seam+stop:stop-v.seam;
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

        public void Sample(float t)
        {
            bool visible=t>=.657f && t<.719f;
            if(renderer.enabled!=visible)renderer.enabled=visible;
            if(!visible)return;
            // Leave a sub-millimetre overlap against the lining. A wider
            // overlap shows through the gaps under the articulated fingers.
            const float overlap=.0002f;
            float bottom=Gauntlet.Opening(0,t)*.124f+overlap;
            float top=Gauntlet.Opening(1,t)*.132f+overlap;
            pos.Clear();normal.Clear();uv.Clear();tangent.Clear();indices.Clear();
            for(int i=0;i<source.Count;i+=3)
            {
                a[0]=source[i];a[1]=source[i+1];a[2]=source[i+2];
                int n=Clip(a,3,b,0,.765f);
                n=Clip(b,n,a,1,bottom);
                n=Clip(a,n,b,2,top);
                if(n<3)continue;
                int start=pos.Count;
                for(int j=0;j<n;j++)
                {
                    var v=b[j];
                    pos.Add(v.p);normal.Add(v.n);uv.Add(v.uv);tangent.Add(v.tangent);
                    if(j<2)continue;
                    indices.Add(start);indices.Add(start+j-1);indices.Add(start+j);
                }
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
