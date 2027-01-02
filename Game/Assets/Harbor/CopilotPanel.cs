using UnityEngine;

namespace Titanium.Harbor
{
    internal sealed partial class Copilot
    {
        GUIStyle type;
        static readonly Color cyan=new Color32(104,226,245,255);

        static void Bar(Rect r,Color c)
        {
            GUI.color=c;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        void Line(Rect r,string text,int size,Color color)
        {
            type??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,wordWrap=true,richText=false};
            type.fontSize=size;
            type.normal.textColor=color;
            GUI.Label(r,text,type);
        }

        internal string Setting(int i)=>i switch
        {
            0=>mode==0?"Off":mode==1?"Hold "+GameKeys.Name(UnityEngine.InputSystem.Key.K):"Wake word",
            1=>string.IsNullOrWhiteSpace(key)?"Unavailable":fish?"On":"Off",
            2=>preview?"Stop":"Play sample",
            _=>loading?"Checking files…":installed?"Verify files":"Download  •  1.15 GB"
        };

        internal string SettingHint(int i)
        {
            if(i==0)return mode==2?"Say “Jarvis” and wait for Listening. Wake detection uses your microphone in play.":
                mode==1?"Hold "+GameKeys.Name(UnityEngine.InputSystem.Key.K)+" until Listening appears, speak, then release.":
                "Press "+GameKeys.Name(UnityEngine.InputSystem.Key.J)+" in play to type a command or question.";
            if(i==1 || i==2)return string.IsNullOrWhiteSpace(key)?"Set FISH_API_KEY on this PC and restart to enable spoken replies.":
                voiceStatus.Length>0?voiceStatus:"Fish Audio receives reply text when enabled. API charges may apply.";
            return progress.Length>0?progress:"Optional Qwen and llama.cpp download. Built-in commands work without it.";
        }

        internal void SetOption(int i,int direction)
        {
            if(i==0)SelectMode((mode+direction+3)%3);
            if(i==1 && !string.IsNullOrWhiteSpace(key))
            {
                Hush();
                voiceStatus="";
                fish=!fish;
                PlayerPrefs.SetInt("pilot.fish",fish?1:0);
                PlayerPrefs.Save();
            }
            if(i==2)
            {
                if(preview)Hush();
                else if(fish)TestVoice();
                else voiceStatus="Enable Fish Audio to test the selected voice.";
            }
            if(i==3 && !loading && !asking)
            {
                progress="";
                loading=Send("install");
                if(!loading)progress="Helper unavailable.";
            }
        }

        internal void EndPreview(){if(preview)Hush();}

        void SelectMode(int value)
        {
            Capture(false);
            mode=value;
            muted=false;
            PlayerPrefs.SetInt("pilot.mic",mode);
            PlayerPrefs.Save();
        }

        void OnGUI()
        {
            if(!p || p.Testing || p.Title.Visible || p.Settings.Visible || p.Paused && !Typing) return;
            var matrix=GUI.matrix;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float w=Screen.width/scale,h=Screen.height/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            var dark=new Color(.02f,.055f,.085f,.93f);
            if(Typing)
            {
                float x=w*.5f-315;
                Bar(new(x-20,h*.5f-94,670,188),dark);
                Line(new(x,h*.5f-80,630,40),"J A R V I S     /     Enter to send     Esc to close",17,cyan);
                GUI.SetNextControlName("pilot");
                draft=GUI.TextField(new(x,h*.5f-26,630,44),draft,240,new GUIStyle(GUI.skin.textField){fontSize=19});
                GUI.FocusControl("pilot");
                Line(new(x,h*.5f+28,630,48),"Fly me to the marina     /     Mark here     /     Help",17,Color.white);
            }
            else
            {
                if(Guide.Label!=null && !p.Fitting)
                {
                    var v=p.View.WorldToScreenPoint(Guide.Point+Vector3.up);
                    float x=Mathf.Clamp(v.z<0 ? (v.x>Screen.width*.5f ? 0 : w) : v.x/scale,100,w-100);
                    float y=Mathf.Clamp(v.z<0 ? h*.5f : h-v.y/scale,85,h-150);
                    float distance=Vector3.Distance(p.transform.position,Guide.Point);
                    Bar(new(x-91,y-34,182,32),dark);
                    Bar(new(x-5,y,10,4),cyan);
                    Line(new(x-86,y-34,176,32),$"{Guide.Label}   {distance:0} m",16,cyan);
                }
                bool visible=Time.unscaledTime<until && Reply!=null;
                bool speaking=speaker.isPlaying;
                if(visible || Prompt || Guide.Active || asking || pending!=null || speaking)
                {
                    float x=w*.5f-300;
                    string state=Guide.Active ? "AUTO   /   "+Guide.Label : "J A R V I S";
                    state+=Prompt ? ready ? (heard && mode==1 ? GameKeys.Prompt("     /     Heard you - release K") : "     /     Listening") :
                        "     /     Mic starting" : speaking ? "     /     Speaking" : pending!=null ? "     /     Preparing voice..." : GameKeys.Prompt("     /     J  Type");
                    float height=visible?Mathf.Clamp(52+Mathf.Ceil(Reply.Length/60f)*21,84,236):36;
                    float top=p.Crew.Notice==null?32:82;
                    Bar(new(x-14,top,628,height),dark);
                    Bar(new(x-14,top,3,height),cyan);
                    Line(new(x,top+1,600,34),state,15,cyan);
                    if(Prompt && ready)
                    {
                        Bar(new(x+468,top+14,120,8),new Color(1,1,1,.17f));
                        Bar(new(x+468,top+14,120*Mathf.Clamp01(level/100f),8),cyan);
                    }
                    if(visible) Line(new(x,top+33,600,height-34),Reply,17,Color.white);
                }
            }
            GUI.matrix=matrix;
        }
    }
}
