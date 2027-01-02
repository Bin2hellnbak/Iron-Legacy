using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    public sealed class HarborMap
    {
        readonly Yard y = new();
        readonly Material iron, white, yellow, rust, cement, navy, glass, steel, orange, lamps;
        const string Metal = "rusty_metal_02_diff_1k";
        HarborMap()
        {
            iron=y.Finish("303D46","",.44f,.35f);
            lamps=y.Finish("F6F2E5");
            white=y.Finish("E2DDD0");
            yellow=y.Finish("FFB928");
            rust=y.Finish("CD7350",Metal);
            cement=y.Finish("F0F1F0","Slab");
            navy=y.Finish("284960");
            glass=y.Finish("436577","",.88f,.52f);
            steel=y.Finish("9AA4A5","",.52f,.42f);
            orange=y.Finish("DF5220","",.39f,.18f);
        }

        public static Transform Create(out HarborClock clock)
        {
            var map=new HarborMap();
            map.Surroundings();
            map.Pier();
            map.Warehouse();
            map.Deck();
            map.Freight();
            map.Crane();
            var city=new CoastalCity(map.y);
            city.Build();
            map.y.Flush();
            Physics.SyncTransforms();
            clock = new HarborClock(map.y.Root,map.lamps,map.glass,city);
            return map.y.Root;
        }

        void Surroundings()
        {
            var sun=Object.FindAnyObjectByType<Light>();
            sun.transform.rotation=Quaternion.Euler(29,137,0);
            sun.useColorTemperature=false;
            sun.color=new Color(1,.87f,.72f);
            sun.intensity=2.45f;
            sun.shadows=LightShadows.Soft;
            RenderSettings.sun=sun;
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.Exponential;
            RenderSettings.fogDensity=.00265f;
            RenderSettings.fogColor=new Color(.76f,.835f,.88f);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.69f,.79f,.94f);
            RenderSettings.ambientEquatorColor=new Color(.54f,.61f,.67f);
            RenderSettings.ambientGroundColor=new Color(.39f,.365f,.34f);
            var sky=new Material(Resources.Load<Shader>("Harbor/Horizon"));
            sky.mainTexture=Resources.Load<Texture2D>("Harbor/kloofendal_48d_partly_cloudy_puresky_1k");
            RenderSettings.skybox=sky;
            var water=new Material(Resources.Load<Shader>("Harbor/Sea"));
            water.SetTexture("_Slopes",HarborChop.Get());
            y.Box(water,0,-2.17f,-385,4100,.2f,4100);
            var sediment=new Material(Resources.Load<Shader>("Harbor/Reef"));
            sediment.SetFloat("_Bed",1);
            sediment.mainTexture=Resources.Load<Texture2D>("Harbor/aerial_rocks_04_diff_1k");
            y.Box(sediment,0,TidalGarden.Bed-1,-385,4100,2,4100,true);
            var rock=new Material(Resources.Load<Shader>("Harbor/Ridge"));
            rock.mainTexture=Resources.Load<Texture2D>("Harbor/aerial_rocks_04_diff_1k");
            for(int ring=0;ring<2;ring++)
            {
                const int width=320, depth=32;
                var vertices=new Vector3[(width+1)*(depth+1)];
                var uv=new Vector2[vertices.Length];
                var tris=new int[width*depth*6];
                int t=0;
                for(int j=0;j<=depth;j++)
                for(int i=0;i<=width;i++)
                {
                    float a=(float)i/width*2*PI, v=(float)j/depth;
                    float x=Sin(a), z=Cos(a);
                    float r=350+ring*145+v*152+PerlinNoise(5+x*4,5+z*4)*85;
                    r-=150*Max(0,-x)*Max(0,-z+.23f);
                    float n=PerlinNoise(11+x*4+ring,5+z*4);
                    float edge=Pow(Sin(v*PI*.98f),1.7f);
                    float h=edge*(8+92*n*n+58*ring+16*PerlinNoise(x*14+20,z*14+33));
                    h+=edge*(12*PerlinNoise(x*30+v*3+40,z*30+39)+6*PerlinNoise(x*85+v*8+87,z*85+86));
                    int k=j*(width+1)+i;
                    // The southern horizon is now physical, traversable terrain.
                    float coast=SmoothStep(0,1,InverseLerp(-245,-123,z*r));
                    vertices[k]=new Vector3(x*r,h*(.75f+.47f*ring)*coast-13,z*r);
                    uv[k]=new Vector2((float)i/width,v);
                    if (j==depth || i==width) continue;
                    tris[t++]=k; tris[t++]=k+width+1; tris[t++]=k+1;
                    tris[t++]=k+1; tris[t++]=k+width+1; tris[t++]=k+width+2;
                }
                var mesh=new Mesh {name="Breakwater ridge",vertices=vertices,triangles=tris,uv=uv};
                mesh.RecalculateNormals();
                y.Draw(mesh,rock).shadowCastingMode=ShadowCastingMode.Off;
            }
        }

        void Pier()
        {
            y.Section("Quay paving and sea wall");
            y.Box(cement,0,-1.63f,0,60,3.15f,72);
            y.Box(y.Tiled("51626A",5),0,-7.89f,0,59.97f,9.4f,71.97f,true);
            y.Block(new Vector3(0,-1,0),new Vector3(60,2,72),Quaternion.identity);
            var dark=y.Finish("DADCD9","Slab");
            var mid=y.Finish("E6E6DE","Slab");
            for(int x=-5;x<5;x++)
            for(int z=-6;z<6;z++)
                y.Box((x+3*z)%4==0?dark:(x-z)%3==0?mid:cement,x*6+3,-.075f,z*6+3,5.982f,.15f,5.982f);
            for(int side=-1;side<=1;side+=2)
            {
                y.Box(yellow,side*3.9f,.007f,0,.10f,.009f,59);
                y.Box(white,side*4.14f,.007f,0,.048f,.009f,59);
                for(int j=-4;j<=4;j++)
                {
                    float z=j*7;
                    if(side>0 && Abs(z+20)<8) continue;
                    y.Box(yellow,side*29,.006f,z,.17f,.01f,6.3f);
                    y.Box(iron,side*29.55f,.11f,z, .86f,.22f,.82f,true);
                    y.Beam(iron,new(side*29.55f,.20f,z),new(side*29.55f,.68f,z),.38f,true);
                    y.Beam(yellow,new(side*29.55f,.58f,z),new(side*29.55f,.69f,z),.58f,true);
                }
                if(side<0)
                {
                    Rail(new(-29.85f,0,-36),Vector3.forward*72);
                    Rail(new(-30,0,-35.86f),Vector3.right*60);
                }
                else
                {
                    Rail(new(29.85f,0,-36),Vector3.forward*9);
                    Rail(new(29.85f,0,-13),Vector3.forward*49);
                    Rail(new(-30,0,35.86f),Vector3.right*23);
                    Rail(new(7,0,35.86f),Vector3.right*23);
                }
            }
            for(int i=-7;i<=7;i++)
                y.Box(white,0,.007f,i*4,.105f,.012f,1.9f);
            for(int i=0;i<11;i++)
                y.Box(white,-3.35f+i*.67f,.012f,-6,.35f,.012f,2.1f);
            for(int i=0;i<7;i++)
            {
                float x= i%2==0? -5.65f:5.65f, z=-30+i*10;
                y.Box(cement,x,.4f,z,.6f,.8f,.60f,true);
                y.Beam(iron,new(x,.6f,z),new(x,6.4f,z),.126f,true);
                y.Beam(iron,new(x,6.32f,z),new(x*.71f,6.8f,z),.11f);
                y.Box(iron,x*.71f,6.8f,z,.94f,.19f,.55f);
                y.Box(lamps,x*.71f,6.69f,z,.83f,.045f,.45f);
            }
        }

        void Rail(Vector3 start, Vector3 delta)
        {
            int n=CeilToInt(delta.magnitude/2.65f);
            Vector3 rise=Vector3.up*1.11f;
            for(int i=0;i<=n;i++)
            {
                Vector3 p=start+delta*((float)i/n);
                y.Beam(iron,p,p+rise,.062f,true);
            }
            y.Beam(yellow,start+rise,start+delta+rise,.071f,true);
            y.Beam(steel,start+rise*.49f,start+delta+rise*.49f,.039f,true);
            y.Block(start+delta/2+Vector3.up*.76f,new(.1f,1.52f,delta.magnitude),Quaternion.LookRotation(delta));
        }

        void Warehouse()
        {
            y.Section("West warehouse");
            var siding=y.Finish("5B737C","",.44f,.19f);
            // Keep the old roof height and outside footprint. Leave a clear
            // sealed entrance on the south side.
            y.Box(siding,-18,4.62f,15.35f,20,9.24f,.3f,true);
            y.Box(siding,-18,6.62f,-11.35f,20,5.24f,.3f,true);
            y.Block(new(-18,9.12f,2),new(20,.24f,27),Quaternion.identity);
            for(int s=-1;s<=1;s+=2)
            {
                y.Box(siding,-18+s*9.85f,4.62f,2,.3f,9.24f,27,true);
                y.Box(cement,-18+s*9.85f,.56f,2,.46f,1.12f,27.25f);
                y.Box(siding,-18+s*7.15f,2,-11.35f,5.7f,4,.3f,true);
                y.Box(cement,-18+s*7.15f,.56f,-11.42f,5.7f,1.12f,.38f);
            }
            y.Box(iron,-18,9.29f,2,21,.34f,28);
            y.Box(yellow,-18,9.14f,2,20.96f,.09f,28.04f);
            for(int i=0;i<7;i++)
            {
                float z=-11.28f+4.42f*i;
                y.Box(iron,-7.94f,4.61f,z,.31f,9.2f,.22f,true);
                if(i==6) continue;
                y.Box(glass,-7.935f,7.24f,z+2.21f,.21f,1.76f,4.12f);
                for(int m=0;m<6;m++) y.Box(steel,-7.806f,7.24f,z+.21f+m*.8f,.05f,1.76f,.05f);
                y.Box(iron,-7.81f,7.28f,z+2.21f,.06f,.06f,4.2f);
                if(i%2==0)
                {
                    y.Box(iron,-7.88f,2.5f,z+2.21f,.38f,5,3.85f,true);
                    for(int m=0;m<20;m++) y.Box(steel,-7.65f,.12f+.235f*m,z+2.21f,.09f,.213f,3.5f);
                    y.Box(yellow,-7.55f,4.92f,z+2.21f,.28f,.18f,4.06f);
                }
            }
            for(int m=0;m<66;m++)
            {
                bool opening=Abs(-9.87f+m*.3f)<4.34f;
                y.Box(siding,-27.87f+m*.30f,opening?6.5f:5,-11.54f,.10f,opening?5:8,.13f);
            }
            y.Box(navy,-18,6.38f,-11.7f,17,3.1f,.21f);
            y.Sign("N O R T H   /   0 7",new(-18,6.42f,-11.83f),1.59f,Color.white);
            y.Box(iron,-18,4.34f,-11.67f,9,.67f,.31f);
            y.Sign("STORAGE    /    07",new(-18,4.34f,-11.86f),.35f,Color.white);
            y.Box(iron,-18,2,-11.37f,8.6f,4,.32f,true);
            for(int j=0;j<22;j++) y.Box(steel,-18,.09f+.179f*j,-11.55f,8.54f,.157f,.075f);
            y.Box(yellow,-18,.084f,-11.61f,8.54f,.134f,.055f);
            for(int i=-1;i<=1;i+=2)
            {
                y.Beam(yellow,new(-18+4.8f*i,0,-12.42f),new(-18+4.8f*i,1.26f,-12.42f),.22f,true);
                y.Box(iron,-18+4.8f*i,1,-12.42f,.23f,.23f,.23f);
            }
        }

        void Deck()
        {
            y.Section("Observation deck and approach");
            y.Box(cement,14,1.525f,11,12,3.05f,14,true);
            var timber=y.Finish("A77E58");
            var timberDark=y.Finish("926B4A");
            y.Block(new(14,3.12f,11),new(12,.16f,14),Quaternion.identity,Surface.Wood);
            for(int j=0;j<56;j++)
            {
                float z=4.125f+j*.25f;
                float split=11+j*5%7;
                y.Box(j%3==0?timberDark:timber,(8+split)/2,3.13f,z,split-8-.012f,.14f,.241f);
                y.Box(j%4==0?timber:timberDark,(20+split)/2,3.13f,z,20-split-.012f,.14f,.241f);
                y.Box(iron,split-.062f,3.201f,z,.022f,.004f,.022f);
                y.Box(iron,split+.062f,3.201f,z,.022f,.004f,.022f);
            }
            y.Box(iron,14,3.06f,11,12.14f,.16f,14.1f);
            y.Box(yellow,14,3.16f,11,12.14f,.055f,14.1f);
            Rail(new(8.1f,3.2f,4.12f),Vector3.forward*13.76f);
            Rail(new(19.9f,3.2f,4.12f),Vector3.forward*13.76f);
            Rail(new(8.1f,3.2f,17.88f),Vector3.right*11.8f);
            Rail(new(12.1f,3.2f,4.12f),Vector3.right*7.8f);
            // A 3.2 m rise over a 12 m approach. The collision surface follows the slope.
            float tilt=-Atan2(3.2f,12)*Rad2Deg;
            var plate=y.Finish("646E72","",.44f,.47f);
            y.Box(plate,10,1.42f,-1.95f,4,.36f,12.54f,true,tilt,Surface.Steel);
            for(int j=0;j<48;j++)
                y.Box(j%8==0?yellow:steel,10,.044f+j/15f,-7.875f+j*.25f,3.83f,.017f,.035f,false,tilt);
            for(int side=-1;side<=1;side+=2)
            {
                Rail(new(10+1.89f*side,0,-8),new(0,3.2f,12));
                for(int j=1;j<=5;j++) y.Box(iron,10+side*1.7f,.25f*j,-8+j*2,.24f,.5f*j,.28f);
            }
            y.Box(navy,16.1f,1.76f,3.97f,6,1.64f,.1f);
            y.Sign("07   /   QUAY",new(16.1f,1.76f,3.89f),.58f,Color.white);
            for(int i=0;i<3;i++) y.Box(iron,17,3.46f,10+i*.21f,2.1f,.13f,.19f,true);
            for(int i=-1;i<=1;i+=2) y.Box(steel,17+i*.8f,3.33f,10.18f,.12f,.26f,.52f);
        }

        void Freight()
        {
            y.Section("Stacked freight");
            Container(10,-14,0,orange);
            Container(13,-14,0,navy);
            Container(13,-14,2.62f,rust);
            Container(-11,-23,0,navy);
            Container(-14,-23,0,rust);
            Container(-14,-23,2.62f,orange);
            Container(-14,24,0,orange);
            Container(-11,24,0,navy);
            Container(-11,24,2.62f,steel);
            Container(24,7,0,orange);
            Container(24,-4,0,navy);
            Container(24,-4,2.62f,rust);
            for(int i=0;i<5;i++)
            {
                float x=6.6f+i*2.8f;
                y.Box(cement,x,.38f,-26,2.56f,.76f,.69f,true);
                y.Box(yellow,x,.72f,-26,2.57f,.115f,.7f);
                for(int j=0;j<4;j++) y.Box(iron,x-.97f+j*.66f,.715f,-26,.26f,.126f,.718f);
            }
        }

        void Container(float x,float z,float bottom,Material paint)
        {
            float h=bottom+1.31f;
            y.Box(paint,x,h,z,2.46f,2.62f,6.08f,true);
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<24;i++) y.Box(paint,x+s*1.248f,h,z-2.8f+i*.244f,.063f,2.39f,.12f);
                float face=z+s*3.054f;
                y.Box(iron,x,h,face,.044f,2.59f,.04f);
                for(int j=0;j<4;j++)
                {
                    float u=x-.99f+.66f*j;
                    y.Beam(steel,new(u,h-1.19f,face+s*.036f),new(u,h+1.19f,face+s*.036f),.041f,true);
                    y.Box(iron,u,h-.58f,face+s*.067f,.265f,.058f,.064f);
                }
                for(int j=-1;j<=1;j+=2)
                {
                    y.Box(iron,x,h+j*1.273f,face,2.48f,.071f,.09f);
                    y.Box(paint,x+s*1.238f,h+j*1.23f,z,.098f,.12f,6.08f);
                    y.Box(iron,x+s*1.205f,h,z+j*3,.09f,2.58f,.09f);
                }
            }
            y.Sign("TMU  07",new(x+.65f,h+.81f,z-3.087f),.14f,Color.white);
            y.Box(yellow,x+.65f,h+.3f,z-3.09f,.38f,.25f,.025f);
        }

        void Crane()
        {
            y.Section("Gantry and winch");
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*8;
                y.Box(iron,x,.54f,27,2,1.08f,10,true);
                for(int j=-1;j<=1;j+=2)
                {
                    Vector3 a=new(x,.9f,27+j*3.8f), b=new(x,14.8f,27+j*.94f);
                    y.Beam(orange,a,b,1.07f);
                    y.Block((a+b)/2,new(1.07f,(b-a).magnitude,1.07f),Quaternion.FromToRotation(Vector3.up,b-a));
                    y.Beam(iron,new(x,2,27+j*3.5f),new(x,9.5f,27-j*1.98f),.17f);
                }
                y.Box(rust,x,14.87f,27,1.7f,1.8f,4.8f);
                y.Box(orange,2,15,27+s*1.49f,33,1.29f,.54f);
                Rail(new(-14.5f,15.66f,27+s*1.52f),Vector3.right*33);
                for(int i=0;i<16;i++)
                {
                    float u=-14+i*2;
                    y.Beam(orange,new(u,15.6f,27+s*1.5f),new(u+1,17,27+s*1.5f),.14f);
                    y.Beam(orange,new(u+1,17,27+s*1.5f),new(u+2,15.6f,27+s*1.5f),.14f);
                }
                y.Box(orange,2,17,27+s*1.5f,33,.2f,.24f);
                y.Beam(iron,new(2+s*.49f,14.8f,27),new(2+s*.15f,7.2f,27),.047f,true);
            }
            y.Box(navy,0,15.06f,25.16f,10,1.67f,.26f);
            y.Sign("N O R T H    Q U A Y",new(0,15,24.98f),.69f,Color.white);
            y.Box(iron,2,14.38f,27,3,1.21f,3.1f);
            y.Box(yellow,2,7,27,1.2f,.57f,.62f);
            y.Beam(iron,new(2,6.83f,27),new(2,6.19f,27),.13f,true);
            y.Box(orange,7.1f,12.7f,24.6f,2.3f,2.8f,2.4f);
            y.Box(glass,7.1f,12.96f,24.6f,2.36f,1.33f,2.46f);
            y.Box(iron,7.1f,14.11f,24.6f,2.61f,.23f,2.64f);
        }
    }
}
