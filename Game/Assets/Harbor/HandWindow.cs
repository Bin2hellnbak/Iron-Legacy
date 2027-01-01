using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // The fitting pose is stationary during contact. Keep a temporary
    // unscaled copy of the exposed sleeves and palms. Clip against the moving
    // lips, interpolating across triangles to avoid a serrated skin edge.
    sealed class HandWindow : ClothWindow
    {
        public const float Start=.532f;
        readonly List<Point> source=new();

        public HandWindow(SkinnedMeshRenderer pilot,Mesh pose,int[] section,System.Func<int,int,int,bool> gusset)
            : base(pilot,"Receiver opening")
        {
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
            Begin();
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
            Commit();
        }
    }
}
