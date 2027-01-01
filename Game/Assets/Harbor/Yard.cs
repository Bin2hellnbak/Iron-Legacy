using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // One draw per finish in each map section. Only structural pieces receive colliders.
    sealed class Yard
    {
        readonly Dictionary<Material, List<CombineInstance>> groups = new();
        readonly Mesh box, post;
        readonly Transform root;
        internal Transform Root => root;
        readonly Dictionary<string,Material> palette = new();
        Transform section;

        public Yard()
        {
            root = new GameObject("The City").transform;
            box = Source(PrimitiveType.Cube);
            post = Source(PrimitiveType.Cylinder);
            Section("Foundation");
        }

        static Mesh Source(PrimitiveType shape)
        {
            var temp = GameObject.CreatePrimitive(shape);
            temp.SetActive(false);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(temp);
            return mesh;
        }

        public Material Finish(string hex, string texture = "", float sheen=.28f, float metal=0)
        {
            string key = hex + texture + sheen + metal;
            if (palette.TryGetValue(key,out var mat)) return mat;
            mat = new Material(Resources.Load<Material>(texture=="Slab"?"Harbor/Slab":"Harbor/Base"));
            if (texture!="" && texture!="Slab") mat.mainTexture = Resources.Load<Texture2D>("Harbor/"+texture);
            ColorUtility.TryParseHtmlString("#"+hex,out var color);
            mat.color=color;
            mat.name=key;
            mat.SetFloat("_Smoothness",sheen);
            mat.SetFloat("_Metallic",metal);
            palette.Add(key,mat);
            return mat;
        }

        // Project construction materials in metres after batching. In particular,
        // one road or island must not stretch a single concrete tile end to end.
        readonly Dictionary<Material,float> repeats=new();

        public Material Tiled(string hex,float metres,string texture="Slab",float sheen=.28f,float metal=0)
        {
            var m=new Material(Finish(hex,texture,sheen,metal));
            repeats.Add(m,1/metres);
            return m;
        }

        static void Project(Mesh mesh,float scale)
        {
            var p=mesh.vertices;
            var n=mesh.normals;
            var t=mesh.tangents;
            var uv=new Vector2[p.Length];
            for(int i=0;i<p.Length;i++)
            {
                Vector3 u=((Vector3)t[i]).normalized;
                Vector3 v=Vector3.Cross(n[i],u)*t[i].w;
                uv[i]=new Vector2(Vector3.Dot(p[i],u),Vector3.Dot(p[i],v))*scale;
            }
            mesh.uv=uv;
        }

        public void Section(string title)
        {
            Flush();
            section = new GameObject(title).transform;
            section.SetParent(root,false);
        }

        readonly List<Mesh> temporary=new();
        public void Batch(Mesh mesh,Material material)
        {
            Piece(mesh,material,Vector3.zero,Quaternion.identity,Vector3.one);
            temporary.Add(mesh);
        }

        public void Flush()
        {
            foreach(var (material,items) in groups)
            {
                var mesh=new Mesh {indexFormat=IndexFormat.UInt32, name=material.name};
                mesh.CombineMeshes(items.ToArray(),true,true);
                if(repeats.TryGetValue(material,out float scale)) Project(mesh,scale);
                Draw(mesh,material);
            }
            groups.Clear();
            foreach(var source in temporary)Object.Destroy(source);
            temporary.Clear();
        }

        public MeshRenderer Draw(Mesh mesh, Material material)
        {
            var go=new GameObject(mesh.name);
            go.transform.SetParent(section,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            return renderer;
        }

        void Piece(Mesh mesh,Material surface,Vector3 p,Quaternion rot,Vector3 size)
        {
            if(!groups.TryGetValue(surface,out var pieces)) groups[surface]=pieces=new List<CombineInstance>();
            pieces.Add(new CombineInstance {mesh=mesh,transform=Matrix4x4.TRS(p,rot,size)});
        }

        public void Box(Material m,float x,float y,float z,float w,float h,float depth,bool solid=false,float tilt=0,
            Surface surface=Surface.Concrete)
        {
            var p=new Vector3(x,y,z);
            var rot=Quaternion.Euler(tilt,0,0);
            var size=new Vector3(w,h,depth);
            Piece(box,m,p,rot,size);
            if(solid) Block(p,size,rot,surface);
        }

        public void Block(Vector3 p,Vector3 size,Quaternion rot,Surface surface=Surface.Concrete)
        {
            var c=new GameObject("Collision").AddComponent<BoxCollider>();
            c.transform.SetParent(section,false);
            c.transform.SetPositionAndRotation(p,rot);
            c.size=size;
            if (surface!=Surface.Concrete) c.gameObject.AddComponent<Footing>().Kind=surface;
        }

        public void Beam(Material m, Vector3 a, Vector3 b, float width, bool round=false)
        {
            Vector3 dir=b-a;
            Piece(round?post:box,m,(a+b)/2,Quaternion.FromToRotation(Vector3.up,dir),
                new Vector3(width,dir.magnitude*(round?.5f:1),width));
        }

        public void Column(Material material,Vector3 centre,float radius,float height)
        {
            var scale=new Vector3(2*radius,height*.5f,2*radius);
            Piece(post,material,centre,Quaternion.identity,scale);
            var wall=new GameObject("Round wall").AddComponent<MeshCollider>();
            wall.transform.SetParent(section,false);
            wall.transform.position=centre;
            wall.transform.localScale=scale;
            wall.sharedMesh=post;
        }

        public void Sign(string label,Vector3 position,float height,Color color,float yaw=0)
        {
            var text=new GameObject(label).AddComponent<TextMesh>();
            text.transform.SetParent(section,false);
            text.transform.SetPositionAndRotation(position, Quaternion.Euler(0,yaw,0));
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var paint=new Material(Resources.Load<Shader>("Harbor/Letter"));
            paint.mainTexture=text.font.material.mainTexture;
            text.GetComponent<MeshRenderer>().sharedMaterial=paint;
            text.fontSize=100;
            text.fontStyle=FontStyle.Bold;
            text.anchor=TextAnchor.MiddleCenter;
            text.alignment=TextAlignment.Center;
            text.color=color;
            text.characterSize=height*.13f;
            text.text=label;
        }
    }
}
