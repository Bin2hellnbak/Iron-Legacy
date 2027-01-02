using System;
using System.Collections.Generic;
using UnityEngine;

namespace Titanium.Harbor
{
    // Part of the packaged Windows smoke run. Exercise a curved course with
    // zero strafe input so input-only banking cannot satisfy this check.
    static class FlightCheck
    {
        public static void Run(HarborWalk player, SkinnedMeshRenderer skin, Action<bool,string> expect)
        {
            var trailOrigin=new Vector3(2,34,-89);
            var impulse=new Vector3(0,-.34f,-5);
            var parcel=JetHistory.Drift(trailOrigin,impulse,.12f);
            expect(parcel.y<trailOrigin.y && JetHistory.Drift(trailOrigin,impulse,1).y<=parcel.y &&
                JetHistory.Drift(trailOrigin,Vector3.back*5,1).y==trailOrigin.y,"exhaust drifts along its original direction");
            var rig = player.Rig;
            var joints = rig.Bones;
            var bind = new List<Vector4>();
            skin.sharedMesh.GetUVs(1,bind);
            var baked = new Mesh();
            foreach (int hz in new[]{30,60,120})
            {
                float dt = 1f/hz;
                player.Respawn();
                if (player.FirstPerson) player.ToggleView();
                CheckTakeoff(player,hz,expect);
                CheckPitch(player,hz,expect);
                CheckRecovery(player,hz,expect);
                CheckSkim(player,hz,expect);
                // Check each direction in clear air. At speed the outlets point
                // aft along the new course, rather than vertically down.
                foreach(var axis in new[]{Vector2.left,Vector2.right,Vector2.down,new Vector2(1,1).normalized})
                {
                    player.Respawn();
                    player.Body.enabled=false;
                    player.transform.position=new Vector3(0,186,-70);
                    player.Body.enabled=true;
                    player.ToggleFlight();
                    Vector3 path=Quaternion.Euler(0,player.Yaw,0)*new Vector3(axis.x,0,axis.y);
                    Vector3 start=player.transform.position;
                    int shocks=rig.Surge.ShockId;
                    player.Simulate(axis,true,false,dt);
                    expect(Vector3.Dot(player.transform.position-start,path)>52*dt,"directional boost "+axis+" "+hz);
                    for(int i=1;i<=hz;i++)player.Simulate(axis,true,false,dt);
                    player.RestoreView();
                    expect(rig.Surge.ShockId==shocks+1,"single directional shock "+hz);
                    for(int side=0;side<2;side++)
                    {
                        var palm=joints[8+8*side].TransformDirection(FlightPose.PalmNormal(side*2-1));
                        var sole=-joints[11+8*side].up;
                        expect(Vector3.Dot(palm,sole)>.99f && Vector3.Dot(palm,path)<-.55f,
                            "aligned high-speed outlets "+axis+" "+hz+" "+Vector3.Dot(palm,path));
                    }
                }
                // Ground contact from the last drop can change the launch
                // impulse. Give the boost test clear air above the crane.
                player.Respawn();
                player.Body.enabled=false;
                player.transform.position=new Vector3(0,186,-70);
                player.Body.enabled=true;
                player.Body.Move(Vector3.zero);
                player.ToggleFlight();
                for (int i=0;i<hz;i++) player.Simulate(Vector2.zero,false,false,dt,true);
                for (int i=0;i<hz;i++) player.Simulate(Vector2.up,false,false,dt);
                float cruise = joints[0].up.z;
                float bend=0, flex=0, shake=0, widest=0;
                int elbowFrame=0, kneeFrame=0, pulses=0;
                bool firing=false;
                float early=0,mid=0;
                int beforeShock=rig.Surge.ShockId;
                for (int i=0;i<hz*7;i++)
                {
                    player.Simulate(Vector2.up,true,false,dt);
                    if(i==0) { early=player.MeasuredSpeed;expect(rig.Surge.ShockId==beforeShock+1,"burst on first frame"); }
                    if(i==hz)mid=player.MeasuredSpeed;
                    player.RestoreView();
                    float arm = -Mathf.DeltaAngle(0,joints[7].localEulerAngles.x);
                    float leg = Mathf.DeltaAngle(0,joints[10].localEulerAngles.x);
                    if (arm>bend) { bend=arm; elbowFrame=i; }
                    if (leg>flex) { flex=leg; kneeFrame=i; }
                    if (!firing && rig.Surge.Pulse>.5f) pulses++;
                    firing = rig.Surge.Pulse>.5f;
                    shake = Mathf.Max(shake,rig.Surge.Rumble.magnitude);
                    widest = Mathf.Max(widest,player.View.fieldOfView);
                }
                expect(bend>42 && flex>43 && kneeFrame>elbowFrame,"staggered boost tuck "+hz);
                expect(cruise>.27f && cruise<.69f && joints[0].up.z>.88f &&
                    early>53 && early<57 && mid>61 && mid<69 && player.MeasuredSpeed>80 &&
                    player.MeasuredSpeed<81.2f && rig.Surge.ShockId==beforeShock+1,"progressive boost "+hz);
                Debug.Log($"FLIGHT {hz} Hz {early:F1} / {mid:F1} / {player.MeasuredSpeed:F1} m/s, {pulses} wave");
                expect(Quaternion.Angle(joints[7].localRotation,Quaternion.identity)<14 &&
                    Quaternion.Angle(joints[10].localRotation,Quaternion.identity)<17,"extend after tuck "+hz);
                expect(pulses==1 && shake>.26f && shake<1 && widest>73 && rig.Surge.Rumble==Vector3.zero,
                    "one bounded burst "+hz);
                expect(rig.Outfit.Finish.GetFloat("_JetPower")>1,"full jet power at top speed "+hz);
                CheckPads();
                player.ToggleView();
                expect(player.View.fieldOfView<77 && !skin.transform.Find("Suit exhaust")
                    .GetComponent<MeshRenderer>().enabled,"clear boosted visor "+hz);
                player.ToggleView();
                for (int i=0;i<hz*2;i++) player.Simulate(Vector2.up,false,false,dt);
                expect(player.MeasuredSpeed<13.1f && rig.Surge.Flow<.01f,"ease back to cruise "+hz);
                player.Respawn();
                expect(rig.Surge.Flow==0 && rig.Surge.Limit==0,"reset boost "+hz);
                Vector3 shoulder = Vector3.zero, knee = Vector3.zero;
                float armTravel = 0, legTravel = 0;
                for (int frame=0; frame<2*hz; frame++)
                {
                    rig.Animate(Vector3.zero,false,0,dt,0,0,0,0,true);
                    if (frame<hz/2) continue;
                    var arm = joints[8].position-joints[6].position;
                    var leg = joints[11].position-joints[9].position;
                    if (frame==hz/2) { shoulder=arm; knee=leg; }
                    armTravel = Mathf.Max(armTravel,(arm-shoulder).magnitude);
                    legTravel = Mathf.Max(legTravel,(leg-knee).magnitude);
                }
                expect(armTravel>.02f && legTravel>.01f,"active hover corrections "+hz);
                CheckPads();
                float heading = 0;
                for (int frame=0;frame<hz;frame++) Travel(0);
                foreach (int turn in new[]{1,-1})
                {
                    for (int frame=0;frame<hz;frame++) Travel(85*turn);
                    expect(joints[0].right.y*turn < -.36f && Mathf.Abs(joints[4].right.y)<.4f,
                        "coordinated bank and steady gaze "+hz);
                    CheckPads();
                }
                for (int frame=0;frame<hz;frame++) Travel(0);
                foreach (int side in new[]{1,-1})
                {
                    for (int frame=0;frame<hz;frame++)
                        rig.Animate(Vector3.forward*13,false,0,dt,0,0,0,-22*side,true);
                    expect(joints[0].right.y*side<-.34f,"steer into bank "+hz);
                }
                for (int frame=0;frame<hz;frame++)
                    rig.Animate(Vector3.forward*13,false,0,dt,0,0,0,0,true);
                expect(Mathf.Abs(joints[0].right.y)<.03f,"level after bank "+hz);

                void Travel(float rate)
                {
                    heading += rate*dt;
                    var velocity = Quaternion.Euler(0,heading,0)*Vector3.forward*16;
                    rig.Animate(velocity,false,0,dt,heading,rate,0,0,true);
                }
            }
            UnityEngine.Object.Destroy(baked);

            void CheckPads()
            {
                rig.DrawThrust(player.View.transform);
                var fire = skin.transform.Find("Suit exhaust").GetComponent<MeshFilter>();
                var boxes = fire.sharedMesh.vertices;
                skin.BakeMesh(baked);
                var points = baked.vertices;
                for (int port=0;port<4;port++)
                {
                    int k=port*8, s=port%2*2-1;
                    bool boot = port<2;
                    var ray = boxes[k+4]-boxes[k];
                    int streak=boxes.Length-4*(SuitJets.Wind-port);
                    var tail=boxes[streak+1]-boxes[streak];
                    expect(tail.sqrMagnitude>0 && Vector3.Dot(ray.normalized,tail.normalized)>.999f,
                        "outer trail follows outlet "+port);
                    var mouth = (boxes[k]+boxes[k+3])*.5f + ray*(.12f/1.12f);
                    var joint = FlightPorts.Joint(joints,port);
                    var emitter = joint.Find("Ember " + joint.name);
                    expect(emitter && Vector3.Distance(emitter.position,fire.transform.TransformPoint(mouth))<.001f,
                        "sound follows exhaust mouth "+port);
                    var nominal = boot ? new Vector3(.188f*s,0,.012f)
                        : new Vector3(.275f*s,s<0 ? .905f : .891f,.065f);
                    var normal = boot ? Vector3.down : FlightPose.PalmNormal(s);
                    int count=0;
                    float error=0;
                    for (int i=0;i<points.Length;i++)
                    {
                        Vector3 offset = (Vector3)bind[i]-nominal;
                        if (Mathf.Abs(Vector3.Dot(offset,normal)+.004f)>.014f ||
                            Vector3.ProjectOnPlane(offset,normal).magnitude>(boot ? .035f : .020f)) continue;
                        count++;
                        error = Mathf.Max(error,Mathf.Abs(Vector3.Dot(points[i]-mouth,ray.normalized)));
                    }
                    expect(count>=3 && error<.001f,"jet perpendicular to baked pad "+port+" error "+error);
                }
            }
        }

