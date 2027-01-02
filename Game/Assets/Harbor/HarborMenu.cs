using UnityEngine;
using UnityEngine.InputSystem;

namespace Titanium.Harbor
{
    [DefaultExecutionOrder(100)] // Submit the visor after the camera has followed the head.
    public sealed class HarborMenu : MonoBehaviour
    {
        public int Selection { get; set; }
        HarborWalk player;
        internal readonly VisorDisplay Helmet = new();

        void LateUpdate()
        {
            var visor=player.Rig.Visor;
            Helmet.Advance(player.Rig.Outfit.Equipped,player.FirstPerson,player.Title.Visible,
                player.Paused,visor.Open,visor.Travel,Time.deltaTime,player.Flying);
            if (!player.Testing) Helmet.Pose(player);
        }

        readonly HealthHeart heart=new();
        readonly SuitPanel panel=new();

        void OnDestroy()
        {
            Helmet.Release();
            heart.Release();
            panel.Release();
        }
        GUIStyle label;
        float helpUntil, nextNavigation, finishUntil;
        float manualUntil;
        public void ShowFinish(bool manual=false)
        {
            finishUntil=Time.unscaledTime+3;
            if (manual) manualUntil=finishUntil;
        }
        readonly Color ink = new(.032f,.062f,.078f,.89f);
        readonly Color amber = new(1,.735f,.22f,1);

        void Awake() { player = GetComponent<HarborWalk>(); Hints(); }
        public void Hints(bool manual=false)
        {
            helpUntil=Time.unscaledTime+10;
            if (manual) manualUntil=helpUntil;
        }

        int Count => player.Notice == null ? 6 : 7;

        public void Navigate(Keyboard keys, Gamepad pad)
        {
            if (pad?.buttonEast.wasPressedThisFrame==true) {player.Pause(false);return;}
            float stick=pad?.leftStick.ReadValue().y??0;
            int step=0;
            if (pad?.dpad.down.wasPressedThisFrame==true || keys?.downArrowKey.wasPressedThisFrame==true ||
                (stick<-.6f && Time.unscaledTime>nextNavigation)) step=1;
            if (pad?.dpad.up.wasPressedThisFrame==true || keys?.upArrowKey.wasPressedThisFrame==true ||
                (stick>.6f && Time.unscaledTime>nextNavigation)) step=-1;
            if (step!=0)
            {
                nextNavigation=Time.unscaledTime+.22f;
                Selection=(Selection+step+Count)%Count;
            }
            if (keys?.enterKey.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true)
                Activate(Selection);
        }

        void Activate(int choice)
        {
            if (choice==0) player.Pause(false);
            if (choice==1) {player.ToggleView();player.Pause(false);}
            if (choice==2) player.Respawn();
            if (choice==3) player.Title.Show();
            if (choice==4) player.Settings.Open();
            if (choice==5 && player.Updater?.Busy!=true) Application.Quit();
            if (choice==6) player.Updater.Install();
        }

