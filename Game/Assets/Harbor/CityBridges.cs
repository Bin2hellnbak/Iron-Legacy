using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    sealed partial class CoastalCity
    {
        void Crossing(float start,float end,float line,bool north,int style)
        {
            y.Section(style==0?"Meridian Gate":style==1?"Tideway arches":style==3?"High Pass bridge":"Channel bridge");
            float length=end-start,mid=(start+end)/2;
            var brushed=y.Tiled("A6B7C0",2.2f,"Slab",.44f,.51f);
            var pier=y.Tiled("CBC4B8",2.8f,"Slab",.21f);
            var plate=y.Tiled("405060",1.65f,"Slab",.42f,.55f);
            var footway=y.Tiled("CECCBE",2.2f,"Slab",.21f);
            Vector3 P(float u,float h,float v)=>north ? new(line+u,h,v) : new(v,h,line+u);
            void Box(Material m,float u,float h,float v,float w,float height,float d,bool solid=false)
            {
                Vector3 p=P(u,h,v);
                y.Box(m,p.x,h,p.z,north?w:d,height,north?d:w,solid,0,Surface.Steel);
            }
            void Girder(Vector3 a,Vector3 b,float width)
            {
                y.Beam(style==0?copper:trim,a,b,width);
                y.Block((a+b)*.5f,new(width,(b-a).magnitude,width),
                    Quaternion.FromToRotation(Vector3.up,b-a),Surface.Steel);
            }
            if(style==3)
            {
                Box(pier,0,-2.13f,start+.26f,15.35f,3.86f,.52f,true);
                for(int side=-1;side<=1;side+=2)
                {
                    Box(pier,side*7.3f,-2.14f,start-5.44f,.68f,5.18f,10.88f,true);
                    Box(plate,side*7.3f,.49f,start-5.44f,.79f,.086f,10.95f);
                    for(int i=0;i<5;i++)
                        Box(pier,side*7.75f,-1.82f,start-.39f-2.47f*i,.49f,3.69f,.7f);
                }
            }
            Box(plate,0,-.52f,mid,14,.91f,length);
            Box(road,0,-.056f,mid,10,.112f,length);
            y.Block(P(0,-.5f,mid),new(north?14:length,1,north?length:14),Quaternion.identity,Surface.Steel);
            int stripes=RoundToInt(length/4);
            for(int i=0;i<stripes;i++)
                Box(paint,0,.009f,start+(i+.5f)*length/stripes,.13f,.015f,2.1f);
            for(int side=-1;side<=1;side+=2)
            {
                float u=6.82f*side;
                Box(footway,6*side,-.051f,mid,2,.102f,length);
                Box(trim,4.72f*side,.009f,mid,.12f,.015f,length);
                Box(zinc,side*5.05f,.033f,mid,.16f,.079f,length);
                Box(rubber,side*5.24f,.009f,mid,.11f,.018f,length);
                Box(iron,side*5.67f,-.94f,mid,.29f,.66f,length);
                Box(zinc,side*5.67f,-1.29f,mid,.55f,.081f,length);
                for(int j=0;j<stripes;j++)
                {
                    float t=start+j*length/stripes;
                    Box(iron,side*6,.008f,t+.05f,1.57f,.018f,.026f);
                    Box(zinc,u,.61f,t+.09f,.26f,1.18f,.22f);
                    Box(zinc,u,.105f,t+.09f,.35f,.21f,.44f);
                    Box(zinc,u,-.45f,t+.09f,.51f,.92f,.19f);
                    if(j%4==0)
                    {
                        Box(rubber,side*2.48f,.011f,t+.031f,4.92f,.022f,.17f);
                        Box(zinc,side*2.48f,.025f,t+.031f,4.92f,.012f,.04f);
                        Box(iron,u,1.22f,t+.09f,.33f,.49f,.31f);
                        Box(lamp,u,1.47f,t+.09f,.29f,.14f,.28f);
                        Box(paint,u,.74f,t+.09f,.27f,.19f,.23f);
                    }
                }
                Box(iron,u,.18f,mid,.29f,.36f,length);
                y.Beam(brushed,P(u,1.035f,start),P(u,1.035f,end),.153f,true);
                Box(zinc,u,1.11f,mid,.102f,.038f,length);
                Box(copper,u,-.42f,mid,.42f,.17f,length);
                y.Block(P(u,.55f,mid),new(north?.32f:length,1.1f,north?length:.32f),Quaternion.identity,Surface.Steel);
                for(int i=0;i<=stripes*2;i++) Box(iron,u,.66f,start+i*length/(stripes*2),.1f,.83f,.1f);
                if(style==0)
                {
                    Girder(P(u,-2,mid),P(u*.62f,31,mid),1.14f);
                    for(int k=0;k<7;k++)
                    {
                        float h=2+k*4.41f;
                        Box(iron,u*(1-.38f*(h+2)/33),h,mid,1.29f,.23f,1.36f);
                    }
                    Box(lamp,u*.62f,31.65f,mid,.84f,.26f,.86f);
                    Box(fender,u,-1.36f,mid,2.52f,.56f,3.43f);
                    Box(stone,u,-6.2f,mid,2.3f,12.6f,3.2f,true);
                    for(int s=-1;s<=1;s+=2)
                    for(int j=0;j<6;j++)
                    {
                        float h=30-j*2.48f;
                        y.Beam(trim,P(u*(1-.38f*(h+2)/33),h,mid),P(u,.55f,mid+s*(24-j*3.55f)),.094f,true);
                    }
                }
                else if(style==1 || style==3)
                {
                    // Two continuous bowstrings with vertical hangers.
                    for(int span=0;span<2;span++)
                    {
                        float z=start+span*length/2;
                        Vector3 Arch(int j)=>P(u,1+14*Sin(j*PI/54),z+j*length/108);
                        for(int j=0;j<54;j++)
                        {
                            var p=Arch(j);
                            var q=Arch(j+1);
                            var tangent=(q-p).normalized;
                            y.Beam(brushed,p-.035f*tangent,q+.035f*tangent,.71f,true);
                            y.Beam(plate,p-Vector3.up*.315f,q-Vector3.up*.315f,.22f,true);
                            if(j%3!=0) continue;
                            y.Block((p+Arch(j+3))*.5f,new(.71f,(Arch(j+3)-p).magnitude,.71f),
                                Quaternion.FromToRotation(Vector3.up,Arch(j+3)-p),Surface.Steel);
                            y.Beam(plate,p-.12f*tangent,p+.12f*tangent,.79f,true);
                            if(j==0) continue;
                            y.Beam(iron,p,P(u,.5f,north?p.z:p.x),.094f);
                            Box(zinc,u,p.y-.4f,north?p.z:p.x,.26f,.91f,.23f);
                            Box(iron,u,1.04f,north?p.z:p.x,.23f,.94f,.3f);
                            if(j%9==0)
                            {
                                Box(copper,u,p.y+.41f,north?p.z:p.x,.51f,.14f,.52f);
                            }
                            if(j%9==0) Box(lamp,u,p.y+.53f,north?p.z:p.x,.34f,.14f,.35f);
                        }
                    }
                    Box(pier,u,-6,mid,2.3f,13,3,true);
                    Box(plate,u,.66f,mid,2.45f,.32f,3.22f);
                    Box(brushed,u,.91f,mid,1.46f,.18f,2.5f);
                    for(int j=0;j<8;j++)
                        Box(rubber,u,-1.5f+.205f*j,mid,2.47f,.105f,3.13f);
                    for(int j=0;j<6;j++)
                    {
                        float v=start+(j+.5f)*length/6;
                        Box(pier,u,-6.39f,v,1.42f,12.2f,1.62f,true);
                        Box(plate,u,-.67f,v,1.79f,.44f,2.09f);
                        y.Beam(brushed,P(u,-1.47f,v),P(side*3.5f,-.94f,v),.36f);
                    }
                }
                else
                {
                    Box(hull,u,4.82f,mid,.43f,.42f,length,true);
                    Box(zinc,u,5.05f,mid,.61f,.082f,length);
                    for(int j=0;j<=12;j++)
                    {
                        float a=start+4*j,h=j%2==0?1:4.82f;
                        Box(iron,u,h,a,.35f,.69f,.91f);
                        for(int k=-1;k<=1;k++)
                            Box(zinc,u,h,a+k*.29f,.41f,.094f,.094f);
                    }
                    for(int j=0;j<12;j++) Girder(P(u,j%2==0?1:4.82f,start+4*j),
                        P(u,j%2==0?4.82f:1,start+4*j+4),.24f);
                }
            }
            if(style==0)
            {
                Box(copper,0,24,mid,10.5f,1.21f,1.15f,true);
                Box(lamp,0,23.31f,mid,9,.14f,1.07f);
                Box(iron,0,7.9f,mid,12.3f,1.26f,.5f,true);
                y.Sign("M E R I D I A N",new(0,7.9f,mid-.28f),.71f,Color.white);
                y.Sign("N O R T H    Q U A Y",new(0,7.9f,mid+.28f),.63f,Color.white,180);
            }
        }

        void Skywalk(float x,float z,float h)
        {
            y.Box(iron,x,h,z,32,3.9f,4,true);
            y.Box(pearl,x,h,z,32,2.65f,4.1f);
            for(int i=-7;i<=7;i++) y.Box(trim,x+i*2,h,z,.13f,3.97f,4.19f);
            y.Box(zinc,x,h-1.72f,z,32,.11f,4.23f);
            for(int s=-1;s<=1;s+=2)
            for(int i=0;i<8;i++)
            {
                float u=x-16+i*4,v=z+s*2.14f;
                y.Beam(iron,new(u,h-1.62f,v),new(u+2,h+1.62f,v),.14f);
                y.Beam(iron,new(u+2,h+1.62f,v),new(u+4,h-1.62f,v),.14f);
                y.Box(lamp,u+2,h-1.96f,v,.36f,.11f,.33f);
            }
        }
    }
}
