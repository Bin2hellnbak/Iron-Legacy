using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Infer aperture, lip spread and rounding from the same audio block
    // that is being played. No speech recognition or transcript needed.
    internal static class SpeechShape
    {
        internal static Vector3 Measure(float[] data)
        {
            float energy=0,diff=0,bass=0,previous=0,low=0;
            foreach(float x in data)
            {
                energy+=x*x;
                diff+=(x-previous)*(x-previous);
                previous=x;
                low+=.18f*(x-low);
                bass+=low*low;
            }
            float rms=Sqrt(energy/data.Length);
            // Lift quiet syllables above the noise floor on the face only.
            float voiced=Clamp01((rms-.003f)*48);
            voiced*=1.8f-.8f*voiced;
            float loud=Clamp01((rms-.003f)*10);
            float bright=Clamp01(Sqrt(diff/(energy+.00001f))*1.65f-.18f);
            float round=Clamp01(bass/(energy+.00001f)*1.9f-.56f)*(1-bright);
            return new Vector3((voiced*.41f+loud*.59f)*(1-.65f*bright),
                voiced*bright,voiced*round);
        }
    }

    // Limited bandwidth, a little grille resonance and a short internal
    // reflection. Cross-fade as the plate moves, without pitching the voice.
    internal sealed class HelmetSpeaker
    {
        float bass,high,body,weight;
        readonly float[] reflection;
        readonly float lower,upper,resonance,step;
        int index;
        internal bool Clear=>weight<=0;
        internal HelmetSpeaker(int rate=SpeechFrame.Rate,bool external=false)
        {
            float ratio=(float)SpeechFrame.Rate/Max(8000,rate);
            reflection=new float[Max(1,RoundToInt(74/ratio))];
            lower=1-Pow(1-.105f,ratio);
            upper=1-Pow(1-.75f,ratio);
            resonance=1-Pow(1-.31f,ratio);
            // Ease the world through the visor without a sudden resonant step on camera changes.
            step=external ? 1f/(.24f*Max(8000,rate)) : .0015f*ratio;
        }

        internal void Filter(float[] block,float seal,int channel=0,int stride=1)
        {
            for(int i=channel;i<block.Length;i+=stride)
            {
                float x=block[i];
                bass+=lower*(x-bass);
                high+=upper*(x-bass-high);
                body+=resonance*(high-body);
                float driver=1.65f*high+.98f*(high-body);
                driver/=1+Abs(driver)*.85f;
                float wet=driver+.15f*reflection[index];
                reflection[index]=driver;
                index=(index+1)%reflection.Length;
                weight=MoveTowards(weight,seal,step);
                block[i]=Clamp(Lerp(x,wet,weight),-.98f,.98f);
            }
        }
        internal void Reset()
        {
            bass=high=body=weight=0;
            System.Array.Clear(reflection,0,reflection.Length);
        }
    }

    internal sealed class PilotSpeech
    {
        const int Size=SpeechFrame.Samples, Slots=50;
        readonly float[] block=new float[Size], silence=new float[Size];
        readonly Vector3[] shapes=new Vector3[Slots];
        readonly HelmetSpeaker speaker=new();
        readonly WalkerRig rig;
        readonly bool local;
        readonly AudioSource mouth;
        readonly AudioClip buffer;
        uint last;
        int write;
        bool received;
        float until;

        internal PilotSpeech(WalkerRig rig,bool local=false)
        {
            this.rig=rig;
            this.local=local;
            mouth=new GameObject(local ? "Hear myself" : "Proximity voice").AddComponent<AudioSource>();
            mouth.transform.SetParent(rig.Visor.Head,false);
            mouth.transform.localPosition=new Vector3(.002f,.005f,.103f);
            mouth.spatialBlend=local ? 0 : 1;
            mouth.volume=local ? .55f : 1;
            mouth.bypassReverbZones=local;
            mouth.minDistance=2.8f;
            mouth.maxDistance=32;
            mouth.rolloffMode=AudioRolloffMode.Custom;
            mouth.SetCustomCurve(AudioSourceCurveType.CustomRolloff,new AnimationCurve(
                new Keyframe(0,1),new Keyframe(.09f,1),new Keyframe(.28f,.52f,-1.5f,-1.5f),
                new Keyframe(.58f,.16f,-.64f,-.64f),new Keyframe(1,0)));
            mouth.dopplerLevel=0;
            mouth.loop=true;
            mouth.playOnAwake=false;
            mouth.priority=12;
            mouth.clip=buffer=AudioClip.Create(mouth.name,Slots*Size,1,SpeechFrame.Rate,false);
        }

        // One decoder for both paths. Avoid doubled speech within earshot.
        internal void Link(bool linked)
        {
            float blend=linked?0:1;
            if(mouth.spatialBlend==blend) return;
            mouth.spatialBlend=blend;
            mouth.bypassReverbZones=linked;
            mouth.volume=linked?.87f:1;
        }

        internal void Push(in SpeechFrame frame)
        {
            if(received && unchecked((int)(frame.Number-last))<=0) return;
            received=true;
            last=frame.Number;
            frame.Read(block);
            QueueBlock();
        }

        internal void Monitor(float[] samples)
        {
            // The helmet filter must never alter the signal sent to the peer.
            System.Array.Copy(samples,block,Size);
            received=true;
            QueueBlock();
        }

        void QueueBlock()
        {
            int at=mouth.timeSamples/Size;
            int lead=(write-at+Slots)%Slots;
            if(!mouth.isPlaying || lead<1 || lead>10)
            {
                Clear();
                write=local ? 2 : 3;
            }
            if(!local) shapes[write]=SpeechShape.Measure(block);
            float voiceSeal=rig.Outfit.Equipped?1-rig.Visor.Travel:0;
            speaker.Filter(block,local ? voiceSeal : Max(voiceSeal,HelmetAudio.Outside));
            buffer.SetData(block,write*Size);
            write=(write+1)%Slots;
            int ahead=(write+13)%Slots;
            shapes[ahead]=Vector3.zero;
            buffer.SetData(silence,ahead*Size);
            if(!mouth.isPlaying) mouth.Play();
            until=Time.unscaledTime+.26f;
        }

        internal void Tick()
        {
            if(!mouth.isPlaying) return;
            if(Time.unscaledTime>=until) { Clear(); return; }
            if(!local) rig.Mouth.Speak(shapes[mouth.timeSamples/Size%Slots]);
        }

        void Clear()
        {
            mouth.Stop();
            mouth.timeSamples=0;
            speaker.Reset();
            if(!local) rig.Mouth.Rest();
            System.Array.Clear(shapes,0,Slots);
            for(int i=0;i<Slots;i++) buffer.SetData(silence,i*Size);
        }

        internal void Reset()
        {
            if(received) Clear();
            received=false;
        }
        internal void Dispose()
        {
            if(mouth) Object.Destroy(mouth.gameObject);
            Object.Destroy(buffer);
        }
    }
}
