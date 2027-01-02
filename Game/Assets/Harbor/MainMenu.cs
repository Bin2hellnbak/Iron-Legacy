using UnityEngine;
using UnityEngine.InputSystem;

namespace Titanium.Harbor
{
    // Keep title navigation and camera state
    // independent of the controls, perspective and equipment used in play.
    public sealed class MainMenu
    {
        public bool Visible { get; private set; }
        public bool Controls { get; private set; }
        public int Selection { get; private set; }
        readonly HarborWalk player;
        readonly HarborMenu pause;
        int world;
        CameraClearFlags clear;
        Color backdrop;
        bool started, confirm;
        float next, opened;
        Vector2 mouse;
        CrewSession Crew => player.Crew;
        int Count => Crew.Browsing ? Crew.Options : Controls ? 1 : confirm ? 2 : player.Notice == null ? 5 : 6;
        GUIStyle label;

        public MainMenu(HarborWalk player, HarborMenu pause)
        {
            this.player=player;
            this.pause=pause;
            Music=player.gameObject.AddComponent<ArcMusic>();
        }

        public void Show()
        {
            if (Visible) return;
            Crew.Leave();
            player.Delivery.Cancel();
            player.Gantry.Cancel();
            var view=player.View;
            world=view.cullingMask;
            clear=view.clearFlags;
            backdrop=view.backgroundColor;
            view.cullingMask=1<<2;
            view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=new Color(.055f,.091f,.129f);
            player.Pause(true);
            player.Rig.Show(true);
            player.Rig.Outfit.Portrait(true);
            Visible=true;
            Music.SetTitle(true);
            opened=Time.unscaledTime;
            Select(0);
            Frame();
        }

        void Select(int index)
        {
            Selection=index;
            next=Time.unscaledTime+.22f;
            mouse=Mouse.current?.position.ReadValue() ?? Vector2.zero;
        }

        public void Play()
        {
            if (!Visible) return;
            Selection=0;
            Visible=Controls=confirm=false;
            Music.SetTitle(false);
            started=true;
            player.View.cullingMask=world;
            player.View.clearFlags=clear;
            player.View.backgroundColor=backdrop;
            player.Rig.Outfit.Portrait(false);
            player.Rig.Show(!player.FirstPerson);
            player.Pause(false);
            player.RestoreView();
            pause.Hints();
        }

        public void Frame()
        {
            float t=Time.unscaledTime-opened;
            var head=player.Rig.Visor.Head;
            var view=player.View;
            float aspect=Mathf.Max(.1f,view.aspect);
            float size=1.21f*Mathf.Max(1,1.67f/aspect);
            float zoom=.96f+.04f*Mathf.Exp(-t*1.35f);
            var rotation=head.rotation*Quaternion.Euler(-6,151+4*Mathf.Sin(.34f*t),0);
            var centre=head.position-Vector3.up*.033f;
            view.fieldOfView=32;
            var width=size*zoom*Mathf.Tan(16*Mathf.Deg2Rad)*2*aspect;
            var offset=new Vector3(-width*.241f,.004f*Mathf.Sin(.81f*t),-size*zoom);
            view.transform.SetPositionAndRotation(centre+rotation*offset,rotation);
        }

        void Back()
        {
            int index=Controls?1:4;
            Controls=confirm=false;
            Select(index);
        }

        void Activate(int index)
        {
            if(Crew.Browsing)
            {
                Crew.Select(index);
                Select(Crew.Browsing?0:3);
            }
            else if (Controls) Back();
            else if (confirm)
            {
                if (index==0) Back();
                else if (player.Updater?.Busy!=true) Application.Quit();
            }
            else switch(index)
            {
                case 0: Play(); break;
                case 1: Controls=true; Select(0); break;
                case 2: player.Settings.Open(); break;
                case 3: Crew.Browse(); Select(0); break;
                case 4: confirm=true; Select(0); break;
                case 5: player.Updater?.Install(); break;
            }
        }

        public void Navigate(Keyboard keys,Gamepad pad)
        {
            if (keys?.escapeKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true)
            {
                if(Crew.Browsing) { Crew.Back(); Select(3); }
                else if (Controls || confirm) Back();
                else if (started) Play();
                return;
            }
            if (Selection>=Count) Select(0);
            float stick=pad?.leftStick.ReadValue().y??0;
            int direction=0;
            if (keys?.downArrowKey.wasPressedThisFrame==true || keys?.sKey.wasPressedThisFrame==true ||
                pad?.dpad.down.wasPressedThisFrame==true || (stick<-.6f && Time.unscaledTime>next)) direction=1;
            if (keys?.upArrowKey.wasPressedThisFrame==true || keys?.wKey.wasPressedThisFrame==true ||
                pad?.dpad.up.wasPressedThisFrame==true || (stick>.6f && Time.unscaledTime>next)) direction=-1;
            if (direction!=0) Select((Selection+direction+Count)%Count);
            if (keys?.enterKey.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true)
                Activate(Selection);
        }

        string Option(int i)
        {
            if(Crew.Browsing) return Crew.Option(i);
            if (Controls) return "Back";
            if (confirm) return i==0?"Cancel":"Quit game";
            return i switch { 0=>started?"Continue":"Play", 1=>"Controls", 2=>"Settings", 3=>"Multiplayer", 4=>"Quit game",
                _=>player.Updater.Busy?"Updating…":"Update & restart" };
        }

