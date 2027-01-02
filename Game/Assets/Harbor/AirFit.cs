using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Keep world position and heading. Only the pilot and the fly-in rack
    // take part in this shot, even when the workshop is across the bay.
    sealed class AirFit
    {
        const float Lead=1.12f+.91f, Lift=5*BayTools.Beat, Raise=BayPose.Ready-BayPose.Raise;
        const float Seal=Lead+8*BayTools.Beat+Raise;
        readonly HarborWalk player;
        readonly Sounds audio;
        BayPanels rack;
        float time, azimuth;
        public bool Active { get; private set; }
        internal float Elapsed => Active?time:-1;
        public int Seated => rack?.Seated??0;
        public float Progress => Clamp01(time/Seal);
        public string Label => time>=Seal ? "LOCKED" : time<Lead ? "INBOUND" : Seated+" / "+rack.Count+"   LOCKED";

        public AirFit(HarborWalk owner)
        {
            player=owner;
            if(!owner.Testing) audio=new Sounds(owner.gameObject,false);
        }

        internal sealed class Sounds
        {
            readonly AudioSource motor;
            readonly AudioClip catchSound;
            int cue=-1;
            bool held;

            internal Sounds(GameObject owner,bool remote)
            {
                motor=owner.AddComponent<AudioSource>();
                motor.playOnAwake=false;
                GameMix.Level(motor,.31f);
                motor.clip=Resources.Load<AudioClip>("Harbor/VisorOpen");
                catchSound=Resources.Load<AudioClip>("Harbor/VisorClose");
                if(!remote) return;
                HelmetAudio.Route(motor);
                motor.spatialBlend=1;
                motor.rolloffMode=AudioRolloffMode.Linear;
                motor.minDistance=3;
                motor.maxDistance=18;
                motor.dopplerLevel=0;
            }

            internal void Pause(bool pause)
            {
                if(held==pause) return;
                held=pause;
                if(pause) motor.Pause(); else motor.UnPause();
            }

            internal void Stop()
            {
                cue=-1;
                held=false;
                if(motor) motor.Stop();
            }

            internal void Sample(float time,float clock)
            {
                if(held || time<Lead-.91f || time>=Seal) return;
                int beat=FloorToInt(clock/BayTools.Beat);
                int next=beat*2+(clock-beat*BayTools.Beat>.42f?1:0);
                if(next<0 || next==cue) return;
                cue=next;
                motor.pitch=1.16f-.065f*(beat%4);
                if(next%2==0) motor.Play();
                else motor.PlayOneShot(catchSound,.8f);
            }
        }

        public void Begin()
        {
            if(!player.Workshop.OwnsSuit || Active || player.Gantry.Active || player.Rig.Outfit.Equipped ||
                !player.Body.isGrounded || player.Falls.Locked) return;
            player.Gantry.Cancel();
            player.BeginApproach();
            player.Rig.Show(true);
            time=0;
            Active=true;
            rack=new BayPanels(player.Rig,true);
            azimuth=0;
            // Choose the clearest front three-quarter view, with a side
            // or rear fallback if the pilot is facing a wall.
            float best=-1;
            foreach(float angle in new[]{-24f,24f,-66f,66f,-116f,116f,180f})
            {
                float space=Space(1,angle);
                if(space>best) { best=space; azimuth=angle; }
                if(space>=3.4f) break;
            }
        }

        public void Pause(bool pause)
        {
            if(Active) audio?.Pause(pause);
        }
        public void Release()
        {
            if(rack!=null && player.Rig.Skin) rack.Release();
            rack=null;
        }
        public void Cancel()
        {
            if(!Active) return;
            audio?.Stop();
            Release();
            Active=false;
            player.Rig.Outfit.Finish.SetFloat("_Portrait",0);
            player.EndApproach();
        }

        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        public void Step(float dt,bool skip=false)
        {
            if(!Active || player.Paused) return;
            time=skip ? Seal+1 : time+dt;
            var rig=player.Rig;
            rig.Animate(Vector3.zero,true,0,dt,player.Heading,0,0);
            float clock=Pose(rig,rack,time);
            if(time<Seal)
            {
                audio?.Sample(time,clock);
                return;
            }
            if(rack!=null)
            {
                rack.Release(true);
                rack=null;
                rig.Outfit.Toggle();
            }
            if(time>=Seal+1) Cancel();
        }

        internal static float Pose(WalkerRig rig,BayPanels rack,float time)
        {
            float elapsed=time-Lead;
            float clock=elapsed-Clamp(elapsed-Lift,0,Raise);
            float brace=Ease(0,.85f,time)*(1-Ease(Seal+.14f,Seal+.92f,time));
            rig.Brace(brace);
            BayPose.Arms(rig.Bones,BayPose.Raise+elapsed-Lift,brace);
            if(time<Seal && rack!=null)
            {
                if(elapsed<-.91f)
                {
                    for(int i=0;i<4;i++) rack.Warm();
                }
                else
                {
                    rack.Sample(clock,null,Ease(.48f,Raise,elapsed-Lift),elapsed);
                }
            }
            return clock;
        }

        Vector3 Direction(float angle) =>
            Quaternion.Euler(0,player.Heading+angle,0)*new Vector3(0,.095f,1).normalized;
        float Space(float height,float angle)
        {
            var at=player.transform.position+Vector3.up*height;
            return Physics.SphereCast(at,.16f,Direction(angle),out var hit,4,1,QueryTriggerInteraction.Ignore)
                ? Max(.18f,hit.distance-.06f) : 4;
        }
        public void Frame()
        {
            float sweep=Ease(0,Seal,time);
            float head=Ease(Seal-3,Seal-1,time)*(1-Ease(Seal-.38f,Seal+.88f,time));
            float legs=Ease(Lead-.88f,Lead+.6f,time)*(1-Ease(Lead+2,Lead+4.2f,time));
            float height=.94f+.22f*Ease(Lead+2,Lead+6,time)+.48f*head-.44f*legs;
            float angle=azimuth*(1-.72f*sweep);
            float reach=Space(height,angle);
            if(reach<2 && Space(height,azimuth)>reach) {angle=azimuth;reach=Space(height,angle);}
            float distance=Min(reach,3.48f-.32f*sweep-1.72f*head-1.25f*legs);
            Vector3 dir=Direction(angle);
            var focus=player.transform.position+Vector3.up*height;
            player.View.fieldOfView=Clamp(2*Rad2Deg*Atan((1.38f-.76f*head-.68f*legs)/distance),35,88);
            player.View.transform.SetPositionAndRotation(focus+dir*distance,Quaternion.LookRotation(-dir));
            player.Clock.Illuminate(player.Rig);
        }
    }
}