        static void CheckSkim(HarborWalk p,int hz,Action<bool,string> expect)
        {
            p.Restart(false);
            if(!p.Rig.Outfit.Equipped)p.Rig.Outfit.Toggle();
            float dt=1f/hz;
            var slab=GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.transform.position=new Vector3(0,131.5f,0);
            slab.transform.localScale=new Vector3(32,1,310);
            Physics.SyncTransforms();
            p.Body.enabled=false;
            p.transform.position=new Vector3(0,132.05f,-33);
            p.Body.enabled=true;
            for(int i=0;i<10;i++)p.Simulate(Vector2.zero,false,false,dt);
            p.ToggleFlight();
            for(int i=0;i<hz;i++)p.Simulate(Vector2.up,true,false,dt);
            bool skim=false,touch=false;
            for(int i=0;i<hz*.82f;i++)
            {
                p.Simulate(Vector2.up,true,false,dt,false,true);
                skim|=p.Grazing;
                touch|=p.ContactType==1 && p.RubDistance<.025f && p.RideOffset<-.06f;
                if(!p.Grazing)expect(p.ContactType==0,"no contact feedback in air");
                if(p.Flying && p.Falls.Brace>0)expect(false,"brace during powered glide "+hz);
            }
            Debug.Log($"SKIM {hz} graze {skim} flying {p.Flying} marks {p.Falls.Wear.Count}");
            expect(touch,"armour brushes slab at "+hz);
            expect(skim && p.Flying && !p.Falls.Locked && p.Falls.Wear.Count>0 &&
                p.Falls.Suit.Damaged,"shallow flight scrape "+hz);
            for(int i=0;i<hz*2;i++)p.Simulate(Vector2.zero,false,false,dt,true);
            p.ToggleFlight();
            for(int i=0;i<hz/4;i++)p.Simulate(Vector2.zero,false,false,dt);
            expect(!p.Flying && p.Falls.Dive>.82f && p.Rig.Vertical>0,"cut thrust into a rising dive "+hz);
            expect(!HarborWalk.Skims(new Vector3(0,-30,4),Vector3.up) &&
                SurfaceWake.Entry(28,12,true)>SurfaceWake.Entry(5,12,false) &&
                SurfaceWake.Skim(.5f,45)>.8f && SurfaceWake.Skim(5,65)==0 &&
                AirRush.Strength(0)==0 && AirRush.Strength(25)<AirRush.Strength(76),"entry and airflow curves");
            var wear=p.Falls.Wear;
            int count=wear.Count;
            wear.Dirt(1,1);
            wear.Weather(.75f,false,81);
            expect(wear.Sand>0 && wear.Sand<1 && wear.Mud==1,"wind shifts loose sand");
            wear.Weather(6,true,0);
            expect(wear.Sand==0 && wear.Mud==0 && wear.Count==count,"washing preserves scratches");
            p.Falls.Wear.Repair();
            slab.SetActive(false);
            UnityEngine.Object.Destroy(slab);
        }

