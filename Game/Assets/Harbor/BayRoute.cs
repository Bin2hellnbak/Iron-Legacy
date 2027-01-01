using UnityEngine;
using System.Collections.Generic;

namespace Titanium.Harbor
{
    // The quay is level except for the observation ramp. Find a short path
    // only on request, then remove waypoints with a clear capsule sweep.
    static class BayRoute
    {
        const int Width=97, Depth=117;
        const float Cell=.6f;
        static Vector3 Ground(Vector3 p) => new(p.x,0,p.z);
        static Vector3 Point(int i) => new((i%Width-48)*Cell,0,(i/Width-58)*Cell);
        static bool Clear(Vector3 from,Vector3 to,float radius=.42f)
        {
            var d=to-from;
            return !Physics.CapsuleCast(from+Vector3.up*.68f,from+Vector3.up*1.49f,
                radius,d.normalized,d.magnitude,1,QueryTriggerInteraction.Ignore);
        }

        public static bool Find(Vector3 position,List<Vector3> stops)
        {
            stops.Clear();
            // Sweeps alone cannot tell open water from a clear path.
            // Keep the fitting walk inside the original quay footprint.
            if(Mathf.Abs(position.x)>30 || Mathf.Abs(position.z)>36) return false;
            var start=Ground(position);
            var end=Ground(ServiceBay.Pad);
            if(position.y>.28f)
            {
                // Walk off the deck by the ramp, never jump from a roof.
                if(position.x<8 || position.x>20 || position.z < -8 || position.z>18 ||
                    position.y>3.45f || (position.z<4 && position.x>12)) return false;
                if(position.z>=4)
                {
                    // Avoid the short seating steps at the east end.
                    if(position.x>15 && Mathf.Abs(position.z-10)<2)
                        stops.Add(new(position.x,0,position.z<10?8:12));
                    stops.Add(new(10,0,Mathf.Max(5,stops.Count>0?stops[0].z:start.z)));
                    stops.Add(new(10,0,4));
                }
                start=new(10,0,-9);
                stops.Add(start);
            }
            if(Clear(start,end)) { stops.Add(end); return true; }
            var prev=new int[Width*Depth];
            var queue=new Queue<int>();
            int sx=Mathf.RoundToInt(start.x/Cell)+48, sz=Mathf.RoundToInt(start.z/Cell)+58;
            for(int dz=-2;dz<=2;dz++)
            for(int dx=-2;dx<=2;dx++)
            {
                int x=sx+dx,z=sz+dz;
                if(x<0||x>=Width||z<0||z>=Depth) continue;
                int i=x+z*Width;
                if(!Free(i)||!Clear(start,Point(i),.326f)) continue;
                prev[i]=-1;
                queue.Enqueue(i);
            }
            while(queue.Count>0)
            {
                int i=queue.Dequeue();
                var p=Point(i);
                if((p-end).sqrMagnitude<4 && Clear(p,end))
                {
                    var reverse=new List<Vector3>{end};
                    for(int j=i;j>=0;j=prev[j]-1) reverse.Add(Point(j));
                    reverse.Reverse();
                    int next=0;
                    while(next<reverse.Count)
                    {
                        int far=reverse.Count-1;
                        while(far>next && !Clear(start,reverse[far])) far--;
                        start=reverse[far];
                        stops.Add(start);
                        next=far+1;
                    }
                    return true;
                }
                if(i%Width>0) Visit(i-1,i);
                if(i%Width<Width-1) Visit(i+1,i);
                if(i>=Width) Visit(i-Width,i);
                if(i<prev.Length-Width) Visit(i+Width,i);
            }
            return false;

            bool Free(int i) => !Physics.CheckCapsule(Point(i)+Vector3.up*.68f,
                Point(i)+Vector3.up*1.49f,.44f,1,QueryTriggerInteraction.Ignore);
            void Visit(int j,int from)
            {
                if(prev[j]!=0) return;
                prev[j]=-2;
                if(!Free(j)) return;
                prev[j]=from+1;
                queue.Enqueue(j);
            }
        }
    }
}
