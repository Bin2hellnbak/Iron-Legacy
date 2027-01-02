using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // The shared sky controls the weather. Only the local lens accumulates water.
    sealed class Rainfall
    {
        StormField rainField;
        VisorRain beads;
        internal bool OnGlass=>beads?.Visible==true;
        float air,probe;
        bool covered;
        Vector3 check;
        AudioSource bed,back;
        Thunder thunder;
        ShellRain shell;
        float volume;
        static AudioSource Ambience(Transform view,string asset,bool loop)
        {
            var audio=new GameObject(asset).AddComponent<AudioSource>();
            audio.transform.SetParent(view,false);
            audio.playOnAwake=false;
            audio.clip=Resources.Load<AudioClip>("Harbor/"+asset);
            audio.volume=0;
            audio.loop=loop;
            HelmetAudio.Route(audio);
            return audio;
        }
        internal void Frame(HarborWalk p,float speed)
        {
            var view=p.View.transform;
            float rain=p.Clock.Rain,dt=p.Paused?0:Min(.05f,Time.deltaTime);
            if (p.Clock.Strike!=null) thunder??=new Thunder();
            if(p.Fitting || view.position.y<HarborWalk.Sea)
            {
                thunder?.Frame(p.Clock,view.position,true);
                StopRain();
                return;
            }
            if(rain<=0 && !OnGlass && air==0 && p.Clock.Strike==null){Stop();return;}
            probe-=dt;
            if(probe<=0 || (check-view.position).sqrMagnitude>2)
            {
                check=view.position;
                covered=Physics.Raycast(check,Vector3.up,400,1,QueryTriggerInteraction.Ignore);
                probe=.085f;
            }
            thunder?.Frame(p.Clock,view.position,covered);
            float stream=SmoothStep(0,1,InverseLerp(10,76,speed));
            air=MoveTowards(air,covered?0:rain,dt*4);
            bool sealedView=p.FirstPerson && p.Rig.Outfit.Equipped && p.Rig.Visor.Travel<.015f;
            if(!sealedView)beads?.Clear();
            if(air<=0 && !OnGlass){StopRain();return;}
            if(rainField==null)
            {
                rainField=new StormField();
                beads=new VisorRain();
                bed=Ambience(view,"StormRain",true);
                back=Ambience(view,"StormRain",true);
                back.pitch=.9217f;
                shell=new ShellRain(p.Rig);
            }
            if(air>0)rainField.Frame(p,air,dt);
            if(sealedView)beads.Step(p.View,air,stream,dt);
            if(p.Rig.Outfit.Equipped)shell.Step(p.FirstPerson,air,dt);
            if(!bed.isPlaying)
            {
                bed.Play();
                back.timeSamples=back.clip.samples/3;
                back.Play();
            }
            volume=MoveTowards(volume,air,dt*1.85f);
            float wash=GameMix.Effects*volume*(thunder?.RainGain ?? 1);
            bed.volume=.58f*wash;
            back.volume=.34f*wash;
        }
        internal void Stop()
        {
            StopRain();
            thunder?.Stop();
        }
        void StopRain()
        {
            air=probe=volume=0;
            beads?.Clear();
            if(bed && bed.isPlaying)bed.Stop();
            if(back && back.isPlaying)back.Stop();
        }
        internal void Release()
        {
            Stop();
            if(bed)Object.Destroy(bed.gameObject);
            if(back)Object.Destroy(back.gameObject);
            thunder?.Release();
            shell?.Release();
            rainField?.Release();
            beads?.Release();
        }
    }
}
