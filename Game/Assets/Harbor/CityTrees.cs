using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    sealed partial class CoastalCity
    {
        // One cutout texture for every tree. Make a tapered spray of leaves,
        // then arrange the sprays around actual branches instead of facing the camera.
        static Material Foliage()
        {
            const int n=256;
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,true) {name="Coastal ash",anisoLevel=4};
            var pixels=new Color32[n*n];
            var rng=new System.Random(167);
            float Range(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
            void Leaf(Vector2 origin,Vector2 tip,float width,Color32 colour)
            {
                Vector2 axis=tip-origin;
                float length=axis.magnitude;
                Vector2 right=Vector2.Perpendicular(axis/length);
                for(float i=0;i<length;i+=.72f)
                {
                    float extent=width*Sin(PI*i/length);
                    Vector2 centre=origin+axis*(i/length);
                    for(float j=-extent;j<=extent;j+=.74f)
                    {
                        var p=centre+right*j;
                        int u=RoundToInt(p.x),v=RoundToInt(p.y);
                        if(u>=0 && v>=0 && u<n && v<n)pixels[v*n+u]=colour;
                    }
                }
            }
            var twig=new Color32(87,74,48,255);
            Leaf(new(128,0),new(128,243),2.15f,twig);
            for(int k=0;k<16;k++)
            {
                var root=new Vector2(128,9+k*13);
                var dir=new Vector2((k%2==0?-1:1)*Min(93,(16-k)*9),Min(90,227-root.y));
                Leaf(root,root+dir,1.55f,twig);
                for(int j=0;j<=16;j++)
                {
                    var p=root+dir*(j/16f);
                    float a=Atan2(dir.y,dir.x)+(j%2==0?-1:1)*Range(.35f,1.45f);
                    float l=Range(12,32);
                    byte light=(byte)Range(135,232);
                    Leaf(p,p+l*new Vector2(Cos(a),Sin(a)),l*.32f,new Color32(light,light,light,255));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return new Material(Resources.Load<Shader>("Harbor/CityCanopy")){mainTexture=texture};
        }

        void Tree(float x,float z,bool shrub=false,float baseHeight=.75f)
        {
            var rng=new System.Random(RoundToInt(x*137+z*313));
            float Range(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
            float h=Range(4.6f,6.6f);
            var root=new Vector3(x,0,z);
            var fork=root+new Vector3(Range(-.13f,.13f),2.04f,Range(-.12f,.12f));
            if(!shrub)
            {
                y.Beam(bark,root,fork+Vector3.up*.23f,.32f,true);
                y.Beam(bark,fork,fork+Vector3.up*(h-2),.19f,true);
                y.Block(root+Vector3.up*(h*.5f),new(.34f,h,.34f),Quaternion.identity);
            }
            const int limbs=9, sprays=14;
            var points=new Vector3[limbs*sprays*4];
            var normal=new Vector3[points.Length];
            var uv=new Vector2[points.Length];
            var tint=new Color32[points.Length];
            var indices=new int[limbs*sprays*6];
            for(int k=0;k<limbs;k++)
            {
                float a=k*2.4f+x;
                Vector3 outwards=new(Sin(a),0,Cos(a));
                float t=k/(limbs-1f);
                var centre=root+outwards*Lerp(1.55f,.12f,t)+Vector3.up*(h-1.42f+2.65f*t);
                var elbow=Vector3.Lerp(fork,centre,.57f)+Vector3.up*.29f;
                if(shrub)centre=root+new Vector3((t-.5f)*1.96f,baseHeight,Range(-.29f,.29f));
                else
                {
                    var joint=fork+Vector3.up*(t*1.53f);
                    y.Beam(bark,joint,elbow,.129f,true);
                    y.Beam(bark,elbow-(centre-elbow).normalized*.052f,centre,.075f);
                }
                for(int j=0;j<sprays;j++)
                {
                    float b=a+j*2.4f;
                    var d=new Vector3(Cos(b),Range(-1,1.45f),Sin(b)).normalized;
                    var u=Quaternion.AngleAxis(Range(-59,59),d)*Vector3.Cross(d,Vector3.up).normalized;
                    u*=Range(.54f,.97f);
                    var basePoint=centre-d*.35f;
                    var top=centre+d*Range(1.03f,1.72f);
                    var shade=Color.Lerp(new Color(.071f,.145f,.058f),new Color(.41f,.56f,.146f),t*.6f+Range(0,.39f));
                    if(shrub)
                    {
                        u*=.36f;
                        d.y=Abs(d.y)+.21f;
                        basePoint=centre-Vector3.up*.11f;
                        top=centre+d*Range(.29f,.47f);
                        shade=Color.Lerp(new Color(.089f,.177f,.073f),new Color(.42f,.56f,.18f),Range(.1f,.88f));
                    }
                    int s=k*sprays+j,i=4*s;
                    points[i]=basePoint-u;points[i+1]=basePoint+u;
                    points[i+2]=top+u;points[i+3]=top-u;
                    uv[i]=Vector2.zero;uv[i+1]=Vector2.right;uv[i+2]=Vector2.one;uv[i+3]=Vector2.up;
                    for(int m=0;m<4;m++)
                    {
                        normal[i+m]=shrub ? Vector3.up : (points[i+m]-root-Vector3.up*(h-1.3f)).normalized;
                        tint[i+m]=shade*(m>1?1.15f:.5f);
                    }
                    indices[6*s]=i;indices[6*s+1]=i+1;indices[6*s+2]=i+2;
                    indices[6*s+3]=i;indices[6*s+4]=i+2;indices[6*s+5]=i+3;
                }
            }
            y.Batch(new Mesh{name="Ash crown",vertices=points,colors32=tint,normals=normal,uv=uv,triangles=indices},canopy);
        }
    }
}
