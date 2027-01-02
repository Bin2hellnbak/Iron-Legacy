using UnityEngine;

namespace Titanium.Harbor
{
    // Runs synchronously in -tmSmoke, including on machines without an audio device.
    static class ThrusterCheck
    {
        public static void Run(HarborWalk player, System.Action<bool,string> expect)
        {
            const float dt = 1/60f;
            player.Respawn();
            if (!player.Rig.Outfit.Equipped) player.Rig.Outfit.Toggle();
            var jets = player.GetComponent<ThrusterAudio>();
            var burners = new AudioSource[4];
            var valves = new AudioSource[4];
            int[] joints = {11,19,8,16};
            player.ToggleFlight();
            Fly(42,true,false);
            for (int i=0; i<4; i++)
            {
                var joint = player.Rig.Bones[joints[i]];
                var emitter = joint.Find("Ember " + joint.name);
                var voices = emitter.GetComponentsInChildren<AudioSource>();
                expect(voices.Length==2,"one loop and one valve per jet "+i);
                foreach (var source in voices)
                {
                    expect(source.GetComponents<AudioSource>().Length==1 && source.GetComponent<HelmetAudio>() &&
                        (source.transform.position-emitter.position).sqrMagnitude<.00001f,"isolated jet filter "+i);
                    expect(source.spatialBlend==1 && source.dopplerLevel==0 && source.clip &&
                        source.clip.channels==1,"spatial mono jet "+i);
                    if (source.loop) burners[i]=source;
                    else valves[i]=source;
                }
                expect(burners[i].clip.name=="EmberBurn sustained" && valves[i].clip.name=="EmberIgnite",
                    "Ember launch "+i);
            }

            var burn=burners[0].clip;
            var samples=new float[burn.samples];
            expect(burn.length>15 && burn.GetData(samples,0),"long decoded jet loop");
            float energy=0;
            for(int i=0;i<2400;i++) energy+=samples[i]*samples[i]+samples[^(i+1)]*samples[^(i+1)];
            expect(Mathf.Abs(samples[0]-samples[^1])<.03f && energy>1,"continuous pressure through loop boundary");
            var shock=player.Rig.Bones[2].GetComponent<AudioSource>();
            expect(shock && shock.clip && shock.clip.name=="Pressure break" && shock.spatialBlend==1,"pressure boom at chest");
            float climb = burners[0].volume;
            Fly(135,false,false);
            var hover = System.Array.ConvertAll(burners, source => source.volume);
            expect(player.Flying && hover[0]>0 && hover[0]<climb,"quieter in hover than climb");
            if (!player.FirstPerson) player.ToggleView();
            Fly(50,false,true);
            for (int i=0; i<4; i++)
                expect(burners[i].volume>hover[i]*2 && burners[i].pitch==1,
                    "faster flight increases level in first person "+i);
            player.ToggleView();
            player.ToggleFlight();
            jets.Step(dt);
            CheckCut();

            player.Respawn();
            player.ToggleFlight();
            Fly(24,true,false);
            for (int i=0; i<180 && player.Flying; i++)
            {
                player.Simulate(Vector2.zero,false,false,dt,false,true);
                jets.Step(dt);
            }
            expect(!player.Flying,"touchdown disengages jets");
            CheckCut();

            void Fly(int frames, bool climbInput, bool fast)
            {
                for (int i=0; i<frames; i++)
                {
                    player.Simulate(fast ? Vector2.up : Vector2.zero,fast,false,dt,climbInput);
                    jets.Step(dt);
                }
            }

            void CheckCut()
            {
                foreach (var valve in valves)
                    expect(valve.clip && valve.clip.name=="EmberCut","pressure cutoff at "+valve.name);
            }
        }
    }
}
