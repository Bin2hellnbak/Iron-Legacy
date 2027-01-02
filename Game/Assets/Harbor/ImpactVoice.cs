using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Titanium.Harbor
{
    // Optional player-owned takes live outside the game and survive updates.
    // No recording is requested over the network. A short synthetic grunt covers missing takes.
    internal sealed class ImpactVoice : MonoBehaviour
    {
        readonly List<AudioClip> takes=new(6);
        readonly System.Random random=new();
        AudioSource mouth;
        int previous=-1;
        AudioClip fallback;

        IEnumerator Start()
        {
            var player=GetComponent<HarborWalk>();
            if(!player) yield break;
            Bind(player.Rig.Visor.Head,false);
            string folder=Path.Combine(Application.persistentDataPath,"Voice");
            if(!Directory.Exists(folder)) yield break;
            for(int i=1;i<=6;i++)
            {
                string file=Path.Combine(folder,"pain"+i+".wav");
                if(!File.Exists(file)) continue;
                using var request=UnityWebRequestMultimedia.GetAudioClip(new Uri(file).AbsoluteUri,AudioType.WAV);
                yield return request.SendWebRequest();
                if(request.result!=UnityWebRequest.Result.Success) continue;
                var take=DownloadHandlerAudioClip.GetContent(request);
                if(take) takes.Add(take);
            }
        }

        // Remote players use the built-in reaction. Private recordings stay local.
        internal void Bind(Transform head,bool remote)
        {
            fallback=Exertion();
            mouth=new GameObject("Landing reaction").AddComponent<AudioSource>();
            if(!GetComponent<HarborWalk>()) HelmetAudio.Route(mouth);
            mouth.transform.SetParent(head,false);
            mouth.transform.localPosition=new Vector3(0,.01f,.092f);
            mouth.playOnAwake=false;
            mouth.dopplerLevel=0;
            mouth.minDistance=4;
            mouth.spatialBlend=remote?1:.42f;
            mouth.priority=32;
            if(remote)
            {
                mouth.rolloffMode=AudioRolloffMode.Linear;
                mouth.maxDistance=17;
            }
        }

        // Short breath and descending glottal pulses through three vowel resonances.
        // A clip is ready even before any local files finish loading.
        internal static AudioClip Exertion()
        {
            const int hz=24000;
            float[] data=new float[10800];
            var noise=new System.Random(425);
            float phase=0,air=0,peak=.001f;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)hz;
                float n=(float)noise.NextDouble()*2-1;
                air+=.31f*(n-air);
                phase+=((81+70*Mathf.Exp(-10*t)+17*Mathf.Sin(29*t)*Mathf.Exp(-6*t))*(1+.22f*n))/hz;
                phase-=Mathf.Floor(phase);
                float age=phase/.011f;
                float pulse=Mathf.Sin(6.283f*phase)+.45f*Mathf.Sin(12.566f*phase);
                float resonant=Mathf.Sin(age*(.67f-.32f*t))+.54f*Mathf.Sin(age*1.09f)+.32f*Mathf.Sin(age*2.44f);
                float envelope=Mathf.Min(1,t*70)*Mathf.Pow(1-t/.45f,1.7f);
                data[i]=envelope*((pulse*.47f+resonant*Mathf.Exp(-age*.056f))*Mathf.Exp(-4*t)+air*(.54f+1.5f*t));
                peak=Mathf.Max(peak,Mathf.Abs(data[i]));
            }
            for(int i=0;i<data.Length;i++) data[i]*=.79f/peak;
            var clip=AudioClip.Create("Impact breath",data.Length,1,hz,false);
            clip.SetData(data,0);
            return clip;
        }

        internal static int Choose(int count,int previous,int pick)
        {
            if(count==0) return -1;
            if(count==1) return 0;
            return previous>=0 && pick>=previous ? pick+1 : pick;
        }

        internal void ReactToFall(int damage)
        {
            if(damage<=0 || !mouth) return;
            int choices=takes.Count-(previous<0 ? 0 : 1);
            previous=Choose(takes.Count,previous,random.Next(Math.Max(1,choices)));
            GameMix.Level(mouth,Mathf.Lerp(.91f,1,damage/75f));
            mouth.pitch=previous<0 ? .94f+.10f*(float)random.NextDouble() : 1;
            mouth.clip=previous<0 ? fallback : takes[previous];
            mouth.Play();
        }

        void OnDestroy()
        {
            if(mouth) Destroy(mouth.gameObject);
            if(fallback) Destroy(fallback);
            foreach(var take in takes) if(take) Destroy(take);
        }
    }
}
