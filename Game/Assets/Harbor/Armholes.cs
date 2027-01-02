using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // The scans were made with the arms down. On each side the sleeve and
    // ribcage share a strip of triangles all the way down towards the elbow.
    // Open that strip once in bind space, before the fitting and visor passes.
    internal sealed class Armholes
    {
        readonly bool metal;
        readonly float start, end, join, fold;
        readonly List<Vector3> points, normals;
        readonly List<Vector2> texture;
        readonly List<BoneWeight> bones;
        readonly List<int> faces;
        readonly Dictionary<(int,int), (int body,int arm)> cuts = new();
        const int Rows = 12;

        Armholes(bool armour, Vector3[] p, Vector3[] n, Vector2[] uv, BoneWeight[] w, int count)
        {
            metal = armour;
            // Each plane starts in the air gap above the elbow and ends in
            // the continuous shoulder. Positions are metres in WalkerRig.
            start = metal ? 1.275f : 1.236f;
            end = metal ? 1.465f : 1.438f;
            join = metal ? 1.448f : 1.427f;
            fold = metal ? 1.318f : 1.315f;
            points = new(p);
            normals = new(n);
            texture = new(uv);
            bones = new(w);
            faces = new(count + 24000);
        }

        public static void Open(bool armour, ref Vector3[] p, ref Vector3[] n, ref Vector2[] uv,
            ref BoneWeight[] w, ref int[] indices, ref int firstHead)
        {
            var m = new Armholes(armour,p,n,uv,w,indices.Length);
            int count = armour ? firstHead : indices.Length;
            for (int i=0; i<p.Length; i++)
            {
                if (p[i].y < m.start-.035f || p[i].y > (armour?1.56f:1.596f) || Abs(p[i].x)<.088f) continue;
                bool arm = m.Distance(p[i]) > 0;
                m.bones[i] = m.Skin(p[i],arm,w[i]);
                m.normals[i] = m.Round(p[i],arm,n[i]);
            }
            for (int i=0; i<count; i+=3) m.Split(indices[i],indices[i+1],indices[i+2]);
            if (armour)
            {
                firstHead = m.faces.Count;
                for (int i=count; i<indices.Length; i++) m.faces.Add(indices[i]);
            }
            p = m.points.ToArray();
            n = m.normals.ToArray();
            uv = m.texture.ToArray();
            w = m.bones.ToArray();
            indices = m.faces.ToArray();
        }

        static float Fade(float a,float b,float x) => SmoothStep(0,1,InverseLerp(a,b,x));
        float Seam(float y) => metal ? .2025f : .1695f+.06f*(y-1.26f);
        float Distance(Vector3 p) => Abs(p.x)-Seam(p.y);

        // Keep the two sides independent below the armpit. Share the load
        // progressively between chest, collar and humerus at the shoulder.
        BoneWeight Skin(Vector3 p,bool arm,BoneWeight source=default)
        {
            int collar = p.x<0 ? 5 : 13;
            float y=p.y, roll=Fade(1.415f,1.535f,y);
            // A wider, lower transition on the rigid shell keeps the long
            // breastplate edges from being dragged into a forward reach.
            float width=metal ? .084f : .074f;
            float bias=metal ? .010f : -.004f;
            float lateral=Fade(-width-.004f-.015f*roll,width-.004f+.008f*roll,Distance(p)+bias-.015f*roll);
            float reach=Lerp(arm?1:0,lateral,Fade(fold,join,y));
            float crown=Fade(1.49f,1.617f,y);
            float lift=4*lateral*(1-lateral)*(metal?.15f:.27f)*Fade(1.355f,1.478f,y)+.5f*reach*crown;
            if(!metal)
            {
                // Let the clavicle carry the jacket crown instead of folding
                // it inward around the upper arm pivot. Transfer the sleeve
                // below the seam as one piece, retaining the biceps volume.
                float cap=Fade(1.454f,1.565f,y)*Fade(.135f,.217f,Abs(p.x));
                lift=Lerp(lift,.94f,cap);
                float cuff=Fade(.169f,.22f,Abs(p.x))*(1-Fade(1.36f,1.46f,y));
                reach=Lerp(reach,1,cuff);
                lift*=1-cuff*.92f;
            }
            float sleeve=reach*(1-.78f*crown)*(1-lift);
            float trunk=1-lift-sleeve;
            float elbow=1-Fade(metal?1.17f:1.184f,metal?1.293f:1.303f,y);
            float waist=1-Fade(metal?1.14f:1.18f,fold,y);
            float t=source.weight0==0 ? 1 : Fade(start-.035f,start-.012f,y)*
                (1-Fade(metal?1.50f:1.545f,metal?1.56f:1.596f,y))*Fade(.088f,.13f,Abs(p.x));

            // Merge repeated influences at the falloff and keep the four
            // largest in descending order, as required by Unity skinning.
            System.Span<float> weights=stackalloc float[22];
            weights.Clear();
            weights[source.boneIndex0]+=source.weight0*(1-t);
            weights[source.boneIndex1]+=source.weight1*(1-t);
            weights[source.boneIndex2]+=source.weight2*(1-t);
            weights[source.boneIndex3]+=source.weight3*(1-t);
            weights[1]+=t*trunk*waist;
            weights[2]+=t*trunk*(1-waist);
            weights[collar]+=t*lift;
            weights[collar+1]+=t*sleeve*(1-elbow);
            weights[collar+2]+=t*sleeve*elbow;
            System.Span<int> joints=stackalloc int[4];
            System.Span<float> amounts=stackalloc float[4];
            float total=0;
            for(int k=0;k<4;k++)
            {
                int best=0;
                for(int j=1;j<weights.Length;j++) if(weights[j]>weights[best]) best=j;
                joints[k]=best;
                amounts[k]=weights[best];
                total+=amounts[k];
                weights[best]=0;
            }
            return new BoneWeight {
                boneIndex0=joints[0], boneIndex1=joints[1], boneIndex2=joints[2], boneIndex3=joints[3],
                weight0=amounts[0]/total, weight1=amounts[1]/total, weight2=amounts[2]/total, weight3=amounts[3]/total
            };
        }

        Vector3 Round(Vector3 p,bool arm,Vector3 n)
        {
            float mix=(1-Fade(0,metal?.019f:.039f,Abs(Distance(p))))*
                Fade(start-.01f,start+.037f,p.y)*(1-Fade(fold,join,p.y));
            float sign=Sign(p.x)*(arm?-1:1);
            var radial=new Vector3(sign*.046f,0,(p.z+.041f)*(arm?1.45f:1));
            return Vector3.Lerp(n,radial.normalized,mix*(metal?.67f:.94f)).normalized;
        }

        int Add(Vector3 p,Vector3 normal,Vector2 uv,bool arm)
        {
            int index=points.Count;
            points.Add(p);
            normals.Add(normal);
            texture.Add(uv);
            bones.Add(Skin(p,arm));
            return index;
        }

        void Triangle(int a,int b,int c)
        {
            faces.Add(a);
            faces.Add(b);
            faces.Add(c);
        }

        // Rotate the indices cyclically to put the lone vertex at b.
        void Split(int a,int b,int c)
        {
            if ((points[a].y<start && points[b].y<start && points[c].y<start) ||
                (points[a].y>end && points[b].y>end && points[c].y>end))
            {
                Triangle(a,b,c);
                return;
            }
            bool ta=Distance(points[a])>0, tb=Distance(points[b])>0, tc=Distance(points[c])>0;
            if(ta==tb && tb==tc) { Triangle(a,b,c); return; }
            if(ta==tb) (a,b,c)=(b,c,a);
            else if(tb==tc) (a,b,c)=(c,a,b);
            bool arm=Distance(points[b])>0;
            var x=Cut(a,b);
            var y=Cut(b,c);
            if(x.arm<0 && y.arm<0) { Triangle(a,b,c); return; }
            // Terminate the cut on a shared vertex, never a T-junction.
            if(x.arm<0) { Triangle(a,b,y.body); Triangle(a,y.body,c); return; }
            if(y.arm<0) { Triangle(a,x.body,c); Triangle(x.body,b,c); return; }
            int i=arm?x.arm:x.body, j=arm?y.arm:y.body;
            int u=arm?x.body:x.arm, v=arm?y.body:y.arm;
            Triangle(i,b,j);
            Triangle(a,u,v);
            Triangle(a,v,c);
            if(i==u && j==v) return;
            Close(i,j,arm);
            Close(v,u,!arm);
        }

        (int body,int arm) Cut(int a,int b)
        {
            if(a>b) (a,b)=(b,a);
            if(cuts.TryGetValue((a,b),out var hit)) return hit;
            float x=Distance(points[a]), y=Distance(points[b]);
            float t=x/(x-y);
            Vector3 p=Vector3.LerpUnclamped(points[a],points[b],t);
            if(p.y<start || p.y>end) return (-1,-1);
            Vector2 uv=Vector2.LerpUnclamped(texture[a],texture[b],t);
            Vector3 n=Vector3.LerpUnclamped(normals[a],normals[b],t).normalized;
            int body=Add(p,Round(p,false,n),uv,false);
            int sleeve=p.y>=join ? body : Add(p,Round(p,true,n),uv,true);
            return cuts[(a,b)]=(body,sleeve);
        }

        // Round both newly exposed walls into the same shoulder socket.
        // Give the inner sleeve its own fabric grain, or a
        // ribbed shoulder seal, without stretching any exterior UVs.
        void Close(int a,int b,bool arm)
        {
            int i=Panel(a,0,arm), j=Panel(b,0,arm);
            for(int row=1; row<=Rows; row++)
            {
                int u=Panel(a,row,arm);
                Triangle(i,j,u);
                if(row==Rows) break;
                int v=Panel(b,row,arm);
                Triangle(u,j,v);
                i=u; j=v;
            }
        }

        readonly Dictionary<(int,bool),int> panelStart=new();

        int Panel(int index,int row,bool arm)
        {
            // Edges with the same source vertex reuse the entire column.
            if(panelStart.TryGetValue((index,arm),out int first)) return first+row;
            var edge=points[index];
            float sign=Sign(edge.x);
            var hub=new Vector3(sign*Seam(join),join,-.041f);
            var inward=new Vector3(arm?-sign:sign,0,0);
            first=points.Count;
            panelStart.Add((index,arm),first);
            for(int k=0;k<=Rows;k++)
            {
                float u=(float)k/Rows;
                Vector3 p=Vector3.Lerp(edge,hub,u);
                p+=inward*(Sin(PI*u)*(metal?.003f:.007f)*(1-Fade(fold,join,edge.y)));
                Vector3 n=Vector3.Lerp(normals[index],inward,Fade(0,.52f,u)).normalized;
                Vector2 uv=metal ? new Vector2(-2,0)
                    : new Vector2(.34f+.23f*(p.z+.041f),.702f+.39f*(p.y-1.35f));
                Add(p,n,uv,arm);
            }
            return first+row;
        }
    }
}
