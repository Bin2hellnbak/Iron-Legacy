using UnityEngine;
using UnityEngine.InputSystem;

namespace Titanium.Harbor
{
    // No camera or additional microphone input. Both ends reconstruct the
    // portrait from the existing in-game rig and permitted speech frames.
    sealed class HelmetCall
    {
        enum State { Off, Ringing, Dialling, Joined, Test }
        const byte Invite=1,Accept=2,Stop=3;
        readonly CrewSession session;
        readonly HarborWalk pilot;
        State state;
        float deadline, lostAt=-1;
        CallPortrait face;
        GUIStyle type;
        string control, prompt;
        bool demo;
        AudioSource ring;
        float nextRing;
        internal bool InviteVisible => Incoming && !pilot.Rig.Visor.Open && pilot.Rig.Visor.Travel<.01f;
        void Ring()
        {
            if(!ring)
            {
                // Short, soft comms double pulse with a long quiet interval.
                const int rate=24000;
                float[] data=new float[rate];
                for(int i=0;i<data.Length;i++)
                {
                    float t=(float)i/rate;
                    float u=t<.29f?t:t-.29f;
                    float a=Mathf.Sin(Mathf.PI*Mathf.Clamp01(u/.278f));
                    float wave=u*2*Mathf.PI*(562+19*Mathf.Exp(-27*u));
                    data[i]=a*a*(Mathf.Sin(wave)+.17f*Mathf.Sin(2.016f*wave))*.45f;
                }
                ring=new GameObject("Helmet incoming").AddComponent<AudioSource>();
                ring.transform.SetParent(pilot.transform,false);
                ring.playOnAwake=false;
                ring.clip=AudioClip.Create("Comms double pulse",rate,1,rate,false);
                ring.clip.SetData(data,0);
                ring.spatialBlend=0;
                ring.bypassReverbZones=true;
            }
            ring.volume=.19f*GameMix.Effects;
            if(Time.unscaledTime<nextRing)return;
            ring.Play();
            nextRing=Time.unscaledTime+3.65f;
        }
        internal bool Linked=>state==State.Joined;
        internal bool Incoming=>state==State.Ringing;
        internal bool Connected=>Linked || state==State.Test;
        internal bool Lost=>Connected && lostAt>=0;
        internal HelmetCall(CrewSession crew,HarborWalk player)
        {
            session=crew;
            pilot=player;
        }

        void Set(State next)
        {
            if(ring)
            {
                ring.Stop();
                Object.Destroy(ring.clip);
                Object.Destroy(ring.gameObject);
                ring=null;
            }
            nextRing=0;
            state=next;
            deadline=Time.unscaledTime+20;
            lostAt=-1;
            control=null;
        }
        internal void Reset()
        {
            if(state==State.Off)return;
            Set(State.Off);
            face?.Dispose();
            face=null;
        }
        void HangUp()
        {
            if(state!=State.Test) session.Signal(Stop);
            Reset();
        }
        internal void Decline() { if(Incoming) HangUp(); }

        internal void Press()
        {
            if(state==State.Dialling || Connected) { HangUp();return; }
            if(!pilot.Rig.Outfit.Equipped){ session.Tell("Equip a suit to use helmet comms.");return; }
            if(!session.Active)
            {
                Set(State.Test);
                return;
            }
            if(!session.HasPeer || session.Peer?.Suited!=true)
            {
                session.Tell("Waiting for another suited pilot.");
                return;
            }
            if(Incoming && !InviteVisible)return;
            bool pickedUp=Incoming;
            Set(pickedUp?State.Joined:State.Dialling);
            session.Signal(pickedUp?Accept:Invite);
        }

        internal void Receive(byte message,ulong from)
        {
            if(!session.HasPeer || !session.Member(from))return;
            if(message==Stop){Reset();return;}
            if(message==Accept && state==State.Dialling)Set(State.Joined);
            if(message!=Invite)return;
            if(!pilot.Rig.Outfit.Equipped || session.Peer?.Suited!=true)
            {
                session.Signal(Stop);
                return;
            }
            if(state==State.Off)Set(State.Ringing);
            else if(state==State.Dialling)
            {
                Set(State.Joined);
                session.Signal(Accept);
            }
        }

