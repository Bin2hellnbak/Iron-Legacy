using UnityEngine;
using UnityEngine.InputSystem;

namespace Titanium.Harbor
{
    // Both menus enter the same modal. Input stays here until Back so that
    // changing a setting cannot also change armour paint or unpause the game.
    internal sealed class SettingsMenu
    {
        readonly HarborWalk player;
        readonly DisplayOptions display;
        public bool Visible { get; private set; }
        public int Selection { get; private set; }
        const int Rows = 8;
        float nextStick;
        Vector2 pointer;
        GUIStyle label;
        static readonly Color Gold = new Color32(255,188,64,255);
        static readonly Color Ink = new Color32(9,19,26,255);
        static readonly Color Soft = new Color32(192,209,220,255);
        static readonly string[] Names = {"Window mode","Resolution","VSync","Your mic","Hear friend","Hear myself"};

        public SettingsMenu(HarborWalk player,DisplayOptions display)
        {
            this.player=player;
            this.display=display;
        }

        public void Open()
        {
            Visible=true;
            Selection=0;
            pointer=Mouse.current?.position.ReadValue() ?? Vector2.zero;
            nextStick=Time.unscaledTime+.22f;
        }

        void Change(int row,int direction)
        {
            switch (row)
            {
                case 0: display.ToggleWindow(); break;
                case 1: display.Cycle(direction); break;
                case 2: display.ToggleSync(); break;
                case 3: player.Crew.Voice.Change(direction); break;
                case 4: player.Crew.Voice.ToggleHear(); break;
                case 5: player.Crew.Voice.ToggleSelf(); break;
                case 6:
                    if (player.Notice!=null) player.Updater?.Install();
                    else player.Updater?.Retry();
                    break;
                case 7: Visible=false; break;
            }
        }

        public void Navigate(Keyboard keys,Gamepad pad)
        {
            if (keys?.escapeKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true ||
                pad?.startButton.wasPressedThisFrame==true) { Visible=false; return; }

            var stick=pad?.leftStick.ReadValue() ?? Vector2.zero;
            bool repeat=Time.unscaledTime>=nextStick;
            int step=0, adjust=0;
            if (keys?.downArrowKey.wasPressedThisFrame==true || keys?.sKey.wasPressedThisFrame==true ||
                pad?.dpad.down.wasPressedThisFrame==true || (repeat && stick.y<-.65f)) step=1;
            if (keys?.upArrowKey.wasPressedThisFrame==true || keys?.wKey.wasPressedThisFrame==true ||
                pad?.dpad.up.wasPressedThisFrame==true || (repeat && stick.y>.65f)) step=-1;
            if (keys?.rightArrowKey.wasPressedThisFrame==true || keys?.dKey.wasPressedThisFrame==true ||
                pad?.dpad.right.wasPressedThisFrame==true || (repeat && stick.x>.65f)) adjust=1;
            if (keys?.leftArrowKey.wasPressedThisFrame==true || keys?.aKey.wasPressedThisFrame==true ||
                pad?.dpad.left.wasPressedThisFrame==true || (repeat && stick.x<-.65f)) adjust=-1;
            if (step!=0 || adjust!=0) nextStick=Time.unscaledTime+.25f;
            if (step!=0) Selection=(Selection+step+Rows)%Rows;
            else if (keys?.enterKey.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true)
                Change(Selection,1);
            else if (adjust!=0 && Selection<Names.Length) Change(Selection,adjust);
        }

