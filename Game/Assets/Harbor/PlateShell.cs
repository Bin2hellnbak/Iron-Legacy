using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // Build the reveal only along an open perimeter. Texture islands may
    // duplicate vertices along a perfectly continuous piece of armour.
    sealed class PlateShell
    {
        readonly List<Vector3> points=new(), normals=new();
        readonly List<Vector4> tangents=new(), bind=new();
        readonly List<Vector2> uv=new();
        readonly List<int> front=new(), graphite=new(), alloy=new();
        public readonly Vector3 centre;
        public readonly Mesh mesh;

        public PlateShell(PlateCuts cuts,int id,List<int> indices)
        {
            var map=new Dictionary<int,int>();
            var bounds=new Bounds(cuts.vertices[indices[0]].p,Vector3.zero);
            foreach(int src in indices)
            {
                if(!map.TryGetValue(src,out int local))
                {
                    map[src]=local=points.Count;
                    var v=cuts.vertices[src];
                    bounds.Encapsulate(v.p);
                    Add(v.p,v.n,v.tangent,v.uv,v.rest);
                }
                front.Add(local);
            }
            centre=bounds.center;
            for(int i=0;i<points.Count;i++) points[i]-=centre;
            if(id!=112) Thicken(id);
            mesh=new Mesh {
                name="MK3 "+id,
                indexFormat=points.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16,
                subMeshCount=id==112?1:3
            };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0,uv);
            mesh.SetUVs(1,bind);
            mesh.SetTriangles(front,0);
            if(id!=112)
            {
                mesh.SetTriangles(graphite,1);
                mesh.SetTriangles(alloy,2);
            }
        }

        void Add(Vector3 p,Vector3 n,Vector4 tangent=default,Vector2 tex=default,Vector4 rest=default)
        {
            points.Add(p);
            normals.Add(n);
            tangents.Add(tangent);
            uv.Add(tex);
            bind.Add(rest);
        }

        public Vector3 Socket(Vector3 normal)
        {
            var target=normal*mesh.bounds.extents.magnitude;
            Vector3 best=points[0];
            foreach(int i in front)
                if((points[i]-target).sqrMagnitude<(best-target).sqrMagnitude) best=points[i];
            return best;
        }

        // Pull the backing towards the axis of the limb. Extruding along
        // individual scan normals folds the lip at a ridge or texture seam.
        // A common affine inset keeps straight edges straight on both sides.
        Vector3 Inner(int id,Vector3 local)
        {
            int station=id/16;
            int side=(id&8)==0?-1:1;
            Vector3 world=centre+local;
            float along=world.x*side;
            Vector3 axis=station switch
            {
                0=>new(.19f*side,.064f,-.015f),
                1=>new(side*(.2f-.096f*world.y),world.y,-.059f),
                2=>new(side*(.21f-.12f*world.y),world.y,-.014f),
                5=>new(world.x,1.525f-.12f*along,-.037f+.21f*Mathf.Max(0,along-.45f)),
                6=>new(0,1.735f,-.018f),
                _=>new(0,world.y,-.03f)
            };
            float fraction=station switch {0=>.105f,1=>.14f,2=>.125f,5=>.115f,6=>.042f,_=>.103f};
            return local*.984f+(axis-world)*fraction;
        }

        void Thicken(int id)
        {
            int count=points.Count;
            var weld=new int[count];
            var keys=new Dictionary<Vector3Int,int>(count);
            for(int i=0;i<count;i++)
            {
                var key=Vector3Int.RoundToInt(points[i]*100000);
                if(!keys.TryGetValue(key,out int root)) keys[key]=root=i;
                weld[i]=root;
            }
            for(int i=0;i<count;i++)
                Add(Inner(id,points[weld[i]]),-normals[i]);
            var edges=new HashSet<(int,int)>();
            void Edge(int a,int b)
            {
                a=weld[a]; b=weld[b];
                if(a!=b && !edges.Remove((b,a))) edges.Add((a,b));
            }

            for(int i=0;i<front.Count;i+=3)
            {
                int a=front[i], b=front[i+1], c=front[i+2];
                // The imported head already has an inward-facing liner. An
                // offset copy of those triangles would poke through the paint.
                if(uv[a].x<-.5f || uv[b].x<-.5f || uv[c].x<-.5f) continue;
                graphite.Add(count+c); graphite.Add(count+b); graphite.Add(count+a);
                Edge(a,b); Edge(b,c); Edge(c,a);
            }
            foreach(var (a,b) in edges)
            {
                Vector3 p=points[a], q=points[b], r=points[count+a], s=points[count+b];
                // Narrow chamfer catches a highlight, then a dark gasket
                // and a second alloy return wrap the inside of the lip.
                var u=Vector3.Lerp(p,r,.26f)*.989f;
                var v=Vector3.Lerp(q,s,.26f)*.989f;
                var x=Vector3.Lerp(p,r,.81f)*.989f;
                var y=Vector3.Lerp(q,s,.81f)*.989f;
                Rim(p,q,u,v,alloy);
                Rim(u,v,x,y,graphite);
                Rim(x,y,r,s,alloy);
                // Recess a ribbed graphite seal behind the armhole. Follow
                // the actual socket perimeter, including the sloped armpit.
                if(id/16==4 && SocketEdge(p+centre) && SocketEdge(q+centre))
                {
                    Vector3 pa=r,pb=s;
                    for(int j=1;j<=9;j++)
                    {
                        var ra=Seal(p+centre,j)-centre;
                        var rb=Seal(q+centre,j)-centre;
                        Rim(pa,pb,ra,rb,graphite);
                        Rim(pb,pa,rb,ra,graphite);
                        pa=ra; pb=rb;
                    }
                }
            }
        }

        static bool SocketEdge(Vector3 p) =>
            Mathf.Abs(Mathf.Abs(p.x)-.144f-1.1f*Mathf.Max(0,1.454f-p.y))<.00015f;

        static Vector3 Seal(Vector3 p,int j)
        {
            // Finish behind the sleeve, even on the high rear sightline
            // through the socket as the arm rotates to horizontal.
            float radial=.1f+.075f*j;
            float inset=(j%2==1?.025f:.019f)+.003f*j;
            return new Vector3(p.x-Mathf.Sign(p.x)*inset,
                Mathf.Lerp(p.y,1.48f,radial),Mathf.Lerp(p.z,-.024f,radial));
        }

        void Rim(Vector3 a,Vector3 b,Vector3 c,Vector3 d,List<int> indices)
        {
            int i=points.Count;
            var n=Vector3.Cross((a-b)*100,(c-a)*100).normalized;
            Add(a,n); Add(b,n); Add(c,n); Add(d,n);
            indices.Add(i+1); indices.Add(i); indices.Add(i+2);
            indices.Add(i+1); indices.Add(i+2); indices.Add(i+3);
        }
    }
}
