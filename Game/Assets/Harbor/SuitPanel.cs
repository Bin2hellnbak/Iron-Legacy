using UnityEngine;

namespace Titanium.Harbor
{
    // Same readout on the chase camera and the powered visor. Values follow
    // the wearer's left and right. Colour is never the only damage cue.
    internal sealed class SuitPanel
    {
        static readonly string[] names={"HELM","MASK","CHEST","CORE","Shoulder","Upper arm","Forearm","Hand","Thigh","Shin","Boot"};
        static readonly Color ice=new(.52f,.91f,1), white=new(.85f,.97f,1);
        static readonly Color gold=new(1,.77f,.32f), red=new(1,.38f,.29f);
        static readonly Color dim=new(.19f,.51f,.63f,.55f);
        readonly string[] values=new string[101];
        readonly int[] last=new int[18];
        readonly GUIContent content=new();
        GUIStyle font;
        Texture2D figure;
        const int Scale=3, W=58*Scale, H=96*Scale;
        readonly byte[] parts=new byte[W*H];
        readonly Color32[] pixels=new Color32[W*H];

        internal SuitPanel()
        {
            for(int i=0;i<=100;i++) values[i]=i.ToString();
        }

        // Rasterise the segmented armour once and cache its part indices.
        void PlateShape(Plate part,int side,params int[] path)
        {
            for(int y=0;y<H;y++)
            {
                float row=(y+.5f)/Scale, lo=29,hi=-29;
                for(int i=0,j=path.Length-2;i<path.Length;j=i,i+=2)
                {
                    int a=path[i+1],b=path[j+1];
                    if((a>row)==(b>row)) continue;
                    float edge=side*Mathf.Lerp(path[i],path[j],(row-a)/(b-a));
                    lo=Mathf.Min(lo,edge);
                    hi=Mathf.Max(hi,edge);
                }
                for(int x=Mathf.RoundToInt(lo*Scale);x<Mathf.RoundToInt(hi*Scale);x++)
                    parts[(H-y-1)*W+W/2+x]=(byte)(1+(int)part);
            }
        }

        void Prepare()
        {
            figure=new Texture2D(W,H,TextureFormat.RGBA32,true)
                {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            PlateShape(Plate.Helmet,1,-6,9,-6,4,-3,1,3,1,6,4,6,9,0,7);
            PlateShape(Plate.Faceplate,1,-5,10,0,8,5,10,3,14,-3,14);
            PlateShape(Plate.Chest,1,-13,16,-5,15,0,17,5,15,13,16,10,26,0,30,-10,26);
            PlateShape(Plate.Core,1,-9,28,0,32,9,28,8,40,0,46,-8,40);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                PlateShape(Plate.LeftShoulder+i,side,14,16,20,18,22,24,13,25);
                PlateShape(Plate.LeftArm+i,side,14,26,21,25,21,34,16,35);
                PlateShape(Plate.LeftForearm+i,side,16,36,23,35,25,47,20,48);
                PlateShape(Plate.LeftHand+i,side,20,49,26,48,27,54,23,56,20,54);
                PlateShape(Plate.LeftThigh+i,side,1,47,10,41,13,52,12,63,5,64);
                PlateShape(Plate.LeftShin+i,side,5,66,13,65,14,73,13,87,8,86);
                PlateShape(Plate.LeftBoot+i,side,8,88,13,89,18,93,18,95,7,95);
            }
        }

        static Color Tint(int value) => value<=35 ? red : value<100 ? gold : ice;

        void UpdateMap(SuitHealth health)
        {
            bool changed=!figure;
            if(!figure) Prepare();
            for(int i=0;i<last.Length;i++)
            {
                int value=health[(Plate)i];
                if(last[i]!=value) changed=true;
                last[i]=value;
            }
            if(!changed) return;
            for(int i=0;i<pixels.Length;i++)
                pixels[i]=parts[i]==0 ? Color.clear : Tint(last[parts[i]-1]);
            figure.SetPixels32(pixels);
            figure.Apply();
        }

        internal void Release() { if(figure) Object.Destroy(figure); }

        static void Box(Rect rect,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
        }

        void Text(float x,float y,string value,Color colour,bool bold=false)
        {
            GUI.color=Color.white;
            font.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            font.normal.textColor=colour;
            content.text=value;
            GUI.Label(new Rect(x-86,y,172,18),content,font);
        }

        internal void Draw(SuitHealth health,float w,float h,float opacity,float jitter)
        {
            if(opacity<=.01f || Event.current.type!=EventType.Repaint) return;
            font??=new GUIStyle(GUI.skin.label){fontSize=13,alignment=TextAnchor.MiddleCenter,
                padding=new RectOffset(),wordWrap=false};
            UpdateMap(health);
            var colour=GUI.color;
            GUI.BeginGroup(new Rect(w-233+jitter,Mathf.Round(h*.5f-164),178,298));
            Box(new Rect(0,0,178,298),new Color(.012f,.061f,.097f,.76f*opacity));
            Box(new Rect(0,0,178,1),new Color(.35f,.82f,1,opacity));
            Box(new Rect(0,1,32,2),new Color(.35f,.82f,1,opacity));
            Box(new Rect(0,297,178,1),new Color(.35f,.82f,1,opacity));
            GUI.color=new Color(1,1,1,opacity);
            GUI.DrawTexture(new Rect(7,30,58,96),figure);
            Color Fade(Color tint) { tint.a*=opacity; return tint; }
            Text(89,6,"I N T E G R I T Y    %",Fade(ice),true);
            for(int i=0;i<4;i++)
            {
                float y=31+24*i;
                int value=last[i];
                Text(98,y,names[i],Fade(white));
                Text(148,y,values[value],Fade(Tint(value)),true);
                Box(new Rect(72,y+18,92,2),Fade(dim));
                Box(new Rect(72,y+18,.92f*value,2),Fade(Tint(value)));
            }
            Box(new Rect(12,133,154,1),Fade(dim));
            Text(28,136,"L",Fade(ice),true);
            Text(150,136,"R",Fade(ice),true);
            Text(89,136,"L I M B S",Fade(ice));
            for(int i=0;i<7;i++)
            {
                int a=last[4+2*i],b=last[5+2*i];
                int y=155+19*i;
                Text(28,y,values[a],Fade(Tint(a)),true);
                Text(89,y,names[i+4],Fade(white));
                Text(150,y,values[b],Fade(Tint(b)),true);
                if(a<100) Box(new Rect(4,y+3,2,12),Fade(Tint(a)));
                if(b<100) Box(new Rect(172,y+3,2,12),Fade(Tint(b)));
            }
            GUI.EndGroup();
            GUI.color=colour;
        }
    }
}
