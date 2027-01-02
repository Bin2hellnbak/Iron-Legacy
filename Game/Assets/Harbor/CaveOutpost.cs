using UnityEngine;

namespace Titanium.Harbor
{
    // The mesh and the terrain shader share the actual wick positions. Use
    // short-range, shadowless spill for the actor and nearby equipment only.
    internal static class CaveOutpost
    {
        internal static void Build(Material stone,Transform world)
        {
            var y=new Yard();
            y.Root.SetParent(world,false);
            y.Root.name="Underground supply line";
            var oak=y.Tiled("8B6847",1.7f,"aerial_rocks_04_diff_1k",.17f);
            var pine=y.Tiled("BB9A71",1.3f,"concrete_floor_02_diff_1k",.21f);
            var grit=y.Tiled("807467",2.8f);
            var steel=y.Tiled("484644",.75f,"rusty_metal_02_diff_1k",.28f,.35f);
            var black=y.Finish("29241D","",.41f,.56f);
            var light=new Material(Resources.Load<Shader>("Harbor/CityLamp"));
            light.SetFloat("_Oil",1);
            var lamps=new Vector4[25];
            Vector3 Ground(float x,float z)
            {
                var pos=HighPass.Origin+new Vector3(x,HighPass.Floor(z),z);
                if(Physics.Raycast(pos+Vector3.up*3,Vector3.down,out var hit,6,1)) pos=hit.point;
                return pos;
            }
            for(int i=0;i<lamps.Length;i++)
            {
                if(i%6==0)y.Section("Lantern gallery");
                int s=i%3==0 ? -1:1;
                float z=-8-12*i;
                float radius=HighPass.Radius(z);
                float x=HighPass.Track(z)+s*Mathf.Max(3.7f,.38f*radius);
                var ground=Ground(x,z);
                var p=ground+Vector3.up*(1.74f+.34f*Mathf.Sin(i*4.71f));
                Vector3 up=Vector3.up, right=Vector3.right*s;
                var post=p+right*.38f;
                y.Beam(oak,post-up*2.9f,post+up*.59f,.156f);
                y.Beam(oak,p+up*.45f-right*.14f,post+up*.45f+right*.16f,.11f);
                y.Beam(oak,post+up*.13f,p+up*.445f,.062f);
                y.Beam(steel,p+up*.21f,p+up*.45f,.016f,true);
                y.Beam(black,p-up*.214f,p-up*.117f,.251f,true);
                y.Beam(light,p-up*.117f,p+up*.115f,.162f,true);
                y.Beam(steel,p+up*.115f,p+up*.158f,.263f,true);
                y.Beam(black,p+up*.158f,p+up*.23f,.147f,true);
                for(int k=0;k<4;k++)
                {
                    var edge=p+Quaternion.Euler(0,k*90,0)*right*.097f;
                    y.Beam(black,edge-up*.14f,edge+up*.14f,.012f,true);
                }
                var glow=new GameObject("Wick").AddComponent<Light>();
                glow.type=LightType.Point;
                glow.transform.SetParent(y.Root,false);
                glow.transform.position=p-right*.2f;
                glow.color=new Color(1,.58f,.24f);
                glow.shadows=LightShadows.None;
                glow.range=10;
                glow.intensity=13;
                lamps[i]=p-HighPass.Origin;
                // A mixture of braced timber uprights and abandoned footings.
                // All fixtures stand clear of the central paths and spawn pad.
                if(i%3!=1)
                {
                    Vector3 b=Ground(x+s*1.35f,z);
                    float high=Mathf.Min(7.5f,radius*.53f);
                    for(int k=-1;k<=1;k+=2)
                    {
                        var a=b+Vector3.forward*k*1.45f;
                        y.Box(grit,a.x,a.y-.41f,a.z,.89f,1.54f,.97f,true);
                        y.Beam(oak,a+up*.35f,a+up*high,.31f);
                        y.Beam(pine,a+up*(high-1.48f),a+up*high-Vector3.forward*k*1.26f,.185f);
                        y.Beam(steel,a+up*.43f,a+up*.62f,.339f);
                        y.Beam(steel,a+up*(high-.4f),a+up*(high-.21f),.345f);
                        y.Block(a+up*high*.5f,new Vector3(.31f,high,.31f),Quaternion.identity,Surface.Wood);
                    }
                    y.Box(oak,b.x,b.y+high+.14f,b.z,.41f,.31f,3.95f);
                    // Broken crosspieces and open ends on a freestanding rack.
                    y.Beam(oak,b+up*(high+.37f)-right*1.42f,b+up*(high+.37f)+right*1.3f,.19f);
                    y.Beam(steel,b+up*(high+.23f),b+up*(high+.56f),.28f,true);
                    for(int k=0;k<6;k++)
                        y.Box(k%3==0?oak:pine,b.x,b.y+.043f+k*.082f,b.z+k*.06f,.37f,.081f,1.93f);
                }
                if(radius<16)continue;
                // Banded shipping crates and a half-finished low block wall.
                var site=Ground(x-s*.48f,z+1.98f);
                for(int layer=0;layer<1+i%2;layer++)
                {
                    var b=site+up*(layer*.73f+.32f);
                    y.Box(pine,b.x,b.y,b.z,1.21f,.64f,.83f,true,0,Surface.Wood);
                    for(int k=-1;k<=1;k+=2)
                    {
                        y.Box(steel,b.x+k*.43f,b.y,b.z,.085f,.69f,.86f);
                        y.Box(oak,b.x,b.y+k*.32f,b.z,1.3f,.088f,.89f);
                    }
                }
                if(z>-235)continue;
                for(int k=0;k<6;k++)
                {
                    Vector3 b=Ground(x+s*(k*1.21f+.9f),z+2.4f);
                    y.Box(grit,b.x,b.y-.06f,b.z,1.196f,.75f,.43f,true);
                    if(k<4)y.Box(grit,b.x+s*.605f,b.y+.46f,b.z,1.196f,.28f,.41f,true);
                }
            }
            stone.SetVectorArray("_Wicks",lamps);
            y.Flush();
        }
    }
}
