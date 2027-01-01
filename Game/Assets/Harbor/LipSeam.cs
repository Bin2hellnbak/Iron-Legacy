using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Split only the textured lip line on the supplied head in bind space.
    // All units below are millimetres. Keep both UV seams exactly coincident
    // when closed and leave the armour submesh untouched.
    internal sealed class LipSeam
    {
        readonly HashSet<int> upper=new(),lower=new(),inside=new();
        readonly List<int> face=new();
        readonly HashSet<int> recessed=new();
        static float Line(float x)
        {
            x=Abs(x-2);
            return 1667.6f+Min(3.6f,.16f*x);
        }

        internal void Cut(ref Vector3[] positions,ref Vector3[] normals,ref Vector2[] uv,
            ref BoneWeight[] weights,ref int[] triangles,int first)
        {
            int originalCount=positions.Length;
            var source=triangles;
            var v=new List<Vector3>(positions);
            var n=new List<Vector3>(normals);
            var tex=new List<Vector2>(uv);
            var skin=new List<BoneWeight>(weights);
            var output=new List<int>(triangles.Length+900);
            var polygon=new List<int>(4);
            var edge=new List<int>(2);
            int Add(Vector3 p,Vector3 normal,Vector2 t)
            {
                int i=v.Count;
                v.Add(p); n.Add(normal); tex.Add(t);
                skin.Add(new BoneWeight{boneIndex0=4,weight0=1});
                face.Add(i);
                return i;
            }
            float Height(int i)=>v[i].y*1000-Line(v[i].x*1000);
            int Back(int i,bool top)
            {
                if(i<originalCount) return i;
                // The inner lips meet before the cheek. Close the gap in
                // depth as well as height for views across the mouth.
                float rim=1-SmoothStep(0,1,InverseLerp(.012f,.021f,Abs(v[i].x-.002f)));
                int j=Add(v[i]+new Vector3(0,(top?.0013f:-.0013f)*rim,-.006f),
                    new Vector3(0,top?-1:1,.1f).normalized,tex[i]);
                inside.Add(j);
                (top?upper:lower).Add(j);
                return j;
            }
            // Return the lip rim into a continuous, recessed oral lining.
            // Use the dark occlusion swatch from the same face texture.
            int Recess(int i,bool top,bool deep)
            {
                if(i<originalCount) return i;
                var p=v[i];
                if(deep)
                {
                    float side=InverseLerp(.008f,.021f,Abs(p.x-.002f));
                    p.z-=.025f*SmoothStep(1,0,side);
                }
                int j=Add(p,Vector3.forward,new Vector2(.046020508f,.2960205f));
                if(deep) recessed.Add(j);
                inside.Add(j);
                (top?upper:lower).Add(j);
                return j;
            }
            bool Through(int a,int b)
            {
                float u=Height(a),w=Height(b);
                return (u>=0)!=(w>=0) && Abs(Lerp(v[a].x,v[b].x,u/(u-w))-.002f)<.026f;
            }
            int tl=0,tr=0,bl=0,br=0;
            void Clip(int k,bool top)
            {
                polygon.Clear(); edge.Clear();
                for(int j=0;j<3;j++)
                {
                    int a=source[k+j],b=source[k+(j+1)%3];
                    float u=Height(a),w=Height(b);
                    if((u>=0)==top && !polygon.Contains(a)) polygon.Add(a);
                    if((u>=0)==(w>=0)) continue;
                    // Canonical interpolation keeps UV splits watertight.
                    if(u<0) { (a,b)=(b,a); (u,w)=(w,u); }
                    float t=u/(u-w);
                    // End the split on an existing cheek vertex. A new point
                    // on an uncut edge would drift apart during jaw motion.
                    if(!Through(a,b))
                    {
                        int opposite=source[k+(j+2)%3];
                        int end=Through(a,opposite)?b:a;
                        if(!polygon.Contains(end)) polygon.Add(end);
                        edge.Add(end);
                        continue;
                    }
                    int i=Add(Vector3.Lerp(v[a],v[b],t),Vector3.Lerp(n[a],n[b],t).normalized,
                        Vector2.Lerp(tex[a],tex[b],t));
                    polygon.Add(i); edge.Add(i);
                    (top?upper:lower).Add(i);
                }
                for(int i=2;i<polygon.Count;i++)
                {
                    output.Add(polygon[0]); output.Add(polygon[i-1]); output.Add(polygon[i]);
                }
                int l=edge[0],r=edge[1];
                if((v[l].x>v[r].x)==top) (l,r)=(r,l);
                int a0=Back(l,top),b0=Back(r,top);
                Lining(l,a0,r);
                Lining(r,a0,b0);
                if(top)
                {
                    tl=Recess(a0,true,false);tr=Recess(b0,true,false);
                    bl=Recess(a0,true,true);br=Recess(b0,true,true);
                    return;
                }
                int ll=Recess(b0,false,false),lr=Recess(a0,false,false);
                int dl=Recess(b0,false,true),dr=Recess(a0,false,true);
                // The recess folds at each corner as the lips round. Keep
                // the lining visible from both sides of those folds.
                void Lining(int a,int b,int c)
                {
                    if(a==b || b==c || a==c) return;
                    output.Add(a);output.Add(b);output.Add(c);
                    output.Add(c);output.Add(b);output.Add(a);
                }
                void Quad(int a,int b,int c,int d)
                {
                    Lining(a,b,c);
                    Lining(a,c,d);
                }
                Quad(tl,bl,br,tr);
                Quad(bl,dl,dr,br);
                Quad(dl,ll,lr,dr);
            }
            var seen=new HashSet<int>();
            for(int k=0;k<triangles.Length;k+=3)
            {
                int a=triangles[k],b=triangles[k+1],c=triangles[k+2];
                if(k>=first)
                {
                    seen.Add(a);seen.Add(b);seen.Add(c);
                    if(Abs(v[a].x)<.045f && Abs(v[a].y-1.668f)<.02f &&
                       Min(v[a].z,Min(v[b].z,v[c].z))>.060f &&
                       (Through(a,b) || Through(b,c) || Through(c,a)))
                    {
                        Clip(k,true); Clip(k,false);
                        continue;
                    }
                }
                output.Add(a);output.Add(b);output.Add(c);
            }
            foreach(int i in seen)
                if(v[i].y>1.60f && v[i].y<1.70f && v[i].z>.026f && Abs(v[i].x)<.072f) face.Add(i);
            positions=v.ToArray(); normals=n.ToArray(); uv=tex.ToArray();
            weights=skin.ToArray(); triangles=output.ToArray();
        }

        internal void Shapes(Mesh mesh)
        {
            var vertex=mesh.vertices;
            var jaw=new Vector3[vertex.Length];
            var spread=new Vector3[vertex.Length];
            var round=new Vector3[vertex.Length];
            foreach(int i in face)
            {
                var p=vertex[i]*1000;
                float x=p.x-2,d=Abs(x),height=p.y-Line(p.x);
                bool top=upper.Contains(i) || !lower.Contains(i) && height>=0;
                float width=SmoothStep(1,0,InverseLerp(6,22,d));
                float lip=width*SmoothStep(1,0,InverseLerp(1,21,Abs(height)));
                float corner=SmoothStep(1,0,InverseLerp(18,49,d))*SmoothStep(1,0,Abs(height)/24);
                if(inside.Contains(i)) p.z+=6+(recessed.Contains(i)?25*SmoothStep(1,0,InverseLerp(8,21,d)):0);
                float chin=SmoothStep(0,1,InverseLerp(1610,1636,p.y))*SmoothStep(1,0,InverseLerp(30,66,d))
                    *SmoothStep(0,1,InverseLerp(36,82,p.z))*SmoothStep(1,0,InverseLerp(1651,1689,p.y));
                float dip=top?3.9f:-10.2f;
                float inset=inside.Contains(i)?1:0;
                jaw[i]=new Vector3(0,dip*lip-(1-lip)*chin*8.6f,(-2.1f*chin*(1-lip)-lip*(top?-.4f:1.25f)))*.001f;
                spread[i]=new Vector3(.14f*x*corner,1.8f*corner+(top?1.2f:-.8f)*lip,-1.3f*corner)*.001f;
                round[i]=new Vector3(-.18f*x*corner,(top?-.7f:.55f)*lip,(4.3f-.9f*inset)*lip)*.001f;
            }
            mesh.AddBlendShapeFrame("Speech jaw",100,jaw,null,null);
            mesh.AddBlendShapeFrame("Speech spread",100,spread,null,null);
            mesh.AddBlendShapeFrame("Speech round",100,round,null,null);
        }
    }
}
