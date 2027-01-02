using UnityEngine;

namespace Titanium.Harbor
{
    internal sealed class FallSequence
    {
        readonly HarborWalk player;
        readonly FallPose pose;
        readonly LandingRagdoll ragdoll;
        readonly ImpactVoice voice;
        readonly MetalImpact impact;
        readonly BodyImpact body;
        float landingSpeed;
        bool released;

        internal void CutThrust()
        {
            var at=player.transform.position;
            released=at.y>HarborWalk.Sea+4.25f &&
                !Physics.Raycast(at+Vector3.up*.2f,Vector3.down,4.45f,1,QueryTriggerInteraction.Ignore);
        }
        internal byte StrikeId { get; private set; }
        internal Vector3 StrikePoint { get; private set; }
        internal float StrikeSpeed { get; private set; }
        internal int Damage { get; private set; }
        internal int BodyHits { get; private set; }
        internal readonly LandingHealth Health=new();
        internal readonly SuitHealth Suit=new();
        internal readonly PlateWear Wear;
        float shock;

        // Damped suspension kick. Apply to the lens only, never to aiming or the camera boom.
        internal Vector3 Rumble
        {
            get
            {
                if(!Locked || !armour || elapsed>=.39f) return Vector3.zero;
                float t=elapsed;
                float envelope=shock*Mathf.Exp(-7.8f*t)*(1-Ease(.28f,.39f,t));
                return envelope*new Vector3(1.05f*Mathf.Cos(53*t)+.23f*Mathf.Sin(91*t),
                    .19f*Mathf.Sin(63*t),.41f*Mathf.Sin(46*t));
            }
        }
        internal bool Locked { get; private set; }
        internal bool Dead => Health.Value==0;
        internal float Dive { get; private set; }
        internal float Brace { get; private set; }
        bool armour;
        float elapsed,airTime,gettingUp;
        internal FallSequence(HarborWalk owner)
        {
            player=owner;
            Wear=new PlateWear(owner.Rig,Suit,!owner.Testing);
            pose=new FallPose(owner.Rig.Bones);
            ragdoll=new LandingRagdoll(owner.Rig.Bones);
            if(!owner.Testing)
            {
                voice=owner.gameObject.AddComponent<ImpactVoice>();
                impact=owner.gameObject.AddComponent<MetalImpact>();
                body=owner.gameObject.AddComponent<BodyImpact>();
            }
        }

        internal void Reset()
        {
            released=false;
            ragdoll.Release();
            Health.Reset();
            if(player.Testing) Suit.Reset();
            shock=landingSpeed=0;
            BodyHits=0;
            elapsed=airTime=Dive=Brace=0;
            Locked=false;
        }

        internal void Glance()
        {
            Health.Move(0,0,0,false,true);
            Dive=Brace=airTime=0;
            released=false;
        }

        internal void Float()
        {
            released=false;
            ragdoll.Release();
            Health.Move(0,0,0,false,false);
            Locked=false;
            elapsed=airTime=Dive=Brace=gettingUp=0;
        }

