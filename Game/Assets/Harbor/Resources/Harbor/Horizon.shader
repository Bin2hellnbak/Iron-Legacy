Shader "Titanium/Horizon" {
Properties { _MainTex ("Panorama",2D) = "white" {} }
SubShader {
Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
Cull Off ZWrite Off
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
struct V {float4 pos:SV_POSITION; float3 dir:TEXCOORD0;};
V vert(float4 p:POSITION) {V o; o.pos=TransformObjectToHClip(p.xyz); o.dir=p.xyz; return o;}
half4 frag(V i):SV_Target {
 float3 d=normalize(i.dir);
 float2 uv=float2(.5-atan2(d.z,d.x)*.159155,.5+asin(d.y)*.31831);
 float3 sky=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
 return half4(lerp(float3(.61,.735,.78),min(sky*1.1,5.),smoothstep(-.04,.24,d.y)),1);
}
ENDHLSL
}
}
}
