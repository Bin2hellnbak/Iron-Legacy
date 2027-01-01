using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // The fitting pose holds the arms out. Cut across each limb
    // in that pose so the aloft cuffs stay perpendicular to the wrists.
    sealed class PlateCuts
    {
        internal struct Vertex
        {
            public Vector3 p,n;
            public Vector4 tangent,rest;
            public Vector2 uv;
        }

        sealed class Cut
        {
            public readonly int id;
            public readonly Func<Vertex,float> distance;
            public readonly Cut low, high;
            public Cut(int id) => this.id=id;
            public Cut(Func<Vertex,float> distance,Cut low,Cut high)
            {
                this.distance=distance;
                this.low=low;
                this.high=high;
            }
        }

        // Each leaf is one latch. Paired leaves share a carrier path, so
        // the toe box, greave, cuisse, belt and breastplate stay recognisable.
        public static float Bank(int group,Vector3 p)=>group==0?p.z+.043f-.37f*p.y:p.z+.023f;

        static Cut Pattern()
        {
            static Cut LeftRight(Func<int,Cut> pair) => new(v=>v.p.x,pair(0),pair(8));
            static Cut FrontBack(int i) => new(v=>Bank(i/16,v.p),new(i),new(i+1));
            static Cut Legs(int side)
            {
                Cut Boot(int i) => new(v=>Abs(v.p.x)-.18f-.19f*v.p.z,new(i),new(i+1));
                Cut boots=new(v=>Bank(0,v.p),Boot(side),Boot(side+2));
                Cut shins=new(v=>v.p.y-.346f-.22f*v.p.z,FrontBack(16+side),FrontBack(18+side));
                Cut thighs=new(v=>v.p.y-.683f+.24f*v.p.z,FrontBack(32+side),FrontBack(34+side));
                return new(v=>v.p.y-.132f+.10f*v.p.z,boots,
                    new(v=>v.p.y-.523f+.12f*v.p.z,shins,thighs));
            }

            static Cut Belt(int side)
            {
                float Rake(Vertex v) => v.p.y-.29f*Abs(v.p.x);
                return new(v=>Rake(v)-.965f,FrontBack(48+side),
                    new(v=>Rake(v)-1.067f,FrontBack(50+side),FrontBack(52+side)));
            }

            static Cut Ribs(int i)
            {
                // Keep the shoulder socket on one yoke. A cut through the
                // armhole leaves a pointed sliver at its upper corner.
                float Rake(Vertex v) => v.p.y-.15f*Abs(v.p.x);
                return new(v=>Rake(v)-1.267f,new(i),
                    new(v=>Rake(v)-1.348f,new(i+2),new(i+4)));
            }

            static Cut Arm(int side)
            {
                int i=80+side;
                static float Length(Vertex v) => Abs(v.p.x)-.17f*(v.p.y-1.45f);
                Cut Sleeve(int j) => new(v=>FittingHands.Sleeve(v.p),new(j),new(j+1));
                return new(v=>FittingHands.Wrist(v.p),
                    new(v=>Length(v)-.442f,Sleeve(i),
                        new(v=>Length(v)-.613f,Sleeve(i+2),Sleeve(i+4))),new(i+6));
            }

            Cut chest=new(v=>v.p.z+.024f,LeftRight(s=>Ribs(64+s)),
                new(v=>Abs(v.p.x)-.107f+.045f*(v.p.y-1.38f),new(71),LeftRight(s=>Ribs(65+s))));
            Cut helmet=LeftRight(s=>new(v=>v.p.y-1.713f+.2f*v.p.z,FrontBack(96+s),FrontBack(98+s)));
            Cut trunk=new(v=>v.p.y-1.59f-3f*Max(0,Abs(v.p.x)-.103f),chest,helmet);
            // End the cuisses below the crotch bridge. The belt carries the
            // entire bridge and the raised ridges along the hip.
            Cut body=new(v=>v.p.y-.816f-.21f*Abs(v.p.x),LeftRight(Legs),
                new(v=>v.p.y-1.184f-.19f*Abs(v.p.x),LeftRight(Belt),trunk));
            return new(v=>Abs(v.p.x)-.144f-1.1f*Max(0,1.454f-v.p.y),body,LeftRight(Arm));
        }

        public readonly List<Vertex> vertices;
        public readonly SortedDictionary<int,List<int>> bins=new();
        public int SourceIndices {get;}
        readonly Dictionary<(int,int,Cut),int> seams=new();

        public PlateCuts(Mesh suit,Mesh pose)
        {
            var p=pose.vertices;
            var n=pose.normals;
            var tangents=pose.tangents;
            var uv=suit.uv;
            var rest=new List<Vector4>();
            suit.GetUVs(1,rest);
            var weights=suit.boneWeights;
            vertices=new(p.Length+5000);
            for(int i=0;i<p.Length;i++)
                vertices.Add(new Vertex {p=p[i],n=n[i],tangent=tangents[i],rest=rest[i],uv=uv[i]});

            var tris=suit.GetTriangles(0);
            SourceIndices=tris.Length;
            var pattern=Pattern();
            var visor=new Cut(112);
            for(int i=0;i<tris.Length;i+=3)
            {
                int a=tris[i],b=tris[i+1],c=tris[i+2];
                // The visor is already a complete part with its own inner shell.
                int mask=(weights[a].boneIndex0==21?1:0)+(weights[b].boneIndex0==21?1:0)
                    +(weights[c].boneIndex0==21?1:0);
                Split(mask>=2?visor:pattern,a,b,c);
            }
            JoinIslands();
        }

        // Split the open pose on continuous planes. The original glove
        // stays whole for the relaxed pose and the wearable handoff.
        public PlateCuts(PlateCuts source,int glove,Vector3[] correction)
        {
            var indices=source.bins[glove];
            vertices=new(indices.Count);
            var map=new Dictionary<int,int>();
            int Copy(int k)
            {
                if(map.TryGetValue(k,out int index))return index;
                var v=source.vertices[k];
                v.p=FittingHands.Open(v.p,1,out var turn);
                // PlateShell assigns original vertices in first-use order.
                // Split also appends seam vertices, which have no corrections.
                v.p+=correction[map.Count];
                v.n=turn*v.n;
                var tangent=turn*(Vector3)v.tangent;
                v.tangent=new Vector4(tangent.x,tangent.y,tangent.z,v.tangent.w);
                map[k]=index=vertices.Count;
                vertices.Add(v);
                return index;
            }
            var thumb=new Cut(v=>FittingHands.Thumb(v.p),new(2),new(0));
            var palm=new Cut(v=>FittingHands.Seam(v.p),thumb,new(1));
            for(int i=0;i<indices.Count;i+=3)
                Split(palm,Copy(indices[i]),Copy(indices[i+1]),Copy(indices[i+2]));
        }

        // A cutting plane can graze a raised detail twice, leaving a small
        // disconnected island on the wrong plate. Follow shared positions
        // across UV splits and transfer that island to the adjoining plate.
        void JoinIslands()
        {
            var roots=new Dictionary<Vector3Int,int>();
            var weld=new int[vertices.Count];
            var parent=new int[weld.Length];
            var owners=new Dictionary<int,List<int>>();
            var loose=new List<(int id,List<int> tris)>();
            int Root(int a)
            {
                while(parent[a]!=a) a=parent[a]=parent[parent[a]];
                return a;
            }
            foreach(var (id,indices) in bins)
            {
                // Preserve the nested helmet lining and the uncut visor.
                if(id>=96) continue;
                foreach(int i in indices)
                {
                    var key=Vector3Int.RoundToInt(vertices[i].p*100000);
                    if(!roots.TryGetValue(key,out int r)) roots[key]=r=i;
                    parent[r]=weld[i]=r;
                }
                for(int i=0;i<indices.Count;i+=3)
                {
                    int r=Root(weld[indices[i]]);
                    parent[Root(weld[indices[i+1]])]=r;
                    parent[Root(weld[indices[i+2]])]=r;
                }
                var pieces=new Dictionary<int,List<int>>();
                List<int> main=null;
                foreach(int index in indices)
                {
                    int r=Root(weld[index]);
                    if(!pieces.TryGetValue(r,out var tris)) pieces[r]=tris=new();
                    tris.Add(index);
                    if(main==null || tris.Count>main.Count) main=tris;
                }
                foreach(var piece in pieces.Values)
                    if(piece!=main) loose.Add((id,piece));
                indices.Clear();
                indices.AddRange(main);
                foreach(int index in main)
                {
                    int r=weld[index];
                    if(!owners.TryGetValue(r,out var neighbours)) owners[r]=neighbours=new();
                    if(!neighbours.Contains(id)) neighbours.Add(id);
                }
            }
            foreach(var (id,tris) in loose)
            {
                int target=id, best=0;
                var hits=new Dictionary<int,int>();
                foreach(int vertex in tris)
                {
                    if(!owners.TryGetValue(weld[vertex],out var neighbours)) continue;
                    foreach(int candidate in neighbours)
                    {
                        hits.TryGetValue(candidate,out int n);
                        hits[candidate]=++n;
                        if(n>best) {best=n;target=candidate;}
                    }
                }
                bins[target].AddRange(tris);
            }
        }

        void Split(Cut cut,int a,int b,int c)
        {
            if(a==b || b==c || a==c) return;
            if(cut.distance==null)
            {
                if(!bins.TryGetValue(cut.id,out var bin)) bins[cut.id]=bin=new();
                bin.Add(a); bin.Add(b); bin.Add(c);
                return;
            }
            float x=cut.distance(vertices[a]), y=cut.distance(vertices[b]), z=cut.distance(vertices[c]);
            if(x<=0 && y<=0 && z<=0) {Split(cut.low,a,b,c); return;}
            if(x>=0 && y>=0 && z>=0) {Split(cut.high,a,b,c); return;}

            // Rotate the lone corner to A, retaining winding on both sides.
            if((x<0)==(y<0)) {(a,b,c)=(c,a,b); (x,y,z)=(z,x,y);}
            else if((x<0)==(z<0)) {(a,b,c)=(b,c,a); (x,y,z)=(y,z,x);}
            int ab=Join(cut,a,b,x,y), ac=Join(cut,a,c,x,z);
            var other=x<0?cut.high:cut.low;
            Split(x<0?cut.low:cut.high,a,ab,ac);
            Split(other,ab,b,c);
            Split(other,ab,c,ac);
        }

        int Join(Cut cut,int a,int b,float x,float y)
        {
            if(x==0) return a;
            if(y==0) return b;
            if(a>b) {(a,b)=(b,a); (x,y)=(y,x);}
            var key=(a,b,cut);
            if(seams.TryGetValue(key,out int index)) return index;
            var u=vertices[a];
            var v=vertices[b];
            float t=x/(x-y);
            index=vertices.Count;
            seams.Add(key,index);
            vertices.Add(new Vertex {
                p=Vector3.LerpUnclamped(u.p,v.p,t),
                n=Vector3.LerpUnclamped(u.n,v.n,t).normalized,
                tangent=Vector4.LerpUnclamped(u.tangent,v.tangent,t),
                rest=Vector4.LerpUnclamped(u.rest,v.rest,t),
                uv=Vector2.LerpUnclamped(u.uv,v.uv,t)
            });
            return index;
        }
    }
}
