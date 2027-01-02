Shader "Iron Legacy/Projection" {
Properties { _Beam ("Beam", Vector)=(.025,.61,1,1) }
SubShader {
 Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _Beam;
 struct V { float4 pos:SV_POSITION; float3 local:TEXCOORD0; float3 world:TEXCOORD1; float3 normal:TEXCOORD2; half tone:TEXCOORD3; };
 V vert(float3 p:POSITION,float3 n:NORMAL,half4 c:COLOR) {
    V o; o.world=TransformObjectToWorld(p); o.local=p;
    o.pos=TransformWorldToHClip(o.world); o.normal=TransformObjectToWorldNormal(n); o.tone=c.r; return o;
 }
 ENDHLSL
 // Only the nearest shell contributes so bolts, rails and inset details
 // don't add together into a solid white mass on oblique views.
 Pass {
  Tags { "LightMode"="SRPDefaultUnlit" }
  ColorMask 0 ZWrite On
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment depth
  half4 depth(V i):SV_Target {return 0;}
  ENDHLSL
 }
 Pass {
  Tags { "LightMode"="UniversalForward" }
  ZWrite Off ZTest Equal Blend SrcAlpha OneMinusSrcAlpha
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  half4 frag(V i):SV_Target {
    float3 n=normalize(i.normal);
    float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
    float d=distance(_WorldSpaceCameraPos,i.world);
    float near=1.-smoothstep(28.,70.,d);
    float rim=pow(1.-saturate(dot(eye,n)),3.);
    float key=.58+.42*dot(n,float3(-.50,.72,-.48));
    float y=i.local.y;
    float band=y+0.32-frac(_Time.y*.26)*5.85;
    float sweep=exp2(-10.*abs(band))+.7*exp2(-180.*abs(band));
    float stripe=cos(154.*y-_Time.y*2.8)*(1.-smoothstep(.004,.022,fwidth(y)));
    float3 coord=i.local*2.;
    float3 edge=abs(frac(coord+.5)-.5)/max(fwidth(coord),.0002);
    float3 wire=(1.-smoothstep(.3,1.45,edge))*(1.-abs(n))*(1.-smoothstep(.16,.52,fwidth(coord)));
    float graticule=max(max(wire.x,wire.y),wire.z);
    float bright=.09+(.23+.83*i.tone)*key+.46*rim+near*(.34*sweep+.068*stripe+.12*graticule);
    float3 col=_Beam.rgb*bright+float3(1.,1.,1.)*(.28*smoothstep(.77,1.12,bright)+.36*near*sweep);
    return half4(lerp(col,unity_FogColor.rgb,smoothstep(70.,270.,d)),saturate(.59+.24*i.tone+.14*rim+.16*sweep*near));
  }
  ENDHLSL
 }
}
}
