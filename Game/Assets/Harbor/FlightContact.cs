using UnityEngine;

namespace Titanium.Harbor
{
    public sealed partial class HarborWalk
    {
        bool sampling;
        Vector3 approach,contactAxis,contactPoint;
        float strongest,scrapeTime;
        internal bool Grazing {get;private set;}
        internal bool CanRepair=>Workshop.Powered && Rig.Outfit.Equipped && !Paused && !Fitting &&
            !Crew.Busy && !Falls.Locked && !flying && Body.isGrounded &&
            Gantry.Remaining<3.35f && Falls.Wear.NeedsService;

        internal bool RepairSuit()
        {
            if(!CanRepair)return false;
            Falls.Wear.Repair();
            return true;
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if(!sampling || hit.normal.y<.1f)return;
            float pressure=-Vector3.Dot(approach,hit.normal);
            if(pressure<strongest)return;
            strongest=pressure;
            contactAxis=hit.normal;
            contactPoint=hit.point;
        }

        internal static bool Skims(Vector3 velocity,Vector3 normal)
        {
            var along=Vector3.ProjectOnPlane(velocity,normal);
            float speed=along.magnitude;
            float press=-Vector3.Dot(velocity,normal);
            return speed>=6.2f && press>=-.08f && press<speed*1.3f;
        }

        bool Slide(Vector3 travel,CollisionFlags contact,float dt)
        {
            scrapeTime=Mathf.Max(0,scrapeTime-dt);
            if(contactAxis.sqrMagnitude<.25f || !Skims(travel,contactAxis) || contact==CollisionFlags.None)return false;
            Grazing=true;
            arresting=false;
            var along=Vector3.ProjectOnPlane(travel,contactAxis);
            flightVelocity=along*Mathf.Exp(-dt*.48f);
            if(scrapeTime<=0)
            {
                Falls.Wear.Scrape(Rig,contactPoint,contactAxis,Mathf.Clamp(Mathf.RoundToInt(along.magnitude/21),1,4));
                scrapeTime=.32f;
            }
            Falls.Glance();
            return true;
        }
    }
}
