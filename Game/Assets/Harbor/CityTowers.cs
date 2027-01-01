using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    sealed partial class CoastalCity
    {
        // The roof heights match the collision surface, including the pad deck.
        internal static readonly Vector3[] Pads={
            new(-24,36.24f,136),new(24,68.24f,184),
            new(192,32.24f,-44),new(192,64.24f,52)
        };

        void Tower(float x,float z,int floors,int id,bool pad)
        {
            var wall=walls[id%walls.Length];
            var pane=(id%3) switch {0=>teal,1=>blue,_=>pearl};
            var accent=id%2==0?copper:trim;
            float h=floors*4;
            float w=pad?25:19+id*5%9,d=pad?25:18+id*7%9;
            bool crown=floors>=13&&!pad;
            // Recessed ground-floor glazing with a canopy over the entrance.
            y.Box(iron,x,2.2f,z,w,4.4f,d,true);
            y.Box(pane,x,2.1f,z,w+.04f,3.3f,d+.04f);
            y.Box(wall,x,4,z,w+1,.7f,d+1);
            y.Box(accent,x,3.35f,z-d/2-1.09f,7.4f,.29f,2.2f,true);
            y.Box(lamp,x,3.18f,z-d/2-1.9f,6.8f,.08f,.22f);
            for(int s=-1;s<=1;s+=2)
            {
                y.Box(warm,x+s*.82f,1.49f,z-d/2-.04f,1.57f,2.93f,.07f);
                y.Box(iron,x+s*.15f,1.4f,z-d/2-.1f,.062f,.69f,.066f);
            }
            for(int f=1;f<floors;f++)
            {
                if(crown && (f==floors-5 || f==floors-2)) { w-=3; d-=3; }
                float y0=f*4;
                y.Box(pane,x,y0+2,z,w,4,d);
                if(f==1 || (crown && (f==floors-5 || f==floors-2)))
                {
                    int end=!crown || f==floors-2?floors:f==1?floors-5:floors-2;
                    y.Block(new(x,(f+end)*2,z),new(w,(end-f)*4,d),Quaternion.identity);
                }
                y.Box(wall,x,y0+3.64f,z,w+.48f,.72f,d+.48f);
                if(f%5==0 || f==floors-1)
                    y.Box(f==floors-1 && id%2==1?lamp:accent,x,y0+3.26f,z,w+.57f,.17f,d+.57f);
                for(int side=-1;side<=1;side+=2)
                {
                    float front=z+side*(d/2+.04f),edge=x+side*(w/2+.04f);
                    for(int j=0;j<8;j++)
                    {
                        int room=id*73+f*23+j*13+side*7;
                        float u=(j-3.5f)/8;
                        var light=(id+room%3)%4<2?warm:cool;
                        if((room*17+f*j)%11<4)
                            y.Box(light,x+u*w,y0+1.64f,front,w/8-.31f,2.61f,.1f);
                        if((room*7+j*f)%13<5)
                            y.Box(light,edge,y0+1.64f,z+u*d,.1f,2.61f,d/8-.31f);
                    }
                    int step=id%3==0?1:2;
                    for(int j=-4;j<=4;j+=step)
                    {
                        var bar=Abs(j)==4?wall:iron;
                        float r=Abs(j)==4?.53f:.155f;
                        y.Box(bar,x+j*w/8,y0+2,front,r,4,r+.15f);
                        y.Box(bar,edge,y0+2,z+j*d/8,r+.15f,4,r);
                    }
                }
            }
            if(pad) { LandingPad(x,z,h); return; }
            y.Box(iron,x,h+.08f,z,w-.3f,.15f,d-.3f);
            y.Box(wall,x,h+1.52f,z,7,3,6,true);
            for(int i=-1;i<=1;i++)
            {
                y.Box(stone,x+2.6f*i,h+.59f,z+5,2.2f,1.16f,2,true);
                for(int j=0;j<4;j++) y.Box(iron,x+2.6f*i,h+1.19f,z+4.4f+j*.34f,1.7f,.05f,.18f);
            }
            if(!crown) return;
            y.Box(lamp,x,h+2.93f,z,7.14f,.23f,6.14f);
            y.Box(iron,x,h+6,z,2.1f,6,2.1f,true);
            y.Box(id==7?copper:trim,x,h+13,z,.36f,10,.36f,true);
            y.Box(lamp,x,h+18,z,.65f,.63f,.65f);
        }

        void LandingPad(float x,float z,float h)
        {
            y.Box(iron,x,h+.12f,z,23,.24f,23,true,0,Surface.Steel);
            for(int i=0;i<64;i++)
            {
                Vector3 On(float r,int k) => new(x+r*Sin(k*PI/32),h+.255f,z+r*Cos(k*PI/32));
                y.Beam(paint,On(8,i),On(8,i+1),.27f);
                if(i%2==0) y.Beam(lamp,On(9.7f,i),On(9.7f,i+1),.18f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                y.Box(trim,x+2*s,h+.26f,z,1.3f,.03f,8);
                y.Box(lamp,x+12.83f*s,h-.88f,z,.18f,.42f,21);
                y.Box(lamp,x,h-.88f,z+12.83f*s,21,.42f,.18f);
            }
            y.Box(trim,x,h+.26f,z,4,.03f,1.23f);
        }
    }
}
