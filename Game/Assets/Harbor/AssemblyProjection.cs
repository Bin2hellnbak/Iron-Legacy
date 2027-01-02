using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // Snapshot the actual fabrication meshes once in pad coordinates. The
    // projection owns no gameplay components, scripts, physics or lights.
    internal sealed class AssemblyProjection
    {
        internal readonly Transform Root=new GameObject("Assembly plan").transform;
        readonly Mesh shell=new Mesh {name="Projected gantry",indexFormat=IndexFormat.UInt32};
        readonly Material light=new Material(Resources.Load<Shader>("Harbor/Projection"));
        readonly List<TextMesh> signs=new();
        int tint;

        internal AssemblyProjection(Transform frame,Transform parked)
        {
            var parts=new List<CombineInstance>();
            var shades=new List<Color32>();
            void Collect(Transform root,Matrix4x4 pose)
            {
                var toPad=pose*root.worldToLocalMatrix;
                foreach(var source in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh=source.sharedMesh;
                    if(!mesh || !source.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled) continue;
                    var finish=renderer.sharedMaterial;
                    float value=finish.IsKeywordEnabled("_EMISSION")?1:
                        Mathf.Lerp(.06f,.8f,finish.color.grayscale);
                    parts.Add(new CombineInstance{mesh=mesh,transform=toPad*source.transform.localToWorldMatrix});
                    Color32 c=new Color(value,0,0,1);
                    for(int i=0;i<mesh.vertexCount;i++) shades.Add(c);
                }
            }
            Collect(frame,Matrix4x4.identity);
            Collect(parked,Matrix4x4.TRS(Vector3.up*.15f,Quaternion.Euler(0,180,0),Vector3.one));
            shell.CombineMeshes(parts.ToArray(),true,true);
            shell.SetColors(shades);
            shell.UploadMeshData(true);
            Root.gameObject.AddComponent<MeshFilter>().sharedMesh=shell;
            var view=Root.gameObject.AddComponent<MeshRenderer>();
            view.sharedMaterial=light;
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.receiveShadows=false;
            view.lightProbeUsage=LightProbeUsage.Off;
            view.reflectionProbeUsage=ReflectionProbeUsage.Off;
            foreach(var source in frame.GetComponentsInChildren<TextMesh>(true))
            {
                var sign=Object.Instantiate(source,Root,false);
                sign.transform.localPosition=frame.InverseTransformPoint(source.transform.position);
                sign.transform.localRotation=Quaternion.Inverse(frame.rotation)*source.transform.rotation;
                signs.Add(sign);
            }
        }

        internal void Tint(bool valid)
        {
            int next=valid?1:-1;
            if(tint==next) return;
            tint=next;
            var c=valid?new Color(.025f,.61f,1):new Color(1,.095f,.025f);
            light.SetVector("_Beam",c);
            foreach(var sign in signs) sign.color=Color.Lerp(c,Color.white,.55f);
        }

        internal void Release()
        {
            if(Root) Object.Destroy(Root.gameObject);
            Object.Destroy(shell);
            Object.Destroy(light);
        }
    }
}
