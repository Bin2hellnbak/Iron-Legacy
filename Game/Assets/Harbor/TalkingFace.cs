using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Speech shapes live on both original skins. The dental arches are
    // children of the head joint and never follow the moving visor.
    public sealed class TalkingFace : MonoBehaviour
    {
        SkinnedMeshRenderer body;
        Armour outfit;
        Faceplate plate;
        Vector3 target,current;
        internal Vector3 Articulation => current;
        float deadline;
        MeshRenderer fixedArch,jaw;
        Material[] finish;

        internal static TalkingFace Create(SkinnedMeshRenderer skin,Transform head,Armour armour,Faceplate visor)
        {
            var root=new GameObject("Articulation");
            root.transform.SetParent(head,false);
            var face=root.AddComponent<TalkingFace>();
            face.body=skin;
            face.outfit=armour;
            face.plate=visor;
            return face;
        }

        internal void Speak(Vector3 amount)
        {
            target=amount;
            deadline=Time.unscaledTime+.07f;
        }
        internal void Rest() => target=Vector3.zero;

        void LateUpdate()
        {
            if(Time.unscaledTime>deadline) Rest();
            if(target==Vector3.zero && current==Vector3.zero) return;
            float rate=target.x>current.x?36:23;
            current=Vector3.Lerp(current,target,1-Exp(-rate*Time.unscaledDeltaTime));
            if(current.sqrMagnitude<.00001f) current=Vector3.zero;
            Pose(current);
        }

        internal void Pose(Vector3 shape)
        {
            if(!fixedArch) Build();
            bool suited=body.sharedMesh==outfit.Plates;
            float scale=suited ? SmoothStep(0,.72f,plate.Travel) : 1;
            shape*=scale;
            int start=suited?1:0;
            body.SetBlendShapeWeight(start,shape.x*100);
            body.SetBlendShapeWeight(start+1,shape.y*100);
            body.SetBlendShapeWeight(start+2,shape.z*100);
            bool show=shape.sqrMagnitude>.00001f && !body.forceRenderingOff &&
                      body.enabled && body.shadowCastingMode!=ShadowCastingMode.ShadowsOnly;
            fixedArch.enabled=jaw.enabled=show;
            jaw.transform.localPosition=new Vector3(0,-.0083f*shape.x,-.0016f*shape.x);
        }

        Material Surface(Color32 tint,float polish)
        {
            var material=new Material(Resources.Load<Material>("Harbor/Base"));
            material.SetColor("_BaseColor",tint);
            material.SetFloat("_Smoothness",polish);
            return material;
        }

        internal void LinkLighting()
        {
            if(!fixedArch) Build();
            foreach(var m in finish)
            {
                Color color=m.GetColor("_BaseColor");
                m.shader=Resources.Load<Shader>("Harbor/LinkSkin");
                m.SetColor("_Tint",color*new Color(.34f,.47f,.52f));
            }
        }

        void Build()
        {
            finish=new[] {
                Surface(new Color32(199,184,163,255),.35f),
                Surface(new Color32(172,152,135,255),.32f),
                Surface(new Color32(92,32,33,255),.29f),
                Surface(new Color32(35,10,13,255),.1f),
                Surface(new Color32(111,43,46,255),.38f)
            };
            fixedArch=Arch(true);
            jaw=Arch(false);
        }

        // Rounded rectangular incisor edges, narrower lateral crowns,
        // pointed canines and paired cusps behind them. The lower arch sits
        // slightly behind the upper. Dimensions in bind-space millimetres.
        MeshRenderer Arch(bool upper)
        {
            var v=new List<Vector3>();
            var surfaces=new List<int>[finish.Length];
            for(int i=0;i<surfaces.Length;i++) surfaces[i]=new();
            const int sides=20;
            void Ring(int material,bool start,System.Func<float,Vector3> point)
            {
                int count=v.Count;
                for(int i=0;i<sides;i++)
                {
                    v.Add((point(i*(2*PI/sides))-new Vector3(0,1664,-3))*.001f);
                    if(start) continue;
                    int a=count+i,b=count+(i+1)%sides;
                    var t=surfaces[material];
                    t.Add(a-sides); t.Add(a); t.Add(b);
                    t.Add(a-sides); t.Add(b); t.Add(b-sides);
                }
            }
            void Tissue(int material,Vector3 centre,Vector3 radii)
            {
                for(int i=0;i<=12;i++)
                {
                    float lat=PI*(i/12f-.5f);
                    Ring(material,i==0,t=>centre+Vector3.Scale(radii,new(Cos(t)*Cos(lat),Sin(lat),Sin(t)*Cos(lat))));
                }
            }
            if(upper)
            {
                Tissue(3,new(2,1666,55),new(30,18,19));
                Tissue(2,new(2,1676,81),new(26,5,14));
            }
            else
            {
                Tissue(2,new(2,1660,78),new(25,5,14));
                Tissue(4,new(2,1666,71),new(17,4.5f,12));
            }
            float[] width=upper ? new[]{8.3f,6.8f,7.4f,6.7f,6.6f,8.6f,8.4f} :
                new[]{5.5f,6.1f,6.6f,6.8f,6.8f,8.5f,8.3f};
            for(int side=-1;side<=1;side+=2)
            {
                float along=0;
                for(int tooth=0;tooth<width.Length;tooth++)
                {
                    float w=width[tooth],distance=along+.5f*w;
                    along+=w;
                    float radius=upper?25:23.8f;
                    float angle=Min(distance/radius,1.49f);
                    var axis=new Vector3(side*Sin(angle),0,Cos(angle));
                    var across=new Vector3(Cos(angle),0,-side*Sin(angle));
                    var centre=new Vector3(2+side*radius*Sin(angle),
                        (upper?1667.8f:1668.4f)+(tooth==1?.65f:0)+side*.085f,
                        (upper?91.8f:88.6f)-radius*(1-Cos(angle))-Max(0,distance-radius*angle));
                    float RoundEdge(float x)=>Sign(x)*Pow(Abs(x),tooth<2?.49f:.72f);
                    for(int row=0;row<=10;row++)
                    {
                        float h=(upper?row:10-row)*.1f;
                        float taper=(.982f-.16f*h*h)*Lerp(.78f,1,SmoothStep(0,1,h*6));
                        Ring(tooth==0 && upper?0:1,row==0,t=>
                        {
                            float x=RoundEdge(Cos(t)),z=RoundEdge(Sin(t));
                            float edge=tooth==2?1.8f*Abs(x)-.6f:tooth>2?.75f*(1-Abs(z)):.62f*Pow(Abs(x),5);
                            float depth=tooth<2?2:3.15f;
                            return centre+across*(x*w*.50f*taper)+axis*(z*depth*(.25f+.75f*Sin(Pow(h,.67f)*PI))+
                                .9f*Sin(PI*h)-.65f*x*x)+Vector3.up*((upper?1:-1)*(h*(upper?10:8)+edge*(1-h)));
                        });
                    }
                }
            }
            var node=new GameObject(upper?"Maxilla":"Mandible"){layer=body.gameObject.layer};
            node.transform.SetParent(transform,false);
            var mesh=new Mesh{name=node.name};
            mesh.SetVertices(v);
            mesh.subMeshCount=surfaces.Length;
            for(int i=0;i<surfaces.Length;i++) mesh.SetTriangles(surfaces[i],i);
            mesh.RecalculateNormals();
            node.AddComponent<MeshFilter>().sharedMesh=mesh;
            var arch=node.AddComponent<MeshRenderer>();
            arch.sharedMaterials=finish;
            arch.shadowCastingMode=ShadowCastingMode.Off;
            return arch;
        }

        void OnDestroy()
        {
            if(fixedArch) Destroy(fixedArch.GetComponent<MeshFilter>().sharedMesh);
            if(jaw) Destroy(jaw.GetComponent<MeshFilter>().sharedMesh);
            if(finish!=null) foreach(var material in finish) Destroy(material);
        }
    }
}
