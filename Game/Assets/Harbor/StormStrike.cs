using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Fixed world coordinates and the shared clock give both pilots the same
    // channel. Nothing moves with the listener, even after they pass the bolt.
    internal sealed class StormStrike
    {
        internal readonly float Time;
        internal readonly Vector3 Foot, Cloud;
        internal readonly int Seed;
        StormStrike(int second, float x, float z, float driftX, float driftZ)
        {
            Time=second;
            Foot=new Vector3(x,HarborWalk.Sea,z);
            Cloud=new Vector3(x+driftX,365,z+driftZ);
            Seed=second*353;
        }
        static readonly StormStrike[] Strikes={
            new(71, 194,-164,-63,-48), new(88,-128,-821,87,27),
            new(345,396,-679,-85,47), new(379,-206,-80,-39,99)
        };
        internal static StormStrike At(float second)
        {
            for(int i=Strikes.Length-1;i>=0;i--)
            {
                if(second<Strikes[i].Time)continue;
                return second-Strikes[i].Time<17 ? Strikes[i] : null;
            }
            return null;
        }

        internal float Light(float time)
        {
            float age=time-Time;
            // One return stroke followed by an illuminated cloud decay.
            return age<0 || age>.88f ? 0 : .64f*Exp(-13*age)+.36f*Exp(-4.5f*age);
        }
        internal static float Arrival(float metres)=>metres/343f;
        // The mono strike has the headroom for a strong local report. Pull
        // the added presence back out as the crack disperses into the roll.
        internal static float Gain(float metres)
        {
            float spread=SmoothStep(1,.36f,InverseLerp(140,1100,metres));
            return .97f*spread/Pow(1+metres/260,.93f);
        }
        internal static float Cutoff(float metres)=>510+15900*Exp(-metres/282);

        internal Vector3 Contact()
        {
            // Only the static terrain or the water surface can stop a channel.
            Vector3 top=new Vector3(Foot.x,310,Foot.z);
            return Physics.Raycast(top,Vector3.down,out var hit,310-Foot.y,1,QueryTriggerInteraction.Ignore)
                ? hit.point : Foot;
        }
    }

    internal sealed class Thunder
    {
        readonly AudioSource source;
        readonly AudioLowPassFilter filter;
        readonly LightningFork fork = new();
        StormStrike current;
        bool heard;
        float cover;
        internal Thunder()
        {
            source=new GameObject("Thunder at strike").AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.clip=Resources.Load<AudioClip>("Harbor/ThunderRoll");
            source.spatialBlend=1;
            source.spread=0;
            source.dopplerLevel=0;
            source.maxDistance=10000;
            source.rolloffMode=AudioRolloffMode.Custom;
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff,AnimationCurve.Linear(0,1,1,1));
            filter=source.gameObject.AddComponent<AudioLowPassFilter>();
            filter.lowpassResonanceQ=1;
            HelmetAudio.Route(source);
        }

        internal float RainGain {get;private set;}=1;
        internal void Frame(HarborClock sky,Vector3 listener,bool sheltered)
        {
            var strike=sky.Strike;
            if(strike!=current)
            {
                current=strike;
                heard=false;
                fork.Hide();
                if(strike!=null)
                {
                    source.Stop();
                    source.transform.position=strike.Contact();
                    if(sky.Lightning>0)fork.Build(strike,source.transform.position);
                }
            }
            RainGain=1;
            if(strike==null)return;
            fork.Show(sky.Lightning);
            float distance=Vector3.Distance(listener,source.transform.position);
            float elapsed=sky.Seconds-strike.Time-StormStrike.Arrival(distance);
            // Test the travelling wave against the moving listener. Joining
            // after it passed must not replay the initial crack.
            cover=MoveTowards(cover,sheltered?1:0,Time.deltaTime*4);
            source.volume=GameMix.Effects*StormStrike.Gain(distance)*(1-.68f*cover);
            filter.cutoffFrequency=Lerp(StormStrike.Cutoff(distance),450,cover);
            // Briefly make space for the initial transient, leaving voices,
            // UI and every other effect untouched.
            if(elapsed>=0 && elapsed<2 && (heard || elapsed<=.32f))
                RainGain=1-.38f*StormStrike.Gain(distance)*SmoothStep(0,1,Clamp01(elapsed/.04f))*
                    (1-SmoothStep(0,1,InverseLerp(.32f,2,elapsed)));
            if(heard || elapsed<0) return;
            heard=true;
            if(elapsed>.32f)return;
            source.pitch=Lerp(1.035f,.87f,InverseLerp(50,1300,distance));
            // Skip quiet pre-roll in the recording, aligning its attack to arrival.
            source.time=.928f;
            source.Play();
        }

        internal void Stop()
        {
            if(source && source.isPlaying)source.Stop();
            fork.Hide();
        }
        internal void Release()
        {
            fork.Release();
            if(source)Object.Destroy(source.gameObject);
        }
    }
}
