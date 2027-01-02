using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Titanium.Harbor
{
    // Read this player's finished scene, including transparent exhaust, weather
    // and projections. No persistent colour copy or work for reflection cameras.
    internal sealed class WindLensPass : ScriptableRenderPass
    {
        readonly Camera view;
        readonly Material lens;
        int activeFrame=-1;

        internal WindLensPass(Camera camera)
        {
            view=camera;
            lens=new Material(Resources.Load<Shader>("Harbor/WindBlur"));
            renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture=true;
            RenderPipelineManager.beginCameraRendering+=Begin;
        }

        internal void Set(float amount)
        {
            activeFrame=amount>0 ? Time.frameCount : -1;
            if(activeFrame>=0)lens.SetFloat("_Wind",amount);
        }

        void Begin(ScriptableRenderContext context, Camera camera)
        {
            if(camera==view && activeFrame==Time.frameCount && lens)
                camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var buffers=frame.Get<UniversalResourceData>();
            if(buffers.isActiveTargetBackBuffer)return;
            var scene=buffers.activeColorTexture;
            var desc=graph.GetTextureDesc(scene);
            desc.name="Exposed vision";
            desc.clearBuffer=false;
            var result=graph.CreateTexture(desc);
            graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(scene,result,lens,0),"Open visor");
            buffers.cameraColor=result;
        }

        internal void Release()
        {
            RenderPipelineManager.beginCameraRendering-=Begin;
            Object.Destroy(lens);
        }
    }
}
