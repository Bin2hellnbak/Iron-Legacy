using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    sealed partial class CoastalCity
    {
        void Park(float x,float z)
        {
            for(int side=-1;side<=1;side+=2)
            for(int row=-1;row<=1;row+=2)
            {
                float u=x+side*8,v=z+row*8;
                y.Box(grass,u,.035f,v,12,.07f,12);
                Tree(u+side*2,v);
                Tree(u-side*2,v+row*3.1f);
                Bench(u,v-6.7f*row);
            }
            // Open paths through the four lawns meet at a sculptural beacon.
            y.Box(iron,x,.36f,z,3.8f,.72f,3.8f,true);
            for(int j=0;j<18;j++)
            {
                float a=j*.38f;
                y.Beam(j%3==0?lamp:copper,new(x+1.52f*Sin(a),.8f+j*.39f,z+1.52f*Cos(a)),
                    new(x-1.52f*Sin(a),.8f+j*.39f,z-1.52f*Cos(a)),.27f);
            }
            y.Box(iron,x,3.8f,z,.44f,7.2f,.44f,true);
        }

        void Tree(float x,float z)
        {
            float h=4.4f+1.55f*PerlinNoise(x*.3f+200,z*.2f+130);
            var bark=walls[3];
            y.Beam(bark,new(x,0,z),new(x,h,z),.34f,true);
            y.Block(new(x,h*.5f,z),new(.34f,h,.34f),Quaternion.identity);
            // Each branch carries a cluster of pointed leaf fans.
            for(int k=0;k<5;k++)
            {
                float a=k*2.4f+x;
                var tip=new Vector3(x+Sin(a)*1.45f,h-.76f+k*.36f,z+Cos(a)*1.45f);
                y.Beam(bark,new(x,2.36f,z),tip,.145f);
                for(int j=0;j<4;j++)
                {
                    float yaw=a+j*1.57f;
                    y.Beam(j==0?grass:leaf,tip-Vector3.up*.55f,
                        tip+new Vector3(Cos(yaw),1.08f,Sin(yaw)),1.51f);
                }
            }
        }

        void Bench(float x,float z)
        {
            for(int j=-1;j<=1;j++) y.Box(walls[3],x,.51f,z+j*.19f,2.45f,.12f,.16f);
            for(int s=-1;s<=1;s+=2) y.Box(iron,x+s*.83f,.23f,z,.15f,.46f,.57f);
            y.Block(new(x,.28f,z),new(2.45f,.56f,.55f),Quaternion.identity);
        }

        void Promenade()
        {
            for(int i=-8;i<=6;i++)
            {
                float x=i*14;
                if(Abs(x)<10) continue;
                y.Box(iron,x,.29f,97,6,.58f,3,true);
                y.Box(grass,x,.59f,97,5.7f,.06f,2.68f);
                Tree(x,97);
                Bench(x,94);
                LightPost(x,101);
            }
            y.Box(blue,-82,-.23f,81,50,.46f,14,true);
            for(int i=-7;i<=7;i++)
            {
                float x=-82+i*3.2f;
                y.Box(trim,x,2.25f,79,.22f,4.5f,.22f,true);
                y.Beam(copper,new(x,4.45f,75),new(x,6.5f+Cos(i*.65f),86),.36f);
            }
            y.Box(iron,-82,4.18f,79,46,.46f,6,true);
            y.Sign("F E R R Y     /     0 3",new(-82,3.55f,75.96f),.76f,Color.white);
        }

        void Marina()
        {
            for(int i=-5;i<=8;i++)
            {
                float z=i*15+1;
                if(Abs(z-East)<10||Abs(z-Channel)<10) continue;
                Tree(155,z);
                LightPost(148,z);
            }
            // Pier heads and moored sailboats on the sheltered channel.
            for(int jetty=0;jetty<3;jetty++)
            {
                float z=14+jetty*29;
                y.Box(walls[3],126,-.3f,z,36,.6f,3.45f,true,0,Surface.Wood);
                for(int j=0;j<8;j++)
                {
                    y.Box(iron,110+4*j,-1,z-1.58f,.24f,3,.24f);
                    y.Box(lamp,110+4*j,.56f,z-1.58f,.28f,.18f,.28f);
                }
                for(int i=0;i<4;i++)
                {
                    float x=112+i*8,v=z+8.3f;
                    y.Box(trim,x,-1.78f,v,3.5f,1.76f,10.4f,true);
                    y.Box(jetty==1?copper:blue,x,-1.28f,v,3.55f,.29f,10.47f);
                    y.Box(iron,x,-.44f,v-2,2.46f,1,3.5f,true);
                    y.Box(trim,x,.11f,v-2,2.61f,.16f,3.8f);
                    y.Box(trim,x,5.3f,v,.14f,12.4f,.14f,true);
                    y.Beam(iron,new(x,11.4f,v),new(x,-.85f,v+5),.041f);
                    y.Beam(iron,new(x,11.4f,v),new(x,-.85f,v-5),.041f);
                    y.Box(i%2==0?copper:teal,x,10.93f,v-.64f,.06f,.58f,1.26f);
                }
            }
        }
    }
}
