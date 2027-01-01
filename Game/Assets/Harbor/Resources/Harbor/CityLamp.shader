Shader "Iron Legacy/Quay lighting" {
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _QuayCycle;
 struct V {float4 pos:SV_POSITION; half fog:TEXCOORD0;};
 V vert(float3 p:POSITION) {
    V o; o.pos=TransformObjectToHClip(p);o.fog=ComputeFogFactor(o.pos.z);return o;
 }
 half4 frag(V i):SV_Target {
    half3 bulb=lerp(half3(.66,.7,.69),half3(2.65,1.86,.93),_QuayCycle.z);
    return half4(MixFog(bulb,i.fog),1);
 }
 ENDHLSL
 }
 }
}
