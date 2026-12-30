using UnityEngine;

namespace Titanium.Harbor
{
    // Original angled lettering. Rasterise the outlines once at triple resolution
    // so the wordmark stays sharp when the window moves between displays.
    internal static class TitleArt
    {
        const int Scale=3;
        static readonly Color Pale=new Color32(238,246,255,255);
        static readonly Color Gold=new Color32(255,186,61,255);

        public static Texture2D Wordmark()
        {
            const int width=498*Scale, height=142*Scale;
            var data=new Color32[width*height];
            void Path(int x,int y,float stretch,params int[] line)
            {
                // Even-odd scan conversion also handles the counter inside A.
                var cuts=new float[line.Length/2];
                for (int row=0;row<64*Scale;row++)
                {
                    float t=(row+.5f)/Scale;
                    int count=0;
                    for(int i=0,j=line.Length-2;i<line.Length;j=i,i+=2)
                    {
                        int a=line[i+1], b=line[j+1];
                        if ((a>t)==(b>t)) continue;
                        float u=line[i]+(line[j]-line[i])*(t-a)/(b-a);
                        cuts[count++]=Scale*(x+stretch*u+.15f*(64-t));
                    }
                    System.Array.Sort(cuts,0,count);
                    Color c=y==0?Pale:Gold;
                    float light=1.06f-.19f*t/64;
                    Color32 colour=new Color(c.r*light,c.g*light,c.b*light,1);
                    int at=(height-y*Scale-row-1)*width;
                    for(int k=0;k<count;k+=2)
                    for(int n=Mathf.RoundToInt(cuts[k]);n<Mathf.RoundToInt(cuts[k+1]);n++) data[at+n]=colour;
                }
            }
            void Letter(char ch,int x,int y,float s)
            {
                switch(ch)
                {
                    case 'T': Path(x,y,s,0,0,62,0,62,14,40,14,40,64,22,64,22,14,0,14);break;
                    case 'I': Path(x,y,s,0,0,18,0,18,64,0,64);break;
                    case 'A': Path(x,y,s,0,64,23,0,47,0,70,64,51,64,47,52,22,52,18,64,
                        0,64,27,38,43,38,35,13,27,38);break;
                    case 'N': Path(x,y,s,0,64,0,0,20,0,47,37,47,0,64,0,64,64,45,64,17,26,17,64);break;
                    case 'U': Path(x,y,s,0,0,18,0,18,45,23,50,42,50,47,45,47,0,65,0,65,51,52,64,13,64,0,51);break;
                    case 'M': Path(x,y,s,0,64,0,0,22,0,39,34,56,0,78,0,78,64,61,64,61,26,46,56,32,56,17,26,17,64);break;
                }
            }
            int[] upper={11,79,104,168,244,314,339,410};
            for(int i=0;i<8;i++) Letter("TITANIUM"[i],upper[i],0,.98f);
            Letter('M',0,76,1.26f);
            Letter('A',105,76,1.26f);
            Letter('N',199,76,1.26f);
            Path(294,76,1,0,44,181,44,181,48,0,48);
            for(int i=0;i<3;i++) Path(418+i*20,76,1,0,54,14,54,14,64,0,64);
            return Texture(width,height,data);
        }

        public static Texture2D Fade()
        {
            const int w=512,h=288;
            var data=new Color32[w*h];
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++)
            {
                float x=i/(float)w, y=j/(float)h;
                float radius=new Vector2((x-.72f)*1.65f,y-.62f).magnitude;
                float fog=.045f*Mathf.Exp(-5*radius*radius);
                float shade=Mathf.Max(Mathf.SmoothStep(.025f,.99f,Mathf.InverseLerp(.56f,.235f,x)),
                    Mathf.SmoothStep(0,.95f,Mathf.InverseLerp(.235f,0,y)));
                data[j*w+i]=Color.Lerp(new Color(.14f,.37f,.56f,fog),new Color(.012f,.025f,.045f,.99f),shade);
            }
            return Texture(w,h,data);
        }

        static Texture2D Texture(int width,int height,Color32[] pixels)
        {
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,true);
            texture.wrapMode=TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }
    }
}
