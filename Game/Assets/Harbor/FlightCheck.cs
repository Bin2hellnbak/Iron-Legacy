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
            var rig = player.Rig;
            var joints = rig.Bones;
            var bind = new List<Vector4>();
            skin.sharedMesh.GetUVs(1,bind);
            var baked = new Mesh();
            foreach (int hz in new[]{30,60,120})
            {
                player.Respawn();
                float dt = 1f/hz;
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
    }
}
