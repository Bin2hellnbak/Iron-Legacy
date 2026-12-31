using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // One transparent draw for four plumes. Stack soft discs along the exhaust
    // axis so the same plume reads from the side and straight down the nozzle.
    sealed class SuitJets
    {
        const int Steps = 18, Quads = 4 * (Steps + 2);
        readonly Mesh mesh;
        readonly Texture2D mask;
        readonly Material material;
        readonly MeshRenderer renderer;
        readonly Vector3[] points = new Vector3[4 * Quads];
        readonly Color[] colours = new Color[4 * Quads];
        readonly Transform[] bones;
        readonly Transform root;
        Vector3 right, up;
        int next;

        public SuitJets(Transform parent, Transform[] joints)
        {
            root = parent;
            bones = joints;
            var go = new GameObject("Suit exhaust");
            go.transform.SetParent(root, false);
            renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            mask = new Texture2D(64,64,TextureFormat.RGBA32,false);
            mask.wrapMode = TextureWrapMode.Clamp;
            for (int y=0;y<64;y++)
                for (int x=0;x<64;x++)
                {
                    float d = new Vector2(x-31.5f,y-31.5f).magnitude / 31.5f;
                    mask.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-d*d),3)));
                }
            mask.Apply(false,true);
            material = renderer.sharedMaterial = new Material(Resources.Load<Shader>("Harbor/Letter")) { mainTexture=mask };
            mesh = go.AddComponent<MeshFilter>().sharedMesh = new Mesh { name="Thrust" };
            mesh.MarkDynamic();
            var uv = new Vector2[points.Length];
            var indices = new int[6 * Quads];
            for (int i=0;i<Quads;i++)
            {
                int v=i*4, t=i*6;
                uv[v]=Vector2.zero; uv[v+1]=Vector2.up; uv[v+2]=Vector2.one; uv[v+3]=Vector2.right;
                indices[t]=v; indices[t+1]=v+1; indices[t+2]=v+2;
                indices[t+3]=v; indices[t+4]=v+2; indices[t+5]=v+3;
            }
            mesh.vertices=points;
            mesh.uv=uv;
            mesh.triangles=indices;
        }

        public void Release()
        {
            Object.Destroy(mesh);
            Object.Destroy(material);
            Object.Destroy(mask);
        }

        public void Hide() => renderer.enabled=false;

        public void Draw(Transform camera, float weight, float speed, float time)
        {
            renderer.enabled=true;
            right=root.InverseTransformDirection(camera.right);
            up=root.InverseTransformDirection(camera.up);
            next=0;
            for (int i=0;i<4;i++)
            {
                bool boot = i < 2;
                int side = i%2;
                var joint=bones[(boot ? 11 : 8)+side*8];
                var offset = boot ? new Vector3(0,-.102f,.03f) : new Vector3(0,-.112f,.012f);
                Vector3 start=root.InverseTransformPoint(joint.TransformPoint(offset));
                Vector3 axis=root.InverseTransformDirection(-bones[0].up);
                axis=Vector3.Slerp(axis,root.InverseTransformDirection(-joint.up),.28f);
                float pulse = 1 + .042f * Mathf.Sin(47*time+i*2.7f);
                float scale = (boot ? 1 : .55f)*weight;
                float length = (.48f + .62f*speed)*scale*pulse;
                float width = .096f*scale;
                Disc(start,width*2.6f,new Color(.06f,.55f,1,.44f));
                for (int j=Steps-1;j>=0;j--)
                {
                    float t=(float)j/Steps;
                    float heat=1-t;
                    var colour=Color.Lerp(new Color(.015f,.21f,1),new Color(.42f,1,1),heat*heat);
                    colour.a=.68f*heat*heat;
                    Disc(start+axis*(length*t),width*(1.2f-.53f*t),colour);
                }
                Disc(start,width*.78f,new Color(.9f,1,1,1));
            }
            mesh.vertices=points;
            mesh.colors=colours;
            mesh.RecalculateBounds();
        }

        void Disc(Vector3 centre,float radius,Color tint)
        {
            Vector3 x=right*radius,y=up*radius;
            points[next]=centre-x-y; points[next+1]=centre-x+y;
            points[next+2]=centre+x+y; points[next+3]=centre+x-y;
            for(int i=0;i<4;i++) colours[next++]=tint;
        }
    }
}
