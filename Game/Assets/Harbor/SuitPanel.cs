using UnityEngine;

namespace Titanium.Harbor
{
    // Only the silhouette carries part integrity. The neighbouring percentage is charge.
    internal sealed class SuitPanel
    {
        static readonly Color cool=new(.60f,.85f,.96f);
        static readonly Color gold=new(1,.66f,.23f), red=new(1,.29f,.16f);
        readonly int[] last=new int[18];
        Texture2D figure;
        internal const int W=120,H=264;
        byte[] projection;
        readonly Color32[] pixels=new Color32[W*H];

        static Color Tint(int value) => value<=35 ? red : value<100 ? gold : cool;

        void UpdateMap(SuitHealth health)
        {
            bool changed=!figure;
            if(!figure)
            {
                projection=Resources.Load<TextAsset>("Harbor/ArmourReadout").bytes;
                figure=new Texture2D(W,H,TextureFormat.RGBA32,true)
                    {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            }
            for(int i=0;i<last.Length;i++)
            {
                int value=health[(Plate)i];
                if(last[i]!=value) changed=true;
                last[i]=value;
            }
            if(!changed) return;
            for(int i=0;i<pixels.Length;i++)
            {
                int part=projection[i*2]-1;
                if(part<0) continue;
                float shade=projection[i*2+1]/255f;
                Color tint=Tint(last[part])*(.11f+shade*1.13f);
                tint.a=.94f;
                pixels[i]=tint;
            }
            figure.SetPixels32(pixels);
            figure.Apply();
        }

        internal void Release() { if(figure) Object.Destroy(figure); }

        internal void Draw(SuitHealth health,float h,float opacity,float slide)
        {
            if(opacity<=.01f || Event.current.type!=EventType.Repaint) return;
            UpdateMap(health);
            var original=GUI.color;
            float x=103+slide,y=Mathf.Round(h*.5f)-20;
            GUI.color=new Color(1,1,1,opacity);
            GUI.DrawTexture(new Rect(x-32,y-70,64,141),figure);
            GUI.color=original;
        }
    }
}
