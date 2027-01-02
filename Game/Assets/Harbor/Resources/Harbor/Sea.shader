Shader "Iron Legacy/Sea" {
SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Cull Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 float4 _QuayCycle, _QuaySun;
 float4 _EntryA,_EntryB,_WakeA,_WakeB,_HeadingA,_HeadingB;
 void swell(float2 p,float4 impact,float4 wake,float2 heading,inout float2 slope,inout float foam) {
    float t=_Time.y-impact.z;
    float churn=dot(slope,float2(.69,-.52));
    if(impact.w>0 && t>=0 && t<3.6) {
       float2 delta=p-impact.xy;
       float dist=length(delta);
       float crest=dist-sqrt(t+.01)*(.96+5.8*impact.w)+.23*churn;
       float fade=impact.w*(1.-smoothstep(.15,3.6,t));
       float band=exp2(-abs(crest)*2.9);
       float roll=sin(crest*5.)*exp2(-abs(crest)*1.63);
       slope+=delta/max(.01,dist)*fade*(.85*roll+.46*band);
       foam+=fade*(band+exp2(-abs(crest+1.08)*4.)*.51+.4*exp2(-dist*.74));
    }
    if(wake.z>0) {
       float2 q=p-wake.xy;
       float along=-dot(q,heading);
       float spread=abs(dot(q,float2(heading.y,-heading.x)));
       float lateral=spread-.47-.26*along+churn*.93;
       float width=.29+.053*max(0.,along);
       float fade=wake.z*smoothstep(-1.,.1,along)*(1.-smoothstep(1.,wake.w,along));
       float wakeEdge=exp2(-abs(lateral)/width);
       slope+=fade*wakeEdge*float2(heading.y,-heading.x)*sin(6.*lateral+.26);
       foam+=fade*(wakeEdge+.28*exp2(-spread/width));
    }
 }
struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0;};
 V vert(float3 p:POSITION) {V o; o.world=TransformObjectToWorld(p); o.pos=TransformWorldToHClip(o.world); return o;}
 // Non-aligned wave trains. Filter each octave at its screen footprint
 // instead of sampling high-frequency normals all the way to the horizon.
 float2 ripple(float2 p) {
   float t=_Time.y;
   float footprint=max(length(ddx(p)),length(ddy(p)));
   float2 wind=float2(.87,.493);
   float2 result=0.;
   float2 bend=sin(mul(float2x2(.138,.081,-.038,.121),p)+float2(.18,-.27)*t)
       +.7*cos(p*.217-t*.34)+3.6*sin(p.yx*.061+t*.16);
   float rate=.95, amp=.045;
   [unroll] for(int j=0;j<7;j++){
      float phase=dot(p+1.31*bend,wind)*rate+t*sqrt(rate)*1.41+1.28*sin(dot(p,wind.yx)*rate*.61+t*.42);
      float fade=1.-smoothstep(.32,2.46,rate*footprint);
      result+=amp*fade*wind*(sin(phase)+.19*sin(2.31*phase+1.37*j));
      wind=mul(float2x2(.391,-.9204,.9204,.391),wind);
      amp*=.88;
      rate*=1.927;
   }
   return result*(1.-smoothstep(.026,.49,footprint)*.84);
 }
 half4 frag(V i):SV_Target {
   clip(i.world.y+2.071);
   float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
   float d=distance(i.world,_WorldSpaceCameraPos);
   float2 p=i.world.xz;
   float2 slope=ripple(p);
   float foam=0.;
   swell(p,_EntryA,_WakeA,_HeadingA.xy,slope,foam);
   swell(p,_EntryB,_WakeB,_HeadingB.xy,slope,foam);
   float3 n=normalize(float3(slope.x,1,slope.y));
   if(_WorldSpaceCameraPos.y < -2.07) {
      float shaft=pow(saturate(dot(-eye,normalize(float3(.21,1.,.18)+float3(slope.x,0.,slope.y)))),8.);
      float3 below=lerp(float3(.032,.21,.25),float3(.4,.79,.87),shaft*.72+.18+slope.y);
      return half4(lerp(below*(1.-.84*_QuayCycle.x),unity_FogColor.rgb,smoothstep(8.,36.,d)),1.);
   }
   float3 ref=reflect(-eye,n);
   float glint=pow(saturate(dot(ref,GetMainLight().direction)),lerp(170.,42.,saturate(d*.005)));
   float fresnel=pow(1.-saturate(dot(eye,n)),3.7);
   float3 sky=lerp(float3(.49,.67,.76),float3(.12,.32,.49),saturate(ref.y*2.3));
   float current=sin(dot(p,float2(.051,.073))+.79*sin(.15*p.y)+sin(.37*p.x+.27*p.y)+_Time.y*.22);
   float3 water=lerp(float3(.009,.076,.103)*(1.+.85*slope.y+.046*current),sky,fresnel);
   water*=lerp(float3(1,1,1),float3(.028,.05,.10),_QuayCycle.x);
   float3 shine=lerp(float3(4,3.32,2.44),float3(.24,.53,1.15),_QuayCycle.x);
   water+=_QuayCycle.y*float3(.22,.046,.016)*pow(1-saturate(eye.y),3);
   float fleck=saturate(.65+1.8*slope.y+.35*sin(dot(p,float2(7.,-13.))+_Time.y*3.+slope.x*21.));
   water=lerp(water,float3(.68,.89,.96)*(1.-.84*_QuayCycle.x),saturate(foam*(.54+.74*fleck)));
   return half4(lerp(water+glint*shine,unity_FogColor.rgb,smoothstep(50,360,d)),1);
 }
 ENDHLSL
 }
}
}
