using UnityEngine;

namespace Titanium.Harbor
{
    // Render the outline once. Clip a second, fixed-size heart from the bottom
    // so the fill line stays level and the empty container never changes size.
    internal sealed class HealthHeart
    {
        Texture2D outline, fill;
        const int Size=192;

        static float Distance(float x,float y)
        {
            x=Mathf.Abs(x);
            if(x+y>1) return new Vector2(x-.25f,y-.75f).magnitude-.3535534f;
            return (x-y)*.7071068f;
        }

        static Texture2D Make(Color32[] pixels)
        {
            var texture=new Texture2D(Size,Size,TextureFormat.RGBA32,true)
                {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        void Prepare()
        {
            var frame=new Color32[Size*Size];
            var inside=new Color32[Size*Size];
            for(int i=0;i<frame.Length;i++)
            {
                float x=((i%Size+.5f)/Size-.5f)*1.4f;
                float y=((i/Size+.5f)/Size-.5f)*1.4f+.55f;
                float d=Distance(x,y);
                Color edge=Color.Lerp(Color.white,new Color(.014f,.027f,.038f,.83f),
                    Mathf.Clamp01((Mathf.Abs(d+.018f)-.029f)*150+.5f));
                edge.a*=Mathf.Clamp01((.05f-d)*150);
                frame[i]=edge;
                inside[i]=new Color(1,1,1,Mathf.Clamp01((-d-.012f)*150));
            }
            outline=Make(frame);
            fill=Make(inside);
        }

        internal void Draw(Rect rect,int health)
        {
            if(Event.current.type!=EventType.Repaint) return;
            if(!outline) Prepare();
            GUI.DrawTexture(rect,outline);
            if(health<=0) return;
            float level=Mathf.Lerp(.14f,.86f,health/(float)LandingHealth.Maximum);
            rect.y+=rect.height*(1-level);
            rect.height*=level;
            GUI.DrawTextureWithTexCoords(rect,fill,new Rect(0,0,1,level));
        }

        internal void Release()
        {
            if(outline) Object.Destroy(outline);
            if(fill) Object.Destroy(fill);
        }
    }
}
