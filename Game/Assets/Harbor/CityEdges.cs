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
                y.Box(iron,a,.29f,b,Abs(dx)+.44f,.58f,Abs(dz)+.44f,true);
                y.Box(trim,a,.6f,b,Abs(dx)+.5f,.1f,Abs(dz)+.5f);
                for(int j=0;j<length;j+=9)
                {
                    float u=x+j*dx/length,v=z+j*dz/length;
                    y.Box(iron,u,.84f,v,.46f,.47f,.46f);
                    y.Box(lamp,u,1.11f,v,.44f,.1f,.44f);
                }
            }
            Edge(-144,88,37,0); Edge(-57,88,50,0); Edge(7,88,89,0);
            Edge(-144,88,0,160); Edge(-144,248,240,0);
            Edge(96,88,0,17); Edge(96,119,0,129);
            Edge(144,-116,144,0); Edge(288,-116,0,300); Edge(144,184,144,0);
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
                    y.Box(i%2==0?blue:warm,277,k+1.55f,z,13.1f,1.52f,15);
                    y.Box(trim,277,k+.72f,z,14,.23f,16.2f);
                }
                y.Box(iron,277,h+.24f,z,14,.5f,17,true);
            }
            for(int i=-6;i<=3;i++) Tree(20*i,242);
            for(int i=0;i<9;i++) Tree(-138,98+i*17);
            // The central beacon is visible from both spans, with an open deck
            // on the western jetty facing back towards the city.
            y.Section("West light");
            y.Box(stone,-82,-1.75f,29,29,3.5f,29,true);
            y.Box(walls[3],-82,-.24f,58.75f,6,.48f,30.5f,true,0,Surface.Wood);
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
            Drum(iron,6,0,2);
            Drum(trim,4,1,13);
            Drum(copper,4.04f,6,10,false);
            Drum(trim,3.55f,13,22);
            Drum(copper,3.58f,15,19,false);
            Drum(trim,3.1f,22,31);
            Drum(iron,5.2f,30,31);
            Drum(lamp,5.23f,30.1f,30.38f,false);
            Drum(warm,2.21f,31,35);
            Drum(copper,2.9f,35,35.65f);
            for(int j=0;j<12;j++)
            {
                float a=j*PI/6;
                y.Box(iron,-82+2.2f*Sin(a),33,29+2.2f*Cos(a),.17f,4,.17f);
            }
        }
    }
}
