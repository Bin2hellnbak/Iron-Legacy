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

        readonly Rainfall weather=new();
        WindLensPass windLens;
        UniversalAdditionalCameraData lensCamera;
        CameraOverrideOption dryColor;
        bool colorRequested;
        // A partial seal protects the eyes as the actual plate crosses them.
        internal static float Exposure(float speed,float travel)
        {
            float wind=Mathf.InverseLerp(17,81,speed);
            return wind*wind*(3-2*wind)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.75f,travel));
        }

        internal void WindLens(float amount)
        {
            bool blur=amount>.002f && View.transform.position.y>=Sea;
            Workshop?.Lens(blur?amount:0);
            bool request=weather.OnGlass;
            if(request!=colorRequested)
            {
                if(!lensCamera) lensCamera=View.GetUniversalAdditionalCameraData();
                if(request) dryColor=lensCamera.requiresColorOption;
                lensCamera.requiresColorOption=request?CameraOverrideOption.On:dryColor;
                colorRequested=request;
            }
            if(blur && windLens==null) windLens=new WindLensPass(View);
            windLens?.Set(blur?amount:0);
        }
    }
}
