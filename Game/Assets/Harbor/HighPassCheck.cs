using System;
using UnityEngine;

namespace Titanium.Harbor
{
    // Traverse the actual colliders, including the shore and both deck seams.
    internal static class HighPassCheck
    {
        internal static void Run(HarborWalk p,Action<bool,string> expect)
        {
            Vector3 origin=HighPass.Origin;
            bool reach=true;
            Vector3 Local()=>p.transform.position-origin;
            void Go(float destination)
            {
                for(int i=0;i<8200 && Local().z<destination;i++)
                {
                    Vector3 here=Local();
                    float target=HighPass.Track(here.z+1.3f);
                    p.Simulate(new Vector2(target-here.x,1.3f).normalized,true,false,1f/30);
                    if(p.Falls.Locked || p.transform.position.y<-.18f) { reach=false; break; }
                }
                reach &= Local().z>=destination;
            }
            expect(Physics.Raycast(p.transform.position+Vector3.up*2,Vector3.up,out var roof,40,1) &&
                roof.distance>14,"clear chamber overhead");
            float low=Local().y;
            foreach(float chamber in new[]{-171f,-105f,-36f})
            {
                Go(chamber);
                expect(reach && Local().y>low+6 && HighPass.Inside(Local()),"gallery ascent "+Local());
                low=Local().y;
            }
            Go(HighPass.Fork);
            expect(reach,"cave exit to fork "+Local());
            for(int i=0;i<2600 && Local().x<354 && reach;i++)
                p.Simulate(Vector2.right,true,false,1f/30);
            expect(Local().x>=354 && Local().y>87 && p.Body.isGrounded,"winter climb "+Local());
            p.Restart(true);
            reach=true;
            for(int side=-1;side<=1;side+=2)
            for(int j=-18;j<=12;j++)
            {
                var ray=new Vector3(origin.x+side*5.83f,2,HighPass.Shore+j*.5f);
                expect(Physics.Raycast(ray,Vector3.down,out var hit,3,1) && Mathf.Abs(hit.point.y)<.09f,
                    "shoulder at abutment "+ray);
            }
            for(int side=-1;side<=1;side+=2)
            for(int level=4;level<=12;level++)
            {
                var start=new Vector3(origin.x+side*4.71f,-level,HighPass.Shore+1.5f);
                expect(Physics.Raycast(start,Vector3.back,out var bank,1.55f,1) &&
                    (level==4 ? Mathf.Abs(bank.distance-.98f)<.02f : bank.collider is MeshCollider coast &&
                     coast.sharedMesh==coast.GetComponent<MeshFilter>().sharedMesh) &&
                    bank.normal.z>.9f,"submerged bank at "+start);
            }
            Go(805);
            expect(reach && p.Body.isGrounded && !p.InPass,"cave to Tideway on foot "+Local());
            Debug.Log("HIGH PASS continuous route ends at "+p.transform.position);
        }
    }
}
