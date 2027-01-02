using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    sealed partial class CoastalCity
    {
        void Shoreline()
        {
            y.Section("Breakwaters and navigation");
            void Edge(int x,int z,int dx,int dz)
            {
                float length=Abs(dx+dz);
                float a=x+dx*.5f,b=z+dz*.5f;
                y.Box(chalk,a,.29f,b,Abs(dx)+.44f,.58f,Abs(dz)+.44f,true);
                y.Box(trim,a,.6f,b,Abs(dx)+.5f,.1f,Abs(dz)+.5f);
                for(int j=0;j<length;j+=9)
                {
                    float u=x+j*dx/length,v=z+j*dz/length;
                    y.Box(fender,u,-.85f,v,.84f,2.96f,.84f);
                    y.Box(rubber,u,-1.55f,v,.91f,.82f,.91f);
                    y.Box(iron,u,.84f,v,.46f,.47f,.46f);
                    y.Box(paint,u,.83f,v,.49f,.09f,.49f);
                    if(j+9<=length)
                    {
                        for(int k=0;k<3;k++)
                        {
                            Vector3 p=new(u+k*3*dx/length,.98f,v+k*3*dz/length);
                            y.Beam(zinc,p,p+new Vector3(3*dx/length,0,3*dz/length),.067f);
                            y.Beam(iron,p-Vector3.up*.33f,p,.071f);
                        }
                    }
                    y.Box(lamp,u,1.11f,v,.44f,.1f,.44f);
                }
            }
            Edge(-144,88,37,0); Edge(-57,88,50,0); Edge(7,88,89,0);
            Edge(-144,88,0,160); Edge(-144,248,240,0);
            Edge(96,88,0,17); Edge(96,119,0,129);
            Edge(144,-116,65,0); Edge(223,-116,65,0); Edge(288,-116,0,300); Edge(144,184,144,0);
            Edge(144,-116,0,89); Edge(144,-13,0,25); Edge(144,16,0,25);
            Edge(144,45,0,25); Edge(144,74,0,31); Edge(144,119,0,65);

            // Low terraces break up the outer edge without obscuring the flight lanes.
            for(int i=0;i<15;i++)
            {
                float z=-105+i*19;
                if(i%3==0) { Tree(276,z);continue; }
                float h=7+3*(i%4);
                y.Box(walls[i%5],277,h/2,z,13,h,16,true);
                for(int k=0;k<h-1;k+=3)
                {
                    y.Box(i%2==0?blue:pearl,277,k+1.62f,z,13.1f,2.33f,15);
                    y.Box(trim,277,k+.72f,z,14,.23f,16.2f);
                }
                y.Box(iron,277,h+.24f,z,14,.5f,17,true);
                y.Box(chalk,277,h+.51f,z,13.48f,.08f,16.48f);
                y.Box(hull,270.41f,1.52f,z, .37f,3.04f,4.2f);
                for(int j=-3;j<=3;j++)
                {
                    y.Box(zinc,270.37f,h*.5f,z+j*2.55f,.22f,h,.14f);
                    y.Box(iron,270.16f,1.59f+j*.32f,z,.08f,.055f,3.97f);
                }
                y.Box(zinc,270.05f,1.53f,z+2.17f,.3f,3.08f,.21f);
                y.Box(zinc,270.05f,1.53f,z-2.17f,.3f,3.08f,.21f);
                y.Box(copper,269.95f,3.12f,z,1.39f,.24f,5.1f);
                y.Box(lamp,269.69f,2.94f,z,.14f,.07f,3.41f);
                y.Box(iron,278,h+1.14f,z,3,1.37f,5.1f,true);
                for(int j=-3;j<=3;j++)y.Box(zinc,276.4f,h+1.15f+j*.156f,z,.12f,.08f,4.8f);
            }
            for(int i=-6;i<=3;i++) Tree(20*i,242);
            for(int i=0;i<9;i++) Tree(-138,98+i*17);
            // The central beacon is visible from both spans, with an open deck
            // on the western jetty facing back towards the city.
            y.Section("West light");
            y.Box(stone,-82,-1.75f,29,29,3.5f,29,true);
            y.Box(timber,-82,-.24f,58.75f,6,.48f,30.5f,true,0,Surface.Wood);
            for(int side=-1;side<=1;side+=2)
            {
                y.Box(iron,-82+side*2.9f,.51f,58.75f,.14f,1.02f,30.5f,true);
                y.Box(lamp,-82+side*2.9f,1.04f,58.75f,.16f,.08f,30.5f);
                Bench(-82+side*8,39);
                LightPost(-82+side*11,19);
            }
            void Drum(Material m,float r,float bottom,float top,bool solid=true)
            {
                if(solid) y.Column(m,new(-82,(bottom+top)/2,29),r,top-bottom);
                else y.Beam(m,new(-82,bottom,29),new(-82,top,29),2*r,true);
            }
            // Retain the cylinder's continuous wrap around the beacon.
            var render=y.Finish("F2EFEB","Slab");
            render.mainTextureScale=new Vector2(4,2);
            render.SetTextureScale("_BumpMap",new Vector2(4,2));
            Drum(iron,6,0,2);
            Drum(render,4,1,13);
            Drum(copper,4.04f,6,10,false);
            Drum(render,3.55f,13,22);
            Drum(copper,3.58f,15,19,false);
            Drum(render,3.1f,22,31);
            Drum(iron,5.2f,30,31);
            Drum(lamp,5.23f,30.1f,30.38f,false);
            Drum(lamp,2.21f,31,35);
            Drum(iron,4.18f,12.71f,13,false);
            Drum(zinc,3.76f,21.78f,22,false);
            Drum(zinc,2.11f,35.64f,36.76f,false);
            Drum(iron,.16f,36.74f,40.7f,false);
            Drum(lamp,.22f,40.66f,40.92f,false);
            for(int j=0;j<32;j++)
            {
                Vector3 At(int k,float r,float h)=>new(-82+r*Sin(k*PI/16),h,29+r*Cos(k*PI/16));
                y.Beam(zinc,At(j,5,31),At(j,5,32.2f),.084f);
                for(int m=1;m<=2;m++) y.Beam(iron,At(j,5,31+m*.6f),At(j+1,5,31+m*.6f),.082f);
                if(j%2==0)y.Beam(iron,At(j,3,27.83f),At(j,5.08f,30),.17f);
                if(j%4==0)
                {
                    y.Beam(iron,At(j,3.99f,4.2f),At(j,4.14f,4.2f),1.18f,true);
                    y.Beam(hull,At(j,4.14f,4.2f),At(j,4.19f,4.2f),.89f,true);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                y.Box(zinc,-82+s*.46f,16.2f,24.76f,.088f,28,.096f);
                for(int k=0;k<6;k++)y.Beam(iron,new(-82+s*.46f,3+k*5,24.76f),new(-82+s*.46f,3+k*5,26.7f),.083f);
            }
            for(int k=0;k<84;k++) y.Box(iron,-82,2.33f+k*.33f,24.75f,.95f,.053f,.065f);
            y.Box(iron,-82,2.62f,33.04f,2.3f,1.45f,.24f);
            y.Sign("W E S T   /   0 1",new(-82,2.62f,33.18f),.236f,Color.white,180);
            for(int s=-1;s<=1;s+=2)
            {
                for(int k=0;k<8;k++)
                {
                    float px=-82+12.8f*s,pz=15+k*3.94f;
                    y.Box(fender,px,-1.18f,pz,.52f,3.47f,.48f);
                    y.Beam(zinc,new(px,0,pz),new(px,1.14f,pz),.088f);
                    if(k>0)y.Beam(iron,new(px,1.14f,pz-3.94f),new(px,1.14f,pz),.074f);
                }
            }
            Drum(copper,2.9f,35,35.65f);
            for(int j=0;j<12;j++)
            {
                float a=j*PI/6;
                y.Box(iron,-82+2.2f*Sin(a),33,29+2.2f*Cos(a),.17f,4,.17f);
            }
        }
    }
}
