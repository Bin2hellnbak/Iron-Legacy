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
                    case 'I': Path(x,y,s,0,0,18,0,18,64,0,64);break;
                    case 'A': Path(x,y,s,0,64,23,0,47,0,70,64,51,64,47,52,22,52,18,64,
                        0,64,27,38,43,38,35,13,27,38);break;
                    case 'N': Path(x,y,s,0,64,0,0,20,0,47,37,47,0,64,0,64,64,45,64,17,26,17,64);break;
                    case 'R': Path(x,y,s,0,64,0,0,51,0,63,11,63,32,51,42,66,64,45,64,32,45,18,45,18,64,
                        0,64,0,0,18,14,18,31,41,31,45,27,45,18,41,14,18,14,0,0);break;
                    case 'O': Path(x,y,s,0,12,12,0,54,0,66,12,66,52,54,64,12,64,0,52,
                        0,12,18,18,18,46,22,50,44,50,48,46,48,18,44,14,22,14,18,18);break;
                    case 'L': Path(x,y,s,0,0,18,0,18,49,55,49,55,64,0,64);break;
                    case 'E': Path(x,y,s,0,0,56,0,56,14,18,14,18,25,51,25,51,38,18,38,18,50,56,50,56,64,0,64);break;
                    case 'G': Path(x,y,s,0,12,12,0,63,0,63,14,22,14,18,18,18,46,22,50,46,50,
                        46,39,32,39,32,26,64,26,64,64,12,64,0,52);break;
                    case 'C': Path(x,y,s,0,12,12,0,60,0,60,14,22,14,18,18,18,46,22,50,60,50,60,64,12,64,0,52);break;
                    case 'Y': Path(x,y,s,0,0,21,0,35,24,49,0,69,0,44,40,44,64,26,64,26,40);break;
                }
            }
            int[] upper={11,53,168,284}, lower={0,72,145,226,311,383};
            for(int i=0;i<upper.Length;i++) Letter("IRON"[i],upper[i],0,1.58f);
            for(int i=0;i<lower.Length;i++) Letter("LEGACY"[i],lower[i],76,1.14f);
            Path(402,0,1,0,6,74,6,74,10,0,10);
            for(int i=0;i<3;i++) Path(412+i*23,0,1,0,20,16,20,16,63,0,63);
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
