Shader "Iron Legacy/Rain Glass"
{
 SubShader
 {
  Tags{"Queue"="Transparent+94" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Blend SrcAlpha OneMinusSrcAlpha
  ZTest Always ZWrite Off Cull Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   float4 _QuayCycle;
   struct V{float4 pos:SV_POSITION;float4 bead:TEXCOORD0;};
   V vert(float3 p:POSITION,float4 data:TEXCOORD0)
   {
    V o; o.pos=TransformObjectToHClip(p);o.bead=data;return o;
   }
   half4 frag(V i):SV_Target
   {
    float2 uv=GetNormalizedScreenSpaceUV(i.pos.xy);
    float4 d=i.bead;
    bool trail=d.w<0;
    float2 disk=float2(d.x,d.y-clamp(d.y,0,d.z));
    float r=length(disk);
    if(!trail)r*=1+.058*sin(d.x*5+d.y*3.4)+.04*cos(d.y*7-d.x*2);
    float feather=clamp(fwidth(r)*1.35,.05,.37);
    float2 normal=float2(ddx(r),ddy(r));
    normal*=rsqrt(max(1.e-8,dot(normal,normal)))*min(1,r);
    float mask=(1-smoothstep(.91-feather,.91,r))*abs(d.w);
    float2 bend=normal*float2(_ScreenParams.y/_ScreenParams.x,1)*(trail?.003:.020);
    float3 through=SampleSceneColor(saturate(uv-bend*(1.42-.75*r)));
    float3 n=float3(normal,sqrt(saturate(1-dot(normal,normal))));
    float spec=pow(saturate(dot(n,float3(-.39,-.56,.73))),45);
    float rim=smoothstep(.45,.85,r);
    float3 sky=lerp(float3(.69,.86,1),float3(.21,.35,.56),_QuayCycle.z);
    float3 wet=through*(.94-.28*rim+.25*n.y)+sky*(1.4*spec+.29*rim*saturate(n.y)+.026);
    return half4(wet,mask);
   }
   ENDHLSL
  }
 }
}
