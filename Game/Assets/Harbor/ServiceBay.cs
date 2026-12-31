using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    static class ServiceBay
    {
        public static readonly Vector3 Pad = new(-18,.15f,-4);
        public static Material Lit(Yard yard,string hex,Color colour)
        {
            var m=yard.Finish(hex);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",colour);
            return m;
        }

        public static void Build(Yard y)
        {
            y.Section("MK3 service bay");
            var gun=y.Finish("283341","",.48f,.54f);
            var rail=y.Finish("89959B","",.58f,.66f);
            var dark=y.Finish("121D24","",.3f,.22f);
            var paint=y.Finish("EA851D","",.41f,.19f);
            var lamp=Lit(y,"D2FAFF",new(2.3f,3.9f,4.6f));
            var amber=Lit(y,"FFD474",new(3.6f,1.26f,.08f));
            const float x=-18,z=-4;
            void Box(Material mat,float u,float h,float v,float w,float a,float d,bool solid=false)
                =>y.Box(mat,x+u,h,z+v,w,a,d,solid);
            void Disc(Material mat,float h,float diameter,float height)
                =>y.Beam(mat,new(x,h-height,z),new(x,h,z),diameter,true);

            // Recessed service deck with an accessible front approach.
            Box(gun,0,.032f,0,5.4f,.064f,5.4f);
            y.Block(new(x,.031f,z),new(5.4f,.062f,5.4f),Quaternion.identity,Surface.Steel);
            Disc(rail,.083f,4.94f,.021f);
            Disc(dark,.105f,4.79f,.023f);
            Disc(amber,.108f,3.82f,.006f);
            Disc(gun,.117f,3.76f,.012f);
            Disc(rail,.13f,2.5f,.019f);
            Disc(dark,.14f,2.42f,.012f);
            Disc(lamp,.145f,1.68f,.006f);
            Disc(gun,.15f,1.62f,.006f);
            y.Block(new(x,.104f,z),new(3.45f,.092f,3.45f),Quaternion.identity,Surface.Steel);
            for(int i=0;i<80;i++)
            {
                float a=i*PI/40;
                Vector3 r=new(Sin(a),0,Cos(a));
                y.Beam(i%5==0?paint:rail,Pad+r*1.97f-Vector3.up*.041f,
                    Pad+r*(i%5==0?2.31f:2.11f)-Vector3.up*.041f,.027f);
                if(i%5==0) y.Beam(dark,Pad+r*.87f-Vector3.up*.032f,Pad+r*1.86f-Vector3.up*.032f,.023f);
                if(i%2==0) y.Beam(rail,Pad+r*2.27f-Vector3.up*.05f,Pad+r*2.27f-Vector3.up*.034f,.052f,true);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Box(rail,.19f*s,.152f,0,.16f,.006f,.33f);
                Box(dark,.19f*s,.156f,0,.13f,.004f,.31f);
                Box(paint,s*4.34f,2,-7.6f,.18f,4,.32f);
                Box(lamp,s*4.34f,2,-7.79f,.06f,3.4f,.07f);
                Box(paint,s*1.31f,.011f,-6.5f,.078f,.015f,7.48f);
                for(int i=0;i<8;i++) Box(i%3==0?amber:rail,s*1.13f,.012f,-3.2f-i*.85f,.11f,.014f,.35f);
                // Paired hydraulic columns and an overhead crosshead.
                float u=s*2.06f;
                Box(dark,u,.27f,.65f,.98f,.4f,1.38f,true);
                Box(gun,u,2.04f,.65f,.52f,3.66f,.74f,true);
                Box(paint,u,2,.205f,.41f,3.4f,.15f);
                Box(dark,u,2,.119f,.25f,3.08f,.047f);
                Box(lamp,u,2,.087f,.055f,2.92f,.02f);
                for(int j=-1;j<=1;j+=2)
                    y.Beam(rail,new(x+u+.36f*j,.37f,z+.49f),new(x+u+.36f*j,3.83f,z+.49f),.11f,true);
                for(int j=0;j<14;j++) Box(rail,u,.52f+.224f*j,.073f,.115f,.021f,.024f);
                y.Beam(gun,new(x+u,2.8f,z+.65f),new(x+u*.54f,3.86f,z+.65f),.23f);
                // Ribbed rear wall, service cabinets and roof trusses.
                for(int i=0;i<7;i++)
                {
                    float v=-6+i*4;
                    Box(gun,9.53f*s,4.5f,v,.3f,9,.27f);
                    y.Beam(gun,new(x+9.5f*s,6.2f,z+v),new(x+6.4f*s,8.82f,z+v),.19f);
                    Box(lamp,5.6f*s,8.34f,v,.24f,.12f,3.4f);
                    Box(gun,(i+1)*s,2.4f,4.56f,.94f,4.8f,.26f);
                    for(int j=0;j<6;j++) Box(rail,(i+1)*s,1.26f+.1f*j,4.39f,.63f,.036f,.07f);
                }
                Box(lamp,1.39f*s,2.03f,4.25f,.095f,3.77f,.08f);
                Box(paint,3.8f*s,2.4f,4.23f,.22f,4.8f,.22f);
                Box(rail,3.35f*s,1.16f,3.34f,1.76f,.12f,1.05f);
                Box(dark,3.35f*s,.57f,3.34f,1.66f,1.14f,.91f,true);
                for(int j=0;j<5;j++) Box(gun,3.35f*s,.2f+j*.19f,2.86f,1.48f,.155f,.08f);
                for(int j=0;j<3;j++) Box(j==0?amber:lamp,3.83f*s,1.44f+.16f*j,4.04f,.16f,.056f,.12f);
                var light=new GameObject("Bay flood").AddComponent<Light>();
                light.transform.SetParent(y.Root,false);
                light.transform.position=new(x+s*2.4f,3.34f,z-1.5f);
                light.type=LightType.Point;
                light.range=9;
                light.color=s<0?new Color(.52f,.84f,1):new Color(1,.81f,.61f);
                light.intensity=19;
            }
            Box(dark,0,2.5f,4.73f,15,5,.4f,true);
            Box(gun,0,4,.65f,4.84f,.43f,.82f,true);
            Box(paint,0,4,.20f,4.61f,.19f,.1f);
            Box(lamp,0,3.74f,.43f,3.6f,.09f,.27f);
            Box(rail,0,3.49f,.68f,.22f,.67f,.21f);
            Box(gun,0,3.17f,.68f,.49f,.36f,.44f);
            Box(amber,0,3.11f,.44f,.39f,.055f,.048f);
            y.Sign("IRON LEGACY",new(x,2.95f,z+4.22f),.295f,Color.white);
            y.Sign("MK3    /    ASSEMBLY",new(x,2.46f,z+4.22f),.17f,new Color(1,.64f,.14f));
        }
    }
}
