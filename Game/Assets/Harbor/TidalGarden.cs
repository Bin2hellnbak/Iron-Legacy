using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Beyond the underwater visibility limit reuse the same 4x4 set of
    // outcrops. Each tile has one draw and a static rock-only collider.
    sealed class TidalGarden
    {
        internal const float Bed=-12.25f;
        const int Span=28;
        const int Period=4;
        readonly Transform root;
        readonly Transform[,] cells=new Transform[Period,Period];
        readonly List<Mesh> meshes=new();
        readonly Material growth;
        int lastX=int.MinValue,lastZ=int.MinValue;

        internal TidalGarden(Transform map)
        {
            root=new GameObject("Intertidal garden").transform;
            root.SetParent(map,false);
            root.gameObject.SetActive(false);
            growth=new Material(Resources.Load<Shader>("Harbor/Reef"));
            growth.mainTexture=Resources.Load<Texture2D>("Harbor/aerial_rocks_04_diff_1k");
            var baker=new Shoal();
            for(int z=0;z<Period;z++)
            for(int x=0;x<Period;x++)
            {
                var tile=new GameObject("Kelp and shelf rock");
                tile.transform.SetParent(root,false);
                cells[x,z]=tile.transform;
                baker.Bake(731+x*223+z*3107,out var detail,out var solid);
                meshes.Add(detail);
                meshes.Add(solid);
                tile.AddComponent<MeshFilter>().sharedMesh=detail;
                var draw=tile.AddComponent<MeshRenderer>();
                draw.sharedMaterial=growth;
                draw.shadowCastingMode=ShadowCastingMode.Off;
                draw.lightProbeUsage=LightProbeUsage.Off;
                draw.reflectionProbeUsage=ReflectionProbeUsage.Off;
                tile.AddComponent<MeshCollider>().sharedMesh=solid;
            }
        }

        internal void Follow(Vector3 p)
        {
            bool wet=p.y<HarborWalk.Sea+.5f;
            if(!wet)
            {
                if(root.gameObject.activeSelf) root.gameObject.SetActive(false);
                return;
            }
            // The access lane along the pier straddles the x=126 tile edge.
            int cx=RoundToInt((p.x-126)/Span),cz=RoundToInt(p.z/Span);
            if(lastX!=cx || lastZ!=cz)
            {
                for(int x=cx-2;x<cx+2;x++)
                for(int z=cz-2;z<cz+2;z++)
                {
                    var cell=cells[x&3,z&3];
                    var at=new Vector3(x*Span+126,Bed,z*Span);
                    if(cell.position!=at) cell.position=at;
                }
                lastX=cx;
                lastZ=cz;
            }
            if(!root.gameObject.activeSelf) root.gameObject.SetActive(true);
        }

        internal void Release()
        {
            foreach(var mesh in meshes) Object.Destroy(mesh);
            Object.Destroy(growth);
            if(root) Object.Destroy(root.gameObject);
        }

        sealed class Shoal
        {
            readonly List<Vector3> pos=new();
            readonly List<Vector2> tex=new();
            readonly List<Color32> tint=new();
            readonly List<int> faces=new();
            System.Random rng;
            float Pick(float a=0,float b=1)=>Lerp(a,b,(float)rng.NextDouble());
            Vector3 Ray(float angle)=>new(Cos(angle),0,Sin(angle));
            Vector3 Offset(float radius)=>Ray(Pick(0,PI*2))*Pick(0,radius);

            void Add(Vector3 p,Color c,float u,float v)
            {
                pos.Add(p);
                tint.Add(c);
                tex.Add(new Vector2(u,v));
            }

            void Join(int a,int b,int c,int d)
            {
                faces.Add(a);faces.Add(b);faces.Add(c);
                faces.Add(c);faces.Add(b);faces.Add(d);
            }

            void Stone(Vector3 center,float size,int sides,int rings)
            {
                int start=pos.Count;
                float phase=Pick(0,6),h=size*Pick(.47f,1.04f),length=Pick(.55f,1.22f);
                float tilt=Pick(-.22f,.22f);
                Color col=Color.Lerp(new Color(.35f,.41f,.43f),new Color(.85f,.81f,.63f),Pick());
                for(int j=0;j<=rings;j++)
                {
                    float t=(float)j/rings;
                    float rise=Sin(t*1.57f);
                    for(int i=0;i<sides;i++)
                    {
                        float a=2*PI*i/sides;
                        float crag=.95f+.138f*Sin(3*a+phase)+.081f*Sin(5*a+1.5f*phase+.71f*t);
                        float radius=Pow(Max(.0001f,Cos(t*1.57f)),.72f)*size*crag*Pick(.91f,1.08f);
                        if(j==rings) radius=0;
                        Vector3 dir=Ray(a);
                        dir.z*=length;
                        dir.y=tilt*dir.x+.049f*Sin(4*a+phase);
                        float y=h*(rise-.135f);
                        Vector3 point=center+Ray(phase)*(.24f*y)+radius*(Quaternion.Euler(0,phase*51,0)*dir)+Vector3.up*y;
                        Add(point,col*(.48f+.52f*rise),0,-1);
                        if(j==0)continue;
                        int a0=start+(j-1)*sides+i,a1=start+(j-1)*sides+(i+1)%sides;
                        if(j<rings) Join(a0,a0+sides,a1,a1+sides);
                        else { faces.Add(a0);faces.Add(start+j*sides);faces.Add(a1); }
                    }
                }
            }

            void Frond(Vector3 anchor,float height,float width,Color hue,int steps,float bend)
            {
                float a=Pick(0,6.28f),phase=Pick(0,6.28f);
                Vector3 reach=Ray(a);
                int start=pos.Count;
                for(int k=0;k<=steps;k++)
                {
                    float t=(float)k/steps;
                    Vector3 spine=anchor+Vector3.up*(height*t)+reach*(height*bend*t*t)+
                        Ray(a+1.57f)*(.066f*height*t*Sin(7*t+phase));
                    float r=width*(.12f+.88f*Pow(Max(0,Sin(PI*Pow(t,.81f))),.58f));
                    Vector3 across=Ray(a+1.57f+.76f*Sin(6*t+phase))*r;
                    Color color=hue*(.28f+.72f*Sqrt(t));
                    Add(spine-across,color,-1,t*height);
                    Add(spine+across,color,1,t*height);
                    if(k>0) {int b=start+2*k;Join(b-2,b-1,b,b+1);}
                }
            }

            internal void Bake(int seed,out Mesh detail,out Mesh solid)
            {
                rng=new System.Random(seed);
                pos.Clear();tint.Clear();tex.Clear();faces.Clear();
                var sites=new Vector3[10];
                for(int i=0;i<sites.Length;i++)
                {
                    Vector3 c=sites[i]=new Vector3(Pick(3,Span-3),0,Pick(2,Span-2));
                    float size=Pick(.62f,1.66f);
                    Stone(c,size,14,6);
                    for(int j=0;j<4;j++) Stone(c+Offset(1.7f),size*Pick(.18f,.59f),10,4);
                }
                solid=new Mesh{name="Reef contact"};
                solid.SetVertices(pos);
                solid.SetTriangles(faces,0);
                foreach(Vector3 site in sites)
                {
                    for(int i=0;i<32;i++) Stone(site+Offset(3.65f),Pick(.034f,.21f),6,2);
                    Vector3 garden=site+Ray(Pick(0,6.28f))*1.42f;
                    for(int i=0;i<12;i++)
                    {
                        var olive=Color.Lerp(new Color(.12f,.28f,.16f),new Color(.61f,.53f,.14f),Pick());
                        Frond(garden+Offset(.64f)-Vector3.up*.044f,Pick(.68f,2.23f),Pick(.046f,.109f),olive,11,Pick(.06f,.42f));
                    }
                    for(int j=0;j<15;j++)
                    {
                        Vector3 tuft=site+Offset(4.8f)-Vector3.up*.031f;
                        var eelgrass=Color.Lerp(new Color(.094f,.39f,.245f),new Color(.51f,.59f,.19f),Pick());
                        for(int k=0;k<10;k++)
                            Frond(tuft+Offset(.25f),Pick(.17f,.68f),Pick(.016f,.043f),eelgrass,4,Pick(.25f,.9f));
                    }
                }
                detail=new Mesh{name="Shoal and ribbon kelp"};
                detail.SetVertices(pos);detail.SetUVs(0,tex);detail.SetColors(tint);detail.SetTriangles(faces,0);
                detail.RecalculateNormals();
                detail.bounds=new Bounds(new Vector3(14,1.5f,14),new Vector3(39,5,39));
                detail.UploadMeshData(true);
            }
        }
    }
}
