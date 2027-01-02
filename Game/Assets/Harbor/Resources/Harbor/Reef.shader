Shader "Iron Legacy/Reef" {
 Properties { _MainTex ("Rock",2D)="white" {}
 _Bed ("Sediment",Float)=0 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Transparent-80" }
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 float4 _QuayCycle;
 float _Bed;
 struct V {float4 pos:SV_POSITION; float3 at:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; half3 tint:COLOR;};
 V vert(float3 p:POSITION, float3 n:NORMAL, float2 uv:TEXCOORD0, half4 c:COLOR) {
   V o;
   o.at=TransformObjectToWorld(p);
   float h=_Bed>0?0.:max(0.,uv.y);
   float a=_Time.y*1.22+dot(o.at.xz,float2(.51,.63))+h*1.87;
   o.at.xz+=h*float2(.116*sin(a)+.10,.064*sin(a*.7));
   o.pos=TransformWorldToHClip(o.at);
   o.n=n; o.tint=c.rgb; o.uv=uv;
   if(_Bed>0.) {o.uv.y=-2.;o.tint=float3(.97,.91,.71);}
   return o;
 }
 half4 frag(V i):SV_Target {
   float3 n=SafeNormalize(i.n);
   float3 p=i.at;
   float2 q=p.xz+float2(.68,.39)*p.y;
   float3 stone=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,q*.34).rgb;
   float patina=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,q*.085).g;
   float3 base=i.tint*(.15+stone*1.36)*lerp(float3(.86,.79,.62),float3(.29,.76,.48),smoothstep(.08,.28,patina));
   float key=saturate(.4+.6*dot(n,float3(.41,.76,-.50)));
   if(i.uv.y>=0.) {
     float blade=abs(i.uv.x);
     base=i.tint*(.32+.27*blade+.23*exp2(-12*blade)+.34*stone.g);
     key=.4+.6*abs(dot(n,float3(.51,.55,.66)));
   }
   float dancing=abs(sin(dot(q,float2(2.65,2.31))+1.43*sin(3.31*q.y+_Time.y*.6))+
                .83*sin(3.5*q.x+sin(q.y*4.-_Time.y*.36)));
   float shaft=exp2(-9.*dancing);
   float3 lit=base*float3(.69,.95,1.)*(.36+.72*key+.29*shaft)*(1.-.73*_QuayCycle.x);
   float3 toScene=p-_WorldSpaceCameraPos;
   float sun=saturate(.58+normalize(toScene).y*.52);
   float3 scatter=lerp(float3(.005,.052,.063),float3(.037,.246,.32),sun*sun)*(1.-.77*_QuayCycle.x);
   return half4(lerp(scatter,lit,exp2(-length(toScene)*.156)),1.);
 }
 ENDHLSL
 Pass {
  Tags { "LightMode"="UniversalForward" }
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  ENDHLSL
 }

}
}
