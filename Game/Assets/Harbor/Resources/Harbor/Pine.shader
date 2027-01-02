Shader "Iron Legacy/Subalpine fir" {
 Properties { _MainTex ("Needle sprays", 2D)="white" {} }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 p:TEXCOORD1;
     half4 tint:TEXCOORD2; half3 normal:TEXCOORD3; half fog:TEXCOORD4; };
 V vert(float3 p:POSITION, float2 uv:TEXCOORD0, half4 c:COLOR, half3 n:NORMAL) {
    V o;
    o.p=TransformObjectToWorld(p);
    float wind=dot(o.p.xz,float2(.83,.45))+_Time.y*1.8;
    o.p.xz+=float2(.017,.009)*uv.y*(sin(wind)+.58*sin(wind*1.64));
    o.pos=TransformWorldToHClip(o.p); o.uv=uv;
    o.normal=n; o.tint=c; o.fog=ComputeFogFactor(o.pos.z);
    return o;
 }
 half4 frag(V i):SV_Target {
    float4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
    float alpha=saturate((tex.a-.31)/max(.09,fwidth(tex.a))+.5);
    clip(tex.a-.412);
    float3 n=normalize(i.normal);
    Light key=GetMainLight(TransformWorldToShadowCoord(i.p));
    float d=distance(i.p,_WorldSpaceCameraPos);
    // Recover colour under filtered coverage. Powder is confined to the
    // upper tips. Darker tapered ribs show through the green needle fans.
    float3 t=tex.rgb/max(tex.a,.05);
    float powder=smoothstep(.56,.78,i.tint.a*t.g);
    float3 needles=lerp(float3(.084,.048,.023),float3(.051,.122,.078),t.b);
    float3 pigment=lerp(needles*(.45+.93*t.r),float3(.59,.705,.82)*(.78+.29*t.r),powder);
    float3 lit=pigment*i.tint.rgb*(SampleSH(n)+key.color*(.24+.65*saturate(dot(n,key.direction)))
        *(.36+.64*key.shadowAttenuation));
    // Use the same aerial perspective as the adjacent rock and snow.
    lit=lerp(lit,unity_FogColor.rgb,.54*smoothstep(30.,270.,d));
    return half4(MixFog(lit,i.fog),alpha);
 }
 half4 depth(V i):SV_Target {
    clip(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a-.39);
    return 0;
 }
 ENDHLSL
 Pass {
    AlphaToMask On
    HLSLPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma multi_compile_fog
    #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
    #pragma multi_compile_fragment _ _SHADOWS_SOFT
    ENDHLSL
 }
 Pass {
    Tags { "LightMode"="ShadowCaster" }
    ColorMask 0
    HLSLPROGRAM
    #pragma vertex vert
    #pragma fragment depth
    ENDHLSL
 }
 }
}
