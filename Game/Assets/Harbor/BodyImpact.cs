using UnityEngine;

namespace Titanium.Harbor
{
    // Torso compression, a broad fabric slap, then the limbs settling.
    // Keep the onset at the point of contact even as the rig rolls away.
    internal sealed class BodyImpact : MonoBehaviour
    {
        readonly AudioClip[] clips=new AudioClip[3];
        AudioSource contact;
        int next;

        void Awake()
        {
            contact=new GameObject("Body contact").AddComponent<AudioSource>();
            HelmetAudio.Route(contact);
            contact.playOnAwake=false;
            contact.spatialBlend=GetComponent<HarborWalk>() ? .92f : 1;
            contact.dopplerLevel=0;
            if(contact.spatialBlend==1)
            {
                contact.rolloffMode=AudioRolloffMode.Linear;
                contact.maxDistance=24;
            }
            contact.minDistance=4.1f;
            contact.priority=42;
            for(int i=0;i<clips.Length;i++) clips[i]=Bake(i);
        }

        internal static AudioClip Bake(int variant)
        {
            const int rate=32000;
            float[] data=new float[rate/2];
            var random=new System.Random(195+variant);
            float skin=0,cloth=0,wood=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate;
                float n=2*(float)random.NextDouble()-1;
                skin+=.42f*(n-skin);
                cloth+=.18f*(skin-cloth);
                wood+=.075f*(cloth-wood);
                float Pulse(float age,float pitch,float decay)
                {
                    if(age<=0) return 0;
                    float bend=1-Mathf.Exp(-age*84);
                    float phase=age*pitch*2*Mathf.PI+5.3f*bend;
                    float weight=.62f*Mathf.Sin(phase)+.18f*Mathf.Sin(1.69f*phase)+1.16f*wood;
                    float slap=(.24f*skin+.88f*cloth+.044f*n)*Mathf.Exp(-age*57);
                    return (weight+slap)*Mathf.Min(1,age*545)*Mathf.Exp(-age*decay);
                }
                float tail=Mathf.Max(0,t-.066f);
                float f=61+3*variant;
                float mix=Pulse(t,f,22)+.62f*Pulse(t-.022f-variant*.002f,f*1.54f,34)
                    +.4f*Pulse(t-.087f+variant*.004f,108,29)+.18f*Pulse(t-.152f,90,33)
                    +.27f*(cloth-wood)*Mathf.Min(1,tail*62)*Mathf.Exp(-tail*14);
                data[i]=mix/Mathf.Sqrt(.56f+mix*mix);
            }
            var clip=AudioClip.Create("Body fall "+variant,data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        internal void Strike(Vector3 point,float speed)
        {
            if(!contact) return;
            contact.transform.position=point;
            GameMix.Level(contact,Mathf.Lerp(.64f,.94f,Mathf.InverseLerp(11,27,speed)));
            contact.pitch=Mathf.Lerp(1.07f,.89f,Mathf.InverseLerp(11,30,speed));
            contact.clip=clips[next];
            next=(next+1)%clips.Length;
            contact.Play();
        }

        void OnDisable() { if(contact) contact.Stop(); }

        void OnDestroy()
        {
            if(contact) Destroy(contact.gameObject);
            foreach(var clip in clips) if(clip) Destroy(clip);
        }
    }
}
