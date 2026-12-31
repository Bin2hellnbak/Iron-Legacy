using UnityEngine;

namespace Titanium.Harbor
{
    // Measure local rotation after animation and foot IK. Translating the player,
    // turning the camera or banking the whole rig cannot make a still joint whir.
    internal sealed class LimbDrives : MonoBehaviour
    {
        static readonly int[] joints={6,7,8,9,10,11,14,15,16,17,18,19};
        static readonly float[] gearing={1.04f,1.16f,1.27f,.83f,.92f,1.01f};
        static readonly float[] level={.056f,.04f,.024f,.062f,.053f,.034f};
        readonly AudioSource[] motors=new AudioSource[joints.Length];
        readonly Quaternion[] previous=new Quaternion[joints.Length];
        readonly float[] speed=new float[joints.Length];
        readonly AudioClip[] loops=new AudioClip[3];
        HarborWalk player;
        bool active;

        void Start()
        {
            player=GetComponent<HarborWalk>();
            for(int i=0;i<loops.Length;i++) loops[i]=Rotor(i);
            for(int i=0;i<joints.Length;i++)
            {
                var bone=player.Rig.Bones[joints[i]];
                var source=motors[i]=new GameObject("Drive "+bone.name).AddComponent<AudioSource>();
                source.transform.SetParent(bone,false);
                source.playOnAwake=false;
                source.loop=true;
                source.dopplerLevel=0;
                source.spatialBlend=1;
                source.minDistance=2.65f;
                source.maxDistance=14;
                source.volume=0;
                source.clip=loops[i%3];
                source.priority=168;
            }
        }

        // Three seamless, mono drive loops. A slow shaft, gear mesh and a
        // filtered air bypass share the speed of the joint at playback.
        internal static AudioClip Rotor(int size)
        {
            const int hz=24000;
            float[] data=new float[hz];
            var random=new System.Random(184+size);
            float air=0,low=0;
            for(int i=0;i<hz;i++)
            {
                float a=2*Mathf.PI*i/hz;
                float rotor=a*(81+7*size)+.092f*Mathf.Sin(6*a)+.023f*Mathf.Sin(21*a);
                float mesh=rotor*7+.42f*Mathf.Sin(rotor*2);
                float grit=(float)random.NextDouble()*2-1;
                air+=.41f*(grit-air);
                low+=.098f*(air-low);
                float fade=Mathf.Clamp01(Mathf.Min(i,hz-i-1)/96f);
                float shaft=.23f*Mathf.Sin(rotor)+.16f*Mathf.Sin(2*rotor+.3f*Mathf.Sin(11*a));
                float teeth=.081f*Mathf.Sin(mesh)+.046f*Mathf.Sin(mesh*2+Mathf.Sin(17*a));
                float pressure=(air-low)*fade*(.49f+.1f*Mathf.Sin(3*rotor));
                data[i]=shaft+teeth+pressure;
            }
            var clip=AudioClip.Create("Joint drive "+size,hz,1,hz,false);
            clip.SetData(data,0);
            return clip;
        }

        internal static float Pitch(float degreesPerSecond) =>
            Mathf.Lerp(.59f,1.78f,1-Mathf.Exp(-degreesPerSecond/290));

        void LateUpdate()
        {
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
                float demand=Mathf.Clamp(rate-9,0,690);
                speed[i]=Mathf.Lerp(speed[i],demand,1-Mathf.Exp(-dt*(demand>speed[i]?29:15)));
                int type=i%6;
                float gain=level[type]*Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,75,speed[i]));
                gain*=.61f+.39f*Mathf.Clamp01(speed[i]/360);
                source.volume=gain;
                if(gain<.0007f)
                {
                    if(source.isPlaying) source.Stop();
                    continue;
                }
                source.pitch=gearing[type]*Pitch(speed[i])*(i<6?.986f:1.017f);
                if(source.isPlaying) continue;
                source.timeSamples=(i*1523+Time.frameCount*71)%source.clip.samples;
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
