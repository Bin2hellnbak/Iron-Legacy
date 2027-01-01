using System.Collections.Generic;
using UnityEngine;

namespace Titanium.Harbor
{
    // Cut relief into the original, rigid inner skin once at mesh load. Only
    // long edges on the plate backing are split. The outside, rim, face,
    // hinge weights and all the joints keep their original coordinates.
    internal static class MachineLining
    {
        static float Ramp(float a,float b,float x) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));

        // Millimetres. Follow the aperture and leave a continuous sealing land.
        static float Profile(float x,float h)
        {
            float u=x-52;
            float y=h-.192f*u-.003f*u*u;
            float edge=Mathf.Max(Mathf.Abs(y)-3.9f,Mathf.Max(-u-24-.65f*y,u-22-.56f*y));
            float surround=Ramp(.2f,1.65f,edge)*(1-Ramp(5.8f,7.5f,edge));
            float rib=1-Ramp(.43f,1.52f,Mathf.Abs(edge-9.4f));
            float bridge=1-Ramp(6.3f,8.4f,x-.154f*Mathf.Abs(h));
            float cheek=Ramp(13,15,edge)*(1-Ramp(24,26,edge));
            float collar=1-Ramp(1.8f,3.1f,Mathf.Abs(Mathf.Abs(h)-36));
            float envelope=Ramp(0,4,edge)*(1-Ramp(59,70,x))*(1-Ramp(46,58,Mathf.Abs(h)));
            return envelope*(1.8f*surround+.94f*rib+1.32f*bridge+.82f*cheek+.62f*collar);
        }

        internal static void Cut(ref Vector3[] vertices,ref Vector3[] normals,ref Vector2[] uv,
            ref BoneWeight[] weights,ref int[] indices,ref int firstHead)
        {
            var p=new List<Vector3>(vertices);
            var n=new List<Vector3>(normals);
            var tex=new List<Vector2>(uv);
            var bones=new List<BoneWeight>(weights);
            var result=new List<int>(indices.Length);
            var split=new Dictionary<(int,int),int>();
            bool Back(int i) => bones[i].boneIndex0==HelmetInterior.Joint && tex[i].x<-.5f && tex[i].y<.3f;
            int Middle(int a,int b)
            {
                var pair=a<b ? (a,b) : (b,a);
                if(split.TryGetValue(pair,out int found)) return found;
                int index=p.Count;
                split[pair]=index;
                p.Add((p[a]+p[b])*.5f);
                n.Add((n[a]+n[b]).normalized);
                tex.Add((tex[a]+tex[b])*.5f);
                bones.Add(bones[a]);
                return index;
            }
            void Patch(int a,int b,int c)
            {
                float ab=(p[a]-p[b]).sqrMagnitude,bc=(p[b]-p[c]).sqrMagnitude,ca=(p[c]-p[a]).sqrMagnitude;
                if(Mathf.Max(ab,Mathf.Max(bc,ca))> .00165f*.00165f)
                {
                    if(bc>ab && bc>=ca) (a,b,c)=(b,c,a);
                    else if(ca>ab && ca>bc) (a,b,c)=(c,a,b);
                    int m=Middle(a,b);
                    Patch(a,m,c);
                    Patch(m,b,c);
                    return;
                }
                result.Add(a);result.Add(b);result.Add(c);
            }
            for(int i=0;i<firstHead;i+=3)
            {
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                if(Back(a) && Back(b) && Back(c)) Patch(a,b,c);
                else { result.Add(a); result.Add(b); result.Add(c); }
            }
            int boundary=result.Count;
            for(int i=firstHead;i<indices.Length;i++) result.Add(indices[i]);
            for(int i=0;i<p.Count;i++)
            {
                var v=p[i];
                // Seat the rigid cheek pads a little deeper in their shells.
                // Keep the exterior, gold plate, head and hinge unchanged.
                if(bones[i].boneIndex0==4 && tex[i].x<-.5f)
                {
                    var r=new Vector3((Mathf.Abs(v.x)-.048f)/.021f,
                        (v.y-1.663f)/.020f,(v.z-.069f)/.024f);
                    float relief=.00235f*Ramp(1,.4f,r.magnitude);
                    p[i]+=new Vector3(.8f*Mathf.Sign(v.x),0,.6f)*relief;
                }
                if(!Back(i)) continue;
                float dx=v.x*1000-2.7f,x=Mathf.Abs(dx),h=v.y*1000-1748.8f;
                float d=Profile(x,h);
                if(d<=0) continue;
                v.z-=d*.001f;
                p[i]=v;
                float gx=Mathf.Sign(dx)*(Profile(x+.5f,h)-Profile(x-.5f,h));
                float gy=Profile(x,h+.5f)-Profile(x,h-.5f);
                n[i]=(n[i]+new Vector3(-gx,-gy,0)*Mathf.Abs(n[i].z)).normalized;
            }
            vertices=p.ToArray(); normals=n.ToArray(); uv=tex.ToArray();
            weights=bones.ToArray(); indices=result.ToArray(); firstHead=boundary;
        }
    }
}
