using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Titanium.Harbor
{
    internal static class LandingCheck
    {
        static bool LandingPacket(HarborWalk player)
        {
            using var writer=new FastBufferWriter(256,Allocator.Temp);
            writer.WriteNetworkSerializable(new PilotFrame(player,1));
            if(writer.Length>=200) return false;
            using var reader=new FastBufferReader(writer,Allocator.Temp);
            reader.ReadNetworkSerializable(out PilotFrame received);
            return received.Valid && received.Landing && received.Fall.Speed>0 &&
                received.Fall.Damage==(player.Rig.Outfit.Equipped?0:100-player.Health.Value);
        }

        internal static bool Drop(HarborWalk player, float height, int rate, bool suited)
        {
            var outfit=player.Rig.Outfit;
            if(suited!=outfit.Equipped) outfit.Toggle();
            player.Respawn();
            player.Body.enabled=false;
            player.transform.position=HarborWalk.Spawn+Vector3.up*height;
            player.Body.enabled=true;
            bool impact=false,dead=false,dive=false,braced=false;
            float firstHip=0,firstKick=0;
            bool next=false;
            int bodyHits=0;
            for(int i=0;i<rate*5;i++)
            {
                player.Simulate(Vector2.zero,false,false,1f/rate);
                bodyHits=Mathf.Max(bodyHits,player.Falls.BodyHits);
                if(next)
                {
                    // At 9 m the capsule stops while the pelvis is still above ground.
                    // The next frame must continue at well over the old 3.8 m/s cap.
                    if(!suited && firstHip>.59f && (firstHip-player.Rig.Bones[0].position.y)*rate<8) return false;
                    next=false;
                }
                if(!impact && player.Falls.Locked)
                {
                    if(!LandingPacket(player)) return false;
                    firstHip=player.Rig.Bones[0].position.y;
                    firstKick=player.Falls.Rumble.magnitude;
                    next=true;
                }
                impact |= player.Falls.Locked;
                dead |= player.Falls.Dead;
                dive |= player.Falls.Dive>.35f;
                braced |= !player.Body.isGrounded && player.Falls.Brace>.42f;
            }
            if(!player.Body.isGrounded || player.Falls.Locked) return false;
            // Ground adhesion must never turn a stationary peer into a walker.
            var idle=new PilotFrame(player,2);
            if(idle.Motion.sqrMagnitude>.01f || idle.Landing) return false;
            if(bodyHits!=(height>4 && !suited ? 1 : 0)) return false;
            if(height<=3) return !impact && !dive && !dead && player.Health.Value==100;
            if(!impact || !dive || suited!=braced) return false;
            if(suited)
            {
                var hull=player.Falls.Suit;
                int boot=hull[Plate.LeftBoot];
                outfit.Toggle();
                outfit.Toggle();
                return !dead && player.Health.Value==100 && firstKick>.3f && player.Falls.Rumble==Vector3.zero &&
                    boot<100 && boot==hull[Plate.RightBoot] && boot<hull[Plate.LeftShin] &&
                    hull[Plate.RightShin]<100 && hull[Plate.Chest]==100 && hull[Plate.LeftHand]==100;
            }
            if(firstKick!=0) return false;
            if(height>=18) return dead && player.Health.Value==100;
            if(dead) return false;
            int remaining=player.Health.Value;
            outfit.Toggle();
            outfit.Toggle();
            return Mathf.Abs(remaining-(100-(height-4)*8))<=2 && player.Health.Value==remaining;
        }

        internal static bool Downhill(HarborWalk player)
        {
            if(player.Rig.Outfit.Equipped) player.Rig.Outfit.Toggle();
            var bank=GameObject.CreatePrimitive(PrimitiveType.Cube);
            bank.name="Recovery slope fixture";
            bank.transform.SetPositionAndRotation(new Vector3(12,94,12),Quaternion.Euler(27,0,0));
            bank.transform.localScale=new Vector3(8,.4f,12);
            Physics.SyncTransforms();
            player.Respawn();
            player.Body.enabled=false;
            player.transform.position=new Vector3(12,102,12);
            player.Body.enabled=true;
            Vector3 impact=default, low=default;
            bool struck=false, downhill=true;
            for(int k=0;k<540;k++)
            {
                player.Simulate(k<70 ? Vector2.up : Vector2.zero,false,false,1f/60);
                Vector3 at=player.transform.position;
                if(player.Falls.Locked)
                {
                    if(!struck) impact=low=at;
                    struck=true;
                    if(at.z>low.z) low=at;
                    downhill &= at.z>=low.z-.16f;
                }
                else if(struck) break;
            }
            var end=player.transform.position;
            bank.SetActive(false);
            UnityEngine.Object.Destroy(bank);
            Debug.Log("SLOPE "+impact+" to "+end+" locked "+player.Falls.Locked);
            bool ok=struck && downhill && !player.Falls.Locked && end.z>=low.z-.16f &&
                end.z>impact.z+.12f && end.y<impact.y-.06f;
            player.Respawn();
            return ok;
        }

        internal static bool Gauge()
        {
            if(HealthHeart.Distance(new Vector2(128,40))<=0 ||
               HealthHeart.Distance(new Vector2(128,128))>=0 ||
               HealthHeart.Distance(new Vector2(52,32))!=0 ||
               HealthHeart.Distance(new Vector2(128,224))!=0) return false;
            for(int hp=0;hp<=LandingHealth.Maximum;hp++)
            {
                float height=0,previous=0;
                for(int y=42;y<214;y++)
                {
                    float row=HealthHeart.Coverage(y,hp);
                    if(row<previous || row<0 || row>1) return false;
                    height+=row;
                    previous=row;
                }
                if(Mathf.Abs(height-172f*hp/LandingHealth.Maximum)>.001f) return false;
            }
            return HealthHeart.Coverage(127,50)==0 && HealthHeart.Coverage(128,50)==1;
        }

        internal static bool Parts()
        {
            var hull=new SuitHealth();
            hull.Land(9);
            if(hull[Plate.RightBoot]!=100) return false;
            hull.Hit(Plate.LeftHand,130);
            hull.Hit(Plate.LeftHand,-40);
            hull.Land(28);
            if(hull[Plate.LeftHand]!=0 || hull[Plate.RightHand]!=100 || hull[Plate.RightThigh]>=100) return false;
            hull.Reset();
            return hull[Plate.LeftHand]==100 && hull[Plate.RightBoot]==100;
        }

        internal static bool Stride(HarborWalk player,bool armour)
        {
            if(player.Rig.Outfit.Equipped!=armour) player.Rig.Outfit.Toggle();
            var bones=player.Rig.Bones;
            foreach(bool run in new[]{false,true})
            {
                player.Respawn();
                for(int i=0;i<100;i++)
                {
                    player.Simulate(Vector2.up,run,false,1/60f);
                    if(i<30) continue;
                    if(bones[19].position.x-bones[11].position.x<(armour?.185f:.161f) ||
                        bones[18].position.x-bones[10].position.x<.15f ||
                        bones[20].position.x-bones[12].position.x<.154f) return false;
                }
            }
            return true;
        }

        internal static bool Voice()
        {
            if(ImpactVoice.Choose(0,-1,0)!=-1 || ImpactVoice.Choose(1,0,0)!=0) return false;
            var breath=ImpactVoice.Exertion();
            bool sound=breath.length>.3f && LimbDrives.Pitch(40)<LimbDrives.Pitch(380) &&
                LimbDrives.Pitch(690) is >.72f and <.76f && LimbDrives.Pitch(0) is >.47f and <.50f &&
                Mathf.Abs(20*Mathf.Log10(LimbDrives.Trim)+7)<.1f;
            Object.Destroy(breath);
            for(int i=0;i<3;i++)
            {
                var rotor=LimbDrives.Rotor(i);
                var hit=BodyImpact.Bake(i);
                var data=new float[rotor.samples];
                sound &= rotor.name=="VisorOpen sustained" && rotor.channels==1 && rotor.GetData(data,0) && hit.length>.35f;
                // Include the wrap point. Limit discontinuities and harsh treble.
                float peak=0,diff=0;
                for(int j=0;j<data.Length;j++)
                {
                    peak=Mathf.Max(peak,Mathf.Abs(data[j]));
                    diff=Mathf.Max(diff,Mathf.Abs(data[j]-data[(j+1)%data.Length]));
                }
                Debug.Log($"Motor {i} peak {peak:F3} largest step {diff:F3}");
                sound &= peak>.2f && peak<1 && diff<.08f;
                Object.Destroy(rotor);
                Object.Destroy(hit);
            }
            if(!sound) return false;
            for(int prev=0;prev<6;prev++)
            {
                int mask=0;
                for(int k=0;k<5;k++)
                {
                    int picked=ImpactVoice.Choose(6,prev,k);
                    if(picked<0 || picked>=6 || picked==prev) return false;
                    mask|=1<<picked;
                }
                if((mask|(1<<prev))!=63) return false;
            }
            return true;
        }
    }
}
