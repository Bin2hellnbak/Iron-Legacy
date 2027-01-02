using UnityEngine;

namespace Titanium.Harbor
{
    // Measure local rotation after animation and foot IK. Translating the player,
    // turning the camera or banking the whole rig cannot make a still joint whir.
    internal sealed class LimbDrives : MonoBehaviour
    {
        // The gantry sample is close to the player's ears at twelve joints.
        // Transpose the whole speed curve -7 semitones and trim by 7 dB.
        internal const float Trim=.446684f;
        const float Ratio=.6674199f; // Seven semitones below the gantry recording.
        static readonly int[] joints={6,7,8,9,10,11,14,15,16,17,18,19};
        static readonly float[] gearing={1.02f,1.05f,1.09f,.9f,.93f,.97f};
        static readonly float[] level={.043f,.029f,.013f,.078f,.065f,.025f};
        readonly AudioSource[] motors=new AudioSource[joints.Length];
        readonly Quaternion[] previous=new Quaternion[joints.Length];
        readonly float[] speed=new float[joints.Length];
        readonly AudioClip[] loops=new AudioClip[3];
        HarborWalk player;
        bool active;

        void Start()
        {
            player=GetComponent<HarborWalk>();
            if(player) Setup(player.Rig);
        }

        internal void Setup(WalkerRig rig)
        {
            for(int i=0;i<loops.Length;i++) loops[i]=Rotor(i);
            for(int i=0;i<joints.Length;i++)
            {
                var bone=rig.Bones[joints[i]];
                var source=motors[i]=new GameObject("Drive "+bone.name).AddComponent<AudioSource>();
                if(!player) HelmetAudio.Route(source);
                source.transform.SetParent(bone,false);
                source.playOnAwake=false;
                source.loop=true;
                source.dopplerLevel=0;
                source.spatialBlend=1;
                source.minDistance=2.65f;
                source.maxDistance=14;
                if(!player) source.rolloffMode=AudioRolloffMode.Linear;
                source.volume=0;
                source.clip=loops[i%3];
                source.priority=168;
            }
        }

        // Same moving drive as the gantry. Independent offsets and pitch
        // keep matched left/right joints from summing into a single tone.
        internal static AudioClip Rotor(int size) =>
            DriveLoop.Make("VisorOpen",.145f,.678f,.186f,8,198+size);

        internal static float Pitch(float degreesPerSecond) =>
            Ratio*(.73f+.41f*(1-Mathf.Exp(-degreesPerSecond/254)));

        void LateUpdate()
        {
            if(!player) return;
            float dt=Time.deltaTime;
            UpdateMotors(dt,player.Rig.Outfit.Equipped && !player.Title.Visible && !player.Paused && dt>0);
        }

        internal void UpdateMotors(float dt,bool powered)
        {
            if(!powered && !active) return;
            for(int i=0;i<motors.Length;i++)
            {
                var source=motors[i];
                var current=source.transform.parent.localRotation;
                float rate=active && powered ? Quaternion.Angle(previous[i],current)/Mathf.Max(.001f,dt) : 0;
                previous[i]=current;
                if(!powered)
                {
                    source.Stop();
                    speed[i]=source.volume=0;
                    continue;
                }
                float demand=Mathf.Clamp(rate-12,0,690);
                speed[i]=Mathf.Lerp(speed[i],demand,1-Mathf.Exp(-dt*(demand>speed[i]?24:14)));
                int type=i%6;
                // Let each stroke breathe. A rolling joint winds down between
                // loads instead of holding a constant note through the stride.
                float drive=Mathf.SmoothStep(0,1,Mathf.InverseLerp(8,256,speed[i]));
                float gain=GameMix.Effects*Trim*level[type]*(.58f*Mathf.Sqrt(drive)+.42f*drive);
                source.volume=Mathf.Lerp(source.volume,gain,1-Mathf.Exp(-dt*42));
                if(source.volume<.00045f && gain<.00045f)
                {
                    if(source.isPlaying) source.Stop();
                    continue;
                }
                source.pitch=gearing[type]*Pitch(speed[i])*(i<6?.99f:1.01f);
                if(source.isPlaying) continue;
                source.timeSamples=source.clip.samples*i/motors.Length;
                source.Play();
            }
            active=powered;
        }

        void OnDestroy()
        {
            foreach(var source in motors) if(source) Destroy(source.gameObject);
            foreach(var clip in loops) if(clip) Destroy(clip);
        }
    }
}
