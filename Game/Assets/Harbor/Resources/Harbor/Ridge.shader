Shader "Iron Legacy/Ridge" {
Properties { _MainTex ("Rock",2D) = "white" {} }
SubShader {
 Tags { "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 float4 _QuayCycle, _QuaySun;
struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 n:TEXCOORD1; float3 world:TEXCOORD2;};
 V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
    V o; o.pos=TransformObjectToHClip(p);o.uv=uv*float2(69.,8.);o.n=n;o.world=p;return o;
 }
 half4 frag(V i):SV_Target {
    float3 n=normalize(i.n);
    float sun=saturate(dot(n,GetMainLight().direction));
    float3 stone=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
    float3 land=lerp(stone*.65,stone*float3(.26,.45,.36),smoothstep(.38,.9,n.y))*(.45+1.3*sun);
    float haze=saturate(.12+.63*smoothstep(83.,350.,length(i.world.xz))+.16*exp(-max(0.,i.world.y)*.12));
    float3 tone=lerp(float3(1,1,1),float3(.024,.048,.095),_QuayCycle.x);
    float3 hazeTint=lerp(float3(.46,.62,.73),float3(.012,.028,.062),_QuayCycle.x);
    hazeTint=lerp(hazeTint,float3(.42,.145,.084),.85*_QuayCycle.y);
    return half4(lerp(lerp(land*tone,hazeTint,haze),unity_FogColor.rgb,.68*_QuayCycle.w),1);
 }
 ENDHLSL
 }
}
}
