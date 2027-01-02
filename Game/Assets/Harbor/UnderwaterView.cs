using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Titanium.Harbor
{
    public sealed partial class HarborWalk
    {
        Material waterFilm;
        Mesh waterMesh;
        MeshRenderer waterLens;
        CameraOverrideOption dryDepth;

        // Request depth only while submerged. One fullscreen triangle before
        // transparent bubbles. The HUD and interior visor remain sharp.
        void WaterLens(float eye)
        {
            bool wet=eye<Sea;
            if(!wet && !waterLens) return;
            if(!waterLens)
            {
                var go=new GameObject("Water column");
                go.transform.SetParent(View.transform,false);
                waterMesh=new Mesh {name="Water column"};
                waterMesh.vertices=new[]{Vector3.zero,Vector3.right,Vector3.up};
                waterMesh.triangles=new[]{0,1,2};
                waterMesh.bounds=new Bounds(Vector3.forward,Vector3.one*4);
                go.AddComponent<MeshFilter>().sharedMesh=waterMesh;
                waterFilm=new Material(Resources.Load<Shader>("Harbor/WaterColumn"));
                waterLens=go.AddComponent<MeshRenderer>();
                waterLens.enabled=false;
                waterLens.shadowCastingMode=ShadowCastingMode.Off;
                waterLens.receiveShadows=false;
                waterLens.allowOcclusionWhenDynamic=false;
                waterLens.sharedMaterial=waterFilm;
            }
            if(waterLens.enabled!=wet)
            {
                var data=View.GetUniversalAdditionalCameraData();
                if(wet) dryDepth=data.requiresDepthOption;
                data.requiresDepthOption=wet?CameraOverrideOption.On:dryDepth;
                waterLens.enabled=wet;
            }
        }
    }
}
