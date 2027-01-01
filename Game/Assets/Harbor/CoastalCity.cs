using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Local coordinates are metres. The north road and the two east-west
    // bridges form a continuous loop around the channel at sea-wall height.
    sealed partial class CoastalCity
    {
        readonly Yard y;
        readonly Material road, stone, trim, iron, paint, copper, blue, teal, pearl, lamp, cool, warm, leaf, grass;
        readonly Material[] walls;
        readonly System.Collections.Generic.List<Light> street=new();
        const float East=-20, Channel=112;
        public CoastalCity(Yard yard,Material window)
        {
            y=yard;
            warm=window;
            lamp=y.Finish("EBFAFF");
            cool=y.Finish("38677D","",.75f,.4f);
            road=y.Finish("474F59","Slab");
            stone=y.Finish("C5CBD0","Slab");
            trim=y.Finish("DDE5DF");
            iron=y.Finish("293747","",.46f,.29f);
            copper=y.Finish("DB5D38","",.43f,.2f);
            paint=y.Finish("FFC443");
            blue=y.Finish("295572","",.85f,.45f);
            teal=y.Finish("277283","",.78f,.33f);
            pearl=y.Finish("8DAFBD","",.71f,.4f);
            leaf=y.Finish("37775B");
            grass=y.Finish("61894A");
            walls=new[]{iron,stone,trim,y.Finish("BA8862"),y.Finish("517080")};
        }

        public void Build()
        {
            Crossing(36,88,0,true,0);
            Crossing(30,144,East,false,1);
            Crossing(96,144,Channel,false,2);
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
            y.Sign("M E R I D I A N",new(0,35,181.85f),1.25f,Color.white);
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
            foreach(int x in xs) Lane(x,south,north,zs,true);
            foreach(int z in zs) Lane(z,left,right,xs,false);
            // Stand well clear of the crossing mouths and road centre lines.
            for(int i=0;i<xs.Length;i++)
            for(int j=0;j<zs.Length;j++)
            {
                int x=xs[i],z=zs[j];
                for(int k=-4;k<=4;k++)
                {
                    y.Box(trim,x+k,.045f,z-6,.51f,.02f,1.7f);
                    y.Box(trim,x+6,.045f,z+k,1.7f,.02f,.51f);
                }
                LightPost(x-7,z-7);
                if((i+j)%2==0) LightPost(x+7,z+7);
            }
        }

        void Lane(int line,int start,int end,int[] crosses,bool north)
        {
            void Strip(Material m,float u,float v,float h,float w,float d)
            {
                if(north) y.Box(m,line+u,h,v,w,.012f,d);
                else y.Box(m,v,h,line+u,d,.012f,w);
            }
            float middle=(start+end)*.5f;
            Strip(road,0,middle,north?.009f:.024f,10,end-start);
            for(int i=start+2;i<end;i+=4)
            {
                bool clear=true;
                foreach(int cross in crosses) if(Abs(i-cross)<8) clear=false;
                if(!clear) continue;
                Strip(paint,0,i,.046f,.14f,2.25f);
                for(int s=-1;s<=1;s+=2) Strip(trim,s*4.54f,i,.046f,.08f,3.99f);
            }
        }

        public void LightCity(float night)
        {
            lamp.color=Color.Lerp(new Color(.89f,.98f,1),new Color(3,11,16),night);
            cool.color=Color.Lerp(new Color(.21f,.4f,.49f),new Color(.65f,1.63f,2.58f),night);
            foreach(var l in street)
            {
                l.enabled=night>.015f;
                l.intensity=night*63;
            }
        }

        void LightPost(float x,float z)
        {
            var l=new GameObject("Street lantern").AddComponent<Light>();
            l.transform.SetParent(y.Root,false);
            l.transform.SetPositionAndRotation(new(x,5,z),Quaternion.Euler(90,0,0));
            l.type=LightType.Spot;
            l.color=new Color(.72f,.88f,1);
            l.range=15;
            l.spotAngle=123;
            l.innerSpotAngle=77;
            l.shadows=LightShadows.None;
            street.Add(l);
            y.Box(iron,x,2.6f,z,.16f,5.2f,.16f,true);
            y.Box(iron,x,5.21f,z,.42f,.18f,1.64f);
            y.Box(lamp,x,5.1f,z,.38f,.07f,1.47f);
            y.Box(paint,x,.79f,z,.17f,.22f,.17f);
        }
    }
}