        void Fill(Rect r,Color tint)
        {
            GUI.color=tint;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        void Type(Rect r,string text,int size,Color tint,bool bold=false)
        {
            label.fontSize=size;
            label.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            label.normal.textColor=tint;
            GUI.Label(r,text,label);
        }

        void Swatches(Armour suit, float x, float y, bool trim, string shortcut)
        {
            int selected = trim ? suit.Trim : suit.Shell;
            Type(new(x,y,160,28),shortcut+(trim?"    Trim":"    Shell"),16,Color.white,true);
            Type(new(x+185,y,120,28),Armour.Palette[selected].Name,16,amber);
            for (int i=0; i<Armour.Palette.Length; i++)
            {
                var r = new Rect(x+i*37,y+33,33,33);
                if (i==selected) Fill(r,ArcMenu.Cyan);
                else if (r.Contains(Event.current.mousePosition)) Fill(r,Color.white);
                Fill(new(r.x+3,r.y+3,27,27),ink);
                Fill(new(r.x+5,r.y+5,23,23),Armour.Palette[i].Paint);
                if (GUI.Button(r,GUIContent.none,GUIStyle.none))
                    suit.Paint(trim?suit.Shell:i,trim?i:suit.Trim);
            }
        }

        void PaintPanel(float x, bool pad)
        {
            var suit = player.Rig.Outfit;
            Fill(new(x,118,342,suit.Equipped?345:112),ink);
            Fill(new(x,118,342,2),ArcMenu.Cyan);
            Type(new(x+24,132,300,28),"A R M O U R",15,ArcMenu.Cyan,true);
            Type(new(x+211,132,130,28),Helmet.PowerLabel,15,Color.white,true);
            Rect button = new(x+24,171,294,40);
            string change=player.Fitting?(suit.Equipped?"Finish fitting":"Cancel fitting"):
                suit.Equipped?"Remove armour":"Walk to MK3 gantry";
            if (ArcMenu.Button(button,(pad?"X   ":"T   ")+change,ArcMenu.Icon.Power,false,14))
                player.ChangeOutfit();
            if (!suit.Equipped) return;
            Swatches(suit,x+24,224,false,pad?"D-pad →":"C");
            Swatches(suit,x+24,309,true,pad?"D-pad ←":"G");
            Rect visor = new(x+24,402,294,41);
            string action=player.Rig.Visor.Open ? "Close faceplate" : "Open faceplate";
            if (ArcMenu.Button(visor,(pad?"RB   ":"H   ")+action,ArcMenu.Icon.Camera,false,14))
                player.ChangeVisor();
        }

        void Methods(float w,float h,bool pad)
        {
            float x=(w-1280)*.5f+50,y=(h-368)*.5f;
            ArcMenu.Background(w,h);
            ArcMenu.Armour(new Vector2(w*.5f+278,h*.5f),525);
            Type(new(x+30,y+17,360,26),"IRON LEGACY     /     MK3",15,ArcMenu.Cyan,true);
            Type(new(x+30,y+43,400,46),"Choose a fitting",32,Color.white,true);
            if(ArcMenu.Button(new Rect(x+404,y+23,154,39),"Back",ArcMenu.Icon.Back,false,14))
            {
                player.Choose(-1);
                return;
            }
            for(int i=0;i<2;i++)
            {
                bool enabled=i==1 || (player.CanWalk && !player.Crew.Busy);
                var r=new Rect(x+30,y+104+100*i,522,52);
                string title=i==0?"Walk to the gantry":"Call the armour";
                bool click=ArcMenu.Button(r,title,i==0?ArcMenu.Icon.Location:ArcMenu.Icon.Call,
                    i==player.Method,19,-1,enabled);
                string note=i==1?"The plates fly to you and lock into place.":
                    player.Crew.Busy?"Gantry occupied by your friend.":enabled?"Walk to the west bay for the full fitting.":"Return to North Quay for the gantry.";
                Type(new(r.x+63,r.y+54,462,28),note,16,enabled?Color.white:new Color32(157,182,196,255));
                if(click) { player.Choose(i); return; }
            }
            Type(new(x+32,y+309,530,34),pad?"D-pad   Select          A   Confirm          B   Back":
                "1 / 2   Choose      ↑ ↓   Select      Enter   Confirm      Q   Back",15,ArcMenu.Cyan,true);
        }

        void OnGUI()
        {
            if (player.Testing || player.Assistant.Typing) return;
            label ??= new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleLeft };
            if(!player.Paused && !player.Title.Visible && player.Crew.Voice.Label is string mic)
            {
                var prior=GUI.matrix;
                float ratio=Mathf.Min(Screen.width/1280f,Screen.height/720f);
                GUI.matrix=Matrix4x4.Scale(new Vector3(ratio,ratio,1));
                Fill(new(34,94,207,34),ink);
                Type(new(47,94,191,34),mic,15,amber,true);
                GUI.matrix=prior;
            }
            if (!player.Fitting && Helmet.Visible && !player.Paused && !player.Title.Visible)
            {
                Helmet.Draw(player,panel);
                if (player.Crew.Notice==null && ((Helmet.Powered && Helmet.Clock < VisorDisplay.Duration) || Time.unscaledTime >= manualUntil)) return;
            }
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float h=Screen.height/scale,w=Screen.width/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            bool pad=player.UsingPad;
            if (player.Settings.Visible)
            {
                player.Settings.Draw(w,h);
                GUI.matrix=Matrix4x4.identity;
                return;
            }
            if (player.Title.Visible)
            {
                player.Title.Draw(w,h);
                GUI.matrix=Matrix4x4.identity;
                return;
            }
            if (player.Choosing)
            {
                Methods(w,h,pad);
                GUI.matrix=Matrix4x4.identity;
                return;
            }
            if(!player.Paused && player.Crew.Notice is string message)
            {
                Fill(new(w*.5f-232,32,464,44),ink);
                Type(new(w*.5f-214,32,436,44),message,17,amber,true);
            }
            if (player.Paused)
            {
                ArcMenu.Background(w,h);
                float origin=(w-1280)/2, top=(h-720)/2;
                var prior=GUI.matrix;
                GUI.matrix=prior*Matrix4x4.Translate(new Vector3(origin,top,0));
                Type(new(66,42,780,30),player.Crew.Active ? player.Crew.Status : "I R O N    L E G A C Y      /      M K 3",15,ArcMenu.Cyan,true);
                Type(new(65,98,390,66),"The City",50,Color.white,true);
                Type(new(67,156,670,32),"PAUSED     /     "+player.BuildId,15,Color.white);
                for(int i=0;i<Count;i++)
                {
                    var r=new Rect(66,211+i*56,487,48);
                    if (r.Contains(Event.current.mousePosition) && Event.current.type==EventType.MouseMove) Selection=i;
                    bool on=i==Selection;
                    string text=i switch{0=>"Resume",1=>player.FirstPerson?"Switch to third person":"Switch to first person",2=>"Return to start",3=>player.Crew.Active?(player.Crew.Hosting?"End game & return to menu":"Leave game & return to menu"):"Main menu",4=>"Settings",5=>"Quit game",_=>player.Updater.Busy?"Updating…":"Update & restart"};
                    var icon=i switch{0=>ArcMenu.Icon.Play,1=>ArcMenu.Icon.Camera,2=>ArcMenu.Icon.Location,
                        3=>ArcMenu.Icon.Back,4=>ArcMenu.Icon.Settings,5=>ArcMenu.Icon.Power,_=>ArcMenu.Icon.Update};
                    if(ArcMenu.Button(r,text,icon,on,17)) Activate(i);
                }
                bool equipped=player.Rig.Outfit.Equipped;
                ArcMenu.Armour(new Vector2(938,equipped?183:275),equipped?324:451);
                GUI.matrix=GUI.matrix*Matrix4x4.Translate(new Vector3(0,equipped?224:388,0));
                PaintPanel(767,pad);
                if (!pad) Type(new(68,609,390,27),"F11    Toggle fullscreen",15,ArcMenu.Cyan);
                Type(new(68,643,620,30),pad?"D-pad   Select       A   Confirm       B   Back":"↑ ↓   Select      Enter   Confirm      Esc   Back",15,Color.white);
                GUI.matrix=prior;
            }
            else if (player.Fitting || player.Gantry.Blocked)
            {
                var bay=player.Gantry;
                var air=player.Delivery;
                float x=(w-516)*.5f;
                Fill(new(x,h-82,516,48),ink);
                Fill(new(x,h-36,516*(air.Active?air.Progress:bay.Progress),3),amber);
                if (bay.Blocked) Type(new(x+20,h-82,490,48),"Return to North Quay or press "+(pad?"LB":"Q")+" to call the armour.",17,amber,true);
                else
                {
                    Type(new(x+18,h-82,276,48),"IRON LEGACY   /   "+(air.Active?air.Label:bay.Label),16,amber,true);
                    string hint=air.Active || bay.OnPad?(pad?"A   Skip       ":"Space   Skip       "):"";
                    Type(new(x+294,h-82,222,48),hint+(player.Rig.Outfit.Equipped?"":pad?"X   Cancel":"T   Cancel"),16,Color.white);
                }
                GUI.matrix=Matrix4x4.identity;
                return;
            }
            else if (Time.unscaledTime<helpUntil)
            {
                Fill(new(34,34,235,48),ink);
                Fill(new(34,34,5,48),amber);
                Type(new(52,34,220,48),"07    /    THE CITY",18,Color.white,true);
            }
            if (!player.Paused && Time.unscaledTime<helpUntil)
            {
                float x=player.Rig.Outfit.Equipped ? 34 : 96;
                string text=pad?"LS  Move     RS  Look     RT / L3  Run     A  Jump     Y  View     Menu  Pause":
                    "WASD  Move    Mouse  Look    Shift  Run    Space  Jump    V  View    Esc  Pause";
                Fill(new(x,h-76,704,42),ink);
                Type(new(x+15,h-76,685,42),text,15,Color.white,true);
            }
            if (!player.Paused && Time.unscaledTime < Mathf.Max(helpUntil,finishUntil))
            {
                var suit = player.Rig.Outfit;
                string action = suit.Equipped ? (pad?"X":"T")+"   Remove armour" : pad?"LB   MK3 options      X   Gantry":"Q   MK3 options      T   Gantry";
                if (suit.Equipped) action += (pad?"      D-pad →   Shell   ":"      C   Shell   ")+Armour.Palette[suit.Shell].Name+
                    (pad?"      D-pad ←   Trim   ":"      G   Trim   ")+Armour.Palette[suit.Trim].Name;
                float y = Time.unscaledTime<helpUntil ? h-120 : h-76;
                if (suit.Equipped) action += pad?"      RB   Visor      B   Flight":"      H   Visor      F   Flight";
                if (suit.Equipped && player.FirstPerson) action += pad?"      D-pad ↓   HUD":"      F2   HUD";
                float x=suit.Equipped ? 34 : 96;
                Fill(new(x,y,suit.Equipped?790:312,42),ink);
                Type(new(x+15,y,764,42),action,15,amber,true);
            }
            if (!player.Paused)
            {
                if(player.Gantry.WithinReach)
                {
                    float mid=w*.5f-151;
                    float top=h-(Time.unscaledTime<Mathf.Max(helpUntil,finishUntil)?182:108);
                    Fill(new(mid,top,302,46),ink);
                    Fill(new(mid,top,4,46),amber);
                    string prompt=player.Crew.Busy ? "MK3    /    Gantry occupied" :
                        (pad?"X":"E")+"     Use MK3 gantry";
                    Type(new(mid+20,top,280,46),prompt,18,amber,true);
                }
                if(!player.Rig.Outfit.Equipped) heart.Draw(new Rect(30,h-81,52,52),player.Health.Value);
            }
            if (player.Notice!=null)
            {
                Rect r=new(w-485,30,452,51);
                if (player.Paused)
                {
                    if (ArcMenu.Button(r,player.Notice,ArcMenu.Icon.Update,false,14)) player.Updater.Install();
                }
                else
                {
                    Fill(r,amber);
                    Type(new(r.x+14,r.y,428,51),player.Notice+"   (pause)",15,Color.black,true);
                }
            }
            GUI.matrix=Matrix4x4.identity;
        }
    }
}
