using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // A shared centreline, expanded in the vertex shader to keep a subpixel
    // core, a soft halo and continuous joins from every viewing direction.
    internal sealed class LightningFork
    {
        readonly List<Vector3> centres=new(1800), tangents=new(1800);
        readonly List<Vector2> sides=new(1800);
        readonly List<int> faces=new(5400);
        readonly Vector3[] trunk=new Vector3[257], branch=new Vector3[33], twig=new Vector3[9];
        readonly Mesh mesh;
        readonly Material material;
        readonly MeshRenderer view;
        System.Random rng;

        internal LightningFork()
        {
            mesh=new Mesh{name="Discharge channel"};
            material=new Material(Resources.Load<Shader>("Harbor/Fork"));
            var root=new GameObject("Return stroke");
            root.AddComponent<MeshFilter>().sharedMesh=mesh;
            view=root.AddComponent<MeshRenderer>();
            view.sharedMaterial=material;
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.receiveShadows=false;
            view.enabled=false;
        }

        float Noise()=>2*(float)rng.NextDouble()-1;
        void Channel(Vector3[] path,Vector3 from,Vector3 to,float strength,bool ground=false)
        {
            int last=path.Length-1;
            path[0]=from;
            path[last]=to;
            float bend=Vector3.Distance(from,to)*.136f;
            for(int step=last/2;step>0;step/=2)
            {
                for(int i=step;i<last;i+=step*2)
                    path[i]=(path[i-step]+path[i+step])*.5f+new Vector3(Noise(),.55f*Noise(),Noise())*bend;
                bend*=.58f;
            }
            for(int i=0;i<=last;i++)
            {
                Vector3 t=(path[Mathf.Min(i+1,last)]-path[Mathf.Max(i-1,0)]).normalized;
                float a=strength*(ground ? Mathf.SmoothStep(0,1,Mathf.Min(1,i/35f)) : 1-i/(float)last);
                int k=centres.Count;
                centres.Add(path[i]); centres.Add(path[i]);
                tangents.Add(t); tangents.Add(t);
                sides.Add(new Vector2(-1,a)); sides.Add(new Vector2(1,a));
                if(i==0)continue;
                faces.Add(k-2); faces.Add(k-1); faces.Add(k);
                faces.Add(k); faces.Add(k-1); faces.Add(k+1);
            }
        }

        internal void Build(StormStrike strike,Vector3 foot)
        {
            rng=new System.Random(strike.Seed);
            centres.Clear(); tangents.Clear(); sides.Clear(); faces.Clear();
            Channel(trunk,strike.Cloud,foot,1,true);
            for(int j=0;j<13;j++)
            {
                Vector3 origin=trunk[rng.Next(17,207)];
                Vector3 drift=new Vector3(Noise(),-.55f+.48f*Noise(),Noise())*Mathf.Min(49+38*Noise(),(origin.y-foot.y)*.63f);
                Channel(branch,origin,origin+drift,.38f+.14f*Noise());
                for(int k=0;k<2;k++)
                {
                    Vector3 start=branch[rng.Next(5,23)];
                    Channel(twig,start,start+.36f*drift+new Vector3(Noise(),-.4f,Noise())*15,.18f);
                }
            }
            mesh.Clear();
            mesh.SetVertices(centres);
            mesh.SetNormals(tangents);
            mesh.SetUVs(0,sides);
            mesh.SetTriangles(faces,0);
        }

        internal void Show(float light)
        {
            view.enabled=light>.022f;
            if(view.enabled)material.SetFloat("_Flash",light);
        }
        internal void Hide(){if(view)view.enabled=false;}
        internal void Release()
        {
            if(view)Object.Destroy(view.gameObject);
            Object.Destroy(material);
            Object.Destroy(mesh);
        }
    }
}
