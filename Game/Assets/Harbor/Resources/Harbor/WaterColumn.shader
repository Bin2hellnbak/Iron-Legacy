Shader "Iron Legacy/Water Column" {
SubShader {
 Tags {"Queue"="Transparent-90" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
 ZWrite Off ZTest Always Cull Off
 Pass {
  Blend One SrcAlpha
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
  float4 _QuayCycle;
  float4 vert(uint id:SV_VertexID):SV_POSITION {return GetFullScreenTriangleVertexPosition(id);}
  half4 frag(float4 pos:SV_POSITION):SV_Target {
    float2 uv=GetNormalizedScreenSpaceUV(pos.xy);
    float depth=SampleSceneDepth(uv);
    float3 at=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
    // Optical depth follows the actual path through water, including at
    // the screen edges. Only the vertical sky gradient depends on direction.
    float3 path=at-_WorldSpaceCameraPos;
    float dist=max(.001,length(path));
    float3 ray=path/dist;
    float wet=smoothstep(0.,.23,-2.07-_WorldSpaceCameraPos.y)*smoothstep(.18,.79,dist);
    float transmit=exp2(-dist*.156);
    float sun=saturate(.58+ray.y*.52);
    float3 scatter=lerp(float3(.005,.052,.063),float3(.037,.246,.32),sun*sun);
    scatter*=1.-.77*_QuayCycle.x;
    return half4(scatter*(1.-transmit)*wet,lerp(1.,transmit,wet));
  }
  ENDHLSL
 }
}
}
