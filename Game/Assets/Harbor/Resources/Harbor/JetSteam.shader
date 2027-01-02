Shader "Iron Legacy/Steam" {
 SubShader {
 Tags { "Queue"="Transparent+7" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 pos:SV_POSITION;float3 uv:TEXCOORD0;half2 kind:COLOR;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 c:COLOR){
    V o; o.pos=TransformObjectToHClip(p);o.uv=float3(uv*2-1,TransformObjectToWorld(p).y);o.kind=c.ra;return o;
 }
 half4 frag(V i):SV_Target{
    float2 p=i.uv.xy;
    float r=length(p);
    float rim=exp2(-19*abs(.78-r));
    float spark=pow(saturate(dot(float3(p,sqrt(saturate(1-r*r))),float3(-.42,.67,.61))),18);
    float mist=saturate(1-r*r);
    float alpha=lerp(mist*mist,(.11+rim+.93*spark)*smoothstep(0,.18,1-r),i.kind.x);
    return half4(float3(.54,.91,1.1)+spark,alpha*i.kind.y*saturate((-2.07-i.uv.z)*9));
 }
 ENDHLSL
 }
 }
}