        static void CheckRecovery(HarborWalk p,int hz,Action<bool,string> expect)
        {
            float dt=1f/hz;
            void Drop(float height)
            {
                p.Respawn();
                p.Body.enabled=false;
                p.transform.position=HarborWalk.Spawn+Vector3.up*height;
                p.Body.enabled=true;
                for(int i=0;i<hz;i++) p.Simulate(Vector2.zero,false,false,dt);
                p.ToggleFlight();
            }
            Drop(78);
            float initial=p.transform.position.y;
            p.Simulate(Vector2.zero,false,false,dt);
            expect((initial-p.transform.position.y)*hz>16,"keep falling momentum "+hz);
            for(int i=1;i<hz;i++) p.Simulate(Vector2.zero,false,false,dt);
            float settled=p.transform.position.y, loss=initial-settled;
            for(int i=0;i<hz;i++) p.Simulate(Vector2.zero,false,false,dt);
            Debug.Log($"MK3 recovery {hz} Hz lost {loss:F2} m from 18 m/s");
            expect(loss>6 && loss<9 && p.Flying && p.Falls.Dive==0 &&
                Mathf.Abs(p.transform.position.y-settled)<.02f,"settled after arrest "+hz);
            Drop(11);
            for(int i=0;i<hz && !p.Falls.Locked;i++) p.Simulate(Vector2.zero,false,false,dt);
            expect(!p.Flying && p.Falls.Locked,"late ignition still lands "+hz);
            p.Respawn();
        }

