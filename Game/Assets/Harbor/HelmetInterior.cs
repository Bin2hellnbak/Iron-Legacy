using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // Camera-relative copy of the *inside* triangles already rigged to joint 21.
    // The two views share the same hinge, backing, bevels and rest coordinates.
    internal sealed class HelmetInterior
    {
        const int Joint = 21;
        const float Scale = 6; // move away from the near plane without changing projected size
        // A single perspective camera needs eye relief to see both slots at 73 degrees.
        static readonly Vector3 Eye = new(.0027f,1.7465f,.036f);
        Mesh lining;
        Material material;
        MeshRenderer panel;
        Vector3 eyeOffset;
        internal Vector4 Optics { get; private set; }

        internal static Mesh Extract(Mesh source)
        {
            var weights=source.boneWeights;
            var rest=source.vertices;
            var uv=source.uv;
            var normals=source.normals;
            var pose=source.bindposes[Joint];
            var indices=source.GetTriangles(0);
            var ids=new int[rest.Length];
            var vertices=new List<Vector3>();
            var coords=new List<Vector3>();
            var tex=new List<Vector2>();
            var directions=new List<Vector3>();
            var triangles=new List<int>();
            bool Inside(int i) => weights[i].boneIndex0==Joint && uv[i].x<-.5f;
            void Add(int i)
            {
                if(ids[i]==0)
                {
                    vertices.Add(pose.MultiplyPoint3x4(rest[i]));
                    directions.Add(pose.MultiplyVector(normals[i]));
                    coords.Add(rest[i]);
                    tex.Add(uv[i]);
                    ids[i]=vertices.Count;
                }
                triangles.Add(ids[i]-1);
            }
            for(int n=0;n<indices.Length;n+=3)
            {
                int a=indices[n], b=indices[n+1], c=indices[n+2];
                if(!Inside(a) || !Inside(b) || !Inside(c)) continue;
                Add(a); Add(b); Add(c);
            }
            var mesh=new Mesh {name="Armour / original faceplate lining", indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(vertices);
            mesh.SetNormals(directions);
            mesh.SetUVs(0,tex);
            mesh.SetUVs(1,coords);
            mesh.SetTriangles(triangles,0);
            return mesh;
        }

        void Attach(HarborWalk player)
        {
            var source=player.Rig.Outfit.Plates;
            lining=Extract(source);
            eyeOffset=source.bindposes[Joint].MultiplyPoint3x4(Eye);
            var go=new GameObject("First person / faceplate") { layer=2 };
            go.transform.SetParent(player.View.transform,false);
            go.transform.localScale=Vector3.one*Scale;
            go.AddComponent<MeshFilter>().sharedMesh=lining;
            panel=go.AddComponent<MeshRenderer>();
            panel.shadowCastingMode=ShadowCastingMode.Off;
            panel.receiveShadows=false;
            material=new Material(Resources.Load<Shader>("Harbor/Interior"));
            panel.sharedMaterial=material;
        }

        internal void Pose(HarborWalk player, bool active, float time, float opacity)
        {
            if(!active || opacity<=0 || time>=.62f)
            {
                if(panel) panel.enabled=false;
                return;
            }
            if(!panel) Attach(player);
            var visor=player.Rig.Visor;
            panel.enabled=true;
            panel.transform.SetLocalPositionAndRotation(
                (visor.Panel.localPosition-visor.Pivot-eyeOffset)*Scale,visor.Panel.localRotation);
            // At seal the lens midpoints are 52 mm from the centreline.
            // Work in the same design units as the electronic overlay.
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float f=Screen.height/(2*scale*Mathf.Tan(player.View.fieldOfView*Mathf.Deg2Rad*.5f));
            float k=f/(.110f-Eye.z);
            Optics=new Vector4(.052f*k,(Eye.y-1.7488f)*k,Screen.width/scale,Screen.height/scale);
            material.SetVector("_Optics",Optics);
            material.SetVector("_Display",new Vector4(time,opacity,scale,0));
        }

        internal void Release()
        {
            if(panel) Object.Destroy(panel.gameObject);
            if(material) Object.Destroy(material);
            if(lining) Object.Destroy(lining);
        }
    }
}
