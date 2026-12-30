using UnityEngine;
using UnityEngine.InputSystem;

namespace Titanium.Harbor
{
    public sealed class HarborMenu : MonoBehaviour
    {
        public int Selection { get; set; }
        HarborWalk player;
        GUIStyle label;
        float helpUntil, nextNavigation;
        readonly Color ink = new(.032f,.062f,.078f,.89f);
        readonly Color amber = new(1,.735f,.22f,1);

        void Awake() { player = GetComponent<HarborWalk>(); Hints(); }
        public void Hints() => helpUntil=Time.unscaledTime+10;

        int Count => player.Notice == null ? 4 : 5;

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
            if (choice==3) Application.Quit();
            if (choice==4) player.Updater.Install();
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

        void OnGUI()
        {
            if (player.Testing) return;
            label ??= new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleLeft };
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float h=Screen.height/scale,w=Screen.width/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            bool pad=player.UsingPad;
            if (player.Paused)
            {
                Fill(new(0,0,w,h),new Color(.02f,.04f,.06f,.25f));
                Fill(new(0,0,483,h),ink);
                Type(new(50,78,370,30),"T I T A N I U M    M A N      /      0 7",15,amber,true);
                Type(new(49,115,390,66),"North Quay",50,Color.white,true);
                Type(new(51,181,395,32),"PAUSED     /     "+player.BuildId,15,Color.white);
                for(int i=0;i<Count;i++)
                {
                    var r=new Rect(52,262+i*61,376,52);
                    if (r.Contains(Event.current.mousePosition) && Event.current.type==EventType.MouseMove) Selection=i;
                    bool on=i==Selection;
                    Fill(r,on ? amber : new Color(1,1,1,.055f));
                    string text=i switch{0=>"Resume",1=>player.FirstPerson?"Switch to third person":"Switch to first person",2=>"Return to start",3=>"Quit game",_=>player.Updater.Busy?"Updating…":"Update & restart"};
                    Type(new(r.x+19,r.y,342,r.height),text,20,on?Color.black:Color.white,on);
                    if(GUI.Button(r,GUIContent.none,GUIStyle.none)) Activate(i);
                }
                Type(new(51,h-80,390,30),pad?"D-pad   Select       A   Confirm       B   Back":"↑ ↓   Select      Enter   Confirm      Esc   Back",15,Color.white);
            }
            else if (Time.unscaledTime<helpUntil)
            {
                Fill(new(34,34,235,48),ink);
                Fill(new(34,34,5,48),amber);
                Type(new(52,34,220,48),"07    /    NORTH QUAY",18,Color.white,true);
            }
            if (player.Paused || Time.unscaledTime<helpUntil)
            {
                float x=player.Paused?512:34;
                string text=pad?"LS  Move     RS  Look     RT / L3  Run     A  Jump     Y  View     Menu  Pause":
                    "WASD  Move    Mouse  Look    Shift  Run    Space  Jump    V  View    Esc  Pause";
                Fill(new(x,h-76,704,42),ink);
                Type(new(x+15,h-76,685,42),text,15,Color.white,true);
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
