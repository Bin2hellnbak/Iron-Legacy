using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    public sealed partial class HarborWalk
    {
        // The rendered sea has its upper face at -2.07 m. Controller origin
        // is at the soles, so full buoyancy puts the shoulders above it.
        internal const float Sea=-2.07f;
        internal const float Immersion=Sea-.78f;
        internal bool Swimming {get;private set;}
        internal bool Sinking {get;private set;}
        float stroke;

        void WaterMove(Vector2 input,bool fast,bool jump,float dt)
        {
            if(Swimming==Rig.Outfit.Equipped) EnterWater();
            if(Swimming) { Swim(input,fast,jump,dt); return; }

            Vector3 wish=Quaternion.Euler(0,Yaw,0)*new Vector3(input.x,0,input.y);
            bool grounded=Body.isGrounded;
            if(wish.sqrMagnitude>.01f)
                heading=MoveTowardsAngle(heading,Atan2(wish.x,wish.z)*Rad2Deg,dt*110);
            float limit=grounded?(fast?1.54f:1.02f):.66f;
            velocity=Vector3.MoveTowards(velocity,wish*limit,dt*(grounded?4.4f:2.8f));
            vertical=grounded?-2.5f:MoveTowards(vertical,-3.85f,dt*5.6f);
            var last=transform.position;
            Body.Move((velocity+vertical*Vector3.up)*dt);
            var planar=(transform.position-last)/dt;
            planar.y=0;
            MeasuredSpeed=planar.magnitude;
            if(transform.position.y>Immersion+.04f) Sinking=false;
            Rig.Animate(planar,Body.isGrounded,Body.isGrounded?0:-.65f,dt,heading,0,0);
        }
        internal bool EnterWater()
        {
            if(transform.position.y>Immersion || (flying && flightVelocity.y>0)) return false;
            Swimming=!Rig.Outfit.Equipped;
            Sinking=!Swimming;
            Falls.Float();
            Assistant.Guide.Cancel();
            flying=arresting=guidedVertical=false;
            Rig.Surge.Reset();
            Rig.HideThrust();
            flightVelocity=Vector3.zero;
            velocity=Vector3.ClampMagnitude(velocity,4.2f);
            grace=buffered=vertical=bob=0;
            if(Swimming) Swim(Vector2.zero,false,false,.001f);
            return true;
        }

        void Swim(Vector2 axes,bool fast,bool jump,float dt)
        {
            Vector3 wish=Quaternion.Euler(0,Yaw,0)*new Vector3(axes.x,0,axes.y);
            // Push out of the water towards a ledge. The capsule sweeps the
            // whole climb and the same movement can leave a shallow beach.
            if(jump && wish.sqrMagnitude>.12f &&
                Physics.Raycast(transform.position+Vector3.up*4.15f+wish.normalized*1.05f,
                    Vector3.down,out var edge,3.65f,1,QueryTriggerInteraction.Ignore) &&
                edge.normal.y>.69f && edge.point.y>Sea-.56f)
            {
                Swimming=false;
                vertical=12.2f;
                velocity=wish*3.5f;
                Body.Move((velocity+vertical*Vector3.up)*dt);
                return;
            }
            stroke+=dt;
            if(wish.sqrMagnitude>.01f)
                heading=MoveTowardsAngle(heading,Atan2(wish.x,wish.z)*Rad2Deg,dt*214);
            velocity=Vector3.MoveTowards(velocity,wish*(fast?3.28f:1.82f),dt*6.6f);
            float surface=Sea-1.265f+.049f*Sin(stroke*3.72f);
            float rise=Clamp((surface-transform.position.y)*9,-3.2f,5);
            var start=transform.position;
            Body.Move((velocity+Vector3.up*rise)*dt);
            if(Body.isGrounded && transform.position.y>Immersion+.08f) Swimming=false;
            var move=(transform.position-start)/dt;
            move.y=0;
            MeasuredSpeed=move.magnitude;
            Rig.Animate(move,false,0,dt,heading,0,0);
            SwimPose(Rig,MeasuredSpeed);
        }

        internal static void SwimPose(WalkerRig rig,float speed)
        {
            var b=rig.Bones;
            float reach=Clamp01(speed/2.7f);
            float phase=rig.PaddlePhase;
            float sweep=Cos(phase), kick=Sin(phase-.95f);
            b[0].localPosition=new Vector3(0,.96f+.03f*kick,0);
            b[0].localRotation=Quaternion.Euler(14+30*reach,0,3*sweep);
            b[1].localRotation=Quaternion.Euler(-4,0,0);
            b[2].localRotation=Quaternion.Euler(-8,0,-2*sweep);
            b[3].localRotation=Quaternion.Euler(-7-11*reach,0,0);
            b[4].localRotation=Quaternion.Euler(-6-14*reach,0,0);
            for(int i=0;i<2;i++)
            {
                int k=5+i*8,side=i*2-1;
                b[k].localRotation=Quaternion.Euler(0,side*7*sweep,0);
                b[k+1].localRotation=Quaternion.Euler(-46-38*reach-30*sweep,side*13,side*(49+27*Sin(phase)));
                b[k+2].localRotation=Quaternion.Euler(-42+32*sweep,0,side*4);
                b[k+3].localRotation=Quaternion.Euler(7,0,side*11);
                b[k+4].localRotation=Quaternion.Euler(-13+kick*18,0,side*(11+8*kick));
                b[k+5].localRotation=Quaternion.Euler(39+31*Sin(phase-.27f),0,0);
                b[k+6].localRotation=Quaternion.Euler(24-12*kick,0,0);
                b[k+7].localRotation=Quaternion.identity;
            }
        }
    }
}
