using UnityEngine;

namespace Titanium.Harbor
{
    public sealed partial class HarborWalk
    {
        bool sampling;
        Vector3 approach,contactAxis,contactPoint;
        float strongest,scrapeTime;
        internal float RideOffset {get;private set;}
        internal byte ContactType {get;private set;}
        internal Vector3 RubPoint {get;private set;}
        internal float RubDistance {get;private set;}
        ScrapeFX friction;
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

            Falls.Glance();
            return true;
        }

        // Lower the posed armour toward the slope before contact. Only the
        // actual controller sweep may authorize wear and friction.
        void FollowGround(float dt,Vector3 motion)
        {
            Vector3 probe=transform.position+Vector3.up*.4f;
            float requested=0;
            if(flying && motion.sqrMagnitude>36 && (Grazing ||
                Physics.Raycast(probe,Vector3.down,2.1f,1,QueryTriggerInteraction.Ignore)))
            {
                Vector3 point=contactPoint, normal=contactAxis;
                if(!Grazing && Physics.Raycast(probe,Vector3.down,out var ground,2.1f,1,QueryTriggerInteraction.Ignore))
                {
                    point=ground.point;
                    normal=ground.normal;
                }
                if(normal.y>.48f && (Grazing || Skims(motion,normal)))
                {
                    Vector3 support=Falls.Wear.Support(Rig,point,normal,dt);
                    // Recheck below the actual plate, including on bridge edges.
                    if(Physics.Raycast(support+Vector3.up*.45f,Vector3.down,out var under,3.4f,1,QueryTriggerInteraction.Ignore)
                        && under.normal.y>.43f)
                    {
                        float gap=Vector3.Dot(probe-point,normal)/normal.y-.4f;
                        float offset=Mathf.Clamp(under.point.y-support.y+.004f,-1.23f,.22f);
                        requested=offset*Mathf.SmoothStep(1,0,Mathf.InverseLerp(0,1.6f,gap));
                        if(Grazing && Mathf.Abs(under.point.y-support.y-offset)<.036f)
                        {
                            requested=offset;
                            RubPoint=under.point;
                            RubDistance=Mathf.Abs((support.y+offset)-under.point.y);
                            var material=under.collider.TryGetComponent<Footing>(out var floor)?floor.Kind:Surface.Concrete;
                            bool groundSoil=under.collider is MeshCollider && under.point.z<HighPass.Shore+1;
                            ContactType=(byte)(groundSoil?(Clock.Rain>.55f?3:2):material==Surface.Wood?4:1);
                            if(scrapeTime<=0)
                            {
                                Falls.Wear.Contact(motion.magnitude>56?2:1,ContactType);
                                scrapeTime=.39f;
                            }
                        }
                    }
                }
            }
            RideOffset=ContactType!=0?requested:Mathf.MoveTowards(RideOffset,requested,dt*7.5f);
            Rig.Bones[0].position+=Vector3.up*RideOffset;
        }
    }
}
