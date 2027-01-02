using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Local coordinates are metres. The north road and the two east-west
    // bridges form a continuous loop around the channel at sea-wall height.
    sealed partial class CoastalCity
    {
        readonly Yard y;
        readonly Material road, stone, trim, iron, paint, copper, blue, teal, pearl, lamp, grass;
        readonly Material zinc, brass, timber, bark, rubber, chalk, fender, hull, canopy, shutter;
        readonly Material[] walls;
        readonly System.Collections.Generic.List<Light> street=new();
        const float East=-20, Channel=112;
        public CoastalCity(Yard yard)
        {
            y=yard;
            lamp=new Material(Resources.Load<Shader>("Harbor/CityLamp"));
            road=y.Tiled("9EABB2",4,"Slab",.23f);
            stone=y.Tiled("FCFDFF",5.5f);
            chalk=y.Tiled("E6E7E2",3.6f);
            trim=y.Finish("DEDCD0","",.42f,.28f);
            iron=y.Finish("32414A","",.51f,.37f);
            zinc=y.Finish("96A1A5","",.58f,.54f);
            brass=y.Finish("B1885F","",.53f,.46f);
            copper=y.Finish("B75132","",.42f,.26f);
            paint=y.Finish("F3B947");
            rubber=y.Finish("1A252B");
            hull=y.Finish("344D5B","",.6f,.26f);
            fender=y.Tiled("BF9985",2.6f,"rusty_metal_02_diff_1k",.36f,.18f);
            bark=y.Finish("917F72","rusty_metal_02_diff_1k");
            timber=y.Tiled("DCAD80",2.35f);
            grass=y.Tiled("A6C280",2.1f,"aerial_rocks_04_diff_1k");
            grass.color*=1.45f;
            walls=new[]{hull,stone,trim,y.Tiled("F1BA94",3.1f),zinc};
            shutter=y.Finish("485456","",.37f,.22f);
            canopy=Foliage();
            var sky=Resources.Load<Texture2D>("Harbor/kloofendal_48d_partly_cloudy_puresky_1k");
            Material Glazing(string hex)
            {
                var m=new Material(Resources.Load<Shader>("Harbor/CityGlass"));
                ColorUtility.TryParseHtmlString("#"+hex,out var tint);
                m.SetColor("_Tint",tint);
                m.mainTexture=sky;
                return m;
            }
            blue=Glazing("82A9BD");
            teal=Glazing("79ADAA");
            pearl=Glazing("C2C8C5");
        }

        public void Build()
        {
            Crossing(36,88,0,true,0);
            Crossing(30,144,East,false,1);
            Crossing(96,144,Channel,false,2);
            Crossing(HighPass.Shore,-116,HighPass.Origin.x,true,3);
            y.Section("Meridian / central waterfront");
            Island(-144,96,88,248,new[]{-96,-48,0,48},new[]{112,160,208});
            // A low waterfront, stepped business district and a tall centre.
            int[,] north={{7,12,9,6,8},{14,21,27,17,10},{6,9,11,7,5}};
            for(int row=0;row<3;row++)
            for(int col=0;col<5;col++)
            {
                int id=row*5+col;
                float x=-120+48*col, z=row==2?228:136+48*row;
                if(id==1 || id==9) Park(x,z);
                else Tower(x,z,north[row,col],id,id==2||id==8);
            }
            Skywalk(0,184,35);
            y.Box(hull,0,35,181.68f,14.8f,1.83f,.26f);
            y.Sign("M E R I D I A N",new(0,35,181.53f),1.25f,Color.white);
            Promenade();
            y.Section("Tideway / east marina");
            Island(144,288,-116,184,new[]{168,216,264},new[]{-68,-20,28,76,112,160});
            int[,] east={{5,8},{8,5},{7,13},{16,10},{5,6},{8,15}};
            float[] blocks={-92,-44,4,52,94,136};
            for(int r=0;r<6;r++)
            for(int c=0;c<2;c++)
            {
                int id=15+r*2+c;
                if(id==19||id==24) Park(192+48*c,blocks[r]);
                else Tower(192+48*c,blocks[r],east[r,c],id,id==17||id==21);
            }
            Skywalk(216,52,24);
            Marina();
            Shoreline();
        }

        void Island(int left,int right,int south,int north,int[] xs,int[] zs)
        {
            int w=right-left,d=north-south;
            y.Box(stone,left+w/2,-1.6f,south+d/2,w,3.2f,d,true);
            y.Box(stone,left+w/2,-7.9f,south+d/2,w-.03f,9.42f,d-.03f,true);
            foreach(int x in xs) Lane(x,south,north,zs,true);
            // End the east lanes on the forecourt, before the terrace doors.
            foreach(int z in zs) Lane(z,left,right==288?269:right,xs,false);
            // Stand well clear of the crossing mouths and road centre lines.
            for(int i=0;i<xs.Length;i++)
            for(int j=0;j<zs.Length;j++)
            {
                int x=xs[i],z=zs[j];
                for(int k=-4;k<=4;k++)
                {
                    y.Box(trim,x+k,.045f,z-6,.51f,.02f,1.7f);
                    if(x!=264)y.Box(trim,x+6,.045f,z+k,1.7f,.02f,.51f);
                }
                Corner(x,z);
                LightPost(x-7,z-7);
                if(x!=264 && (i+j)%2==0) LightPost(x+7,z+7);
            }
        }

        void Lane(int line,int start,int end,int[] crosses,bool north)
        {
            void Strip(Material m,float u,float v,float h,float w,float d,float thickness=.012f)
            {
                if(north)y.Box(m,line+u,h,v,w,thickness,d);
                else y.Box(m,v,h,line+u,d,thickness,w);
            }
            float middle=(start+end)*.5f;
            Strip(road,0,middle,north?.009f:.024f,10,end-start);
            for(int i=start+2;i<end;i+=4)
            {
                bool clear=true;
                foreach(int cross in crosses) if(Abs(i-cross)<8) clear=false;
                if(!clear) continue;
                Strip(paint,0,i,.046f,.116f,2.14f);
                for(int s=-1;s<=1;s+=2)
                {
                    Strip(trim,s*4.54f,i,.046f,.08f,3.99f);
                    Strip(iron,s*4.88f,i,.035f,.23f,3.99f);
                    Strip(chalk,s*5.15f,i,.057f,.37f,3.975f,.115f);
                    Strip(stone,s*6.71f,i,.022f,2.73f,3.97f,.044f);
                    Strip(zinc,s*8.135f,i,.032f,.065f,3.97f);
                    if((i-start)%20!=10)continue;
                    Strip(rubber,s*4.78f,i,.048f,.388f,.92f);
                    for(int j=-3;j<=3;j++) Strip(zinc,s*4.78f,i+.115f*j,.057f,.346f,.043f);
                }
            }
        }

        void Corner(int x,int z)
        {
            // Offset street furniture from the actual walking and driving lines.
            float u=x-7,v=z-7;
            y.Beam(zinc,new(u,4.13f,v),new(u+1.85f,4.13f,v),.054f,true);
            y.Box(hull,u+1,3.87f,v,1.79f,.48f,.075f);
            y.Box(paint,u+.16f,3.87f,v-.045f,.085f,.47f,.031f);
            int block=x<140?(x+96)/48:(x-168)/48;
            string number=(1+block*10+RoundToInt((z+68)/32f)).ToString("00");
            y.Sign((x<140?"QUAY  /  ":"DOCK  /  ")+number,new(u+1,3.88f,v-.047f),.22f,Color.white);
            y.Box(iron,u,2.68f,v+.15f,.51f,.8f,.37f);
            for(int j=0;j<2;j++)
            {
                var p=new Vector3(u,2.51f+j*.337f,v+.34f);
                y.Beam(j==0?lamp:copper,p,p+Vector3.forward*.056f,.23f,true);
                y.Box(rubber,u,p.y+.14f,v+.43f,.41f,.045f,.24f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float a=x+s*5.77f,b=z+s*5.77f;
                y.Beam(iron,new(a,0,b),new(a,.88f,b),.17f,true);
                y.Beam(paint,new(a,.7f,b),new(a,.79f,b),.18f,true);
                y.Beam(zinc,new(a,.88f,b),new(a,.925f,b),.17f,true);
            }
            y.Box(trim,x-2.4f,.047f,z-7.42f,4.32f,.012f,.21f);
            if(x!=264)y.Box(trim,x+7.42f,.047f,z-2.4f,.21f,.012f,4.32f);
        }

        public void LightCity(float night)
        {
            foreach(var l in street)
            {
                l.enabled=night>.015f;
                l.intensity=night*82;
            }
        }

        void LightPost(float x,float z)
        {
            var l=new GameObject("Street lantern").AddComponent<Light>();
            l.transform.SetParent(y.Root,false);
            l.transform.SetPositionAndRotation(new(x,5,z),Quaternion.Euler(90,0,0));
            l.type=LightType.Spot;
            l.color=new Color(1,.86f,.67f);
            l.range=15;
            l.spotAngle=123;
            l.innerSpotAngle=77;
            l.shadows=LightShadows.None;
            street.Add(l);
            y.Beam(iron,new(x,.12f,z),new(x,5.2f,z),.13f,true);
            y.Block(new(x,2.6f,z),new(.16f,5.2f,.16f),Quaternion.identity);
            y.Box(chalk,x,.28f,z,.46f,.56f,.46f);
            y.Box(iron,x,.58f,z,.42f,.049f,.42f);
            y.Beam(zinc,new(x,4.63f,z),new(x,5.14f,z+.74f),.078f,true);
            y.Beam(iron,new(x,.61f,z),new(x,1.27f,z),.21f,true);
            y.Box(iron,x,5.21f,z,.42f,.18f,1.64f);
            y.Box(lamp,x,5.061f,z,.388f,.128f,1.47f);
            y.Beam(paint,new(x,1,z),new(x,1.12f,z),.218f,true);
        }
    }
}
