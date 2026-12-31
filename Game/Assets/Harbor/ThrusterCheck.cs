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
                var voices = emitter.GetComponents<AudioSource>();
                expect(voices.Length==2,"one loop and one valve per jet "+i);
                foreach (var source in voices)
                {
                    expect(source.spatialBlend==1 && source.dopplerLevel==0 && source.clip &&
                        source.clip.channels==1,"spatial mono jet "+i);
                    if (source.loop) burners[i]=source;
                    else valves[i]=source;
                }
                expect(burners[i].clip.name=="EmberBurn" && valves[i].clip.name=="EmberIgnite",
                    "Ember launch "+i);
            }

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
