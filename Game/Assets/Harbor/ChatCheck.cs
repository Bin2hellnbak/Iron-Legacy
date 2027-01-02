using System;
using System.IO;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Titanium.Harbor
{
    static class ChatCheck
    {
        static void CheckPreferences(HarborWalk p,Action<bool,string> check)
        {
            string path=Path.Combine(Path.GetTempPath(),"iron-voice-"+Guid.NewGuid().ToString("N")+".txt");
            try
            {
                var voice=new CrewVoice(p,path);
                check(voice.Mode==0 && !voice.HearSelf && voice.Hear,"chat defaults");
                voice.Change(-1);
                voice.ToggleSelf();
                voice.ToggleHear();
                voice.EndSession();
                check(voice.Mode==2 && voice.HearSelf && !voice.Hear,"leaving keeps choices");
                voice=new CrewVoice(p,path);
                check(voice.Mode==2 && voice.HearSelf && !voice.Hear && voice.Label==null,
                    "open mic restored without opening device");
                voice.Change(-1);
                voice=new CrewVoice(p,path);
                check(voice.Mode==1 && voice.HearSelf && !voice.Hear,"push to talk restored");
                voice.Change(-1);
                voice.ToggleSelf();
                voice.ToggleHear();
                voice=new CrewVoice(p,path);
                check(voice.Mode==0 && !voice.HearSelf && voice.Hear,"turning off persists");
                foreach(var invalid in new[]{"v1,2,1","v1,2,1,x","v1,3,1,1","v2,2,1,1"})
                {
                    File.WriteAllText(path,invalid);
                    voice=new CrewVoice(p,path);
                    check(voice.Mode==0 && !voice.HearSelf && voice.Hear,"invalid settings stay off");
                }
            }
            finally { File.Delete(path); }
        }

        internal static void Run(HarborWalk p,Action<bool,string> check)
        {
            check(p.Assistant.TestWakeWindow(),"standby, wake, one command and timeout");
            check(p.Crew.Voice.Mode==0 && !p.Crew.Voice.HearSelf && !CrewVoice.Wants(0,true,true,false) &&
                !CrewVoice.Wants(1,false,true,false) && CrewVoice.Wants(1,true,true,false) &&
                !CrewVoice.Wants(2,false,false,false) && !CrewVoice.Wants(2,false,true,true) &&
                CrewVoice.Wants(2,false,true,false),"local mic and monitor are opt-in and close on pause or private input");
            var input=new float[SpeechFrame.Samples];
            check(SpeechShape.Measure(input)==Vector3.zero,"silent mouth");
            for(int i=0;i<input.Length;i++) input[i]=.14f*Mathf.Sin(Mathf.PI*i/40)+.04f*Mathf.Sin(Mathf.PI*i/8);
            var converted=new float[input.Length];
            for(int i=0;i<input.Length;i++) converted[i]=input[i]*.06f;
            check(SpeechShape.Measure(converted).x>.1f,"quiet speech still moves the jaw");
            foreach(int count in new[]{160,320,882,960})
            {
                var stereo=new float[2*count];
                for(int i=0;i<count;i++) stereo[2*i]=.2f*Mathf.Sin(8*Mathf.PI*i/count);
                CrewVoice.ConvertInput(stereo,2,converted);
                check(Mathf.Abs(converted[20]-.1f)<.002f && Mathf.Abs(converted[60]+.1f)<.002f &&
                    SpeechShape.Measure(converted).x>.35f,"stereo mic drives lips at "+count*50+" Hz");
            }
            p.Crew.Voice.ToggleSelf();
            check(p.Crew.Voice.HearSelf && p.Crew.Voice.Mode==0 && p.Crew.Voice.Hear,
                "monitor cannot arm capture or mute a friend");
            p.Crew.Voice.ToggleSelf();
            CheckPreferences(p,check);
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
            HelmetAudio.Listen(false,true,0);
            check(HelmetAudio.Outside==0,"third-person hearing");
            HelmetAudio.Listen(true,true,0);
            check(HelmetAudio.Outside==1,"first-person external speaker");
            HelmetAudio.Listen(true,true,1);
            check(HelmetAudio.Outside==0,"open visor hearing");
            var exterior=new HelmetSpeaker(48000,external:true);
            var quiet=new float[512];
            for(int i=0;i<27;i++)exterior.Filter(quiet,1);
            for(int i=0;i<27;i++)exterior.Filter(quiet,0);
            check(exterior.Clear && System.Array.TrueForAll(quiet,x=>x==0),"silent camera changes add no signal");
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