        static void CheckPitch(HarborWalk p,int hz,Action<bool,string> expect)
        {
            float dt=1f/hz;
            float Fly(Vector2 input,bool fast,float seconds,bool climb=false,bool descend=false)
            {
                float y=p.transform.position.y;
                for(int i=0;i<Mathf.RoundToInt(hz*seconds);i++)
                    p.Simulate(input,fast,false,dt,climb,descend);
                return p.transform.position.y-y;
            }
            p.Respawn();
            p.Body.enabled=false;
            p.transform.position=new Vector3(0,198,-70);
            p.Body.enabled=true;
            p.ToggleFlight();
            p.Look(new Vector2(0,49)); // Spawn pitch is 9 degrees down.
            float hover=Fly(Vector2.zero,true,.5f);
            float slow=Fly(Vector2.up,false,1);
            float strafe=Fly(Vector2.right,true,.5f);
            expect(Mathf.Abs(hover)+Mathf.Abs(slow)+Mathf.Abs(strafe)<.03f,"free look at hover and cruise "+hz);
            float rise=Fly(Vector2.up,true,1.5f);
            float uphill=p.Rig.Bones[0].up.y;
            p.Look(new Vector2(0,-40));
            Fly(Vector2.up,true,1.5f);
            float level=Fly(Vector2.up,true,.4f);
            p.ToggleView();
            p.Look(new Vector2(0,-45));
            float dive=Fly(Vector2.up,true,1.5f);
            expect(rise>12 && Mathf.Abs(level)<.25f && dive < -15 && p.Flying &&
                p.MeasuredSpeed<=FlightSurge.TopSpeed+.15f,"look up, level and dive during boost "+hz);
            Debug.Log($"Pitch flight {hz} Hz rise {rise:F2} level {level:F2} dive {dive:F2} torso Y {uphill:F2}/{p.Rig.Bones[0].up.y:F2}");
            expect(p.Falls.Dive==0 && uphill>.6f && p.Rig.Bones[0].up.y<-.2f,"pose follows fast climb and dive "+hz);
            float coast=Fly(Vector2.zero,false,.6f);
            expect(coast<0 && coast>-9 && Mathf.Abs(Fly(Vector2.zero,false,.5f))<.01f,
                "brake out of a dive and hold a hover "+hz);
            Fly(Vector2.up,true,1.5f);
            Fly(Vector2.up,true,1.5f,true);
            expect(Fly(Vector2.up,true,.5f,true)>1,"manual climb overrides aimed dive "+hz);
            p.Look(new Vector2(0,80));
            Fly(Vector2.up,true,1,false,true);
            expect(Fly(Vector2.up,true,.5f,false,true)<-1,"manual descent overrides aimed climb "+hz);
            p.ToggleView();
        }

