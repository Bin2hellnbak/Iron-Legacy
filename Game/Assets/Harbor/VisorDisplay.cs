using UnityEngine;

namespace Titanium.Harbor
{
    // Driven once per frame, independently of the number of IMGUI events.
    internal sealed class VisorDisplay
    {
        internal const float Duration = 1.46f;
        internal float Clock { get; private set; }
        internal bool Visible { get; private set; }
        internal float Travel { get; private set; }
        internal float Opacity { get; private set; }
        bool started;
        Material glass;
        GUIStyle text;
        readonly GUIContent caption = new();
        static readonly string[] points = { "N","NE","E","SE","S","SW","W","NW" };
        int speedValue=-1, heightValue=int.MinValue, bearingValue=-1;
        string speedLabel, heightLabel, bearingLabel;

        internal void Advance(bool equipped, bool first, bool menu, bool paused,
            bool opening, float travel, float dt)
        {
            Visible = false;
            Travel = travel;
            if (!equipped || menu)
            {
                started = false;
                Clock = 0;
                return;
            }
            if (opening)
            {
                // Keep the current optical image during unlatching. Never put a
                // second opaque plate over an already transparent projection.
                started = false;
                if (Clock>0) Travel=0;
                Opacity = 1 - Ramp(.015f,.23f,travel);
                Visible = first && !paused && Opacity>0;
                return;
            }
            Opacity = 1;
            if (travel>0)
            {
                started = false;
                Clock = 0;
            }
            if (!first || paused) return;
            Visible = true;
            if (travel>0) return;
            if (!started) { Clock = 0; started = true; }
            else Clock = Mathf.Min(Duration, Clock + Mathf.Max(0,dt));
        }

        static float Ramp(float start,float end,float t) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

        public void Release()
        {
            if (glass) Object.Destroy(glass);
        }

        void Label(Vector2 center, string value, float size, float opacity, bool bold=false)
        {
            if (opacity<.01f) return;
            var rect = new Rect(Mathf.Round(center.x-150),Mathf.Round(center.y-size),300,Mathf.Ceil(size*2));
            text.fontSize = Mathf.Max(10,Mathf.RoundToInt(size));
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            caption.text=value;
            var shadow = rect;
            shadow.y+=1;
            text.normal.textColor=new Color(.002f,.032f,.067f,opacity);
            GUI.Label(shadow,caption,text);
            text.normal.textColor=new Color(.72f,.955f,1,opacity);
            GUI.Label(rect,caption,text);
        }

        internal void Draw(HarborWalk player)
        {
            if (!Visible || Event.current.type != EventType.Repaint) return;
            if (!glass)
            {
                var shader=Resources.Load<Shader>("Harbor/VisorGlass");
                if (!shader || !shader.isSupported) return;
                glass=new Material(shader);
            }
            text ??= new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter,
                clipping=TextClipping.Overflow, wordWrap=false, padding=new RectOffset(), richText=false };
            float w=Screen.width,h=Screen.height;
            float scale=Mathf.Min(w/1280f,h/720f);
            float width=w/scale, height=h/scale;
            var center=new Vector2(width,height)*.5f;
            float t=Clock;
            float spread=Ramp(.78f,1.39f,t);
            Vector2 left=Vector2.Lerp(center+new Vector2(-169,0),new Vector2(128,height-121),spread);
            Vector2 right=Vector2.Lerp(center+new Vector2(169,0),new Vector2(width-128,height-121),Ramp(.82f,Duration,t));
            float top=Mathf.Lerp(center.y-122,55,Ramp(.71f,1.28f,t));
            float bottom=Mathf.Lerp(center.y+121,height-51,Ramp(.85f,1.41f,t));
            float speed=player.MeasuredSpeed*3.6f;
            float heightAboveQuay=player.transform.position.y-HarborWalk.Spawn.y;
            int kmh=Mathf.RoundToInt(speed), altitude=Mathf.RoundToInt(heightAboveQuay);
            int yaw=Mathf.RoundToInt(player.Yaw)%360;
            if (speedValue!=kmh) {speedValue=kmh;speedLabel=kmh.ToString("000");}
            if (heightValue!=altitude) {heightValue=altitude;heightLabel=altitude.ToString("000");}
            if (bearingValue!=yaw) {bearingValue=yaw;bearingLabel=points[((yaw+22)/45)%8]+"  "+yaw.ToString("000")+"°";}
            glass.SetVector("_Panel",new Vector4(width,height,scale,t));
            glass.SetVector("_Dials",new Vector4(left.x,left.y,right.x,right.y));
            glass.SetVector("_Rails",new Vector4(top,bottom,Travel,Opacity));
            glass.SetVector("_Data",new Vector4(speed,heightAboveQuay,player.Yaw,player.Flying?1:0));
            Graphics.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,glass);
            if(t<.25f)return;
            float boot=Ramp(.25f,.43f,t)*(1-Ramp(.78f,1.1f,t))*Opacity;
            Label(center*scale-Vector2.up*7*scale,"T I T A N I U M",14*scale,boot,true);
            Label(center*scale+Vector2.up*15*scale,t<.71f?"OS   /   BOOT":"OS   /   ONLINE",12*scale,boot);
            float l=Opacity*Ramp(.43f,.6f,t),r=Opacity*Ramp(.49f,.66f,t);
            Label((left-Vector2.up*5)*scale,speedLabel,30*scale,l,true);
            Label((left+Vector2.up*21)*scale,"KM/H",13*scale,l,true);
            Label((right-Vector2.up*5)*scale,heightLabel,30*scale,r,true);
            Label((right+Vector2.up*21)*scale,"ALT   M",13*scale,r,true);
            Label(new Vector2(center.x,top)*scale,bearingLabel,17*scale,Opacity*Ramp(.38f,.53f,t),true);
            string mode=player.Flying?"F L I G H T":player.Body.isGrounded?"G R O U N D":"A I R";
            Label(new Vector2(center.x,bottom)*scale,mode,14*scale,Opacity*Ramp(.56f,.72f,t),true);
        }
    }
}
