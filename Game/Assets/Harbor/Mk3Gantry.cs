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
        const float Brace=BayPose.Shot, Seal=Brace+BayPose.Duration;
        public const float Duration=Seal+BayPose.Shot;
        public bool Active { get; private set; }
        public bool OnPad => Active && next==path.Count;
        public float Remaining => Vector3.Distance(pilot.transform.position,ServiceBay.Pad);
        internal bool WithinReach => ServiceBay.Built && !pilot.Paused && !pilot.Fitting && !pilot.Falls.Locked &&
            !pilot.Rig.Outfit.Equipped && pilot.Body.isGrounded && Remaining<3.35f &&
            Abs(pilot.transform.position.y-ServiceBay.Pad.y)<.45f;
        public int Count => panels?.Count??0;
        public int Latched => panels?.Latched??0;
        public int Seated => panels?.Seated??0;
        public int Indices => panels?.IndexCount??0;
        public bool Blocked => Time.unscaledTime < retry;
        float retry;
        internal float Elapsed => OnPad?time:-1;
        internal BayTools Machinery => tools;
        float Fitting => time-Brace;
        float Clock => BayPose.Clock(Fitting);
        public string Label => !OnPad ?  "ALIGNING ON PAD" :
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

        public void Pause(bool value) { if(Active) tools.Pause(value); }

        public void Release()
        {
            if(panels!=null && pilot.Rig.Skin) panels.Release();
            panels=null;
        }

        public void Cancel()
        {
            pilot.Crew.Cancel();
            retry=0;
            if(!Active) return;
            Release();
            Active=false;
            pilot.Rig.Outfit.Finish.SetFloat("_Portrait",0);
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

            if(!skip) tools.StartScore();
            time=tools.ScoreTime(time+dt);
            if(skip || time>=Seal)
            {
                if(!pilot.Rig.Outfit.Equipped)
                {
                    panels?.Release(true);
                    panels=null;
                    pilot.Workshop.EarnSuit();
                    pilot.Rig.Outfit.Toggle();
                    pilot.Rig.Outfit.Finish.SetFloat("_Portrait",1);
                }
                if(skip) time=Duration;
            }
            pilot.Align(dt,Bracing(time),skip);
            Pose(pilot.Rig,time,tools,ref panels);
            if(time>=Duration) Cancel();
        }

        internal static float Bracing(float time)
        {
            return S(.85f,Brace-.25f,time)*(1-S(Seal+.6f,Duration-.25f,time));
        }

        internal static void Pose(WalkerRig rig,float time,BayTools tools,ref BayPanels panels)
        {
            float Fitting=time-Brace, Clock=BayPose.Clock(Fitting);
            if(time>=.85f && time<Seal)
            {
                panels??=new BayPanels(rig);
                if(time<Brace) panels.Prime(Fitting);
                else
                {
                    tools.Sample(Clock);
                    panels.Sample(Clock,tools,S(BayPose.Raise+.48f,BayPose.Ready,Fitting),Fitting);
                }
            }
            BayPose.Arms(rig.Bones,Fitting,Bracing(time));
            if(time>=Seal) tools.Sample(8*BayTools.Beat);
        }

        public void Frame()
        {
            pilot.Rig.Show(true);
            FitCamera.Frame(pilot.View,time);
        }
    }
}
