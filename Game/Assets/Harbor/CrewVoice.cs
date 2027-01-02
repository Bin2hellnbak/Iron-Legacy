using System.IO;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Titanium.Harbor
{
    // Each independent 20 ms frame survives a dropped predecessor. G.711
    // companding keeps a 16 kHz mono frame small without a native codec.
    internal struct SpeechFrame : INetworkSerializable
    {
        internal const int Rate=16000, Samples=320;
        internal uint Number;
        FixedList512Bytes<byte> samples;

        static byte Encode(float input)
        {
            int s=Mathf.RoundToInt(Mathf.Clamp(input,-1,1)*32635);
            int value=Mathf.Abs(s)+132, exponent=7;
            while(exponent>0 && value<(1<<(exponent+7))) exponent--;
            return (byte)(255^((s<0?128:0)|(exponent<<4)|((value>>(exponent+3))&15)));
        }

        internal SpeechFrame(uint number,float[] data) : this()
        {
            Number=number;
            for(int i=0;i<Samples;i++) samples.Add(Encode(data[i]));
        }

        internal void Read(float[] block)
        {
            for(int i=0;i<Samples;i++)
            {
                int n=255^samples[i];
                int value=(((n&15)*8+132)<<((n>>4)&7))-132;
                block[i]=value*((n&128)==0?1f/32768:-1f/32768);
            }
        }

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T:IReaderWriter
        {
            s.SerializeValue(ref Number);
            if(s.IsReader) samples.Clear();
            for(int i=0;i<Samples;i++)
            {
                byte sample=s.IsReader?(byte)0:samples[i];
                s.SerializeValue(ref sample);
                if(s.IsReader) samples.Add(sample);
            }
        }
    }

    // Remember local choices only. Opening the device still requires focused
    // gameplay and, in push-to-talk mode, a held button.
    internal sealed class CrewVoice
    {
        readonly HarborWalk pilot;
        readonly string preferences;
        internal bool SaveFailed { get; private set; }
        readonly float[] block=new float[SpeechFrame.Samples];
        AudioClip mic;
        PilotSpeech monitor;
        int frames;
        float[] input;
        uint packet;
        int read, tail;
        float started, activity;
        bool failed;
        internal int Mode { get; private set; }
        internal bool Hear { get; private set; }=true;
        internal bool HearSelf { get; private set; }
        internal string Choice => Mode==0 ? "Off" : Mode==1 ? GameKeys.Prompt("Hold Z / R3") : "Open mic";
        internal string Label => failed ? "No mic  /  Check input" :
            !mic ? null : Time.unscaledTime<activity ? "●   Speaking" : Mode==1 ? "●   Talk" : "●   Open mic";

        internal CrewVoice(HarborWalk player) : this(player,player.Testing ? null :
            Path.Combine(Application.persistentDataPath,"voice-chat.txt")) { }

        // Smoke tests supply a temporary file or no file. Never read real
        // microphone preferences or write test choices to the player's profile.
        internal CrewVoice(HarborWalk player,string path)
        {
            pilot=player;
            preferences=path;
            if(path==null) return;
            try
            {
                if(!File.Exists(path) || new FileInfo(path).Length>32) return;
                var fields=File.ReadAllText(path).Split(',');
                // Validate the entire record before restoring an open mic.
                if(fields.Length!=4 || fields[0]!="v1" ||
                    fields[1] is not ("0" or "1" or "2") ||
                    fields[2] is not ("0" or "1") || fields[3] is not ("0" or "1")) return;
                Mode=fields[1][0]-'0';
                HearSelf=fields[2]=="1";
                Hear=fields[3]=="1";
            }
            catch(System.Exception e) when(e is IOException or System.UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not read voice settings. Chat mic is off.");
            }
        }

        void Save()
        {
            if(preferences==null) return;
            try
            {
                File.WriteAllText(preferences,$"v1,{Mode},{(HearSelf?1:0)},{(Hear?1:0)}");
                SaveFailed=false;
            }
            catch(System.Exception e) when(e is IOException or System.UnauthorizedAccessException)
            {
                SaveFailed=true;
            }
        }

        internal void Change(int step)
        {
            Stop();
            Mode=(Mode+3+step)%3;
            failed=false;
            Save();
        }
        internal void ToggleHear()
        {
            Hear=!Hear;
            Save();
        }
        internal void ToggleSelf()
        {
            HearSelf=!HearSelf;
            if(!HearSelf) monitor?.Reset();
            Save();
        }
        internal void Dispose() => monitor?.Dispose();
        internal void EndSession()
        {
            Stop();
            failed=false;
        }
        internal void Stop()
        {
            if(mic)
            {
                Microphone.End(null);
                Object.Destroy(mic);
                mic=null;
            }
            monitor?.Reset();
            read=tail=0;
            activity=0;
            if(input!=null) System.Array.Clear(input,0,input.Length);
            System.Array.Clear(block,0,block.Length);
            pilot.Rig?.Mouth.Rest();
        }

        internal static bool Wants(int mode,bool held,bool inGame,bool privateInput)
            => inGame && !privateInput && (mode==2 || mode==1 && held);

        internal void Tick(CrewState recipient)
        {
            if(pilot.Testing) return;
            bool held=GameKeys.Held(Keyboard.current,Key.Z)==true || Gamepad.current?.rightStickButton.isPressed==true;
            if(failed || !Wants(Mode,held,Application.isFocused && !pilot.Paused && !pilot.Title.Visible &&
                !pilot.Settings.Visible && pilot.enabled,pilot.Assistant.PrivateCommand))
            {
                if(mic) Stop();
                return;
            }
            if(!mic)
            {
                try
                {
                    if(Microphone.devices.Length>0)
                    {
                        Microphone.GetDeviceCaps(null,out int min,out int max);
                        int rate=max>0 ? Mathf.Clamp(SpeechFrame.Rate,min,max) : SpeechFrame.Rate;
                        mic=Microphone.Start(null,true,1,rate);
                    }
                }
                catch(UnityException) { failed=true; return; }
                if(!mic || mic.frequency<8000 || mic.channels<1 || mic.channels>8)
                {
                    failed=true;
                    Stop();
                    return;
                }
                started=Time.unscaledTime;
                frames=Mathf.RoundToInt(mic.frequency*.02f);
                int size=frames*mic.channels;
                if(input==null || input.Length!=size) input=new float[size];
                return;
            }
            int end=Microphone.GetPosition(null);
            if(end<0 || Time.unscaledTime-started>2 && !Microphone.IsRecording(null))
            {
                failed=true;
                Stop();
                return;
            }
            int available=(end-read+mic.samples)%mic.samples;
            if(available>frames*6) { read=(end+mic.samples-frames)%mic.samples; available=frames; }
            monitor?.Tick();
            Vector3 strongest=Vector3.zero;
            bool captured=available>=frames;
            for(;available>=frames;available-=frames)
            {
                if(!mic.GetData(input,read)) { failed=true; Stop(); return; }
                read=(read+frames)%mic.samples;
                ConvertInput(input,mic.channels,block);
                var shape=SpeechShape.Measure(block);
                if(shape.x>strongest.x) strongest=shape;
                if(shape.x>.03f) { activity=Time.unscaledTime+.20f; tail=10; }
                if(tail>0)
                {
                    tail--;
                    if(HearSelf) (monitor??=new PilotSpeech(pilot.Rig,local:true)).Monitor(block);
                    if(recipient) recipient.Talk(new SpeechFrame(++packet,block));
                }
            }
            // At low frame rates a trailing silent block can hide an entire syllable.
            if(captured) pilot.Rig.Mouth.Speak(strongest);
        }

        // Average the channels and sample intervals of one 20 ms device block.
        // This also handles microphones locked to 44.1 or 48 kHz.
        internal static void ConvertInput(float[] source,int channels,float[] target)
        {
            int count=source.Length/channels;
            if(channels==1 && count==target.Length) { System.Array.Copy(source,target,count); return; }
            for(int i=0;i<target.Length;i++)
            {
                int start=i*count, end=start+count;
                float sum=0;
                while(start<end)
                {
                    int frame=start/target.Length;
                    int next=Mathf.Min(end,(frame+1)*target.Length);
                    for(int ch=0;ch<channels;ch++) sum+=source[frame*channels+ch]*(next-start);
                    start=next;
                }
                target[i]=sum/(count*channels);
            }
        }
    }
}
