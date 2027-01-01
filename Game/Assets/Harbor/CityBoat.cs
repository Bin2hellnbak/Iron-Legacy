using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    sealed partial class CoastalCity
    {
        void Sailboat(float x,float z,int id)
        {
            // Each station defines both the fair curve of the gunwale and
            // the supporting deck. Bow points away from the finger pier.
            Vector3 Rail(int side,int station)
            {
                float t=station/12f;
                float radius=1.76f*(1-.24f*Pow(1-t,4)-.99f*Pow(t,3.7f));
                return new(x+side*radius,-.92f+.39f*t*t,z+10.4f*t-5.2f);
            }
            Vector3 Keel(Vector3 a)=>new(Lerp(x,a.x,.54f),-2.59f,Lerp(z,a.z,.88f));
            var points=new List<Vector3>();
            var triangles=new List<int>();
            void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int n=points.Count;
                points.Add(a);points.Add(b);points.Add(c);points.Add(d);
                triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);
                triangles.Add(n);triangles.Add(n+2);triangles.Add(n+3);
            }
            Material stripe=id%3==1?copper:id%3==2?hull:iron;
            var rise=Vector3.up*.61f;
            for(int i=0;i<12;i++)
            {
                var a=Rail(-1,i);var b=Rail(1,i);var c=Rail(1,i+1);var d=Rail(-1,i+1);
                Panel(a,d,c,b);
                Panel(Keel(a),Keel(d),d,a);
                Panel(b,c,Keel(c),Keel(b));
                if(i==0)Panel(a,b,Keel(b),Keel(a));
                if(i==11)Panel(d,Keel(d),Keel(c),c);
                if(i%2==0)
                {
                    float width=Rail(1,i+1).x-Rail(-1,i+1).x;
                    y.Block(new(x,b.y-.76f,b.z+.867f),new(width,1.52f,1.74f),Quaternion.identity);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    var u=Rail(s,i);var v=Rail(s,i+1);
                    var offset=new Vector3(-s*.035f,-.195f,-.046f);
                    y.Beam(stripe,u+offset,v+offset,.173f);
                    y.Beam(zinc,u,v,.076f);
                    if(i%2==0)y.Beam(zinc,u,u+rise,.034f);
                    y.Beam(zinc,u+rise,v+rise,.027f);
                    y.Beam(iron,u+rise*.53f,v+rise*.53f,.018f);
                }
            }
            var mesh=new Mesh{name="Sailing hull",vertices=points.ToArray(),triangles=triangles.ToArray()};
            mesh.RecalculateNormals();
            y.Draw(mesh,trim);
            var pole=new Vector3(x,11.46f+(id%3-1)*.74f,z);
            y.Beam(zinc,new(x,-.89f,z),pole,.158f,true);
            y.Block((pole+new Vector3(x,-.89f,z))*.5f,new(.16f,pole.y+.89f,.16f),Quaternion.identity);
            y.Box(lamp,x,pole.y+.06f,z,.12f,.16f,.12f);
            y.Beam(iron,pole,Rail(1,12),.033f);
            y.Beam(iron,pole,new(x,-.76f,z-5.17f),.026f);
            y.Box(stripe,x,pole.y-.47f,z-.63f,.034f,.43f,1.22f);
            y.Box(timber,x,-.795f,z-2.67f,2.25f,.12f,4.69f);
            y.Box(trim,x,-.54f,z-.75f,2.45f,.78f,3.65f,true);
            y.Box(hull,x,-.02f,z-.76f,2.13f,.51f,3.27f,true);
            y.Box(trim,x,.27f,z-.74f,2.33f,.14f,3.46f);
            y.Box(zinc,x,.35f,z-1.27f,.81f,.074f,1.09f);
            y.Box(iron,x,.39f,z-1.27f,.73f,.031f,.99f);
            y.Beam(stripe,new(x,1.76f,z),new(x,1.94f,z-4.54f),.34f,true);
            for(int j=1;j<=4;j++)
                y.Beam(trim,new(x,1.76f+j*.04f,z-j),new(x,1.76f+j*.04f,z-j-.061f),.36f,true);
            for(int s=-1;s<=1;s+=2)
            {
                float edge=x+s*1.28f;
                y.Beam(zinc,new(x,6.87f,z),new(edge,6.87f,z),.074f);
                y.Beam(zinc,pole,new(edge,6.87f,z),.022f);
                y.Beam(zinc,new(edge,6.87f,z),Rail(s,5),.022f);
                y.Beam(zinc,Rail(s,0),new(x+s*2,-.018f,z-6.76f),.036f);
                y.Box(trim,x+s*1.05f,-.56f,z-3.71f,.44f,.61f,2.26f);
                for(int j=-1;j<=1;j++)
                {
                    y.Box(trim,x+s*1.07f,-.018f,z-.76f+j*.84f,.048f,.51f,.074f);
                    var a=Rail(s,5+2*j);
                    var b=a+new Vector3(s*.16f,-.07f,0);
                    y.Beam(iron,a+rise,b,.025f);
                    y.Beam(stripe,b,b-Vector3.up*.69f,.21f,true);
                }
            }
        }
    }
}