        static float Ease(float a,float b,float t) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        internal void Track(Vector3 before,float vertical,float dt)
        {
            var pos=player.transform.position;
            bool grounded=player.Body.isGrounded;
            armour=player.Rig.Outfit.Equipped;
            int damage=Health.Move(before.y,pos.y,vertical,grounded,armour);
            airTime+=dt;
            float seconds=2;
            if(vertical<-6 && Physics.Raycast(pos+Vector3.up*.2f,Vector3.down,
               out var floor,18,1,QueryTriggerInteraction.Ignore))
                seconds=Mathf.Max(0,floor.distance-.2f)/-vertical;
            float drop=Health.Drop;
            float prepare=armour && !player.Flying ? Ease(2.6f,5,drop)*Ease(7,11,-vertical)*(1-Ease(.07f,.44f,seconds)) : 0;
            // Stay aerodynamic on powered approaches. A direct impact still
            // braces on contact, and unpowered falls retain their anticipation.
            float dive=player.Flying ? 0 : Ease(3.6f,8,drop)*Ease(9,15,-vertical);
            if(grounded || player.Flying) released=false;
            if(released)
            {
                float clearance=pos.y-HarborWalk.Sea;
                if(Physics.Raycast(pos+Vector3.up*.2f,Vector3.down,out var landing,6,1,QueryTriggerInteraction.Ignore))
                    clearance=Mathf.Min(clearance,landing.distance-.2f);
                dive=Mathf.Max(dive,Ease(1.35f,4.15f,clearance));
            }
            Dive=Mathf.MoveTowards(Dive,dive,dt*(released?5.3f:3.8f));
            Brace=Mathf.MoveTowards(Brace,prepare,dt*6);
            pose.Dive(Dive,airTime);
            pose.Brace(Brace,.22f);
            if(!grounded) return;
            if(damage>0 || (armour && drop>=5 && vertical<-9))
            {
                Locked=true;
                gettingUp=elapsed=0;
                Damage=damage;
                StrikeSpeed=-vertical;
                if(armour)
                {
                    pose.Brace(1,.48f);
                    float force=Mathf.InverseLerp(10,28,-vertical);
                    shock=Mathf.Lerp(.42f,1,force);
                    Suit.Land(-vertical);
                    Wear.Changed();
                    StrikePoint=pos;
                    StrikeId++;
                    impact?.Strike(pos,force);
                }
                else
                {
                    var incoming=(pos-before)/Mathf.Max(.0001f,dt);
                    incoming.y=vertical;
                    float used=Mathf.Max(0,before.y-pos.y)/-vertical;
                    landingSpeed=-vertical;
                    ragdoll.Begin(incoming);
                    ragdoll.Pose(Mathf.Max(0,dt-used),1);
                    Contact();
                    voice?.ReactToFall(damage);
                }
            }
            airTime=Dive=Brace=0;
        }

        void Contact()
        {
            if(landingSpeed<=0 || !ragdoll.Touching) return;
            StrikePoint=ragdoll.Contact;
            StrikeId++;
            body?.Strike(StrikePoint,landingSpeed);
            landingSpeed=0;
            BodyHits++;
        }

        // Move the capsule and camera anchor with the ragdoll, retaining
        // the solved world-space skeleton. Stand up over this last support.
        void FollowHips()
        {
            var hip=player.Rig.Bones[0];
            Vector3 world=hip.position;
            var anchor=ragdoll.Hips;
            if(Physics.Raycast(anchor+Vector3.up*.31f,Vector3.down,out var hit,1.35f,1,
                QueryTriggerInteraction.Ignore))
                anchor.y=hit.point.y+.015f;
            else anchor.y-=.21f;
            player.transform.position=anchor;
            hip.position=world;
        }

        // Only movement is held during contact. Looking, pausing and manual
        // respawn remain available. A lethal fall never plays the get-up.
        internal void Recover(float dt)
        {
            elapsed+=dt;
            player.Rig.Animate(Vector3.zero,true,0,dt,player.Heading,0,0);
            if(armour)
            {
                float load=.48f+.52f*Ease(0,.115f,elapsed)-.30f*Ease(.25f,.63f,elapsed);
                pose.Brace(1-Ease(.38f,1.03f,elapsed),load);
                Locked=elapsed<1.03f;
            }
            else
            {
                if(!Dead && (gettingUp>0 || (elapsed>=.46f && ragdoll.Settled)))
                    gettingUp+=dt;
                if(gettingUp>0) pose.Brace(1-Ease(.52f,1.16f,gettingUp),.84f,true);
                ragdoll.Pose(dt,1-Ease(0,.6f,gettingUp));
                Contact();
                if(gettingUp==0) FollowHips();
                if(Dead && elapsed>=2.65f) player.Respawn();
                else if(!Dead && player.transform.position.y<HarborWalk.Immersion)
                    player.EnterWater();
                else Locked=Dead || gettingUp<1.16f;
            }
        }
    }
}
