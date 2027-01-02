using UnityEngine;

namespace Titanium.Harbor
{
    // Driven once per frame, independently of the number of IMGUI events.
    internal sealed class VisorDisplay
    {
        internal const float Duration = 1.46f;
        internal float Clock { get; private set; }
        internal bool Visible { get; private set; }
        internal float Shutdown { get; private set; }
        internal bool Powered { get; private set; }
        internal float Charge => (float)charge;
        internal string PowerLabel { get; private set; } = "PWR  100.0%";
        // One session starts full. Depletion only turns off the display.
        const float Fizzle = .185f;
        double charge = 1; // double keeps the small drain at high frame rates
        int tenths = 1000;
        bool disabled, inside;
        float Opacity => 1 - Ramp(.14f,1,Shutdown);
        readonly HelmetInterior interior = new();
        readonly TerrainPulse pulse=new();
        int rangeValue=-1;
        string rangeLabel;
        Material glass;
        GUIStyle text;
        readonly GUIContent caption = new();
        static readonly string[] points = { "N","NE","E","SE","S","SW","W","NW" };
        int speedValue=-1, heightValue=int.MinValue, bearingValue=-1;
        string speedLabel, heightLabel, bearingLabel;

        internal void Toggle() => disabled = !disabled;

        internal void Advance(bool equipped, bool first, bool menu, bool paused,
            bool opening, float travel, float dt, bool flying=false)
        {
            dt=Mathf.Max(0,dt);
            Visible=inside=false;
            if (menu)
            {
                disabled=Powered=false;
                Clock=Shutdown=0;
                return;
            }
            if (paused) return;
            charge=System.Math.Clamp(charge+dt*(equipped ? (flying ? -2d : -1d) : 12d)/86400d,0,1);
            int level=(int)System.Math.Ceiling(charge*1000);
            if (level!=tenths)
            {
                tenths=level;
                PowerLabel="PWR  "+(level/10)+"."+(level%10)+"%";
            }
            if (!equipped || opening) disabled=false;
            inside=equipped && first && travel<1;
            bool requested=equipped && !opening && travel==0 && !disabled && charge>0;
            if (!requested)
            {
                // Only decay the last visible frame. An external camera or menu
                // never inherits fragments from an earlier point of view.
                if (first && Clock>.05f && (Powered || Shutdown>0))
                {
                    Shutdown=Mathf.Max(Shutdown+dt/Fizzle,opening ? travel*.79f/Fizzle : 0);
                    if (Shutdown>=1) Clock=Shutdown=0;
                }
                else Clock=Shutdown=0;
                Powered=false;
                Visible=inside || Shutdown>0;
                return;
            }
            // Closing the plate outside the helmet completes the boot
            // off camera. Changing viewpoint must never restart it.
            if (!first)
            {
                Powered=true;
                Shutdown=0;
                Clock=Duration;
                return;
            }
            Visible=true;
            Clock=Powered ? Mathf.Min(Duration,Clock+dt) : 0;
            Shutdown=0;
            Powered=true;
        }

        internal void Pose(HarborWalk player)
        {
            // A view change hides the projection but does not re-arm its sweep.
            pulse.Advance(Powered && Clock>=Duration,player.Paused?0:Time.deltaTime);
            pulse.Draw(player,Visible && !player.Paused);
            // During shutdown the real surface is uncovered under the failing image.
            float inView=1-Ramp(.66f,.98f,player.Rig.Visor.Travel);
            interior.Pose(player,inside,Powered ? Clock : 0,inView*(Shutdown>0 ? 1-Opacity : 1));
        }

        static float Ramp(float start,float end,float t) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

        public void Release()
        {
            pulse.Release();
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
            text.normal.textColor=new Color(.003f,.014f,.026f,opacity);
            GUI.Label(shadow,caption,text);
            text.normal.textColor=new Color(.82f,.922f,.98f,opacity);
            GUI.Label(rect,caption,text);
        }

        internal void Draw(HarborWalk player,SuitPanel panel)
        {
            if (!Visible || Clock<=.05f || Event.current.type != EventType.Repaint) return;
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
            float jitter=Shutdown>0 ? Mathf.Sin(Mathf.Floor(Shutdown*16)*17)*Shutdown*17 : 0;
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
            glass.SetVector("_Rails",new Vector4(top,bottom,Shutdown,Opacity));
            glass.SetVector("_Data",new Vector4(speed,heightAboveQuay,player.Yaw,player.Flying?1:0));
            glass.SetVector("_Optics",interior.Optics);
            glass.SetFloat("_Charge",Charge);
            Graphics.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,glass);
            if(t<.25f)return;
            float reveal=Ramp(.98f,Duration,t);
            var previous=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            panel.Draw(player.Falls.Suit,height,Opacity*reveal,jitter-28*(1-reveal));
            GUI.matrix=previous;
            left.x+=jitter; right.x-=jitter; center.x+=jitter*.6f;
            float boot=Ramp(.25f,.43f,t)*(1-Ramp(.78f,1.1f,t))*Opacity;
            Label(center*scale-Vector2.up*7*scale,"T I T A N I U M",14*scale,boot,true);
            Label(center*scale+Vector2.up*15*scale,t<.71f?"OS   /   BOOT":"OS   /   ONLINE",12*scale,boot);
            float l=Opacity*Ramp(.43f,.6f,t),r=Opacity*Ramp(.49f,.66f,t);
            Label((left-Vector2.up*5)*scale,speedLabel,32*scale,l);
            Label((left+Vector2.up*30)*scale,"K M / H",12*scale,l);
            Label((right-Vector2.up*5)*scale,heightLabel,32*scale,r);
            Label((right+Vector2.up*30)*scale,"ALT   /   M",12*scale,r);
            Label(new Vector2(center.x,top)*scale,bearingLabel,16*scale,Opacity*Ramp(.38f,.53f,t));
            Label(new Vector2(center.x,bottom-32)*scale,PowerLabel,13*scale,Opacity*Ramp(.92f,1.24f,t),true);
            string mode=player.Flying?"F L I G H T":player.Body.isGrounded?"G R O U N D":"A I R";
            Label(new Vector2(center.x,bottom)*scale,mode,12*scale,Opacity*Ramp(.56f,.72f,t));
            if(pulse.Active)
            {
                int distance=Mathf.Clamp(Mathf.RoundToInt(pulse.Radius),0,(int)TerrainPulse.Range);
                if(distance!=rangeValue)
                {
                    rangeValue=distance;
                    rangeLabel="TERRAIN    /    "+distance.ToString("000")+" M";
                }
                Label(new Vector2(center.x,top+41)*scale,rangeLabel,13*scale,Opacity,true);
            }
        }
    }
}
