using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Bake a small orthographic product view on the first catalogue visit.
    // Reading the actual meshes works even when the station is inactive or
    // gameplay is paused, with no render target or preview camera to manage.
    internal static class PlanIcon
    {
        const int Width=384, Height=240;
        static float Cross(Vector3 a,Vector3 b)=>a.x*b.y-a.y*b.x;
        internal static Texture2D Create(Transform model)
        {
            var rgba=new Color32[Width*Height];
            var depth=new float[rgba.Length];
            System.Array.Fill(depth,float.NegativeInfinity);
            var view=Quaternion.Inverse(Quaternion.Euler(24,-29,0));
            var focus=new Vector3(0,1.84f,.53f);
            var key=new Vector3(-.56f,.81f,-.51f).normalized;
            var local=model.worldToLocalMatrix;
            foreach(var part in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh=part.sharedMesh;
                if(!mesh || !part.TryGetComponent<MeshRenderer>(out var renderer))continue;
                var material=renderer.sharedMaterial;
                var tint=material.color;
                if(material.IsKeywordEnabled("_EMISSION"))tint=Color.Lerp(tint,Color.white,.25f);
                var v=mesh.vertices;
                var relative=local*part.transform.localToWorldMatrix;
                for(int i=0;i<v.Length;i++)
                {
                    var p=view*(relative.MultiplyPoint3x4(v[i])-focus);
                    v[i]=new Vector3(Width*.5f+24*p.x,Height*.5f+24*p.y,-p.z);
                }
                var indices=mesh.triangles;
                for(int j=0;j<indices.Length;j+=3)
                {
                    Vector3 a=v[indices[j]],b=v[indices[j+1]],c=v[indices[j+2]];
                    var u=b-a;
                    var w=c-a;
                    float area=Cross(u,w);
                    if(Abs(area)<.01f)continue;
                    var normal=Vector3.Cross(u,w).normalized;
                    normal.z=-normal.z;
                    float bright=Clamp01(.28f+Abs(Vector3.Dot(normal,key))*.71f);
                    Color32 paint=tint*(.54f+.64f*bright)+new Color(.06f,.16f,.21f)*bright;
                    paint.a=255;
                    int right=Min(Width-1,FloorToInt(Max(a.x,Max(b.x,c.x))));
                    int top=Min(Height-1,FloorToInt(Max(a.y,Max(b.y,c.y))));
                    int left=Max(0,CeilToInt(Min(a.x,Min(b.x,c.x))));
                    for(int y=Max(0,CeilToInt(Min(a.y,Min(b.y,c.y))));y<=top;y++)
                    for(int x=left;x<=right;x++)
                    {
                        var d=new Vector3(x-a.x,y-a.y,0);
                        float h=Cross(d,w)/area,k=Cross(u,d)/area;
                        if(h<0 || k<0 || h+k>1.0001f) continue;
                        float z=a.z+h*u.z+k*w.z;
                        int index=y*Width+x;
                        if(z<=depth[index])continue;
                        depth[index]=z;rgba[index]=paint;
                    }
                }
            }
            for(int i=Width+1;i<depth.Length-Width-1;i++)
            {
                if(rgba[i].a==0)continue;
                if(depth[i]-Min(depth[i-1],depth[i-Width])>.43f)
                    rgba[i]=new Color32(106,209,240,255);
            }
            var result=new Texture2D(Width,Height,TextureFormat.RGBA32,true){name="Gantry illustration"};
            result.SetPixels32(rgba);
            result.Apply(true,true);
            return result;
        }
    }
}
