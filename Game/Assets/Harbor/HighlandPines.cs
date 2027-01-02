using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Clusters use separate batches to cull across ridges. Needles, bark and
    // snow vary from tree to tree. Only trunks are solid.
    internal static class HighlandPines
    {
        internal static void Build(Transform world)
        {
            var seed=new System.Random(13291);
            float Pick(float a,float b)=>Lerp(a,b,(float)seed.NextDouble());
            var y=new Yard();
            y.Root.SetParent(world,false);
            y.Root.name="Highlands treeline";
            var timber=y.Tiled("665044",.91f,"aerial_rocks_04_diff_1k");
            var leaf=new Material(Resources.Load<Shader>("Harbor/Pine")){mainTexture=Needles()};
            var normals=new List<Vector3>();
            var tones=new List<Color32>();
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var tris=new List<int>();
            for(int grove=0;grove<31;grove++)
            {
                Vector3 centre=new(Pick(299,515),0,Pick(121,512));
                if(grove<10) centre=new(Pick(320,470),0,171+(grove%2==0?1:-1)*Pick(18,44));
                for(int tree=0;tree<14;tree++)
                {
                    var at=centre+new Vector3(Pick(-23,23),0,Pick(-22,22));
                    if(at.x<299 || HighPass.Loop(at.x,at.z)<8.5f || Abs(at.z-HighPass.Fork)<9) continue;
                    at+=HighPass.Origin;
                    if(!Physics.Raycast(at+Vector3.up*310,Vector3.down,out var hit,313,1) ||
                        hit.normal.y<.76f || hit.point.y<107 || hit.point.y>232) continue;
                    float height=Pick(4.1f,13.2f);
                    var foot=hit.point-Vector3.up*.38f;
                    y.Beam(timber,foot,foot+Vector3.up*(height*.76f),height*.023f,true);
                    y.Block(foot+Vector3.up*(height*.43f),new Vector3(height*.027f,height*.86f,height*.027f),Quaternion.identity,Surface.Wood);
                    float w=height*Pick(.16f,.24f), shade=Pick(.76f,1.12f);
                    float load=Pick(.48f,.98f);
                    // Spiral whorls of bowed boughs with branching side sprays.
                    // Their frames follow the trunk, independent of camera angle.
                    for(int j=0;j<105;j++)
                    {
                        float t=j/105f;
                        float a=2.39996f*j+grove+Pick(-.14f,.14f);
                        var axis=new Vector3(Sin(a),0,Cos(a));
                        var side=new Vector3(axis.z,0,-axis.x);
                        float reach=w*Pow(1-.96f*t,.69f)*Pick(.68f,1.22f);
                        Vector3 start=foot+Vector3.up*height*(.134f+.85f*t);
                        Vector3 mid=start+reach*(axis*.55f+Vector3.up*Lerp(-.47f,.064f,t));
                        Vector3 tip=mid+reach*(axis*.58f+Vector3.up*Lerp(-.14f,.63f,t));
                        float snow=Clamp01(load+Pick(-.14f,.09f)+t*.15f);
                        var normal=(axis+Vector3.up*.67f).normalized;
                        if(j%5==0) y.Beam(timber,start,mid,.031f*reach);
                        void Spray(Vector3 origin,Vector3 end,Vector3 across,float frost)
                        {
                            int v=vertices.Count;
                            var bow=(origin+end)*.5f-Vector3.up*reach*.07f;
                            for(int k=0;k<3;k++)
                            {
                                var p=k==0?origin:k==1?bow:end;
                                float intensity=shade*(.53f+.24f*k);
                                for(int b=-1;b<=1;b+=2)
                                {
                                    vertices.Add(p+across*b*(k==1?1:.85f));
                                    normals.Add((normal+.27f*b*side).normalized);
                                    uv.Add(new Vector2(b>0?1:0,k*.5f));
                                    tones.Add(new Color(intensity,intensity,intensity,frost));
                                }
                                if(k==0) continue;
                                int u=v+(k-1)*2;
                                tris.Add(u);tris.Add(u+2);tris.Add(u+1);
                                tris.Add(u+2);tris.Add(u+3);tris.Add(u+1);
                            }
                        }
                        Spray(start,tip,side*reach*.386f,snow);
                        for(int b=-1;b<=1;b+=2)
                        {
                            Vector3 slope=(side*b*.57f+Vector3.up*.84f)*reach*.253f;
                            var end=Vector3.Lerp(mid,tip,Pick(.49f,1.02f))
                                +(side*b*Pick(.18f,.45f)-Vector3.up*Pick(.1f,.28f))*reach;
                            Spray(Vector3.Lerp(start,mid,.45f),end,slope,snow*Pick(.48f,.91f));
                        }
                    }
                }
                if(vertices.Count==0) continue;
                var mesh=new Mesh{name="Snow boughs"};
                mesh.SetVertices(vertices);
                mesh.SetTriangles(tris,0);
                mesh.SetUVs(0,uv);
                mesh.SetNormals(normals);mesh.SetColors(tones);
                y.Draw(mesh,leaf);
                vertices.Clear();uv.Clear();tris.Clear();tones.Clear();normals.Clear();
            }
            y.Flush();
        }

        // A tapered branch and overlapping needles in linear colour.
        // R holds variation in albedo, G snow coverage and B needle vs bark.
        static Texture2D Needles()
        {
            const int n=384;
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,true,true)
                {name="Fir sprays",anisoLevel=4,wrapMode=TextureWrapMode.Clamp};
            var random=new System.Random(891);
            float Range(float a,float b)=>Lerp(a,b,(float)random.NextDouble());
            var pixels=new Color32[n*n];
            void Stroke(Vector2 a,Vector2 b,float radius,Color32 c)
            {
                var delta=b-a;
                int steps=CeilToInt(delta.magnitude*1.4f);
                var dir=Vector2.Perpendicular(delta.normalized);
                for(int k=0;k<steps;k++)
                {
                    float t=k/(float)steps;
                    var point=a+t*delta;
                    for(float offset=-radius*(1-t);offset<=radius*(1-t)+.6f;offset+=.78f)
                    {
                        var q=point+dir*offset;
                        int x=RoundToInt(q.x),y=RoundToInt(q.y);
                        if(x>0 && x<n-1 && y>=0 && y<n-1) pixels[x+n*y]=c;
                    }
                }
            }
            var bark=new Color32(131,76,0,255);
            Stroke(new(192,0),new(192,366),8,bark);
            for(int j=0;j<36;j++)
            {
                int side=j%2*2-1;
                float length=(1-j*.023f)*Range(119,165);
                Vector2 root=new(192,7+j*9.22f);
                var axis=new Vector2(side,Range(.45f,.96f));
                var tip=root+length*axis;
                Stroke(root,tip,4,bark);
                for(int i=0;i<23;i++)
                {
                    Vector2 joint=Vector2.Lerp(root,tip,i*.044f);
                    float sign=i%2*2-1;
                    Vector2 tangent=(axis+sign*Vector2.Perpendicular(axis)*Range(.42f,1.68f)).normalized;
                    Vector2 shoot=joint+tangent*Range(22,51);
                    Stroke(joint,shoot,2,new Color32(95,96,255,255));
                    float frost=Range(.43f,1);
                    for(int k=0;k<21;k++)
                    {
                        Vector2 p=Vector2.Lerp(joint,shoot,k*.049f);
                        var dir=tangent+Vector2.Perpendicular(tangent)*Range(-1.23f,1.23f);
                        Stroke(p,p+dir*Range(6,14),1.06f,
                            new Color32((byte)Range(80,247),(byte)(frost*244),255,255));
                    }
                }
            }
            texture.Apply(true,true);
            return texture;
        }
    }
}
