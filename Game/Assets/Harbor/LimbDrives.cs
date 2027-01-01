using UnityEngine;

namespace Titanium.Harbor
{
    // Measure local rotation after animation and foot IK. Translating the player,
    // turning the camera or banking the whole rig cannot make a still joint whir.
    internal sealed class LimbDrives : MonoBehaviour
    {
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

        // All ratios repeat exactly at the loop boundary. The loaded shaft
        // modulates the reduction gears, with no air/noise bed at any speed.
        internal static AudioClip Rotor(int size)
        {
            const int hz=24000;
            var data=new float[hz];
            for(int i=0;i<hz;i++)
            {
                float a=2*Mathf.PI*i/hz;
                float shaft=(72+5*size)*a+.21f*Mathf.Sin(5*a)+.075f*Mathf.Sin(13*a);
                float load=.92f+.052f*Mathf.Sin(8*a)+.028f*Mathf.Sin(17*a);
                float main=.37f*Mathf.Sin(shaft)+.21f*Mathf.Sin(shaft*2-.38f);
                float teeth=shaft*4+.64f*Mathf.Sin(shaft)+.33f*Mathf.Sin(11*a);
                float gear=.096f*Mathf.Sin(teeth)+.036f*Mathf.Sin(shaft*6+.4f*Mathf.Sin(9*a));
                data[i]=load*(main+gear+.065f*Mathf.Sin(3*shaft+.44f));
            }
            var clip=AudioClip.Create("Reduction drive "+size,hz,1,hz,false);
            clip.SetData(data,0);
            return clip;
        }

        internal static float Pitch(float degreesPerSecond) =>
            .76f+.59f*(1-Mathf.Exp(-degreesPerSecond/272));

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
                float gain=level[type]*(.58f*Mathf.Sqrt(drive)+.42f*drive);
                source.volume=Mathf.Lerp(source.volume,gain,1-Mathf.Exp(-dt*42));
                if(source.volume<.00045f && gain<.00045f)
                {
                    if(source.isPlaying) source.Stop();
                    continue;
                }
                source.pitch=gearing[type]*Pitch(speed[i])*(i<6?.99f:1.01f);
                if(source.isPlaying) continue;
                source.timeSamples=0;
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