        internal readonly ArcMusic Music;
        readonly float[] emphasis=new float[6];
        readonly Color gold=ArcMenu.Cyan;
        readonly Color soft=new Color32(218,231,239,255);
        readonly string[,] bindings={
            {"Move / look","WASD / Mouse","L stick / R stick"},
            {"Run","Shift","RT / L3"},
            {"Jump","Space","A / Cross"},
            {"Switch camera","V","Y / Triangle"},
            {"Recall owned MK3","Q","LB / L1"},
            {"Use / remove","E","X / Square"},
            {"Blueprints","B","D-pad down on foot"},
            {"Proximity chat","Hold Z","Hold R3"},
            {"Toggle faceplate","H","RB / R1"},
            {"Helmet display","F2","D-pad down"},
            {"Shell / trim","C / G","D-pad right / left"},
            {"Reset position","R","View / Share"},
            {"Pause","Esc","Menu / Options"},
            {"Fullscreen","F11","Keyboard only"}
        };

        void Text(float x,float y,string text,int size,Color colour,bool bold=false)
        {
            label.fontSize=size;
            label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            label.normal.textColor=colour;
            GUI.Label(new Rect(x,y,570,30),text,label);
        }

        static void Bar(Rect rect, Color colour)
        {
            GUI.color=colour;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        void Guide(float x,float y)
        {
            Text(x,y,"Controls",34,Color.white,true);
            for(int half=0;half<2;half++)
            {
                float start=x+half*590;
                for(int i=0;i<3;i++)
                    Text(start+i*180,y+68,i==0?"ACTION":i==1?"KEYBOARD":"GAMEPAD",14,gold,true);
                for(int i=0;i<7;i++)
                {
                    float top=y+111+i*48;
                    Bar(new Rect(start,top-7,538,1),new Color(.33f,.86f,1,.23f));
                    for(int col=0;col<3;col++)
                        Text(start+180*col,top,col==1?GameKeys.Prompt(bindings[half*7+i,col]):bindings[half*7+i,col],16,col==0?Color.white:soft,col==0);
                }
            }
        }

        static ArcMenu.Icon Symbol(int i,bool crew,bool confirm,bool controls,int count)
        {
            if (controls || (crew && i==count-1) || (confirm && i==0)) return ArcMenu.Icon.Back;
            if (confirm) return ArcMenu.Icon.Power;
            if (crew) return ArcMenu.Icon.Crew;
            return (ArcMenu.Icon)i;
        }

        public void Draw(float w,float h)
        {
            label??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,padding=new RectOffset(),richText=false};
            float x=(w-1280)*.5f+73, y=(h-720)*.5f;
            bool pad=player.UsingPad, crew=Crew.Browsing, home=!Controls && !crew && !confirm;
            ArcMenu.Background(w,h,home);
            if (!home)
            {
                Text(x,y+47,crew?"MULTIPLAYER     /     LAN":"IRON LEGACY     /     MK3",15,gold,true);
                if (Controls) Guide(x,y+123);
                else
                {
                    Text(x,y+141,crew?"Multiplayer":"Quit to desktop?",36,Color.white,true);
                    if (crew) Text(x,y+204,Crew.Heading,17,soft);
                }
            }
            var pointer=Mouse.current?.position.ReadValue()??Vector2.zero;
            bool moved=(pointer-mouse).sqrMagnitude>1;
            mouse=pointer;
            int selected=-1;
            int count=Count;
            for(int i=0;i<count;i++)
            {
                float step=crew ? Mathf.Min(59,371f/count) : count==6?54:61;
                float top=Controls?578:crew?258+i*step:confirm?286+i*step:316+i*step;
                var r=new Rect(x,y+top,crew?647:392,Mathf.Min(51,step-5));
                if(moved && r.Contains(Event.current.mousePosition)) Select(i);
                bool on=i==Selection;
                if(Event.current.type==EventType.Repaint)
                    emphasis[i]=Mathf.MoveTowards(emphasis[i],on?1:0,Time.unscaledDeltaTime*10);
                float t=Mathf.SmoothStep(0,1,emphasis[i]);
                r.width+=10*t;
                if(ArcMenu.Button(r,Option(i),Symbol(i,crew,confirm,Controls,count),on,18,t)) selected=i;
            }
            Text(x,y+652,pad?"D-pad    Select       A    Confirm       B    Back":"↑ ↓    Select       Enter    Confirm       F11    Fullscreen",14,soft);
            label.alignment=TextAnchor.MiddleRight;
            Text(x+566,y+652,player.BuildId,14,soft);
            label.alignment=TextAnchor.MiddleLeft;
            if (home && player.Notice!=null)
            {
                float updateX=x+606;
                var banner=new Rect(updateX,y+87,514,50);
                bool busy=player.Updater?.Busy==true;
                if (ArcMenu.Button(banner,player.Notice,ArcMenu.Icon.Update,false,15,-1,!busy))
                    player.Updater?.Install();
            }
            if(selected>=0) Activate(selected);
        }
    }
}
