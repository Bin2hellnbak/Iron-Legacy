using System;
using UnityEngine;

namespace Titanium.Harbor
{
    static class CityCheck
    {
        internal static void Run(HarborWalk player,Action<bool,string> expect)
        {
            void Place(Vector3 point)
            {
                player.Respawn();
                player.Body.enabled=false;
                player.transform.position=point;
                player.Body.enabled=true;
                for(int j=0;j<10;j++) player.Simulate(Vector2.zero,false,false,1/60f);
            }
            void Cross(Vector3 start,Vector2 input,float length)
            {
                Place(start);
                bool level=true;
                int steps=Mathf.CeilToInt((length/5.65f+.65f)*30);
                for(int i=0;i<steps;i++)
                {
                    player.Simulate(input,true,false,1/30f);
                    level &= Mathf.Abs(player.transform.position.y)<.16f;
                }
                var direction=new Vector3(input.x,0,input.y);
                float progress=Vector3.Dot(player.transform.position-start,direction);
                expect(level && progress>length,"continuous bridge from "+start+" reached "+player.transform.position);
            }
            expect(player.Quay.name=="The City","city map title");
            int hulls=0;
            foreach(var part in player.Quay.GetComponentsInChildren<MeshFilter>())
                if(part.sharedMesh && part.sharedMesh.name=="Sailing hull")hulls++;
            expect(hulls==12,"three marina piers with four formed hulls each");
            Cross(new(0,.06f,33),Vector2.up,59);
            Cross(new(27,.06f,-20),Vector2.right,121);
            Cross(new(92,.06f,112),Vector2.right,56);
            // Recheck the whole street loop with kerbs, signs and planting in place.
            Cross(new(0,.06f,92),Vector2.up,20);
            Cross(new(0,.06f,112),Vector2.right,168);
            Cross(new(168,.06f,112),Vector2.down,132);
            Cross(new(168,.06f,-20),Vector2.left,134);
            for(int j=0;j<3;j++)Cross(new(147,.06f,14+j*29),Vector2.left,32);
            var route=new System.Collections.Generic.List<Vector3>();
            expect(!BayRoute.Find(player.transform.position,route),"no fitting route over water");
            foreach(var pad in CoastalCity.Pads)
            {
                Place(pad+Vector3.up*.12f);
                expect(player.Body.isGrounded && Mathf.Abs(player.transform.position.y-pad.y)<.09f &&
                    Footing.Below(player.transform.position)==Surface.Steel &&
                    !Physics.Raycast(pad+Vector3.up*.4f,Vector3.up,100,1),"clear landing pad "+pad);
            }

            int Cadence(bool armour)
            {
                if(player.Rig.Outfit.Equipped!=armour) player.Rig.Outfit.Toggle();
                Place(new(0,.05f,43));
                int count=0,last=-1;
                bool alternating=true;
                for(int i=0;i<620;i++)
                {
                    player.Simulate(Vector2.up,false,false,1/60f);
                    int contact=player.Rig.Contact;
                    if(contact<0 || i<20) continue;
                    alternating &= last!=contact;
                    count++;
                    last=contact;
                }
                expect(alternating && count>=19 && count<=24,"alternating footfalls "+armour);
                return count;
            }
            foreach(int hz in new[]{30,60,120})
            {
                if(player.Rig.Outfit.Equipped) player.Rig.Outfit.Toggle();
                Place(new Vector3(126,3,-53));
                for(int n=0;n<2*hz;n++) player.Simulate(Vector2.zero,false,false,1f/hz);
                var entry=player.transform.position;
                for(int n=0;n<2*hz;n++) player.Simulate(Vector2.up,true,false,1f/hz);
                Debug.Log($"SWIM {hz} entry {entry} end {player.transform.position} swimming {player.Swimming}");
                expect(player.Swimming && !player.Falls.Locked && Mathf.Abs(entry.x-126)<.1f &&
                    Mathf.Abs(entry.z+53)<.1f && Mathf.Abs(entry.y+3.335f)<.13f &&
                    player.transform.position.z>entry.z+5,"swim without teleport "+hz);
                player.Rig.Outfit.Toggle();
                player.Rig.Visor.Follow(true,.71f);
                var visor=player.Rig.Visor;
                bool closing=false;
                for(int n=0;n<4*hz;n++)
                {
                    visor.Advance(1f/hz);
                    player.Simulate(Vector2.zero,false,false,1f/hz);
                    if(!closing && !visor.Open && visor.Moving)
                    {
                        closing=true;
                        float progress=visor.Travel;
                        player.ChangeVisor();
                        expect(!visor.Open && visor.Travel==progress,"locked during seal "+hz);
                    }
                }
                expect(closing,"continuous immersion stroke "+hz);
                var bottom=player.transform.position;
                expect(!visor.Open && visor.Travel==0,"seal on immersion "+hz);
                player.ChangeVisor();
                expect(!visor.Open && !visor.Moving,"underwater interlock "+hz);
                Physics.SyncTransforms();
                var bedHits=Physics.OverlapSphere(bottom,16,1,QueryTriggerInteraction.Ignore);
                expect(System.Array.Exists(bedHits,h=>h is MeshCollider mc && mc.sharedMesh &&
                    mc.sharedMesh.name=="Reef contact"),"solid formations beside water lane "+hz);
                expect(player.Sinking && player.Body.isGrounded && !player.Swimming &&
                    !player.Falls.Locked && Mathf.Abs(bottom.y+12.25f)<.16f,"armoured seabed "+hz);
                for(int n=0;n<2*hz;n++) player.Simulate(Vector2.up,true,true,1f/hz);
                var steps=player.transform.position-bottom;
                Debug.Log($"SEABED {hz} floor {bottom} walking {steps}");
                expect(steps.z>2 && steps.z<3.2f && Mathf.Abs(steps.y)<.1f,"weighted seabed walk "+hz);
                player.ToggleFlight();
                for(int n=0;n<2*hz;n++) player.Simulate(Vector2.zero,false,false,1f/hz);
                expect(player.Flying && player.transform.position.y>HarborWalk.Sea,"powered ascent "+hz);
                player.ChangeVisor();
                expect(visor.Open,"mask releases after ascent "+hz);
                visor.Reset();
                player.Respawn();
            }
            int street=Cadence(false), suit=Cadence(true);
            expect(street>suit,"heavier MK3 cadence");
            Debug.Log($"CITY 3 crossings, street loop, 3 piers, 12 boats, 4 roofs. Steps in ten seconds {street} / {suit}");
            player.Respawn();
        }
    }
}
