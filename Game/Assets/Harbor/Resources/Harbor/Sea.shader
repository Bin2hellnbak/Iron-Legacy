Shader "Iron Legacy/Sea" {
Properties { [NoScaleOffset] _Slopes ("Wave slopes", 2D) = "gray" {} }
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
 TEXTURE2D(_Slopes);
 SAMPLER(sampler_Slopes);

 // Each band travels at its own speed. Sample wrapped, mip-filtered slopes
 // in the local wind frame and rotate the slope back into world space.
 float2 bandSlope(float2 p, float2 dir, float span, float speed) {
   float2 side=float2(-dir.y,dir.x);
   float2 uv=float2(dot(dir,p)-_Time.y*speed,dot(side,p))/span;
   float2 g=SAMPLE_TEXTURE2D(_Slopes,sampler_Slopes,uv).rg-(128./255.);
   return dir*g.x+side*g.y;
 }
 float2 ripple(float2 p) {
   float2 roll=bandSlope(p,float2(.85,.527),82.,2.12);
   float2 bend=p+roll*.59;
   float2 chop=bandSlope(bend,float2(.976,.218),26.8,1.11);
   float2 crossSea=bandSlope(bend,float2(.29,.957),16.73,.78);
   float2 eddies=bandSlope(p,float2(-.667,.745),6.11,.48);
   float2 capillary=bandSlope(p,float2(.726,.688),2.49,.29);
   return (.325*roll+.354*chop+.242*crossSea+.17*eddies+.125*capillary)*(1.+.30*_QuayCycle.w);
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
      float3 below=lerp(float3(.047,.168,.172),float3(.43,.74,.72),shaft*.72+.18+slope.y);
      return half4(lerp(below*(1.-.84*_QuayCycle.x),unity_FogColor.rgb,smoothstep(8.,36.,d)),1.);
   }
   float3 ref=reflect(-eye,n);
   float glint=pow(saturate(dot(ref,GetMainLight().direction)),lerp(235.,52.,saturate(d*.006+.25*_QuayCycle.w)));
   float fresnel=(.026+.94*pow(1.-saturate(dot(eye,n)),4.65));
   float3 sky=lerp(float3(.43,.53,.58),float3(.15,.27,.35),saturate(ref.y*2.1));
   sky=lerp(sky,float3(.23,.29,.31),.87*_QuayCycle.w);
   float current=bandSlope(p,float2(.85,.527),224.,.38).x;
   float3 body=lerp(float3(.020,.067,.067),float3(.048,.090,.074),saturate(.43+1.4*current));
   body*=(1.+.78*slope.y+.34*slope.x)*(1.-.38*_QuayCycle.w);
   float3 water=lerp(body,sky,fresnel);
   water*=lerp(float3(1,1,1),float3(.028,.05,.10),_QuayCycle.x);
   float3 shine=lerp(float3(3.6,3.08,2.46),float3(.24,.53,1.15),_QuayCycle.x);
   water+=_QuayCycle.y*float3(.22,.046,.016)*pow(1-saturate(eye.y),3);
   float fleck=saturate(.65+1.8*slope.y+.35*sin(dot(p,float2(7.,-13.))+_Time.y*3.+slope.x*21.));
   water=lerp(water,float3(.68,.89,.96)*(1.-.84*_QuayCycle.x),saturate(foam*(.54+.74*fleck)));
   return half4(lerp(water+glint*shine*(1.-.94*_QuayCycle.w),unity_FogColor.rgb,smoothstep(50,360,d)),1);
 }
 ENDHLSL
 }
}
}
