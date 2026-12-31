using UnityEngine;

namespace Titanium.Harbor
{
    internal sealed class HealthHeart
    {
        // hud-05.svg, expanded M/L/H/V path, closed and stroked at 10 units.
        // Keep SVG coordinates (Y down) until writing the Unity texture.
        const int Size=256;
        const int StrokeRadius=5, Inset=StrokeRadius+5;
        const int Top=32+Inset, Bottom=224-Inset;
        static readonly Vector2[] Path={
            new(16,68), new(52,32), new(96,32), new(114,50),
            new(142,50), new(160,32), new(204,32), new(240,68),
            new(240,120), new(140,224), new(116,224), new(16,120)
        };

        static readonly Color Backing=new(.018f,.036f,.052f,.91f);
        Texture2D icon;
        int last=-1;
        Color32[] pixels;
        byte[] interior;

        // Distance to finite segments gives the source's round joins.
        // A ray crossing test excludes the notch between the two lobes.
        internal static float Distance(Vector2 p)
        {
            float nearest=float.MaxValue;
            bool inside=false;
            Vector2 a=Path[^1];
            foreach(var b in Path)
            {
                var line=b-a;
                var offset=p-a;
                float t=Mathf.Clamp01(Vector2.Dot(offset,line)/line.sqrMagnitude);
                nearest=Mathf.Min(nearest,(offset-t*line).sqrMagnitude);
                if((a.y>p.y)!=(b.y>p.y) && offset.x<line.x*offset.y/line.y) inside=!inside;
                a=b;
            }
            return (inside?-1:1)*Mathf.Sqrt(nearest);
        }

        void Prepare()
        {
            icon=new Texture2D(Size,Size,TextureFormat.RGBA32,true)
                {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            pixels=new Color32[Size*Size];
            interior=new byte[pixels.Length];
            // Both halves are identical. Bake a dark keyline for bright skies.
            for(int y=0;y<Size;y++)
            for(int x=0;x<Size/2;x++)
            {
                float d=Distance(new Vector2(x+.5f,y+.5f));
                float stroke=Mathf.Clamp01(StrokeRadius+.5f-Mathf.Abs(d));
                Color c=Color.Lerp(Backing,Color.white,stroke);
                c.a*=Mathf.Clamp01(StrokeRadius+4.5f-d);
                int row=(Size-1-y)*Size;
                int i=row+x, j=row+Size-1-x;
                pixels[i]=pixels[j]=c;
                interior[i]=interior[j]=(byte)Mathf.RoundToInt(255*Mathf.Clamp01(.5f-Inset-d));
            }
        }

        internal static float Coverage(int y,int health)
        {
            float surface=Mathf.Lerp(Bottom,Top,health/(float)LandingHealth.Maximum);
            return Mathf.Clamp01(y+1-surface);
        }

        internal void Draw(Rect rect,int health)
        {
            if(Event.current.type!=EventType.Repaint) return;
            if(!icon) Prepare();
            if(last!=health)
            {
                // Integrate the fractional row before downsampling. Preserve the
                // first and last percent at small sizes without scaling the path.
                for(int y=Top;y<Bottom;y++)
                {
                    float level=Coverage(y,health)/255;
                    int start=(Size-1-y)*Size;
                    for(int i=start;i<start+Size;i++)
                        if(interior[i]!=0)
                            pixels[i]=Color.Lerp(Backing,Color.white,level*interior[i]);
                }
                icon.SetPixels32(pixels);
                icon.Apply();
                last=health;
            }
            GUI.DrawTexture(rect,icon);
        }

        internal void Release()
        {
            if(icon) Object.Destroy(icon);
            last=-1;
        }
    }
}
