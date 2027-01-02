Shader "Iron Legacy/Return stroke" {
SubShader {
 Tags { "Queue"="Transparent-30" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
 Pass {
  Blend One One
  Cull Off ZWrite Off ZTest LEqual
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  float _Flash;
  struct V {float4 pos:SV_POSITION; float3 arc:TEXCOORD0;};
  V vert(float3 centre:POSITION,float3 tangent:NORMAL,float2 edge:TEXCOORD0) {
     V o;
     float3 toward=_WorldSpaceCameraPos-centre;
     float range=length(toward);
     float3 across=cross(toward,tangent);
     across*=rsqrt(max(1e-6,dot(across,across)));
     float radius=(.62+.007*range)*(.48+.52*edge.y);
     o.pos=TransformWorldToHClip(centre+across*radius*edge.x);
     o.arc=float3(edge,range);
     return o;
  }
  half4 frag(V i):SV_Target {
     float d=abs(i.arc.x), strength=i.arc.y;
     float width=max(.044, .54*fwidth(i.arc.x));
     float core=exp2(-2.4*d*d/(width*width));
     float air=exp2(-6.5*d)*(1.-d);
     float glow=lerp(_Flash*_Flash,sqrt(_Flash),strength);
     float brightness=glow*strength*exp2(-i.arc.z*.00155);
     return half4((float3(7,7.7,8.4)*core+float3(.65,1.1,2.6)*air)*brightness,0);
  }
  ENDHLSL
 }
}
}
