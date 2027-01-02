using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // A single continuous surface with smaller cells along the playable wash.
    // The shared boundary vertices have identical positions and normals.
    internal sealed class HighPass
    {
        internal static readonly Vector3 Origin=new(216,35,-900);
        internal static float Shore => Origin.z+Axis(160);
        internal const float Fork=171;
        const float Depth=266;
        internal static Vector3 Start => Origin+new Vector3(0,Floor(-Depth)+.07f,-Depth);
        // Three sloping passages separated by broad landings. Keep the
        // bottom hall and the first approach level enough to build on.
        internal static float Floor(float z) =>
            -9*Rise(43,92,-z)-10*Rise(115,157,-z)-9*Rise(181,231,-z);
        static float Hall(float z,float centre,float radius) => 1-Rise(.34f*radius,radius,Abs(-z-centre));
        internal static float Radius(float z) => 10+5*Rise(-18,0,z)+8*Hall(z,35,32)
            +10*Hall(z,104,31)+13*Hall(z,169,32)+23*Hall(z,268,61);
        internal static bool Inside(Vector3 local) => local.z<0 && local.z>-315 &&
            Abs(local.x-Track(local.z))<Radius(local.z)*1.18f && local.y<Floor(local.z)+Radius(local.z)*.65f+6;
        readonly Transform root=new GameObject("High Pass").transform;
        readonly System.Random random=new(47821);
        readonly Material stone=new(Resources.Load<Shader>("Harbor/HighPass"));
        readonly List<Vector3> points=new();
        readonly List<Vector2> details=new();
        readonly List<int> faces=new();

        float Pick(float lo,float hi)=>Lerp(lo,hi,(float)random.NextDouble());
        internal static float Track(float z)
        {
            if(z<0)
            {
                float d=-z;
                return 16*Rise(44,90,d)-36*Rise(110,164,d)+20*Rise(176,234,d);
            }
            float bends=7*Sin(z*.047f)+12*Sin(z*.018f)-5*Sin(z*.077f);
            return Rise(0,17,z)*(1-Rise(500,615,z))*bends;
        }
        static float Noise(float x,float z)=>PerlinNoise(x+71.21f,z+41.72f);
        static float Ridge(float x,float z)=>1-Abs(2*Noise(x,z)-1);
        static float Rise(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));

        // Curved perimeter track. Match the per-pixel distance in HighPass.shader.
        internal static float Loop(float x,float z)
        {
            float a=Abs(x-28+10*Sin(z*.036f))-355;
            float b=Abs(z-324+8*Sin(x*.032f))-111;
            float outside=Sqrt(Max(a,0)*Max(a,0)+Max(b,0)*Max(b,0));
            return Abs(outside+Min(Max(a,b),0)-42);
        }

        static float Height(float x,float z)
        {
            float r=Sqrt(x*x+z*z);
            float s=Abs(x-Track(z));
            float bank=Rise(3,13,s);
            float valley=Rise(5,30,s);
            float rock=Ridge(x*.028f,z*.023f);
            float slope=Rise(12,60,s+5*Sin(.11f*z));
            float folds=Ridge(x*.009f+.007f*z,z*.013f);
            float far=Rise(84,250,r);
            float massif=Rise(10,150,s+.5f*Max(0,Abs(z)-86));
            float ridge=Ridge(x*.004f+12,z*.005f);
            float h=.08f*Noise(x*1.3f,z*1.3f)+.25f*Noise(.27f*x,.14f*z);
            h+=bank*(1.3f*Noise(.16f*x,.13f*z)+.26f*rock);
            h+=valley*(2+5*rock+2*Noise(x*.27f,z*.145f));
            h+=slope*(9*folds+11*rock*rock+5*Noise(x*.06f,z*.07f));
            h+=massif*(15+49*folds*folds+15*rock);
            h+=far*(31+117*ridge*ridge+36*folds);
            h+=Rise(255,610,r)*(95+112*Ridge(.006f*x-.001f*z,.003f*z));
            h-=Rise(560,720,Max(Abs(x),Abs(z)))*580;
            float basin=Lerp(.27f,.58f,Rise(.04f,.58f,s/Max(1,r)));
            float land=h*Rise(3,10,r)*basin-4*Rise(4,57,r)+2*Sin(z*.027f)*Rise(18,100,r);
            float width=Radius(z);
            float room=Rise(-362,-316,z)*(1-Rise(0,12,z))*(1-Rise(width+1,width+30,s));
            float floor=Floor(z)+Rise(Max(6,width*.48f),width,s)*(1.3f*rock+.35f*Noise(x,z)+.044f*s);
            land=Lerp(land,floor,room);

            // Cut a road through the foothills. The last transverse row
            // exactly meets the bridge deck at sea-wall height.
            float coast=Rise(355,647,z);
            float lane=Lerp(-3+6*Sin(z*.023f),-Origin.y,coast);
            float road=1-Rise(5+4*coast,27+48*Rise(80,340,z),s);
            land=Lerp(land,lane,Rise(28,82,z)*road);
            // Factory terraces ease back into the grades before road junctions.
            float d=Loop(x,z);
            float east=Rise(32,446,x), west=Rise(22,340,-x);
            float loopHeight=Lerp(Lerp(lane,18,west),118,east);
            float shelf=Max(Abs(x+175)-104,Abs(z-324)-93);
            float upper=Max(Abs(x-207)-89,Abs(z-323)-82);
            float open=1-Rise(0,60,Min(shelf,upper));
            float grade=Lerp(loopHeight,shelf<upper?9:48,open);
            float blend=Max(1-Rise(0,105,Min(shelf,upper)),1-Rise(12,84,d));
            land=Lerp(land,grade,blend);
            // Fractured spurs and gullies follow the drainage, with relief
            // fading away on building pads and the worn track itself.
            float protect=Rise(5,18,s)*Rise(13,36,d)*Rise(2,39,Min(shelf,upper));
            float erosion=protect*Rise(11,46,r)*(1-room);
            float warp=10*Noise(x*.035f,z*.029f);
            float spur=Ridge(x*.057f+warp*.17f,z*.022f+x*.021f);
            float chips=Ridge(x*.18f+.23f*warp,z*.092f);
            float layers=land*.89f+z*.123f+warp*.74f;
            float bench=Sin(layers)*.62f+Sin(2*layers)*.26f;
            land+=erosion*(bench+(.22f+Rise(0,47,land))*
                (9*spur*spur+2.8f*chips-5.1f+1.34f*Noise(x*.47f,z*.43f)));
            // Continue the escarpment to both sides of the mouth. Break
            // the skyline with broad asymmetric ribs and a scree apron.
            float cut=Rise(16,47,Abs(x+3))*Rise(-103,-40,z)*(1-Rise(-8,39+9*Sin(.086f*x),z));
            land+=cut*(1-Rise(78,142,Abs(x)))*(21+34*rock+26*folds);
            float edge=Rise(552,Axis(160),Max(Abs(x),Abs(z)));
            land=Lerp(land,-49,edge);
            // Run the embankment down below the waterline outside the
            // 14 m deck. A graded toe replaces the open, square map edge.
            float back=Shore-Origin.z-z;
            if(back<139)
            {
                float retreat=Rise(0,103,back);
                float bankWidth=7+retreat*(19+8*folds);
                float shore=-Origin.y+retreat*(5*rock+3*folds);
                shore-=Rise(bankWidth,bankWidth+15+9*rock,Abs(x))*(11+6*folds);
                shore=Lerp(shore,-Origin.y,1-Rise(5,bankWidth+1,Abs(x)));
                float apron=(1-Rise(49,139,back))*(1-Rise(54,115,Abs(x)));
                land=Lerp(land,shore,apron);
                // The shoreline falloff must never drag the road below grade.
                land=Lerp(land,lane,(1-Rise(7.05f,10.8f,Abs(x)))*Rise(532,551,z));
            }
            return land;
        }

        static float Axis(float i)
        {
            float d=Abs(i);
            return Sign(i)*(.38f*d+.000149f*d*d*d);
        }

        public HighPass(Transform world)
        {
            root.SetParent(world,false);
            root.position=Origin;
            stone.mainTexture=Resources.Load<Texture2D>("Harbor/aerial_rocks_04_diff_1k");
            stone.SetTexture("_Sand",Resources.Load<Texture2D>("Harbor/concrete_floor_02_diff_1k"));
            const int size=256, row=2*size+1;
            var grid=new Vector3[row*row];
            var uv=new Vector2[grid.Length];
            int i=0;
            for(int j=-size;j<=size;j++)
            for(int k=-size;k<=size;k++)
            {
                float x=Axis(k*.625f),z=Axis(j*.625f);
                grid[i]=new Vector3(x,Height(x,z),z);
                uv[i++]=new Vector2(x-Track(z),0);
            }
            const int width=64;
            for(int a=0;a<2*size;a+=width)
            for(int b=0;b<2*size;b+=width)
            {
                var normals=new Vector3[(width+1)*(width+1)];
                for(int j=0;j<=width;j++)
                for(int k=0;k<=width;k++)
                {
                    int id=(j+a)*row+k+b, v=points.Count;
                    var dz=grid[Min(row-1,j+a+1)*row+k+b]-grid[Max(0,j+a-1)*row+k+b];
                    var dx=grid[(j+a)*row+Min(row-1,k+b+1)]-grid[(j+a)*row+Max(0,k+b-1)];
                    normals[v]=Vector3.Cross(dz,dx).normalized;
                    points.Add(grid[id]);
                    details.Add(uv[id]);
                    if(j<width && k<width) Quad(v,v+width+1,v+width+2,v+1);
                }
                Draw("Folded ranges",true,normals);
            }
            // Wrap the last terrain row down into the channel. The centre
            // stays below the bridge footing. No exposed mesh boundary.
            for(int iRow=0;iRow<=8;iRow++)
            for(int k=0;k<row;k++)
            {
                var lip=grid[row*(row-1)+k];
                float t=iRow/8f;
                float toe=Rise(7.42f,14,Abs(lip.x));
                // The former skirt hung above the bed under the road.
                // Keep a monotonic slope with the exact same visible collider.
                float variation=Noise(lip.x*.173f,12);
                float bottom=Min(lip.y-.4f,TidalGarden.Bed-Origin.y-1.1f);
                float reach=.44f+toe*(7+variation*7);
                int v=points.Count;
                points.Add(new(lip.x,Lerp(lip.y,bottom,t),lip.z+reach*t));
                details.Add(new(lip.x,0));
                if(k<row-1 && iRow<8)Quad(v,v+row,v+row+1,v+1);
            }
            Draw("Sloped revetment",true);
            for(int j=0;j<1050;j++)
            {
                float z=Pick(-76,85), x=Pick(-51,51);
                float s=Abs(x-Track(z));
                if(s<3.15f || (z<0 && s<8.4f)) continue;
                float scale=Min(.26f*(s-2),.15f+Pow(Pick(0,1),4)*4);
                Boulder(x,z,scale);
            }
            Draw("Talus",true);
            // Scatter larger outcrops on the climb, clear of the road and terraces.
            Physics.SyncTransforms();
            for(int k=0;k<420;k++)
            {
                float x=Pick(-396,458),z=Pick(120,194);
                if(Abs(x-Track(z))<7 || Abs(z-Fork)<13 || Loop(x,z)<9) continue;
                if(Physics.Raycast(Origin+new Vector3(x,320,z),Vector3.down,out var hit,380,1) &&
                    hit.normal.y>.74f)
                    Boulder(x,z,Pick(.48f,3.1f),hit.point.y-Origin.y);
            }
            Draw("Highland outcrops",true);
            for(int k=0;k<285;k++)
            {
                float z=Axis(160)-Pick(2.1f,88),x=(k%2==0?-1:1)*Pick(9.4f,41);
                if(Physics.Raycast(Origin+new Vector3(x,100,z),Vector3.down,out var hit,145,1) &&
                    hit.point.y> -4.3f && hit.point.y<11)
                    Boulder(x,z,Pick(.29f,1.87f),hit.point.y-Origin.y);
            }
            for(int side=-1;side<=1;side+=2)
            for(int k=0;k<82;k++)
            {
                float x=side*Pick(8.7f,17.8f),z=Axis(160)+Pick(-1.2f,5);
                if(Physics.Raycast(Origin+new Vector3(x,8,z),Vector3.down,out var hit,50,1) && hit.point.y> -4)
                    Boulder(x,z,Pick(.35f,1.34f),hit.point.y-Origin.y);
            }
            Draw("Bridge riprap",true);
            for(int j=0;j<2400;j++)
            {
                float z=Pick(-70,34),x=Pick(-18,18);
                float s=Abs(x-Track(z));
                if((z<0 && s<6) || (s<2.6f && Pick(0,1)<.82f)) continue;
                Boulder(x,z,Pick(.025f,s<2.6f?.075f:.22f));
            }
            Draw("Scree",false);
            // Keep the haul route and the central construction area clear.
            for(int j=0;j<1650;j++)
            {
                float z=Pick(-305,-77), span=Radius(z), side=Pick(0,1)<.5f?-1:1;
                float x=Track(z)+side*span*Pick(.56f,.98f);
                float rockSize=Pick(0,1)<.8f ? Pick(.09f,.45f) : Pick(.5f,Min(span*.16f,3.2f));
                if(Physics.Raycast(Origin+new Vector3(x,10,z),Vector3.down,out var hit,55,1))
                    Boulder(x,z,rockSize,hit.point.y-Origin.y);
            }
            Draw("Gallery rockfall",true);
            Chamber();
            Physics.SyncTransforms();
            Scatter();
            CaveOutpost.Build(stone,world);
            HighlandPines.Build(world);
        }

        // Small, dry clumps in the broken ground beside the track. Sampling
        // the collider keeps roots on the actual triangles on steep grades.
        void Scatter()
        {
            for(int i=0;i<770;i++)
            {
                float x=Pick(-60,60),z=Pick(2,162);
                if(i<310) { z=Pick(2,89); x=Track(z)+Pick(-16,16); }
                if(Abs(x-Track(z))<3.1f || Loop(x,z)<3.4f) continue;
                if(!Physics.Raycast(Origin+new Vector3(x,250,z),Vector3.down,out var hit,300,1)
                    || hit.normal.y<.72f || hit.point.y>Origin.y+19) continue;
                Vector3 centre=hit.point-Origin-Vector3.up*.035f;
                float size=Pick(.14f,.48f), leaf=Pick(0,1)>.86f ? 4 : 3;
                for(int j=0;j<26;j++)
                {
                    float a=Pick(0,2*PI), reach=Pick(.05f,1);
                    var dir=new Vector3(Sin(a),0,Cos(a));
                    Vector3 tip=centre+size*(dir*reach+Vector3.up*Pick(.64f,1.27f)*(1-.53f*reach));
                    Vector3 edge=new Vector3(dir.z,0,-dir.x)*size*Pick(.024f,.065f);
                    int k=points.Count;
                    points.Add(centre+dir*size*.18f-edge);
                    points.Add(centre+dir*size*.18f+edge);
                    points.Add(tip);
                    details.Add(new(.25f,leaf));details.Add(new(.25f,leaf));details.Add(new(Pick(.72f,1.4f),leaf));
                    Triangle(k,k+1,k+2); Triangle(k+2,k+1,k);
                }
            }
            var normals=new Vector3[points.Count];
            System.Array.Fill(normals,Vector3.up);
            Draw("Dry scrub",false,normals);
        }

        // Sweep an irregular vault from below the rear wall to the mouth,
        // then turn the same surface back over the roof into the hillside.
        void Chamber()
        {
            const int steps=116, mouth=316;
            for(int j=0;j<=mouth+236;j++)
            {
                float z=j<=mouth ? j-mouth+1 : 1-(j-mouth)*1.5f;
                float outside=Rise(mouth-2,mouth+10,j);
                float width=Radius(z)+outside*29;
                float roof=4.7f+width*.58f+outside*4;
                float end=Lerp(1-Rise(285,315,-z),1-Rise(316,352,-z),outside);
                for(int k=0;k<=steps;k++)
                {
                    float a=Lerp(-.42f,PI+.42f,(float)k/steps);
                    float crag=Ridge(23+3*a,34+z*.071f);
                    float grain=Noise(23+18*a,34+z*.36f);
                    float strata=Ridge(84+8*a+z*.037f,13+z*.135f);
                    float mass=.79f+.27f*crag+.07f*grain+.13f*strata;
                    float x=(width*mass*Cos(a)+1.7f*Sin(z*.13f))*(.24f+.76f*end);
                    float y=roof*(mass*Sin(a)*.87f+.13f)*end-(1-end)*5;
                    float lip=Rise(-13,1,z)*(1.72f*Sin(a*4)+1.24f*grain);
                    // Break up the radial loft at the cliff face, where a
                    // single line of noise would otherwise fan into spikes.
                    float brow=Rise(-6,4,j-mouth)*(1-Rise(10,26,j-mouth));
                    // Sculpt the cliff in Cartesian space so strata run
                    // across the face instead of radiating from the opening.
                    float face=Rise(-17,-4,j-mouth)*(1-Rise(15,42,j-mouth));
                    float massCut=mass-1+.07f;
                    x-=face*massCut*width*Cos(a);
                    y-=face*massCut*roof*Sin(a)*.87f;
                    float seam=y+.23f*x+5.8f*Noise(.14f*x,.11f*y)+2.4f*Noise(.36f*x,.29f*y);
                    float crags=Ridge(.063f*x,.126f*seam);
                    lip=lip*(1-face)+face*(2.1f*Noise(x*.15f,y*.19f)+.6f*Noise(x*.68f,y*.71f)
                        +.26f*Sin(seam*1.59f)+crags*3.3f+1.1f*Sin(x*.23f));
                    float ledge=outside*face;
                    float schist=Ridge(x*.13f+z*.082f,y*.14f);
                    lip+=face*(schist-.5f)*3.3f;
                    y+=face*(2*Ridge(.16f*x,.093f*y)-1)*1.91f;
                    y+=ledge*(11+12*Noise(x*.059f,z*.02f)+6*crags)*Max(0,Sin(a));
                    x+=ledge*Cos(a)*(18+12*Noise(x*.033f,y*.064f));
                    lip+=brow*(4.7f*Sin(a*2+.31f)+4.9f*Abs(Cos(a)));
                    int v=points.Count;
                    points.Add(new(x+Track(z),y+Floor(z),z+lip));
                    details.Add(new(0,-mass));
                    if(k>0 && j>0) Quad(v-steps-2,v-1,v,v-steps-1);
                }
            }
            Draw("High Pass cavern",true);
        }

        void Boulder(float x,float z,float scale,float? ground=null)
        {
            float y=(ground??Height(x,z))-scale*.18f;
            float h=scale*Pick(.52f,1.08f), depth=Pick(.55f,1.16f);
            float offset=Pick(0,PI), tilt=Pick(-.31f,.31f), shade=Pick(.56f,1.16f);
            int count=scale<.24f ? 7 : scale<.68f ? 11 : 18;
            int rings=count==7 ? 3 : count==11 ? 6 : 10;
            int start=points.Count;
            for(int j=0;j<rings;j++)
            for(int i=0;i<count;i++)
            {
                float a=offset+i*2*PI/count;
                float lat=Lerp(-1.13f,1.35f,(float)j/(rings-1));
                float rough=Noise(15+Cos(a)*1.4f+offset,12+Sin(a)*1.4f+lat*.62f);
                float r=scale*Pow(Cos(lat),.69f)*(.75f+.47f*rough)*Pick(.94f,1.06f);
                float dy=Sin(lat)*(.74f+.48f*rough)+tilt*Sin(a)*Cos(lat)+Pick(-.045f,.045f);
                points.Add(new(x+r*Sin(a)+tilt*dy*scale,y+h*dy,z+r*Cos(a)*depth));
                details.Add(new(0,shade));
                int k=start+j*count+i, next=start+j*count+(i+1)%count;
                if(j<rings-1) Quad(k,next,next+count,k+count);
                else if(i>0 && i<count-1) Triangle(start+(rings-1)*count,k,next);
            }
        }

        void Triangle(int a,int b,int c) { faces.Add(a);faces.Add(b);faces.Add(c); }
        void Quad(int a,int b,int c,int d) { Triangle(a,b,c); Triangle(a,c,d); }

        void Draw(string name,bool solid,Vector3[] normals=null)
        {
            var mesh=new Mesh{name=name};
            if(points.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetUVs(0,details);
            mesh.SetTriangles(faces,0);
            if(normals!=null) mesh.normals=normals;
            else mesh.RecalculateNormals();
            var part=new GameObject(name);
            part.transform.SetParent(root,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial=stone;
            if(solid) part.AddComponent<MeshCollider>().sharedMesh=mesh;
            points.Clear(); faces.Clear(); details.Clear();
        }
    }
}