        internal void Update()
        {
            if(state==State.Off)return;
            demo=state==State.Test;
            var peer=session.Peer;
            if(!pilot.Rig.Outfit.Equipped || pilot.Title.Visible || pilot.Fitting ||
                (demo ? session.Active : !session.HasPeer || peer?.Suited!=true) ||
                (!Connected && Time.unscaledTime>deadline))
            {
                HangUp();
                return;
            }
            if(Incoming)Ring();
            if(!Connected)return;
            var local=pilot.Rig.Visor;
            var source=demo?pilot.Rig:peer.Avatar;
            var remote=source.Visor;
            bool sealedNow=!local.Open && local.Travel<.01f && !remote.Open && remote.Travel<.01f;
            if(!sealedNow)
            {
                if(lostAt<0) lostAt=Time.unscaledTime;
                face?.Hide();
                return;
            }
            lostAt=-1;
            if(pilot.Paused || SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                face?.Hide();
                return;
            }
            PilotFrame frame=demo?new PilotFrame(pilot,0):peer.Frame;
            face??=new CallPortrait(frame.Profile);
            face.Frame(frame,source.Mouth.Articulation,demo && session.Voice.Mode==0);
        }

        internal void Draw()
        {
            if(state==State.Off || (Incoming && !InviteVisible) || Event.current.type!=EventType.Repaint)return;
            var oldColor=GUI.color;
            var matrix=GUI.matrix;
            float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
            float x=Screen.width/s-292, y=56, w=253;
            float h=Connected?213:47;
            type??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,
                fontSize=11,fontStyle=FontStyle.Bold,padding=new RectOffset(),wordWrap=false};
            Color blue=new(.46f,.88f,1);
            void Bar(float u,float v,float width,float height,Color c)
            {
                GUI.color=c;
                GUI.DrawTexture(new Rect(x+u,y+v,width,height),Texture2D.whiteTexture);
            }
            void Label(string value,float top,Color c)
            {
                GUI.color=Color.white;
                type.normal.textColor=c;
                GUI.Label(new Rect(x,y+top,w,21),value,type);
            }
            var key=pilot.UsingPad?"LB + ↑":GameKeys.Name(Key.L);
            if(control!=key)
            {
                control=key;
                prompt=state switch{
                    State.Ringing=>pilot.UsingPad?"LB + ↑   ACCEPT      /      LB + ↓   DECLINE":key+"   ACCEPT      /      BACKSPACE   DECLINE",
                    State.Dialling=>key+"    CANCEL",
                    State.Test=>"TEST LINK       /       "+key+"   END",
                    _=>"PILOT LINK       /       "+key+"   END"
                };
            }
            Bar(-1,-1,w+2,h+2,new Color(.035f,.19f,.26f,.93f));
            Bar(0,0,w,h,new Color(.002f,.016f,.026f,.97f));
            if(!Connected)Label(Incoming?"INCOMING   /   HELMET CALL":"CALLING PILOT",2,Color.white);
            else if(Lost)
            {
                float delay=Time.unscaledTime-lostAt;
                if(delay<.5f)
                {
                    uint n=(uint)Time.frameCount;
                    for(int j=0;j<96;j++)
                    {
                        n=1664525*n+1013904223;
                        float a=(n&255)*.0027f*(1-delay*2);
                        Bar(n%22,j*2,w-n%22,2,new Color(.67f,.89f,1,a));
                    }
                }
                if(delay>.32f) Label("VIDEO FEED LOST",86,blue);
            }
            else if(face!=null)
            {
                GUI.color=Color.white;
                var box=new Rect(x,y,w,192);
                GUI.DrawTexture(box,face.Image,ScaleMode.StretchToFill,false);
                face.DrawReadouts(box);
            }
            Label(prompt,h-21,blue);
            Bar(0,0,31,2,blue); Bar(0,0,2,10,blue); Bar(w-31,h-2,31,2,blue); Bar(w-2,h-10,2,10,blue);
            GUI.matrix=matrix;
            GUI.color=oldColor;
        }
    }
}
