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
                for(int s=-1;s<=1;s+=2)
                {
                    y.Box(chalk,u+6*s,.091f,v,.21f,.18f,12.21f);
                    y.Box(chalk,u,.091f,v+6*s,11.79f,.18f,.21f);
                }
                for(int s=-1;s<=1;s+=2) Tree(u+s*3.45f,v+row*5.31f,true,.07f);
                Tree(u+side*2,v);
                Tree(u-side*2,v+row*3.1f);
                Bench(u,v-6.7f*row);
            }
            // Open paths through the four lawns meet at a sculptural beacon.
            y.Box(chalk,x,.09f,z,5.52f,.18f,5.52f);
            y.Box(zinc,x,.21f,z,4.58f,.09f,4.58f);
            y.Box(iron,x,.36f,z,3.8f,.72f,3.8f,true);
            y.Box(brass,x,.74f,z,3.86f,.059f,3.86f);
            for(int j=0;j<18;j++)
            {
                float a=j*.38f;
                y.Beam(j%3==0?lamp:copper,new(x+1.52f*Sin(a),.8f+j*.39f,z+1.52f*Cos(a)),
                    new(x-1.52f*Sin(a),.8f+j*.39f,z-1.52f*Cos(a)),.27f);
            }
            y.Box(iron,x,3.8f,z,.44f,7.2f,.44f,true);
        }

        void Bench(float x,float z)
        {
            for(int j=-1;j<=1;j++) y.Box(timber,x,.51f,z+j*.19f,2.45f,.12f,.16f);
            for(int s=-1;s<=1;s+=2) y.Box(iron,x+s*.83f,.23f,z,.15f,.46f,.57f);
            for(int s=-1;s<=1;s+=2)
            {
                y.Beam(iron,new(x+s*.83f,.46f,z+.2f),new(x+s*.83f,1.04f,z+.36f),.092f);
                y.Beam(iron,new(x+s*1.08f,.46f,z-.23f),new(x+s*1.08f,.78f,z-.23f),.047f);
                y.Beam(iron,new(x+s*1.08f,.78f,z-.23f),new(x+s*1.08f,.78f,z+.35f),.047f);
            }
            for(int j=0;j<3;j++) y.Box(timber,x,.68f+j*.14f,z+.19f+j*.04f,2.45f,.11f,.08f,false,15);
            y.Block(new(x,.28f,z),new(2.45f,.56f,.55f),Quaternion.identity);
        }

        void Shelter(float x,float z,string name)
        {
            // On the landward side of the promenade, clear of the through path.
            y.Box(iron,x,2.77f,z,5.8f,.18f,2.11f,true);
            y.Box(zinc,x,2.89f,z,5.91f,.07f,2.16f);
            y.Box(lamp,x,2.65f,z-.61f,5.4f,.063f,.12f);
            y.Box(hull,x,2.61f,z-1.05f,5.81f,.37f,.099f);
            y.Sign(name,new(x,2.61f,z-1.11f),.226f,Color.white);
            for(int s=-1;s<=1;s+=2)
            {
                float u=x+s*2.56f;
                y.Box(iron,u,1.36f,z+.7f,.14f,2.72f,.14f,true);
                y.Beam(zinc,new(u,2,z+.7f),new(u,2.7f,z-.74f),.077f);
                y.Box(chalk,u,.21f,z+.7f,.33f,.42f,.33f);
            }
            for(int j=0;j<10;j++) y.Box(timber,x,1.14f+j*.126f,z+.71f,5.18f,.082f,.089f);
            Bench(x-.29f,z+.21f);
            y.Box(hull,x+1.75f,1.56f,z+.52f,1.07f,1.61f,.16f);
            y.Box(trim,x+1.75f,1.56f,z+.421f,.87f,1.4f,.043f);
            y.Box(copper,x+1.53f,1.6f,z+.391f,.07f,1.04f,.026f);
            for(int j=0;j<5;j++) y.Box(iron,x+1.78f,1.14f+j*.23f,z+.39f,.54f,.046f,.022f);
        }

        void Promenade()
        {
            for(int i=-8;i<=6;i++)
            {
                float x=i*14;
                if(Abs(x)<10 || Abs(x+96)<8 || Abs(Abs(x)-48)<8) continue;
                y.Box(iron,x,.225f,97,6,.45f,3,true);
                y.Box(grass,x,.615f,97,5.7f,.085f,2.68f);
                y.Box(chalk,x,.51f,97,6.1f,.14f,3.12f);
                Tree(x,97);
                for(int s=-1;s<=1;s+=2) Tree(x+s*1.36f,97,true,.59f);
                Bench(x,94);
                LightPost(x,101);
            }
            Shelter(-72,102.5f,"0 3    /    F E R R Y");
            Shelter(24,102.5f,"0 7    /    M E R I D I A N");
            y.Box(chalk,-82,-.23f,81,50,.46f,14,true);
            for(int j=0;j<20;j++)
            {
                float u=-105.75f+j*2.5f;
                y.Box(fender,u,-1.26f,74.3f,.35f,2.95f,.67f);
                y.Box(paint,u,.011f,74.84f,2.28f,.022f,.14f);
                y.Box(iron,u,4.12f,77,.13f,.41f,6.2f);
            }
            for(int i=-7;i<=7;i++)
            {
                float x=-82+i*3.2f;
                y.Box(trim,x,2.25f,79,.22f,4.5f,.22f,true);
                var tip=new Vector3(x,6.5f+Cos(i*.65f),86);
                var low=new Vector3(x,4.45f,75);
                y.Beam(copper,low,tip,.28f);
                y.Beam(zinc,new(x,3.15f,79),low,.11f);
                y.Beam(zinc,new(x,4.34f,79),tip,.134f);
                y.Box(iron,x,.45f,79,.46f,.9f,.46f);
                y.Box(lamp,x,3.91f,79,.15f,.09f,4.12f);
                if(i<7)
                {
                    var next=new Vector3(x+3.2f,6.5f+Cos((i+1)*.65f),86);
                    for(int j=1;j<=7;j++)
                        y.Beam(j==7?iron:zinc,Vector3.Lerp(low,tip,j/7f),
                            Vector3.Lerp(low+Vector3.right*3.2f,next,j/7f),.11f);
                }
                if(i%3==0)Bench(x,80.4f);
            }
            y.Box(iron,-82,4.18f,79,46,.46f,6,true);
            y.Box(hull,-82,3.52f,76,13,.94f,.18f);
            y.Sign("F E R R Y     /     0 3",new(-82,3.55f,75.89f),.76f,Color.white);
        }

        void Marina()
        {
            for(int i=-5;i<=8;i++)
            {
                float z=i*15+1;
                if(Abs(z-East)<10||Abs(z-Channel)<10||Abs(z-56)<8) continue;
                Tree(155,z);
                LightPost(148,z);
            }
            Shelter(155,56,"0 2    /    M A R I N A");
            y.Box(iron,146,2.35f,40,3.08f,.88f,.14f);
            y.Box(zinc,146,1,40,.15f,2,.11f);
            y.Sign("T I D E W A Y",new(146,2.5f,39.92f),.295f,Color.white);
            y.Sign("M A R I N A   /   0 2",new(146,2.14f,39.92f),.152f,Color.white);
            // Pier heads and moored sailboats on the sheltered channel.
            for(int jetty=0;jetty<3;jetty++)
            {
                float z=14+jetty*29;
                y.Box(timber,126,-.3f,z,36,.6f,3.45f,true,0,Surface.Wood);
                for(int j=0;j<96;j++)y.Box(iron,108+.375f*j,.004f,z,.018f,.009f,3.42f);
                y.Box(fender,126,-.33f,z+1.72f,36,.48f,.14f);
                y.Box(zinc,126,.042f,z-1.68f,36,.093f,.12f);
                for(int j=0;j<8;j++)
                {
                    y.Box(iron,110+4*j,-6,z-1.58f,.24f,13,.24f);
                    y.Box(lamp,110+4*j,.56f,z-1.58f,.28f,.18f,.28f);
                }
                for(int i=0;i<4;i++)
                {
                    float x=112+i*8;
                    y.Box(iron,x,-6.48f,z+1.26f,.42f,12,.42f,true);
                    for(int s=-1;s<=1;s+=2)
                    {
                        y.Box(zinc,x+s*2,.13f,z+1.53f,.54f,.06f,.11f);
                        y.Box(iron,x+s*2,.07f,z+1.53f,.15f,.14f,.1f);
                    }
                    Sailboat(x,z+8.3f,jetty*4+i);
                }
            }
        }
    }
}
