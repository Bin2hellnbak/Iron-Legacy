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
                if (i==selected) Fill(r,amber);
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
            Type(new(x+24,132,300,28),"A R M O U R",15,amber,true);
            Type(new(x+211,132,130,28),Helmet.PowerLabel,15,Color.white,true);
            Rect button = new(x+24,171,294,40);
            Fill(button,new Color(1,1,1,.1f));
            Type(new(x+39,171,267,40),(pad?"X":"T")+(player.Gantry.Active?(suit.Equipped?"    Finish fitting":"    Cancel fitting"):suit.Equipped?"    Remove armour":"    Walk to MK3 gantry"),17,Color.white,true);
            if (GUI.Button(button,GUIContent.none,GUIStyle.none)) player.ChangeOutfit();
            if (!suit.Equipped) return;
            Swatches(suit,x+24,224,false,pad?"D-pad →":"C");
            Swatches(suit,x+24,309,true,pad?"D-pad ←":"G");
            Rect visor = new(x+24,402,294,41);
            Fill(visor,new Color(1,1,1,.1f));
            string action=player.Rig.Visor.Open ? "Close faceplate" : "Open faceplate";
            Type(new(visor.x+15,visor.y,270,41),(pad?"RB / R1":"H")+"    "+action,17,Color.white,true);
            if (GUI.Button(visor,GUIContent.none,GUIStyle.none)) player.ChangeVisor();
        }

        void OnGUI()
        {
            if (player.Testing) return;
            if (!player.Gantry.Active && Helmet.Visible && !player.Paused && !player.Title.Visible)
            {
                Helmet.Draw(player,panel);
                if ((Helmet.Powered && Helmet.Clock < VisorDisplay.Duration) || Time.unscaledTime >= manualUntil) return;
            }
            label ??= new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleLeft };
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
            if (player.Paused)
            {
                Fill(new(0,0,w,h),new Color(.02f,.04f,.06f,.25f));
                Fill(new(0,0,483,h),ink);
                Type(new(50,78,370,30),"T I T A N I U M    M A N      /      0 7",15,amber,true);
                Type(new(49,115,390,66),"North Quay",50,Color.white,true);
                Type(new(51,181,395,32),"PAUSED     /     "+player.BuildId,15,Color.white);
                for(int i=0;i<Count;i++)
                {
                    var r=new Rect(52,229+i*52,376,45);
                    if (r.Contains(Event.current.mousePosition) && Event.current.type==EventType.MouseMove) Selection=i;
                    bool on=i==Selection;
                    Fill(r,on ? amber : new Color(1,1,1,.055f));
                    string text=i switch{0=>"Resume",1=>player.FirstPerson?"Switch to third person":"Switch to first person",2=>"Return to start",3=>"Main menu",4=>"Settings",5=>"Quit game",_=>player.Updater.Busy?"Updating…":"Update & restart"};
                    Type(new(r.x+19,r.y,342,r.height),text,20,on?Color.black:Color.white,on);
                    if(GUI.Button(r,GUIContent.none,GUIStyle.none)) Activate(i);
                }
                PaintPanel(w-376,pad);
                if (!pad) Type(new(51,h-112,390,27),"F11    Toggle fullscreen",15,amber);
                Type(new(51,h-80,390,30),pad?"D-pad   Select       A   Confirm       B   Back":"↑ ↓   Select      Enter   Confirm      Esc   Back",15,Color.white);
            }
            else if (player.Gantry.Active || player.Gantry.Blocked)
            {
                var bay=player.Gantry;
                float x=(w-516)*.5f;
                Fill(new(x,h-82,516,48),ink);
                Fill(new(x,h-36,516*bay.Progress,3),amber);
                if (bay.Blocked) Type(new(x+20,h-82,490,48),"Reach the quay floor, then request the MK3 again.",17,amber,true);
                else
                {
                    Type(new(x+18,h-82,276,48),"IRON LEGACY   /   "+bay.Label,16,amber,true);
                    string hint=bay.OnPad?(pad?"A   Skip       ":"Space   Skip       "):"";
                    Type(new(x+294,h-82,222,48),hint+(player.Rig.Outfit.Equipped?"":pad?"X   Cancel":"T   Cancel"),16,Color.white);
                }
                GUI.matrix=Matrix4x4.identity;
                return;
            }
            else if (Time.unscaledTime<helpUntil)
            {
                Fill(new(34,34,235,48),ink);
                Fill(new(34,34,5,48),amber);
                Type(new(52,34,220,48),"07    /    NORTH QUAY",18,Color.white,true);
            }
            if (player.Paused || Time.unscaledTime<helpUntil)
            {
                float x=player.Paused ? 512 : player.Rig.Outfit.Equipped ? 34 : 96;
                string text=pad?"LS  Move     RS  Look     RT / L3  Run     A  Jump     Y  View     Menu  Pause":
                    "WASD  Move    Mouse  Look    Shift  Run    Space  Jump    V  View    Esc  Pause";
                Fill(new(x,h-76,704,42),ink);
                Type(new(x+15,h-76,685,42),text,15,Color.white,true);
            }
            if (!player.Paused && Time.unscaledTime < Mathf.Max(helpUntil,finishUntil))
            {
                var suit = player.Rig.Outfit;
                string action = (pad?"X":"T")+(suit.Equipped?"   Remove armour":"   Equip armour");
                if (suit.Equipped) action += (pad?"      D-pad →   Shell   ":"      C   Shell   ")+Armour.Palette[suit.Shell].Name+
                    (pad?"      D-pad ←   Trim   ":"      G   Trim   ")+Armour.Palette[suit.Trim].Name;
                float y = Time.unscaledTime<helpUntil ? h-120 : h-76;
                if (suit.Equipped) action += pad?"      RB   Visor      B   Flight":"      H   Visor      F   Flight";
                if (suit.Equipped && player.FirstPerson) action += pad?"      D-pad ↓   HUD":"      F2   HUD";
                float x=suit.Equipped ? 34 : 96;
                Fill(new(x,y,suit.Equipped?790:176,42),ink);
                Type(new(x+15,y,764,42),action,15,amber,true);
            }
            if (!player.Paused)
            {
                if(!player.Rig.Outfit.Equipped) heart.Draw(new Rect(30,h-81,52,52),player.Health.Value);
            }
            if (player.Notice!=null)
            {
                Rect r=new(w-485,30,452,51);
                Fill(r,amber);
                Type(new(r.x+14,r.y,428,51),player.Notice+(player.Paused?"":"   (pause)"),15,Color.black,true);
                if (player.Paused && GUI.Button(r,GUIContent.none,GUIStyle.none)) player.Updater.Install();
            }
            GUI.matrix=Matrix4x4.identity;
        }
    }
}
