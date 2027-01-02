Shader "Iron Legacy/Storm field"
{
 SubShader
 {
  Tags { "Queue"="Transparent+15" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Blend SrcAlpha OneMinusSrcAlpha
  ZWrite Off Cull Off ZTest LEqual
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _QuayCycle,_StormLight,_Drift,_WindRelative;
   struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
   V vert(float3 seed:POSITION,float4 card:TEXCOORD0)
   {
    V o;
    float extent=card.z, r=card.w;
    float3 camera=_WorldSpaceCameraPos.xyz;
    float3 origin=seed*extent+float3(_Drift.x,-(7.2+3.8*r)*_Drift.y,_Drift.z);
    float3 rel=(frac((origin-camera)/extent+.5)-.5)*extent;
    float distanceToEye=max(.01,length(rel));
    float3 ray=rel/distanceToEye;
    float fade=(1-smoothstep(.36,.49,distanceToEye/extent))*smoothstep(.34,1.26,distanceToEye);
    fade*=extent>15?smoothstep(2.5,6.5,distanceToEye):1;
    float3 fall=_WindRelative.xyz-float3(0,7.2+3.8*r,0);
    float3 normal=cross(ray,fall);
    normal*=rsqrt(max(dot(normal,normal),1.e-7));
    float aperture=distanceToEye/(_ScreenParams.y*max(.5,abs(UNITY_MATRIX_P._m11)));
    float width=max(.0018+.0015*r,aperture*1.65);
    float3 segment=fall*(.0047+.004*r);
    float3 world=camera+rel+width*normal*card.x+segment*card.y;
    o.pos=TransformWorldToHClip(world);
    o.uv=card.xy;
    float visibility=lerp(.16,.58,seed.x)*(.71+.29*r)*saturate(.012/max(width,.001));
    half3 tint=lerp(half3(.76,.85,.98),half3(.27,.375,.55),_QuayCycle.z);
    tint+=_StormLight.y*.39;
    o.tint=half4(tint,visibility*fade*_Drift.w*step(-2.07,world.y));
    return o;
   }
   half4 frag(V i):SV_Target
   {
    float2 q=i.uv;
    half feather=saturate(1-abs(q.x))*smoothstep(-1.,.24,q.y)*(1-smoothstep(.64,1.,q.y));
    return half4(i.tint.rgb,i.tint.a*feather);
   }
   ENDHLSL
  }
 }
}
