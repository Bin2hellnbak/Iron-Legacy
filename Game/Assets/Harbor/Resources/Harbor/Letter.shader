Shader "Iron Legacy/Letter" {
Properties { _MainTex ("Text", 2D) = "white" {} }
SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Back ZTest LEqual ZWrite On
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 c:COLOR) {
    V o; o.pos=TransformObjectToHClip(p);o.uv=uv;o.color=c;return o;
 }
 half4 frag(V i):SV_Target {
    // Resolve street lettering after its opaque backing and before the camera colour copy.
    half coverage=i.color.a*SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a;
    clip(coverage-.012);
    return half4(i.color.rgb,coverage);
 }
 ENDHLSL
 }
}
}
