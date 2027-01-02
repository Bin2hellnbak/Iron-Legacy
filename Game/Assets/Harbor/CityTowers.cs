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

        static readonly string[] Fronts={"S A L T    /    W O R K S","A T L A S","H A R B O U R   H O U S E",
            "P I L O T    /    0 3","M A R K E T","P O R T    A U T H O R I T Y","N O R T H    S H I P P I N G",
            "M E R I D I A N","T H E    E X C H A N G E","C U S T O M S","P I E R    O F F I C E",
            "C A B L E    H O U S E","S T A T I O N    /    1 2","T H E    Y A R D","W E S T    C O A S T",
            "S I G N A L","D R Y    D O C K","T I D E W A Y","B R E A K W A T E R","A N C H O R",
            "S A I L    L O F T","F L E E T","B E A C O N","S H I P W R I G H T","E A S T",
            "C H A N N E L","W A T E R L I N E"};

        void Shopfront(float x,float front,float width,int id)
        {
            // Independent awnings over the two outer bays of the market buildings.
            for(int s=-1;s<=1;s+=2)
            {
                float centre=x+s*width*.365f, span=width*.213f;
                var canvas=id==4||id==20?copper:hull;
                for(int j=-4;j<=4;j++)
                {
                    float u=centre+j*span/9;
                    var colour=Abs(j)==3?trim:canvas;
                    y.Box(colour,u,2.98f,front-.96f,span/9,.091f,1.97f,false,-15);
                    y.Box(colour,u,2.66f,front-1.89f,span/9,.21f,.066f);
                }
                for(int k=-1;k<=1;k+=2)
                {
                    float u=centre+k*span*.47f;
                    y.Beam(iron,new(u,2.1f,front-.12f),new(u,2.68f,front-1.84f),.059f);
                }
                y.Box(timber,centre,.91f,front-.17f,span,.12f,.56f);
            }
        }

        void Lobby(float x,float z,float w,float d,int id,Material pane,Material wall)
        {
            float front=z-d*.5f;
            bool shops=id is 4 or 10 or 12 or 15 or 20 or 22 or 26;
            if(shops)Shopfront(x,front,w,id);
            y.Box(iron,x,2.2f,z,w,4.4f,d,true);
            y.Box(pane,x,2,z,w+.04f,4,d+.04f);
            y.Box(wall,x,4,z,w+1,.7f,d+1);
            y.Box(zinc,x,.24f,z,w+.21f,.48f,d+.21f);
            y.Box(iron,x,3.46f,z,w+.86f,.38f,d+.86f);
            for(int s=-1;s<=1;s+=2)
            {
                float left=x+s*(w/2+.08f);
                for(int k=-4;k<=4;k++)
                {
                    float r=Abs(k)==4?.67f:.19f;
                    y.Box(wall,left,1.84f,z+k*d/8,r,3.68f,r);
                    if(s==1 || k!=0)y.Box(wall,x+k*w/8,1.84f,z+s*(d/2+.08f),r,3.68f,r);
                }
                for(int k=1;k<=(shops?1:3);k++)
                {
                    float u=x+s*w*(k+.5f)/8;
                    for(int j=0;j<5;j++)y.Box(id%2==0?brass:zinc,u,2.63f+j*.12f,front-.13f,w/8-.19f,.048f,.32f);
                }
                y.Box(hull,x+s*.82f,1.44f,front-.145f,1.61f,2.88f,.16f);
                y.Box(zinc,x+s*1.66f,1.45f,front-.245f,.102f,2.9f,.23f);
                y.Box(brass,x+s*.16f,1.45f,front-.3f,.05f,1.22f,.085f);
                y.Box(iron,x+s*1.39f,2.91f,front-.68f,.053f,.175f,1.31f);
                y.Beam(zinc,new(x+s*3.1f,3.8f,front-.54f),new(x+s*3.1f,3.1f,front-2),.052f,true);
                y.Box(lamp,x+s*2.72f,3.01f,front-1.31f,.11f,.045f,1.5f);
                y.Box(chalk,x+s*4.92f,.32f,front-1.32f,2.56f,.64f,1.28f,true);
                y.Box(iron,x+s*4.92f,.65f,front-1.32f,2.59f,.08f,1.31f);
                Tree(x+s*4.92f,front-1.32f,true,.78f);
                y.Box(grass,x+s*4.92f,.72f,front-1.32f,2.34f,.17f,1.12f);
            }
            y.Box(id%3==1?copper:iron,x,3.22f,front-1.09f,7.4f,.34f,2.2f,true);
            if(id%3!=2)
            {
                float side=x-w*.5f-.25f;
                y.Box(iron,side,1.46f,z+2,.64f,2.92f,4.62f,true);
                for(int j=0;j<13;j++)y.Box(shutter,side-.33f,.21f+j*.2f,z+2,.093f,.153f,4.36f);
                y.Box(paint,side-.4f,.38f,z+2,.056f,.081f,4.29f);
                y.Box(zinc,side-.38f,3.04f,z+2,1.47f,.17f,5.16f);
                y.Box(lamp,side-.88f,2.92f,z+2,.11f,.069f,3.96f);
                for(int j=-1;j<=1;j+=2)
                {
                    var p=new Vector3(side-.99f,0,z+2+j*2.37f);
                    y.Beam(iron,p,p+Vector3.up*.92f,.19f,true);
                    y.Beam(paint,p+Vector3.up*.65f,p+Vector3.up*.83f,.20f,true);
                }
            }
            y.Box(brass,x,3.37f,front-2.19f,7.48f,.072f,.09f);
            y.Box(rubber,x,3.16f,front-2.2f,7.4f,.31f,.05f);
            y.Sign(Fronts[id],new(x,3.153f,front-2.237f),.225f,Color.white);
            y.Box(iron,x,2.91f,front-.19f,3.49f,.13f,.32f);
            y.Box(rubber,x,.046f,front-1.4f,3.73f,.045f,1.94f);
            for(int k=-2;k<=2;k++)y.Box(zinc,x,.071f,front-1.4f+k*.31f,3.71f,.01f,.016f);
        }

        void Tower(float x,float z,int floors,int id,bool pad)
        {
            var wall=walls[id%walls.Length];
            var pane=(id%3) switch {0=>teal,1=>blue,_=>pearl};
            var accent=id%2==0?brass:zinc;
            float h=floors*4;
            float w=pad?25:19+id*5%9,d=pad?25:18+id*7%9;
            // Leave a walkable pavement along the short east block.
            if(id==23)d=20;
            bool crown=floors>=13&&!pad;
            Lobby(x,z,w,d,id,pane,wall);
            for(int f=1;f<floors;f++)
            {
                bool step=crown && (f==floors-5 || f==floors-2);
                if(step)
                {
                    y.Box(chalk,x,f*4+.04f,z,w,.08f,d);
                    w-=3;d-=3;
                }
                float y0=f*4;
                y.Box(pane,x,y0+2,z,w,4,d);
                if(f==1 || step)
                {
                    int end=!crown || f==floors-2?floors:f==1?floors-5:floors-2;
                    y.Block(new(x,(f+end)*2,z),new(w,(end-f)*4,d),Quaternion.identity);
                    // Full-height corner piers and fins sit in front of the glass.
                    for(int side=-1;side<=1;side+=2)
                    for(int j=-4;j<=4;j++)
                    {
                        bool corner=Abs(j)==4, spine=(id%4==1 && Abs(j)==2) || (id%4==0 && j==-3);
                        bool fin=id%4==2 || id==7;
                        float r=corner?.51f:spine?1.02f:fin?.115f:.083f;
                        float depth=corner?.54f:spine?.72f:fin?.46f:.18f;
                        var bar=corner||spine?wall:fin?accent:iron;
                        y.Box(bar,x+j*w/8,(f+end)*2,z+side*(d/2+.066f),r,(end-f)*4,depth);
                        y.Box(bar,x+side*(w/2+.066f),(f+end)*2,z+j*d/8,depth,(end-f)*4,r);
                    }
                }
                bool top=f==floors-1, balcony=id%4==3 && f%3==0;
                float band=balcony?1.35f:top?.85f:id%4==2?.16f:.39f;
                y.Box(wall,x,y0+3.66f,z,w+band,.68f,d+band);
                y.Box(iron,x,y0+3.29f,z,w+band+.035f,.11f,d+band+.035f);
                if(top||balcony||f%6==0)
                    y.Box(top && id%3==1?lamp:accent,x,y0+3.91f,z,w+band+.08f,.085f,d+band+.08f);
                if(id%4==0 && !top)
                {
                    for(int j=0;j<3;j++)y.Box(accent,x,y0+2.71f+j*.18f,z,w+.69f,.048f,d+.69f);
                }
            }
            if(pad) { LandingPad(x,z,h); return; }
            y.Box(chalk,x,h+.065f,z,w-.3f,.13f,d-.3f);
            ServiceRoof(x,z,w,d,h);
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

        void ServiceRoof(float x,float z,float w,float d,float h)
        {
            for(int s=-1;s<=1;s+=2)
            {
                y.Box(iron,x+s*(w/2-.11f),h+.23f,z,.28f,.46f,d);
                y.Box(iron,x,h+.23f,z+s*(d/2-.11f),w-.5f,.46f,.28f);
                y.Box(zinc,x+s*(w/2-.11f),h+.49f,z,.33f,.065f,d+.1f);
                y.Box(zinc,x,h+.49f,z+s*(d/2-.11f),w-.55f,.065f,.33f);
                y.Box(shutter,x+s*1.64f,h+1.6f,z-3.05f,2.25f,1.72f,.14f);
                for(int j=0;j<8;j++)y.Box(iron,x+s*1.64f,h+.79f+j*.21f,z-3.18f,2.18f,.081f,.21f);
                float u=x+s*4.42f;
                y.Beam(zinc,new(u,h+.52f,z-3),new(u,h+.52f,z+4),.47f,true);
                for(int j=-2;j<=3;j++)y.Box(iron,u,h+.31f,z+j,.65f,.62f,.083f);
                y.Beam(zinc,new(u,h+.52f,z-3),new(x+s*2.8f,h+.52f,z-3),.47f,true);
                y.Beam(zinc,new(u,h+.52f,z+4),new(x+s*2.8f,h+.52f,z+4),.47f,true);
            }
            y.Box(zinc,x,h+3.04f,z,7.32f,.09f,6.24f);
        }

        void LandingPad(float x,float z,float h)
        {
            // Cap the tower completely, covering the flush glass and fascia
            // tops. Paint the marking with a single strip without overlapping joints.
            y.Box(road,x,h+.12f,z,25.98f,.24f,25.98f,true,0,Surface.Steel);
            for(int s=-1;s<=1;s+=2)
            {
                y.Box(zinc,x+s*11.64f,h+.12f,z,.22f,.23f,23.52f);
                y.Box(zinc,x,h+.12f,z+s*11.64f,23.06f,.23f,.22f);
                for(int j=-5;j<=5;j++)
                {
                    y.Box(iron,x+s*11.92f,h+.15f,z+2*j,.33f,.28f,1.95f);
                    y.Box(iron,x+2*j,h+.15f,z+s*11.92f,1.95f,.28f,.33f);
                    y.Box(zinc,x+s*11.92f,h+.30f,z+2*j,.22f,.03f,.091f);
                    y.Box(zinc,x+2*j,h+.30f,z+s*11.92f,.091f,.03f,.22f);
                }
            }
            Vector3 On(float r,int k) => new(x+r*Sin(k*PI/32),h+.264f,z+r*Cos(k*PI/32));
            var ring=new Vector3[128];
            var indices=new int[384];
            for(int i=0;i<64;i++)
            {
                int v=i*2,b=i*6,next=(v+2)%128;
                ring[v]=On(7.9f,i);
                ring[v+1]=On(8.1f,i);
                indices[b]=v;indices[b+1]=v+1;indices[b+2]=next;
                indices[b+3]=next;indices[b+4]=v+1;indices[b+5]=next+1;
                if(i%2==0) y.Beam(trim,On(9.7f,i),On(9.7f,i+1),.07f);
                if(i%4==0){var p=On(10.63f,i);y.Box(iron,p.x,h+.28f,p.z,.49f,.094f,.49f);y.Box(lamp,p.x,h+.34f,p.z,.23f,.06f,.23f);}
            }
            for(int s=-1;s<=1;s+=2)
            {
                y.Box(trim,x+2*s,h+.26f,z,1.3f,.03f,8);
                y.Box(lamp,x+12.83f*s,h-.88f,z,.18f,.42f,21);
                y.Box(lamp,x,h-.88f,z+12.83f*s,21,.42f,.18f);
            }
            var marking=new Mesh {name="Landing circle",vertices=ring,triangles=indices};
            marking.RecalculateNormals();
            y.Batch(marking,paint);
            y.Box(trim,x,h+.26f,z,2.7f,.03f,1.23f);
        }
    }
}
