Shader "Iron Legacy/Letter" {
Properties { _MainTex ("Text", 2D) = "white" {} }
SubShader {
 Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Back ZTest LEqual ZWrite Off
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
    return half4(i.color.rgb, i.color.a*SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a);
 }
 ENDHLSL
 }
}
}
