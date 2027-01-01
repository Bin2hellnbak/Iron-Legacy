using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // During the stationary brace, the four lower stations can share one
    // temporary surface. Clip only the fabric behind each approaching jaw.
    // In particular, never collapse an entire leg to clear a narrow greave.
    sealed class LowerWindow : ClothWindow
    {
        public const float Start=.42f;
        readonly List<int>[] layers=new List<int>[4];
        readonly Vector3[] points,normals;
        readonly Vector2[] uv;
        readonly Vector4[] tangent;
        readonly Vector3[][] folds;

        public LowerWindow(SkinnedMeshRenderer pilot,int[] section,Vector3[][] deltas) : base(pilot,"Lower opening")
        {
            var mesh=pilot.sharedMesh;
            points=mesh.vertices;
            normals=mesh.normals;
            tangent=mesh.tangents;
            uv=mesh.uv;
            folds=deltas;
            for(int j=0;j<4;j++)layers[j]=new();
            var triangles=mesh.triangles;
            for(int i=0;i<triangles.Length;i+=3)
            {
                int x=triangles[i],y=triangles[i+1],z=triangles[i+2];
                int layer=Max(section[x],Max(section[y],section[z]));
                if(layer>=4)continue;
                var source=layers[layer];
                source.Add(x);source.Add(y);source.Add(z);
            }
        }

        public void Sample(float time)
        {
            int layer=FloorToInt(time/BayTools.Beat);
            float t=time-layer*BayTools.Beat;
            bool visible=layer>=0 && layer<4 && t>=Start && t<.785f;
            if(renderer.enabled!=visible)renderer.enabled=visible;
            if(!visible)return;
            var source=layers[layer];
            float fold=FitCloth.Fold(layer,t);
            float back=BayPanels.LowerLimit(layer,-1,t),front=BayPanels.LowerLimit(layer,1,t);
            Begin();
            for(int i=0;i<source.Count;i+=3)
            {
                for(int j=0;j<3;j++)
                {
                    int k=source[i+j];
                    var p=points[k];
                    if(layer==3)p+=fold*folds[layer][k];
                    if(layer>0)p+=folds[layer-1][k];
                    a[j]=new Point {p=p,n=normals[k],uv=uv[k],
                        tangent=tangent.Length>k?tangent[k]:default,
                        distances=new Vector4(PlateCuts.Bank(layer,p),0,0,0)};
                }
                int n=Clip(a,3,b,Boundary.Bank,-back);
                n=Clip(b,n,a,Boundary.Bank,front,-1);
                Emit(a,n);
            }
            Commit();
        }
    }
}
