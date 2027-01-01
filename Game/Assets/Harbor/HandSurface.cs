using System.Collections.Generic;
using UnityEngine;

namespace Titanium.Harbor
{
    // Reconcile adjacent hinge rotations on a welded copy of each hand.
    // A neighbour should stay one rotated rest edge away, even if the
    // scan uses separate texture vertices on opposite sides of a seam.
    // Solve once during the approach. No iterative work in the shot.
    sealed class HandSurface
    {
        readonly Dictionary<Vector3Int,int> weld=new();
        readonly Dictionary<int,int> indices=new();
        readonly List<Vector3> rest=new(),target=new();
        readonly List<Quaternion> rotations=new();
        Vector3[] shift;

        public void Add(int source,Vector3 position,Vector3 opened,Quaternion basis)
        {
            if(Mathf.Abs(position.x)<.744f)return;
            var key=Vector3Int.RoundToInt(position*100000);
            if(!weld.TryGetValue(key,out int index))
            {
                weld.Add(key,index=rest.Count);
                rest.Add(position);
                rotations.Add(basis);
                target.Add(opened);
            }
            indices[source]=index;
        }

        public Vector3 Offset(int vertex)=>indices.TryGetValue(vertex,out int i)?shift[i]:Vector3.zero;

        public void Solve(int[] triangles)
        {
            var edges=new List<(int a,int b,Vector3 dir)>(rest.Count*3);
            var weight=new float[rest.Count];
            var anchor=new Vector3[rest.Count];
            shift=target.ToArray();
            for(int i=0;i<rest.Count;i++)
            {
                weight[i]=Mathf.Abs(rest[i].x)<.771f?40:.15f;
                anchor[i]=weight[i]*target[i];
            }
            for(int k=0;k<triangles.Length;k+=3)
            {
                if(!indices.TryGetValue(triangles[k],out int a)||
                   !indices.TryGetValue(triangles[k+1],out int b)||
                   !indices.TryGetValue(triangles[k+2],out int c))continue;
                Edge(a,b);
                Edge(b,c);
                Edge(c,a);
            }
            void Edge(int a,int b)
            {
                if(a>=b)return;
                var q=Quaternion.Slerp(rotations[a],rotations[b],.5f);
                edges.Add((a,b,q*(rest[a]-rest[b])));
                weight[a]++;
                weight[b]++;
            }
            var sum=new Vector3[rest.Count];
            for(int pass=0;pass<20;pass++)
            {
                anchor.CopyTo(sum,0);
                foreach(var (a,b,d) in edges)
                {
                    sum[a]+=shift[b]+d;
                    sum[b]+=shift[a]-d;
                }
                for(int i=0;i<rest.Count;i++)shift[i]=sum[i]/weight[i];
            }
            for(int i=0;i<rest.Count;i++)shift[i]-=target[i];
        }
    }
}
