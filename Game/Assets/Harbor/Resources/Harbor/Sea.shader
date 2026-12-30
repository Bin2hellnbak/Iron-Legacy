Shader "Titanium/Sea" {
SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0;};
 V vert(float3 p:POSITION) {V o; o.world=TransformObjectToWorld(p); o.pos=TransformWorldToHClip(o.world); return o;}
 float ripple(float2 p) {
   float a=0,t=_Time.y;
   for(int i=0;i<6;i++) {
     a+=sin(p.x+t*(1.+i*.26)+sin(p.y*.85+t*.7))*.37;
     p=mul(float2x2(1.17,1.34,-1.34,1.17),p);
   }
   return a;
 }
 half4 frag(V i):SV_Target {
   float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
   float d=distance(i.world,_WorldSpaceCameraPos);
   float2 p=i.world.xz*float2(1.4,3.2);
   float3 n=normalize(float3(ripple(p)*.09,1,ripple(p+5.78)*.14));
   float3 ref=reflect(-eye,n);
   float glint=pow(saturate(dot(ref,GetMainLight().direction)),175);
   float3 water=lerp(float3(.014,.117,.14),float3(.44,.64,.76),pow(1.-saturate(dot(eye,n)),3.5));
   return half4(lerp(water+glint*4*float3(1,.83,.61),unity_FogColor.rgb,smoothstep(50,360,d)),1);
 }
 ENDHLSL
 }
}
}
