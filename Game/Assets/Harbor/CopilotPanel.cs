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

        public void Settings(float w,float h)
        {
            float x=w*.067f+620,y=(h-720)*.5f;
            Bar(new(x-28,y+28,546,660),new Color(.026f,.061f,.086f,.96f));
            Bar(new(x-28,y+28,546,3),cyan);
            Line(new(x,y+48,470,28),"J A R V I S     /     C O P I L O T",15,cyan);
            Line(new(x,y+84,480,48),"Voice & navigation",32,Color.white);
            Line(new(x,y+143,480,32),"MICROPHONE     /     WINDOWS ENGLISH SPEECH",14,cyan);
            bool Option(float left,float top,float width,string name,bool on)
            {
                var r=new Rect(x+left,y+top,width,44);
                Bar(r,on ? cyan : new Color(1,1,1,r.Contains(Event.current.mousePosition)?.19f:.09f));
                Line(new(r.x+10,r.y,width-10,44),name,16,on?Color.black:Color.white);
                return GUI.Button(r,GUIContent.none,GUIStyle.none);
            }
            if(Option(0,182,90,"Off",mode==0)) SelectMode(0);
            if(Option(100,182,190,"Hold B to talk",mode==1)) SelectMode(1);
            if(Option(300,182,190,"Wake word",mode==2)) SelectMode(2);
            Line(new(x,y+232,490,54),mode==2?"Say “Jarvis”, then speak when Listening appears. Local wake detection uses your mic in play.":
                mode==1?"Hold B, wait for Listening, speak and release.":"Press J in the city to type a command or question.",16,Color.white);

            Line(new(x,y+298,490,24),"SPOKEN REPLIES     /     OPTIONAL",14,cyan);
            if(Option(0,333,307,fish?"Fish Audio    /    On":"Fish Audio    /    Off",fish) && !string.IsNullOrWhiteSpace(key))
            {
                Hush();
                voiceStatus="";
                fish=!fish;
                PlayerPrefs.SetInt("pilot.fish",fish?1:0);
                PlayerPrefs.Save();
            }
            if(Option(317,333,173,preview?"Cancel test":"Test voice",preview))
            {
                if(preview) Hush();
                else if(fish) TestVoice();
                else voiceStatus="Turn on Fish Audio to test the selected voice.";
            }
            Line(new(x,y+383,490,50),string.IsNullOrWhiteSpace(key) ?
                "Set FISH_API_KEY on this PC and restart to enable voice." :
                voiceStatus.Length>0 ? voiceStatus :
                "When on, reply text goes to Fish Audio. Jarvis processes speech locally. API charges may apply.",16,Color.white);

            Line(new(x,y+449,490,24),"GENERAL QUESTIONS     /     LOCAL AI",14,cyan);
            if(Option(0,480,490,loading?"Checking files...  "+progress:installed?"Installed    /    Verify or repair":"Download Qwen + llama.cpp    /    1.15 GB",false)
                && !loading && !asking)
            {
                progress="";
                loading=Send("install");
                if(!loading) progress="Helper unavailable.";
            }
            Line(new(x,y+528,490,55),!loading && progress.Length>0 ? progress :
                "Commands work without a download. AI answers can be wrong.",16,Color.white);
            Bar(new(x,y+599,490,1),cyan);
            Line(new(x,y+611,490,52),"Try   Jarvis, fly me to the nearest pad\nSay stop or use movement controls to take over.",16,Color.white);
        }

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
                    state+=Prompt ? ready ? (heard && mode==1 ? "     /     Heard you - release B" : "     /     Listening") :
                        "     /     Mic starting" : speaking ? "     /     Speaking" : pending!=null ? "     /     Preparing voice..." : "     /     J  Type";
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
