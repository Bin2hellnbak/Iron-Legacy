using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    sealed class Mk3Gantry
    {
        readonly HarborWalk pilot;
        readonly BayTools tools;
        readonly List<Vector3> path=new();
        BayPanels panels;
        int next;
        float pace, jam, time;
        const float Brace=1.18f, Seal=Brace+BayPose.Duration, End=Seal+1.15f;
        public bool Active { get; private set; }
        public bool OnPad => Active && next==path.Count;
        public float Remaining => Vector3.Distance(pilot.transform.position,ServiceBay.Pad);
        public int Count => panels?.Count??0;
        public int Latched => panels?.Latched??0;
        public int Seated => panels?.Seated??0;
        public int Indices => panels?.IndexCount??0;
        public bool Blocked => Time.unscaledTime < retry;
        float retry;
        float Fitting => time-Brace;
        float Clock => BayPose.Clock(Fitting);
        public string Label => !OnPad ? "WEST BAY     /     "+CeilToInt(Remaining)+" m" :
            time<Brace ? "ALIGNING" : time>=Seal ? "LOCKED" :
            Fitting>=BayPose.Raise && Fitting<BayPose.Ready ? "ARM LIFT" :
            FloorToInt(Clock/BayTools.Beat) switch
            {
                0=>"BOOTS", 1=>"GREAVES", 2=>"THIGHS", 3=>"WAIST",
                4=>"CHEST", 5=>"ARMS", 6=>"HELMET", _=>"FACEPLATE"
            };
        public float Progress => Clamp01(time/Seal);

        public Mk3Gantry(HarborWalk player)
        {
            pilot=player;
            tools=new BayTools(player.Quay,player.Testing);
        }

        public void Begin()
        {
            var p=pilot.transform.position;
            if(!Physics.Raycast(p+Vector3.up*.24f,Vector3.down,.46f,1,QueryTriggerInteraction.Ignore)
                || !BayRoute.Find(p,path))
            {
                retry=Time.unscaledTime+3;
                return;
            }
            retry=0;
            Active=true;
            next=0;
            pace=jam=time=0;
            pilot.BeginApproach();
        }

        public void Pause(bool value) => tools.Pause(value);

        public void Release()
        {
            if(panels!=null && pilot.Rig.Skin) panels.Release();
            panels=null;
        }

        public void Cancel()
        {
            retry=0;
            if(!Active) return;
            Release();
            Active=false;
            tools.Park();
            pilot.EndApproach();
        }

        static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        public void Step(float dt,bool skip=false)
        {
            if(!Active || pilot.Paused) return;
            if(!OnPad)
            {
                Vector3 before=pilot.transform.position;
                var delta=path[next]-before;
                delta.y=0;
                float d=delta.magnitude;
                if(d<(next==path.Count-1?.014f:.085f))
                {
                    next++;
                    jam=0;
                    return;
                }
                float goal=next==path.Count-1?Min(4.18f,Sqrt(16*d)):4.18f;
                pace=MoveTowards(pace,goal,dt*9);
                pilot.Approach(delta.normalized*Min(pace,d/dt),dt);
                jam=(pilot.transform.position-before).sqrMagnitude<.01f*dt*dt ? jam+dt : 0;
                if(jam>.65f) {Cancel();retry=Time.unscaledTime+3;}
                return;
            }

            time+=dt;
            if(skip || time>=Seal)
            {
                if(!pilot.Rig.Outfit.Equipped)
                {
                    panels?.Release();
                    panels=null;
                    pilot.Rig.Outfit.Toggle();
                }
                if(skip) time=End;
            }
            float brace=S(.25f,Brace,time)*(1-S(Seal,End,time));
            pilot.Align(dt,brace,skip);
            if(time>=Brace && time<Seal)
            {
                // Bake against the final wrist positions before returning the
                // live skeleton to the current frame. Only arms change pose.
                if(panels==null)
                {
                    BayPose.Arms(pilot.Rig.Bones,BayPose.Ready,1);
                    panels=new BayPanels(pilot.Rig);
                }
                tools.Sample(Clock);
                panels.Sample(Clock,tools);
            }
            BayPose.Arms(pilot.Rig.Bones,Fitting,brace);
            if(time>=End) Cancel();
        }

        public void Frame()
        {
            var camera=pilot.View;
            pilot.Rig.Show(true);
            const float stop=Brace+8*BayTools.Beat;
            float shot=Fitting<0 ? time : time>=Seal ? stop+(time-Seal) : Brace+Clock;
            float wide=S(BayPose.Raise-.54f,BayPose.Ready-.65f,Fitting)*(1-S(BayPose.Ready+.8f,BayPose.Ready+1.61f,Fitting));
            float scan=S(Brace,Brace+6.8f,shot);
            float close=S(Brace+5.95f,Brace+7.18f,shot)*(1-S(stop-.1f,stop+1.15f,shot));
            float inspect=S(.7f,1.94f,shot)*(1-S(stop-.13f,stop+1.15f,shot));
            float sweep=Sin(scan*PI*2-.23f);
            var focus=ServiceBay.Pad-Vector3.up*(wide*.09f)+Vector3.up*(1.04f+inspect*Lerp(-.69f,.46f,scan)+.216f*close);
            float distance=4.4f+.49f*wide-1.92f*inspect-1.45f*close;
            Vector3 offset=Quaternion.Euler(0,24*sweep+close*15,0)*Vector3.back*distance;
            offset.y=.56f-.41f*scan-.11f*close;
            camera.fieldOfView=36+3*inspect-8*close;
            camera.transform.SetPositionAndRotation(focus+offset,Quaternion.LookRotation(-offset));
        }
    }
}
