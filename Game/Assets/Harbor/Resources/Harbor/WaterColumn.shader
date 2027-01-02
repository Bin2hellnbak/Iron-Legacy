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
    float dist=LinearEyeDepth(depth,_ZBufferParams);
    float3 at=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
    float3 ray=normalize(at-_WorldSpaceCameraPos);
    float wet=smoothstep(0.,.23,-2.07-_WorldSpaceCameraPos.y)*smoothstep(.18,.79,dist);
    float transmit=exp2(-dist*.156);
    float sun=saturate(.58+ray.y*.52);
    float shafts=sin(30.*ray.x+ray.z*19.+_Time.y*.45)+.47*sin(63.*ray.z+_Time.y*.18+ray.x*68.);
    float3 scatter=lerp(float3(.005,.052,.063),float3(.037,.246,.32),sun*sun)*(1.+.064*shafts);
    scatter*=1.-.77*_QuayCycle.x;
    return half4(scatter*(1.-transmit)*wet,lerp(1.,transmit,wet));
  }
  ENDHLSL
 }
}
}
