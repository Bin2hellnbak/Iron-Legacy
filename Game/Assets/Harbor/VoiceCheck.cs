using UnityEngine;
using System;

namespace Titanium.Harbor
{
    static class VoiceCheck
    {
        public static void Run(HarborWalk p, Action<bool,string> check)
        {
            var pilot=p.Assistant;
            var guide=pilot.Guide;
            const float dt=1f/30;
            void Travel()
            {
                for(int i=0;i<2460 && guide.Active;i++)
                {
                    guide.Plan(dt);
                    p.Simulate(Vector2.zero,false,false,dt);
                }
            }
            p.Respawn();
            for(int i=0;i<12;i++) p.Simulate(Vector2.zero,false,false,dt);
            if(p.Rig.Outfit.Equipped) p.ChangeOutfit();
            pilot.Submit("Jarvis, voice check.");
            check(pilot.Reply=="Systems online. I can hear you." && !guide.Active,"voice check without local model");
            pilot.Submit("Jarvis, fly me to the nearest player.");
            check(!guide.Active && guide.Label==null,"no phantom contacts");
            pilot.Submit("Jarvis, mark here");
            check(guide.Label!=null && !guide.Active,"mark only");
            pilot.Submit("Jarvis, fly me to the nearest pad.");
            check(guide.Active && p.Delivery.Active,"hands free suit call");
            p.Delivery.Step(dt,true);
            Travel();
            check(!guide.Active && p.Flying && Vector3.Distance(p.transform.position,CoastalCity.Pads[0]+Vector3.up*3)<.7f,
                "voice arrival "+p.transform.position+" "+pilot.Reply);
            pilot.Submit("land");
            Travel();
            for(int i=0;i<25;i++) p.Simulate(Vector2.zero,false,false,dt);
            check(!p.Flying && p.Body.isGrounded,"voice landing");
            var peer=new GameObject("voice test").transform;
            var other=new GameObject("distant test").transform;
            peer.position=CoastalCity.Pads[1];
            other.position=CoastalCity.Pads[3];
            PilotContacts.Join(other);
            PilotContacts.Join(peer);
            pilot.Submit("Jarvis fly me to the nearest player");
            check(guide.Active && guide.Point==peer.position,"choose nearest pilot");
            peer.position+=Vector3.forward;
            guide.Plan(dt);
            check(guide.Point==peer.position,"track moving destination");
            PilotContacts.Leave(peer);
            guide.Plan(dt);
            check(!guide.Active && guide.Label==null,"cancel lost pilot");
            PilotContacts.Leave(other);
            UnityEngine.Object.Destroy(peer.gameObject);
            UnityEngine.Object.Destroy(other.gameObject);
            pilot.Submit("set a waypoint to the marina");
            pilot.Submit("fly to my waypoint");
            check(guide.Active && guide.Label=="Marina","fly to saved point");
            pilot.Submit("stop");
            check(!guide.Active,"voice override");
            pilot.Submit("how do I fly home");
            check(!guide.Active,"unknown phrase cannot fly");
            pilot.Submit("fly to home");
            p.Pause(true);
            check(!guide.Active,"pause cancels route");
            p.Respawn();
            Debug.Log("VOICE navigation checks complete");
        }
    }
}
