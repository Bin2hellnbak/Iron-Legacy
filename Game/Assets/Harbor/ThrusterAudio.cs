using UnityEngine;

namespace Titanium.Harbor
{
    // The first-person camera hides the flames, but it still hears every outlet.
    // Parent both voices to the same moving joint used by the exhaust renderer.
    internal sealed class ThrusterAudio : MonoBehaviour
    {
        const int Count = 4;
        readonly AudioSource[] burners = new AudioSource[Count];
        readonly AudioSource[] valves = new AudioSource[Count];
        HarborWalk player;
        AudioClip ignition, cut, loop;
        AudioSource shock;
        FlightSurge surge;
        int heard;
        bool burning, paused;
        float gain;

        void Awake()
        {
            player = GetComponent<HarborWalk>();
            if(player) Setup(player.Rig);
        }

        internal void Setup(WalkerRig rig)
        {
            surge=rig.Surge;
            shock=Source(rig.Bones[2].gameObject,false);
            HelmetAudio.Route(shock);
            shock.clip=PressureBreak.Clip();
            GameMix.Level(shock,.71f);
            shock.minDistance=6;
            shock.maxDistance=145;
            shock.priority=66;
            ignition = Resources.Load<AudioClip>("Harbor/EmberIgnite");
            cut = Resources.Load<AudioClip>("Harbor/EmberCut");
            loop=DriveLoop.Make("EmberBurn",.075f,3.76f,1.132f,16,1301);
            for (int i=0; i<Count; i++)
            {
                var joint = FlightPorts.Joint(rig.Bones,i);
                var port = new GameObject("Ember " + joint.name);
                port.transform.SetParent(joint,false);
                port.transform.localPosition = FlightPorts.Offset(i<2,i%2*2-1);
                burners[i] = Source(port,true);
                burners[i].clip = loop;
                var valve=new GameObject("Valve");
                valve.transform.SetParent(port.transform,false);
                valves[i] = Source(valve,false);
                HelmetAudio.Route(valves[i]);
                HelmetAudio.Route(burners[i]);
                if(!player) burners[i].rolloffMode=valves[i].rolloffMode=AudioRolloffMode.Linear;
            }
        }

        static AudioSource Source(GameObject port, bool loop)
        {
            var source = port.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 3.1f;
            source.maxDistance = 24;
            source.priority = loop ? 112 : 88;
            return source;
        }

        void LateUpdate() { if(player) Step(Time.deltaTime); }

        internal void Step(float dt)
        {
            Mix(dt,player.Flying && player.Rig.Outfit.Equipped,player.Paused || player.Title.Visible,player.MeasuredSpeed);
        }

        internal void Mix(float dt,bool powered,bool suspend,float speed)
        {
            if (burning && !powered && (paused || suspend))
            {
                // Removing the suit in the menu must not queue a cut on resume.
                Silence();
                return;
            }
            if (suspend != paused)
            {
                paused = suspend;
                if(paused) shock.Pause(); else shock.UnPause();
                for (int i=0; i<Count; i++)
                {
                    if (paused) { burners[i].Pause(); valves[i].Pause(); }
                    else { burners[i].UnPause(); valves[i].UnPause(); }
                }
            }
            if (paused || (!powered && !burning)) return;
            if(heard!=surge.ShockId)
            {
                heard=surge.ShockId;
                if(powered) shock.Play();
            }

            // Use actual travel after collision resolution, including vertical
            // movement. Smooth changes in level without bending Ember's pitch.
            float target=.19f+.28f*Mathf.Clamp01(speed/19)+.36f*surge.Power;
            gain = Mathf.Lerp(gain,target,1-Mathf.Exp(-dt * (target>gain ? 14 : 8)));
            for (int i=0; i<Count; i++)
            {
                var burner = burners[i];
                float weight = i<2 ? 1 : .81f;
                GameMix.Level(burner,gain * weight);
                if (powered == burning) continue;

                var valve = valves[i];
                valve.Stop();
                valve.clip = powered ? ignition : cut;
                // Keep the short transients aligned. Millisecond delays
                // between copies would colour the pressure release.
                GameMix.Level(valve,.17f * weight);
                valve.Play();
                if (powered)
                {
                    // Four different points in the same seamless burn keep the
                    // sources from summing into a single, much louder waveform.
                    burner.timeSamples = burner.clip.samples*i/Count;
                    burner.Play();
                }
                else burner.Stop();
            }
            burning = powered;
            if (!powered) gain = 0;
        }

        internal void Silence()
        {
            if(shock) shock.Stop();
            for (int i=0; i<Count; i++)
            {
                if (burners[i]) burners[i].Stop();
                if (valves[i]) valves[i].Stop();
            }
            gain = 0;
            burning = paused = false;
        }

        void OnDisable() => Silence();
        void OnDestroy() { if(shock && shock.clip) Destroy(shock.clip); if(loop) Destroy(loop); }
    }
}
