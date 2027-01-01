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

    // Capture exists only for a connected second pilot and an explicit
    // session choice. Never arm a mic from saved settings or remote input.
    internal sealed class CrewVoice
    {
        readonly HarborWalk pilot;
        readonly float[] block=new float[SpeechFrame.Samples];
        AudioClip mic;
        float[] input;
        uint packet;
        int read, tail;
        float started, activity;
        bool failed;
        internal int Mode { get; private set; }
        internal bool Hear { get; private set; }=true;
        internal string Choice => Mode==0 ? "Off" : Mode==1 ? "Hold Z / R3" : "Open mic";
        internal string Label => failed ? "No mic  /  Check input" :
            !mic ? null : Time.unscaledTime<activity ? "●   Speaking" : Mode==1 ? "●   Talk" : "●   Open mic";

        internal CrewVoice(HarborWalk player) => pilot=player;
        internal void Change(int step)
        {
            Stop();
            Mode=(Mode+3+step)%3;
            failed=false;
        }
        internal void ToggleHear() => Hear=!Hear;
        internal void Reset()
        {
            Stop();
            Mode=0;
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
            read=tail=0;
            activity=0;
            pilot.Rig?.Mouth.Rest();
        }

        internal static bool Wants(int mode,bool held,bool inGame,bool privateInput)
            => inGame && !privateInput && (mode==2 || mode==1 && held);

        internal void Tick(CrewState network,bool inRange)
        {
            if(pilot.Testing) return;
            bool held=Keyboard.current?.zKey.isPressed==true || Gamepad.current?.rightStickButton.isPressed==true;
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
                    if(Microphone.devices.Length>0) mic=Microphone.Start(null,true,1,SpeechFrame.Rate);
                }
                catch(UnityException) { failed=true; return; }
                if(!mic || mic.frequency!=SpeechFrame.Rate || mic.channels<1 || mic.channels>8)
                {
                    failed=true;
                    Stop();
                    return;
                }
                started=Time.unscaledTime;
                int size=block.Length*mic.channels;
                if(input==null || input.Length!=size) input=mic.channels==1 ? block : new float[size];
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
            if(available>block.Length*6) { read=(end+mic.samples-block.Length)%mic.samples; available=block.Length; }
            for(;available>=block.Length;available-=block.Length)
            {
                if(!mic.GetData(input,read)) { failed=true; Stop(); return; }
                read=(read+block.Length)%mic.samples;
                if(input!=block)
                {
                    int channels=mic.channels;
                    for(int i=0;i<block.Length;i++)
                    {
                        float sum=0;
                        for(int j=0;j<channels;j++) sum+=input[i*channels+j];
                        block[i]=sum/channels;
                    }
                }
                var shape=SpeechShape.Measure(block);
                pilot.Rig.Mouth.Speak(shape);
                if(shape.x>.03f) { activity=Time.unscaledTime+.20f; tail=10; }
                if(tail>0)
                {
                    tail--;
                    if(inRange) network.Talk(new SpeechFrame(++packet,block));
                }
            }
        }
    }
}
