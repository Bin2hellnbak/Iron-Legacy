using UnityEngine;
using System.Collections.Generic;

namespace Titanium.Harbor
{
    // Preserve relative gains and position. Voice chat, monitoring and Jarvis
    // bypass both groups. Never change AudioListener or the Windows device.
    internal static class GameMix
    {
        static readonly Dictionary<AudioSource,(float level,bool music)> sources=new();
        static bool persist;
        internal static float Music {get;private set;}=1;
        internal static float Effects {get;private set;}=1;
        internal static void Load(bool testing)
        {
            sources.Clear();
            persist=!testing;
            Music=persist?Mathf.Clamp01(PlayerPrefs.GetFloat("Arc.music",1)):1;
            Effects=persist?Mathf.Clamp01(PlayerPrefs.GetFloat("Arc.effects",1)):1;
        }
        internal static void Level(AudioSource source,float level,bool music=false)
        {
            sources[source]=(level,music);
            source.volume=level*(music?Music:Effects);
        }
        internal static void Adjust(bool music,float value)
        {
            value=Mathf.Clamp01(value);
            if(music)Music=value;else Effects=value;
            foreach(var pair in sources)
                if(pair.Key && pair.Value.music==music)pair.Key.volume=pair.Value.level*value;
            if(persist)PlayerPrefs.SetFloat(music?"Arc.music":"Arc.effects",value);
        }
        internal static void Save()
        {
            if(persist)PlayerPrefs.Save();
            foreach(var source in new List<AudioSource>(sources.Keys))
                if(!source)sources.Remove(source);
        }
    }
}
