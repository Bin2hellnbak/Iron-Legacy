using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    sealed class BayTools
    {
        public const float Beat=1.16f;
        readonly Transform mount;
        internal Transform ParkedTools => mount;
        readonly Transform[] joints=new Transform[2], wrists=new Transform[2], bases=new Transform[2];
        readonly Transform[] links=new Transform[4], rods=new Transform[4], claws=new Transform[4];
        readonly Transform press,shaft;
        readonly Transform[] anchors=new Transform[4];
        readonly AudioSource drive, latch, score;
        bool started, observing, held;
        readonly AudioClip seal;
        int last=-1;

        public BayTools(Transform quay,bool testing)
        {
            mount=new GameObject("MK3 / manipulators").transform;
            mount.SetParent(quay,false);
            mount.SetPositionAndRotation(ServiceBay.Pad,Quaternion.Euler(0,180,0));
            var steel=Finish("8799AA",.66f);
            var black=Finish("162330",.42f);
            var gold=Finish("F6951A",.28f);
            var white=Finish("CCEFFF",.13f);
            white.EnableKeyword("_EMISSION");
            white.SetColor("_EmissionColor",new Color(.54f,2.9f,4.5f));
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                bases[i]=Hub("Rail bearing",.38f);
                joints[i]=Hub("Elbow",.265f);
                wrists[i]=Hub("Wrist",.15f);
                Piece(wrists[i],"Distributor",black,new(-side*.069f,0,0),new(.076f,.121f,.139f));
                for(int s=-1;s<=1;s+=2)
                {
                    Piece(wrists[i],"Pin",gold,new(-side*.063f,s*.036f,.072f),new(.056f,.013f,.008f));
                    Piece(bases[i],"Coolant pipe",steel,new(.096f*s,0,-.07f),new(.037f,.22f,.037f),true);
                }
                for(int j=0;j<2;j++)
                {
                    int k=i*2+j;
                    // The foot stops retract below the platform between fits.
                    var block=anchors[k]=Piece(mount,"Boot stop",black,Vector3.zero,new(.184f,.093f,.071f));
                    Piece(block,"Grip",steel,new(0,.36f,0),new(1.06f,.32f,1.14f));
                    Piece(block,"Line",j==1?white:gold,new(0,.08f,.52f),new(.67f,.102f,.075f));
                    for(int n=-1;n<=1;n+=2)
                        Piece(block,"Bolt",gold,new(.34f*n,.54f,0),new(.096f,.043f,.25f),true);
                    links[k]=Piece(mount,"Ram",j==0?gold:black,Vector3.zero,Vector3.one);
                    Piece(links[k],"Casing",j==0?black:gold,new(0,.22f,0),new(1.16f,.11f,1.12f));
                    Piece(links[k],"Seal",steel,new(0,.46f,0),new(1.2f,.08f,1.18f));
                    for(int n=0;n<4;n++)
                        Piece(links[k],"Vent",j==0?black:steel,new(0,-.2f+.08f*n,.505f),new(.61f,.031f,.05f));
                    rods[k]=Piece(mount,"Piston",steel,Vector3.zero,Vector3.one,true);
                    claws[k]=Piece(wrists[i],"Clamp",steel,Vector3.zero,new(.205f,.034f,.068f));
                    Piece(claws[k],"Contact",gold,new(-side*.28f,0,.51f),new(.078f,1.12f,.086f));
                    Piece(claws[k],"Tip",black,new(-side*.43f,0,0),new(.21f,1.45f,1.06f));
                }
            }
            shaft=Piece(mount,"Press ram",steel,Vector3.zero,Vector3.one,true);
            press=Piece(mount,"Crown press",black,new(0,2.42f,-.4f),new(.28f,.2f,.32f));
            Piece(press,"Jaw",steel,new(0,-.55f,0),new(.69f,.4f,.76f));
            Piece(press,"Index",white,new(0,0,.51f),new(.42f,.17f,.05f));
            if(!testing)
            {
                score=mount.gameObject.AddComponent<AudioSource>();
                HelmetAudio.Route(score);
                score.playOnAwake=false;
                score.clip=Resources.Load<AudioClip>("Harbor/ColdSteel");
                GameMix.Level(score,.62f,true);
                score.priority=32;
                score.dopplerLevel=0;
                score.rolloffMode=AudioRolloffMode.Linear;
                score.minDistance=5;
                score.maxDistance=40;
                drive=Voice();
                drive.clip=Resources.Load<AudioClip>("Harbor/VisorOpen");
                latch=Voice();
                seal=Resources.Load<AudioClip>("Harbor/VisorClose");
            }
            BayFeed.Racks(mount,black,steel);
            Park();

            AudioSource Voice()
            {
                var source=new GameObject("Assembly actuator").AddComponent<AudioSource>();
                source.transform.SetParent(mount,false);
                HelmetAudio.Route(source);
                source.playOnAwake=false;
                source.spatialBlend=.68f;
                source.minDistance=3;
                GameMix.Level(source,.24f);
                return source;
            }

            Transform Hub(string name,float size)
            {
                var t=new GameObject(name).transform;
                t.SetParent(mount,false);
                for(int j=0;j<4;j++)
                {
                    float width=size*(1-j*.21f);
                    var cap=Piece(t,"Pivot",j switch {0=>black,1=>steel,2=>black,_=>white},
                        new(0,0,j*size*.16f),new(width,size*(j==0?.26f:.063f),width),true);
                    cap.localRotation=Quaternion.Euler(90,0,0);
                }
                return t;
            }
        }

        internal static Material Finish(string hex,float metal)
        {
            var m=new Material(Resources.Load<Material>("Harbor/Base"));
            ColorUtility.TryParseHtmlString("#"+hex,out var c);
            m.color=c;
            m.SetFloat("_Metallic",metal);
            m.SetFloat("_Smoothness",.53f);
            return m;
        }

        internal static Transform Piece(Transform parent,string name,Material mat,Vector3 centre,Vector3 size,bool round=false)
        {
            var g=GameObject.CreatePrimitive(round?PrimitiveType.Cylinder:PrimitiveType.Cube);
            var collider=g.GetComponent<Collider>();
            collider.enabled=false;
            Object.Destroy(collider);
            g.name=name;
            g.GetComponent<MeshRenderer>().sharedMaterial=mat;
            g.transform.SetParent(parent,false);
            g.transform.localPosition=centre;
            g.transform.localScale=size;
            return g.transform;
        }

        public Vector3 Feed(int side,bool overhead) => overhead ?
            press.position : wrists[side<0?0:1].TransformPoint(-.09f*side,0,0);

        public void StartScore()
        {
            if(started || !score || !score.clip) return;
            score.spatialBlend=0;
            GameMix.Level(score,.62f,true);
            score.timeSamples=0;
            score.Play();
            started=true;
        }

        // This machine already has the score. Seek to the operator's clock
        // on first sight (including late join), then let the audio clock run.
        // No music data is sent and packet jitter cannot restart the track.
        internal void Listen(float time,bool pause)
        {
            if(!score || !score.clip) return;
            if(!observing)
            {
                observing=true;
                score.spatialBlend=1;
                GameMix.Level(score,.52f,true);
                drive.spatialBlend=latch.spatialBlend=1;
                drive.dopplerLevel=latch.dopplerLevel=0;
                drive.rolloffMode=latch.rolloffMode=AudioRolloffMode.Linear;
                drive.maxDistance=latch.maxDistance=22;
            }
            if(held!=pause)
            {
                held=pause;
                Pause(pause);
            }
            if(held || time>=score.clip.length-.04f) return;
            if(!started || Mathf.Abs(score.time-time)>.22f)
                score.timeSamples=Clamp(RoundToInt(time*score.clip.frequency),0,score.clip.samples-1);
            if(!started || !score.isPlaying) score.Play();
            started=true;
        }

        public float ScoreTime(float fallback)
        {
            // Follow audio through a long frame during the mesh bake. Fixed-step
            // capture and smoke tests advance with their own clock.
            if(!score || !score.isPlaying || Time.captureFramerate>0) return fallback;
            return score.timeSamples/(float)score.clip.frequency;
        }

        public void Pause(bool pause)
        {
            if(!drive) return;
            if(pause) { score.Pause(); drive.Pause(); latch.Pause(); }
            else { score.UnPause(); drive.UnPause(); latch.UnPause(); }
        }
        internal void Locate(bool built)
        {
            mount.SetPositionAndRotation(ServiceBay.Pad,ServiceBay.Turn*Quaternion.Euler(0,180,0));
            mount.gameObject.SetActive(built);
        }

        public void Park()
        {
            Sample(-1);
            last=-1;
            if(!drive) return;
            started=held=false;
            score.Stop();
            drive.Stop();
            latch.Stop();
            if(observing)
            {
                observing=false;
                drive.spatialBlend=latch.spatialBlend=.68f;
                drive.rolloffMode=latch.rolloffMode=AudioRolloffMode.Logarithmic;
                drive.maxDistance=latch.maxDistance=500;
                drive.dopplerLevel=latch.dopplerLevel=1;
            }
        }

        public void Sample(float time)
        {
            static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
            float phase=Clamp(time/Beat,0,8);
            int cycle=FloorToInt(phase);
            float age=time-cycle*Beat;
            int cue=cycle*2+(age>.73f?1:0);
            if(time>=0 && drive && cue!=last && cycle<8)
            {
                if(cue%2==0) {drive.pitch=.82f+.055f*(cycle%4);drive.Play();}
                else { latch.pitch=cycle==7?1:.76f+.08f*(cycle%3);latch.PlayOneShot(seal); }
                last=cue;
            }
            float drop=S(7*Beat,7*Beat+.54f,time)-S(7*Beat+.73f,8*Beat,time);
            press.localPosition=new(0,2.91f-.84f*drop,-.44f+.67f*drop);
            Vector3 anchor=new(0,3.18f,-.68f);
            shaft.localPosition=(anchor+press.localPosition)*.5f;
            shaft.localRotation=Quaternion.FromToRotation(Vector3.up,anchor-press.localPosition);
            shaft.localScale=new(.134f,(anchor-press.localPosition).magnitude*.5f,.134f);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                float t=age-i*.054f;
                float travel=cycle>=7?0:S(.06f,.65f,t)-S(.83f,1.12f,t);
                float Height(int k)=>k switch{0=>.13f,1=>.35f,2=>.69f,3=>1.04f,4=>1.38f,5=>1.43f,6=>1.72f,_=>1.06f};
                float h=Lerp(Height(cycle-1),Height(cycle),S(0,.32f,age));
                float aperture=.049f+.047f*(1-S(.51f,.75f,t)+S(.79f,1,t));
                float reach=cycle switch {0=>.45f,1=>.42f,2=>.38f,3=>.56f,4=>.55f,5=>1.065f,_=>.32f};
                // The front carriage must clear the hanging hand before
                // crossing the pilot, then withdraw along the same arc.
                float depth=cycle==5?.056f:-.02f;
                if(cycle is 3 or 4) depth=side*(.38f+.23f*(1-S(.54f,.78f,t)));
                // Allow the open fingertips and three-jaw fixture to pass
                // the inside edges of the existing two clamps.
                if(cycle==5)reach+=Gauntlet.Standoff;
                Vector3 shoulder=new(side*1.78f,h+.5f,-.59f);
                Vector3 grip=new(side*Lerp(1.66f,reach,travel),h+.12f*(1-travel),
                    Lerp(-.28f,depth,travel));
                // Clear the greave and thigh crossheads on the way out of
                // the rack, then settle back on the original working path.
                if(cycle is 0 or 1)grip.y+=.20f*S(.945f,Beat,age);
                if(cycle is 1 or 2)grip.y+=.20f*(1-S(.15f,.39f,age));
                // The belt holder passes in front of the waiting hand.
                // Keep it there until the wrist has cleared the fingers.
                if(cycle==3 && side>0)
                    grip.z=Lerp(-.28f,depth+.145f,S(.01f,.36f,t)*(1-S(.97f,1.12f,t)));
                var elbow=(shoulder+grip)*.5f+new Vector3(side*(.48f-.31f*travel),.57f,-.22f);
                bases[i].localPosition=shoulder;
                joints[i].localPosition=elbow;
                wrists[i].localPosition=grip;
                wrists[i].localRotation=Quaternion.Euler(0,side*5,side*(1-travel)*29);
                for(int j=0;j<2;j++)
                {
                    int k=i*2+j;
                    float lockFoot=S(.79f,1.12f,time)-S(7*Beat+.76f,8*Beat,time);
                    int end=j*2-1;
                    anchors[k].localPosition=new(.185f*side,-.063f+.109f*lockFoot,
                        end*Lerp(.34f,end<0?.25f:.227f,S(.25f,1,lockFoot)));
                    claws[k].localPosition=new(-side*.082f,(j*2-1)*aperture,0);
                    Vector3 a=j==0?shoulder:elbow, b=j==0?elbow:grip;
                    float length=(b-a).magnitude;
                    links[k].localPosition=Vector3.Lerp(a,b,.35f);
                    links[k].localRotation=rods[k].localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
                    links[k].localScale=new(.142f,length*.7f,.161f);
                    rods[k].localPosition=Vector3.Lerp(a,b,.81f);
                    rods[k].localScale=new(.086f,length*.19f,.086f);
                }
            }
        }
    }
}