        static void CheckTakeoff(HarborWalk p,int hz,Action<bool,string> expect)
        {
            float dt=1f/hz;
            void Wait(int frames)
            {
                for(int i=0;i<frames;i++) p.Simulate(Vector2.zero,false,false,dt);
            }

            Wait(hz/2);
            float floor=p.transform.position.y;
            expect(p.Body.isGrounded,"start from rest "+hz);
            p.ToggleFlight();
            Wait(1);
            expect(p.Flying && p.transform.position.y>floor,"lift on first frame "+hz);
            Wait(hz-1);
            float hover=p.transform.position.y;
            Wait(3*hz);
            expect(p.Flying && Mathf.Abs(hover-floor-1)<.12f &&
                Mathf.Abs(p.transform.position.y-hover)<.01f,"level low hover "+hz);
            p.ToggleFlight();
            p.ToggleFlight();
            Wait(hz);
            expect(p.Flying && Mathf.Abs(p.transform.position.y-hover)<.01f,"no extra lift in air "+hz);
            for(int i=0;i<hz && p.Flying;i++) p.Simulate(Vector2.zero,false,false,dt,false,true);
            expect(!p.Flying && p.Body.isGrounded,"controlled descent and cutoff "+hz);

            // The launch still uses the controller sweep, even at low frame rates.
            var ceiling=GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceiling.transform.position=p.transform.position+Vector3.up*2.84f;
            Physics.SyncTransforms();
            p.ToggleFlight();
            Wait(hz);
            float height=p.transform.position.y-floor;
            expect(p.Flying && height>.2f && height<.49f,"stop below a low ceiling "+hz);
            ceiling.SetActive(false);
            UnityEngine.Object.Destroy(ceiling);
        }
    }
}
