using UnityEngine;
using UnityEngine.InputSystem;

namespace Titanium.Harbor
{
    // Present the current skin on the title. Keep navigation and camera state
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

        Texture2D logo, fade;
        readonly float[] emphasis=new float[6];
        readonly Color gold=new Color32(255,188,64,255);
        readonly Color soft=new Color32(218,231,239,255);
        readonly Color dark=new Color32(9,19,26,255);
        readonly string[,] bindings={
            {"Move / look","WASD / Mouse","L stick / R stick"},
            {"Run","Shift","RT / L3"},
            {"Jump","Space","A / Cross"},
            {"Switch camera","V","Y / Triangle"},
            {"MK3 fitting options","Q","LB / L1"},
            {"Use at gantry","E","X / Square"},
            {"Walk / remove","T","X / Square"},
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
            Text(x,y,"Controls",36,Color.white,true);
            for(int i=0;i<3;i++)
                Text(x+i*176,y+60,i==0?"ACTION":i==1?"KEYBOARD":"GAMEPAD",14,gold,true);
            for(int i=0;i<bindings.GetLength(0);i++)
            {
                float top=y+88+i*26;
                Bar(new Rect(x,top-3,520,1),new Color(1,1,1,.12f));
                for(int col=0;col<3;col++)
                    Text(x+176*col,top,bindings[i,col],16,col==0?Color.white:soft,col==0);
            }
        }

        public void Draw(float w,float h)
        {
            label??=new GUIStyle(GUI.skin.label){ alignment=TextAnchor.MiddleLeft, padding=new RectOffset() };
            if (!logo) { logo=TitleArt.Wordmark(); fade=TitleArt.Fade(); }
            GUI.DrawTexture(new Rect(0,0,w,h),fade);
            float x=w*.073f, y=(h-720)*.5f;
            bool pad=player.UsingPad;
            Text(x,43,Crew.Browsing ? "M U L T I P L A Y E R      /      L A N" : "T H E    C I T Y      /      0 7",14,gold,true);
            if (Controls) Guide(x,y+106);
            else
            {
                GUI.DrawTexture(new Rect(x,y+128,498,142),logo);
                if(Crew.Browsing) Text(x,y+267,Crew.Heading,18,gold,true);
                if (confirm) Text(x,y+299,"Quit to desktop?",23,Color.white,true);
            }
            var pointer=Mouse.current?.position.ReadValue()??Vector2.zero;
            bool moved=(pointer-mouse).sqrMagnitude>1;
            mouse=pointer;
            int selected=-1;
            for(int i=0;i<Count;i++)
            {
                var r=new Rect(x,y+(Controls?575:confirm?364:310)+i*55,400,48);
                bool over=r.Contains(Event.current.mousePosition);
                if(moved && over) Select(i);
                bool on=i==Selection;
                if(Event.current.type==EventType.Repaint)
                    emphasis[i]=Mathf.MoveTowards(emphasis[i],on?1:0,Time.unscaledDeltaTime*9);
                bool pressed=over && Mouse.current?.leftButton.isPressed==true;
                var k=Mathf.SmoothStep(0,1,emphasis[i]);
                r.width+=24*k;
                var fill=Color.Lerp(new Color(.48f,.64f,.77f,.105f),pressed?Color.white:gold,k);
                Bar(r,fill);
                Bar(new Rect(x-8,r.y,3,r.height),on?gold:new Color(1,1,1,.17f));
                var ink=k>.55f?dark:Color.white;
                Text(x+22+8*k,r.y+12,Option(i),21,ink,on);
                if (on) Text(r.xMax-44,r.y+11,"›",32,ink,true);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) selected=i;
            }
            Bar(new Rect(x,h-76,w-2*x,1),new Color(1,1,1,.2f));
            Text(x,h-62,pad?"D-pad   Select       A   Confirm       B   Back":"↑ ↓   Select       Enter   Confirm       F11   Fullscreen",15,soft);
            label.alignment=TextAnchor.MiddleRight;
            Text(w-x-570,h-62,player.BuildId,15,soft);
            label.alignment=TextAnchor.MiddleLeft;
            if (player.Notice!=null)
            {
                // Keep update status in the open space above the suit portrait.
                // The whole banner is a direct shortcut to the existing updater.
                float updateX=w-531;
                var updateRect=new Rect(updateX,96,496,66);
                bool busy=player.Updater?.Busy==true;
                Bar(updateRect,new Color(.025f,.055f,.073f,.94f));
                Bar(new Rect(updateX,96,4,66),gold);
                Text(updateX+18,101,busy?"INSTALLING UPDATE":"UPDATE AVAILABLE",15,gold,true);
                Text(updateX+18,125,player.Notice,14,soft);
                var actionRect=new Rect(updateX+354,108,126,40);
                Bar(actionRect,busy?new Color(1,1,1,.08f):gold);
                Text(actionRect.x+12,actionRect.y+7,busy?"PLEASE WAIT":"UPDATE  ›",14,busy?soft:dark,true);
                if (!busy && GUI.Button(updateRect,GUIContent.none,GUIStyle.none))
                    player.Updater?.Install();
            }
            if(selected>=0) Activate(selected);
        }
    }
}
