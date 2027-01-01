using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Titanium.Harbor
{
    static class ChatCheck
    {
        internal static void Run(HarborWalk p,Action<bool,string> check)
        {
            check(p.Assistant.TestWakeWindow(),"standby, wake, one command and timeout");
            check(p.Crew.Voice.Mode==0 && !CrewVoice.Wants(0,true,true,false) &&
                !CrewVoice.Wants(1,false,true,false) && CrewVoice.Wants(1,true,true,false) &&
                !CrewVoice.Wants(2,false,false,false) && !CrewVoice.Wants(2,false,true,true) &&
                CrewVoice.Wants(2,false,true,false),"nearby voice is opt-in and closes on pause or private input");
            var input=new float[SpeechFrame.Samples];
            check(SpeechShape.Measure(input)==Vector3.zero,"silent mouth");
            for(int i=0;i<input.Length;i++) input[i]=.14f*Mathf.Sin(Mathf.PI*i/40)+.04f*Mathf.Sin(Mathf.PI*i/8);
            using var writer=new FastBufferWriter(512,Allocator.Temp);
            writer.WriteNetworkSerializable(new SpeechFrame(13,input));
            using var reader=new FastBufferReader(writer,Allocator.Temp);
            reader.ReadNetworkSerializable(out SpeechFrame frame);
            var decoded=new float[input.Length];
            frame.Read(decoded);
            float error=0;
            for(int i=0;i<input.Length;i++) error=Mathf.Max(error,Mathf.Abs(input[i]-decoded[i]));
            check(frame.Number==13 && writer.Length==324 && error<.007f,"companded voice packet");
            var shape=SpeechShape.Measure(decoded);
            check(shape.x>.35f && shape.z>0,"vowel detected");
            var filter=new HelmetSpeaker();
            filter.Filter(decoded,0);
            check(Mathf.Abs(decoded[9]-input[9])<.007f,"raised visor leaves voice natural");
            for(int i=0;i<4;i++) { frame.Read(decoded); filter.Filter(decoded,1); }
            float change=0;
            for(int i=0;i<decoded.Length;i++) change+=Mathf.Abs(decoded[i]-input[i]);
            check(change>4,"lowered visor speaker");
            if(p.Rig.Outfit.Equipped) p.ChangeOutfit();
            p.Rig.Mouth.Pose(shape);
            foreach(var arch in p.Rig.Mouth.GetComponentsInChildren<MeshFilter>())
            {
                var bounds=arch.sharedMesh.bounds;
                check(bounds.size.x>.035f && bounds.size.sqrMagnitude<.05f,"valid dental arch");
            }
            p.Rig.Mouth.Pose(Vector3.zero);
            foreach(var mesh in new[]{p.Rig.Skin.sharedMesh,p.Rig.Outfit.Plates})
            {
                int index=mesh.GetBlendShapeIndex("Speech jaw");
                check(index>=0 && mesh.GetBlendShapeIndex("Speech round")==index+2,"speech channels");
                var offsets=new Vector3[mesh.vertexCount];
                mesh.GetBlendShapeFrameVertices(index,0,offsets,null,null);
                float high=0,low=0;
                foreach(var point in offsets) { high=Mathf.Max(high,point.y); low=Mathf.Min(low,point.y); }
                check(high>.003f && low<-.009f,"upper and lower lips separate");
            }
        }
    }
}
