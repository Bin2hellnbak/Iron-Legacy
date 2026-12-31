using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Titanium.Harbor
{
    // Optional player-owned takes live outside the game and survive updates.
    // No recording is requested over the network. Missing files are silent.
    internal sealed class ImpactVoice : MonoBehaviour
    {
        readonly List<AudioClip> takes=new(6);
        readonly System.Random random=new();
        AudioSource mouth;
        int previous=-1;
        float readyAt;

        IEnumerator Start()
        {
            string folder=Path.Combine(Application.persistentDataPath,"Voice");
            if(!Directory.Exists(folder)) yield break;
            var head=GetComponent<HarborWalk>().Rig.Visor.Head;
            mouth=new GameObject("Landing reaction").AddComponent<AudioSource>();
            mouth.transform.SetParent(head,false);
            mouth.transform.localPosition=new Vector3(0,.01f,.092f);
            mouth.playOnAwake=false;
            mouth.dopplerLevel=0;
            mouth.minDistance=2.9f;
            mouth.spatialBlend=.65f;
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

        internal static int Choose(int count,int previous,int damage,float roll,int pick)
        {
            if(count==0 || damage<=0 || roll>=Mathf.Lerp(.38f,.74f,damage/75f)) return -1;
            if(count==1) return 0;
            return previous>=0 && pick>=previous ? pick+1 : pick;
        }

        internal void React(int damage)
        {
            if(takes.Count==0 || !mouth || mouth.isPlaying || Time.time<readyAt) return;
            int choices=takes.Count-(previous<0 ? 0 : 1);
            int index=Choose(takes.Count,previous,damage,(float)random.NextDouble(),random.Next(choices));
            if(index<0) return;
            previous=index;
            readyAt=Time.time+5;
            mouth.clip=takes[index];
            mouth.volume=Mathf.Lerp(.55f,.77f,damage/75f);
            mouth.Play();
        }

        void OnDestroy()
        {
            if(mouth) Destroy(mouth.gameObject);
            foreach(var take in takes) if(take) Destroy(take);
        }
    }
}
