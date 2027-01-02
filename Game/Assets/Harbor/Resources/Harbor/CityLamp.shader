Shader "Iron Legacy/Quay lighting" {
 Properties { _Oil ("Oil lamp", Float)=0 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _QuayCycle;
 float _Oil;
 struct V {float4 pos:SV_POSITION; half fog:TEXCOORD0; half coverage:TEXCOORD1;};
 V vert(float3 p:POSITION) {
    V o; o.pos=TransformObjectToHClip(p);o.fog=ComputeFogFactor(o.pos.z);
    // Sub-pixel sources are unstable under motion. Ease their radiance
    // down to the fixture before their projected area falls below one pixel.
    float d=distance(TransformObjectToWorld(p),_WorldSpaceCameraPos);
    o.coverage=1.-smoothstep(48.,196.,d*900./_ScreenParams.y);
    o.coverage*=1.-_Oil*smoothstep(19.,68.,d);
    return o;
 }
 half4 frag(V i):SV_Target {
    half3 bulb=lerp(half3(.66,.7,.69),half3(2.65,1.86,.93),_QuayCycle.z);
    bulb=lerp(bulb,half3(2.35,1.08,.23),_Oil);
    return half4(MixFog(lerp(half3(.085,.104,.125),bulb,i.coverage),i.fog),1);
 }
 ENDHLSL
 }
 }
}
