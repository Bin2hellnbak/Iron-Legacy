using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    sealed partial class CoastalCity
    {
        void Crossing(float start,float end,float line,bool north,int style)
        {
            y.Section(style==0?"Meridian Gate":style==1?"Tideway arches":"Channel bridge");
            float length=end-start,mid=(start+end)/2;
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
            Box(iron,0,-.52f,mid,14,.91f,length);
            Box(road,0,-.056f,mid,10,.112f,length);
            y.Block(P(0,-.5f,mid),new(north?14:length,1,north?length:14),Quaternion.identity,Surface.Steel);
            int stripes=RoundToInt(length/4);
            for(int i=0;i<stripes;i++)
                Box(paint,0,.009f,start+(i+.5f)*length/stripes,.13f,.015f,2.1f);
            for(int side=-1;side<=1;side+=2)
            {
                float u=6.82f*side;
                Box(stone,6*side,-.051f,mid,2,.102f,length);
                Box(trim,4.72f*side,.009f,mid,.12f,.015f,length);
                Box(iron,u,.18f,mid,.29f,.36f,length);
                Box(iron,u,1.03f,mid,.15f,.13f,length);
                Box(lamp,u,1.11f,mid,.102f,.038f,length);
                Box(copper,u,-.42f,mid,.42f,.17f,length);
                y.Block(P(u,.55f,mid),new(north?.32f:length,1.1f,north?length:.32f),Quaternion.identity,Surface.Steel);
                for(int i=0;i<=stripes*2;i++) Box(iron,u,.66f,start+i*length/(stripes*2),.1f,.83f,.1f);
                if(style==0)
                {
                    Girder(P(u,-2,mid),P(u*.62f,31,mid),1.14f);
                    Box(lamp,u*.62f,31.65f,mid,.84f,.26f,.86f);
                    Box(stone,u,-1.6f,mid,2.3f,3.4f,3.2f,true);
                    for(int s=-1;s<=1;s+=2)
                    for(int j=0;j<6;j++)
                    {
                        float h=30-j*2.48f;
                        y.Beam(trim,P(u*(1-.38f*(h+2)/33),h,mid),P(u,.55f,mid+s*(24-j*3.55f)),.094f,true);
                    }
                }
                else if(style==1)
                {
                    // Two continuous bowstrings with vertical hangers.
                    for(int span=0;span<2;span++)
                    {
                        float z=start+span*length/2;
                        Vector3 Arch(int j)=>P(u,1+14*Sin(j*PI/18),z+j*length/36);
                        for(int j=0;j<18;j++)
                        {
                            Girder(Arch(j),Arch(j+1),.63f);
                            if(j==0) continue;
                            Vector3 p=Arch(j);
                            y.Beam(iron,p,P(u,.5f,p.x),.094f);
                            if(j%3==0) Box(lamp,u,p.y+.37f,p.x,.34f,.14f,.35f);
                        }
                    }
                    Box(stone,u,-1,mid,2.3f,3,3,true);
                }
                else
                {
                    Box(teal,u,4.82f,mid,.43f,.42f,length,true);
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
            y.Box(warm,x,h,z,32,2.65f,4.1f);
            for(int i=-7;i<=7;i++) y.Box(trim,x+i*2,h,z,.13f,3.97f,4.19f);
            y.Box(lamp,x,h-1.72f,z,32,.11f,4.23f);
        }
    }
}
