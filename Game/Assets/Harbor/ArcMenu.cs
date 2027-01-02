using UnityEngine;
using UnityEngine.InputSystem;

namespace Titanium.Harbor
{
    // Artwork rendered from the game's own MK3. All dimensions use the menu's
    // existing 1280 x 720 reference canvas, independent of the helmet renderer.
    internal static class ArcMenu
    {
        public static readonly Color Cyan = new Color32(103,224,250,255);
        static readonly Color Deep = new Color32(3,31,47,255);
        static readonly Color Pale = new Color32(206,234,246,255);
        static Texture2D title, grid, keys, symbols, suit, ring;
        static GUIStyle caption;

        internal enum Icon { Play, Controls, Settings, Crew, Power, Update, Back, Location, Camera, Call }

        static Texture2D Load(ref Texture2D texture, string name)
        {
            if (!texture) texture=Resources.Load<Texture2D>("Harbor/"+name);
            return texture;
        }

        public static bool Ready =>
            Load(ref title,"ArcTitle") && Load(ref grid,"ArcGrid") &&
            Load(ref keys,"ArcKeys") && Load(ref symbols,"ArcSymbols") &&
            Load(ref suit,"ArcSuit") && Load(ref ring,"ArcRing");

        public static void Background(float width,float height,bool home=false)
        {
            GUI.color=new Color32(2,10,17,255);
            GUI.DrawTexture(new Rect(0,0,width,height),Texture2D.whiteTexture);
            GUI.color=Color.white;
            var art=home ? Load(ref title,"ArcTitle") : Load(ref grid,"ArcGrid");
            GUI.DrawTexture(new Rect((width-1280)*.5f,(height-720)*.5f,1280,720),art);
            if (home) Orbit(new Vector2(width*.5f+216,height*.5f-24.8f),610);
        }

        public static void Armour(Vector2 center,float size)
        {
            GUI.DrawTexture(new Rect(center.x-size/2,center.y-size/2,size,size),Load(ref suit,"ArcSuit"));
            Orbit(center,size*.894f);
        }

        static void Orbit(Vector2 center,float size)
        {
            if(Event.current.type!=EventType.Repaint) return;
            var matrix=GUI.matrix;
            // Compose in menu coordinates so DPI and widescreen offsets rotate
            // neither the pivot nor the rest of the canvas.
            GUI.matrix=matrix*Matrix4x4.TRS(center,Quaternion.Euler(0,0,Time.unscaledTime*5f),Vector3.one)
                *Matrix4x4.Translate(-center);
            GUI.DrawTexture(new Rect(center.x-size/2,center.y-size/2,size,size),Load(ref ring,"ArcRing"));
            GUI.matrix=matrix;
        }

        // Slice the two end caps independently. The circular icon and arrow
        // must retain their proportions on wide rows and small options alike.
        static void Plate(Rect r,int state,float alpha,bool plain=false)
        {
            float scale=r.height/64f;
            float left=66*scale, right=(plain?25:72)*scale;
            var atlas=Load(ref keys,"ArcKeys");
            var previous=GUI.color;
            GUI.color=new Color(1,1,1,alpha);
            void Piece(float x,float width,float start,float length)
            {
                GUI.DrawTextureWithTexCoords(new Rect(r.x+x,r.y,width,r.height),atlas,
                    new Rect((9+start)/512f,(168-80*state)/240f,length/512f,64/240f));
            }
            Piece(0,left,0,66);
            Piece(left,r.width-left-right,66,352);
            Piece(r.width-right,right,plain?465:418,plain?25:72);
            GUI.color=previous;
        }

        public static Color Surface(Rect r,bool selected,Icon icon,bool enabled=true,
            float emphasis=-1,bool plain=false)
        {
            bool over=enabled && r.Contains(Event.current.mousePosition);
            bool down=over && Mouse.current?.leftButton.isPressed==true;
            float fade=emphasis<0 ? (selected || over ? 1:0) : emphasis;
            if (!enabled) fade=0;
            if (Event.current.type==EventType.Repaint)
            {
                if (down) Plate(r,2,1,plain);
                else
                {
                    if (fade<1) Plate(r,0,enabled?1:.44f,plain);
                    if (fade>0) Plate(r,1,fade,plain);
                }
                var previous=GUI.color;
                GUI.color=enabled ? Color.Lerp(Cyan,Color.white,fade) : Color.gray;
                float d=r.height*.57f;
                GUI.DrawTextureWithTexCoords(new Rect(r.x+(r.height-d)/2,r.center.y-d/2,d,d),
                    Load(ref symbols,"ArcSymbols"),new Rect((int)icon*.1f,0,.1f,1));
                GUI.color=previous;
            }
            return down ? Deep : !enabled ? new Color32(153,179,189,255) : Color.Lerp(Pale,Color.white,fade);
        }

        public static bool Button(Rect r,string title,Icon icon,bool selected=false,
            int size=17,float emphasis=-1,bool enabled=true)
        {
            bool compact=r.width<r.height*5;
            var ink=Surface(r,selected,icon,enabled,emphasis,compact);
            caption??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,
                fontStyle=FontStyle.Bold,padding=new RectOffset(),wordWrap=false,richText=false};
            var label=new GUIContent(title.ToUpperInvariant());
            caption.normal.textColor=ink;
            caption.fontSize=size;
            var area=new Rect(r.x+1.24f*r.height,r.y,r.width-(compact?1.63f:2.41f)*r.height,r.height);
            if (Event.current.type==EventType.Repaint)
            {
                float width=caption.CalcSize(label).x;
                if (width>area.width)
                    caption.fontSize=Mathf.Max(11,Mathf.FloorToInt(size*area.width/width));
                GUI.Label(area,label,caption);
            }
            return GUI.Button(r,GUIContent.none,GUIStyle.none) && enabled;
        }
    }
}
