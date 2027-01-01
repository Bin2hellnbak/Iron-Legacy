Shader "Iron Legacy/Coastal trees" {
 Properties { _MainTex ("Branch", 2D) = "white" {} }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 float4 _QuayCycle, _QuaySun;
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 colour:COLOR; half fog:TEXCOORD1;};
 V vert(float3 p:POSITION, float2 uv:TEXCOORD0, half4 c:COLOR,float3 n:NORMAL) {
    V o;
    o.pos=TransformObjectToHClip(p);o.uv=uv;
    float light=saturate(.45+.55*dot(n,_QuaySun.xyz));
    o.colour=half4(c.rgb*(.58+light*.99),1);
    o.fog=ComputeFogFactor(o.pos.z);
    return o;
 }
 half4 frag(V i):SV_Target {
    half4 branch=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
    clip(branch.a-.37);
    half3 tint=lerp(half3(1,1,1),half3(.08,.16,.29),_QuayCycle.x);
    half3 c=branch.rgb*i.colour.rgb*tint;
    return half4(MixFog(c,i.fog),1);
 }
 ENDHLSL
 Pass {
    HLSLPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma multi_compile_fog
    ENDHLSL
 }
 Pass {
    Tags { "LightMode"="ShadowCaster" }
    ColorMask 0
    HLSLPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    ENDHLSL
 }
 }
}