        static void Fill(Rect r,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        void Text(Rect r,string text,int size,Color color,bool bold=false,bool center=false)
        {
            label.alignment=center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            label.fontSize=size;
            label.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            label.normal.textColor=color;
            GUI.Label(r,text,label);
        }

        public void Draw(float w,float h)
        {
            label ??=new GUIStyle(GUI.skin.label){padding=new RectOffset(),wordWrap=false};
            float x=w*.067f, y=(h-720)*.5f;
            const float width=534;
            var update=player.Updater;
            bool pending=update?.Busy==true || update?.Checking==true;
            var mouse=Mouse.current?.position.ReadValue() ?? Vector2.zero;
            bool moved=(mouse-pointer).sqrMagnitude>1;
            pointer=mouse;
            Fill(new(0,0,w,h),new Color(.012f,.027f,.045f,.39f));
            Fill(new(0,0,x+width+48,h),new Color(.026f,.061f,.086f,.956f));
            Text(new(x,y+48,width,28),"I R O N    L E G A C Y      /      S E T T I N G S",14,Gold,true);
            Text(new(x-2,y+77,width,58),"Display & chat",42,Color.white,true);
            Text(new(x,y+137,width,24),"DISPLAY",14,Gold,true);
            var voice=player.Crew.Voice;
            Text(new(x,y+300,width,24),"VOICE    /    SOLO + MULTIPLAYER",14,Gold,true);
            Text(new(x+333,y+300,201,24),voice.SaveFailed ? "UNSAVED" : "SAVED ON THIS PC",13,Soft,true,true);
            string hint=voice.SaveFailed ? "Couldn’t save. Previous mic choices may return on restart." :
                voice.Mode==0 ? "Use Your mic to animate your lips. Use headphones for playback." :
                voice.HearSelf ? "Use headphones. Nearby players can hear you in multiplayer." :
                "Voice is local in solo play and shared with nearby players.";
            Text(new(x,y+469,width,26),hint,15,voice.SaveFailed ? Gold : Soft);

            int clicked=-1, direction=1;
            for (int row=0;row<Rows;row++)
            {
                float top=y+(row<3 ? 162+row*47 : row<Names.Length ? 326+(row-3)*48 : row==6 ? 498 : 583);
                Rect r=new(x,top,width,42);
                bool over=r.Contains(Event.current.mousePosition);
                if (over && moved) Selection=row;
                bool selected=row==Selection, disabled=row==6 && pending;
                bool press=over && !disabled && Mouse.current?.leftButton.isPressed==true;
                Color ink=disabled ? Soft : selected ? Ink : Color.white;
                Fill(r,press ? Color.white : selected && !disabled ? Gold : new Color(1,1,1,over?.14f:.075f));
                Fill(new(x-8,top,3,42),selected ? Gold : new Color(1,1,1,.17f));
                string name=row<Names.Length ? Names[row] : row==7 ? "Back" :
                    update?.Busy==true ? "Updating…" : update?.Checking==true ? "Checking for updates…" :
                    player.Notice==null ? "Check for updates" : "Update & restart";
                Text(new(x+18,top,290,42),name,20,ink,true);
                if (row<Names.Length)
                {
                    string value=row==0 ? (display.Fullscreen ? "Fullscreen" : "Windowed") :
                        row==1 ? display.Resolution : row==2 ? (display.Sync ? "On" : "Off") :
                        row==3 ? voice.Choice : (row==4 ? voice.Hear : voice.HearSelf) ? "On" : "Off";
                    Text(new(x+230,top,46,42),"‹",29,ink,true,true);
                    Text(new(x+276,top,212,42),value,18,ink,true,true);
                    Text(new(x+488,top,46,42),"›",29,ink,true,true);
                }
                if (GUI.Button(r,GUIContent.none,GUIStyle.none) && !disabled)
                {
                    clicked=Selection=row;
                    float local=Event.current.mousePosition.x-x;
                    direction=local>=230 && local<276 ? -1 : 1;
                }
            }
            Text(new(x,y+548,width,30),player.Notice ?? update?.Status ?? "",15,Soft);
            Fill(new(x,y+640,width,1),new Color(1,1,1,.19f));
            Text(new(x,y+653,width,32),player.UsingPad ?
                "D-pad   Select / change       A   Confirm       B   Back" :
                "↑ ↓   Select      ← →   Change      Enter   Confirm      Esc   Back",15,Soft);
            player.Assistant.Settings(w,h);
            if (clicked>=0) Change(clicked,direction);
        }
    }
}
