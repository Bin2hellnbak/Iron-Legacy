using UnityEngine;

namespace Titanium.Harbor
{
    // Attach only to isolated external emitters. The pilot root also plays
    // Jarvis, voice checks and internal cues, so never filter the listener or
    // install a filter on that object.
    internal sealed class HelmetAudio : MonoBehaviour
    {
        static volatile float seal;
        internal static float Outside=>seal;
        HelmetSpeaker[] channels;
        bool dry=true;

        internal static void Listen(bool inside,bool equipped,float travel)
        {
            seal=inside && equipped ? 1-Mathf.SmoothStep(0,1,Mathf.Clamp01(travel*3)) : 0;
        }
        internal static void Route(AudioSource source)
        {
            var target=source.gameObject;
            if(!target.GetComponent<HarborWalk>() && !target.GetComponent<HelmetAudio>())
                target.AddComponent<HelmetAudio>();
        }
        void Awake()
        {
            int rate=AudioSettings.outputSampleRate;
            var filters=new HelmetSpeaker[8];
            for(int i=0;i<filters.Length;i++) filters[i]=new HelmetSpeaker(rate,external:true);
            channels=filters;
        }
        void OnAudioFilterRead(float[] data,int count)
        {
            var filters=channels;
            float amount=seal;
            if(filters==null || count<1 || count>filters.Length || (dry && amount==0))return;
            for(int c=0;c<count;c++)filters[c].Filter(data,amount,c,count);
            dry=amount==0 && filters[0].Clear;
            if(dry) for(int c=0;c<filters.Length;c++)filters[c].Reset();
        }
    }
}
