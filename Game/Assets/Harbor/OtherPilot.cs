using UnityEngine;
using Object=UnityEngine.Object;

namespace Titanium.Harbor
{
    // A presentation rig only. Never give it a controller, input, camera,
    // listener, reflection probe, settings writer or its own gantry.
    sealed class OtherPilot
    {
        readonly HarborWalk local;
        readonly GameObject root=new("Second pilot");
        readonly WalkerRig rig;
        readonly FallPose fall;
        readonly ThrusterAudio engines;
        readonly HarborAudio sound;
        readonly Mesh street;
        readonly Material clothes;
        PilotFrame last, target;
        Vector3 from;
        float received, interval, yaw;
        bool onPad, visible;
        BayPanels panels, delivery;

        internal OtherPilot(HarborWalk pilot)
        {
            local=pilot;
            rig=new WalkerRig(root.transform,true);
            street=rig.Skin.sharedMesh;
            clothes=rig.Skin.sharedMaterial;
            fall=new FallPose(rig.Bones);
            engines=root.AddComponent<ThrusterAudio>();
            engines.Setup(rig);
            sound=pilot.GetComponent<HarborAudio>();
        }

        internal bool Accept(PilotFrame value)
        {
            if(visible && unchecked((int)(value.Number-target.Number))<=0) return false;
            bool snap=!visible || (value.Position-target.Position).sqrMagnitude>64;
            if(snap)
            {
                root.SetActive(true);
                root.transform.position=value.Position;
                rig.Reset();
                yaw=value.Heading;
                visible=true;
                PilotContacts.Join(root.transform);
            }
            last=snap?value:target;
            target=value;
            from=root.transform.position;
            interval=Mathf.Clamp(Time.unscaledTime-received,1f/CrewSession.TickRate,.15f);
            received=Time.unscaledTime;
            return true;
        }

        internal void Render(bool reserved)
        {
            if(!visible) return;
            float dt=Mathf.Clamp(Time.unscaledDeltaTime,.0001f,.1f);
            float age=Time.unscaledTime-received;
            float t=Mathf.Clamp01(age/interval);
            root.transform.position=Vector3.Lerp(from,target.Position,t);
            float angle=Mathf.LerpAngle(last.Heading,target.Heading,t);
            var motion=Vector3.Lerp(last.Motion,target.Motion,t);
            if(age>.3f) motion=Vector3.zero;
            bool bay=target.Bay>=0 && reserved;
            if(!bay) EndBay();
            if(delivery!=null && (target.Air<0 || target.Equipped))
            {
                delivery.Release();
                delivery=null;
            }
            if(target.Equipped && panels!=null) { panels.Release(); panels=null; }
            var suit=rig.Outfit;
            if(suit.Equipped!=target.Equipped) suit.Toggle();
            if(suit.Shell!=target.Shell || suit.Trim!=target.Trim) suit.Paint(target.Shell,target.Trim);
            if(suit.Equipped && rig.Visor.Open!=target.Open) rig.Visor.Toggle();
            rig.Visor.Advance(dt);
            rig.Surge.Step(target.Boost,motion.magnitude,dt);
            rig.Animate(motion,target.Ground,motion.y,dt,angle,Mathf.DeltaAngle(yaw,angle)/dt,
                0,Mathf.Lerp(last.Bank,target.Bank,t),target.Flying);
            yaw=angle;
            if(bay)
            {
                onPad=true;
                float time=last.Bay<0 || target.Equipped ? target.Bay : Mathf.Lerp(last.Bay,target.Bay,t);
                rig.Brace(Mk3Gantry.Bracing(time));
                Mk3Gantry.Pose(rig,time,local.Gantry.Machinery,ref panels);
            }
            else if(target.Air>=0)
            {
                if(!target.Equipped) delivery??=new BayPanels(rig,true);
                AirFit.Pose(rig,delivery,target.Air);
            }
            else
            {
                if(target.Dive>0) fall.Dive(target.Dive,Time.time);
                if(target.Landing || target.Brace>0)
                    fall.Brace(target.Landing?1:target.Brace,.72f,target.Landing && !target.Equipped);
                if(rig.Contact>=0 && target.Ground)
                    sound?.Step(rig.Heel(rig.Contact),motion.magnitude/5.65f,false,suit.Equipped);
            }
            rig.DrawThrust(local.View.transform);
            engines.Mix(dt,target.Flying && suit.Equipped,false,motion.magnitude);
        }

        internal void EndBay()
        {
            if(!onPad) return;
            panels?.Release();
            panels=null;
            local.Gantry.Machinery.Park();
            onPad=false;
        }

        internal void Hide()
        {
            EndBay();
            delivery?.Release();
            delivery=null;
            if(root)
            {
                PilotContacts.Leave(root.transform);
                root.SetActive(false);
            }
            visible=false;
        }

        internal void Dispose()
        {
            Hide();
            rig.ReleaseThrust();
            Object.Destroy(root);
            Object.Destroy(street);
            Object.Destroy(clothes);
            Object.Destroy(rig.Outfit.Plates);
            Object.Destroy(rig.Outfit.Finish);
        }
    }
}
