Shader "Iron Legacy/Jet Trail" {
 Properties { _Chase ("Chase view",Float)=0 }
 SubShader {
 Tags { "Queue"="Transparent+3" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Blend One OneMinusSrcAlpha
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float _Chase;
 struct V {float4 pos:SV_POSITION;float4 uv:TEXCOORD0;float3 world:TEXCOORD1;};
 V vert(float3 p:POSITION,float4 uv:TEXCOORD0){
    V o;o.pos=TransformObjectToHClip(p);o.uv=uv;o.world=TransformObjectToWorld(p);return o;
 }
 half4 frag(V i):SV_Target{
    float age=i.uv.y;
    float dist=distance(_WorldSpaceCameraPos,i.world);
    float near=lerp(smoothstep(.48,1.64,dist),smoothstep(1.5,6.5,dist),_Chase);
    float3 p=i.world*.82+float3(1.39,-.73,.6)*i.uv.w;
    float3 curl=sin(p.zxy*1.23+p.yzx*.51+float3(.43,-.59,.33)*_Time.y);
    float3 wind=cos(p+curl*1.3+_Time.y*.35);
    float billow=dot(wind,float3(.31,.42,.27));
    float spun=sin(dot(p+wind,float3(2.13,-3.17,1.83))+i.uv.x*3.-_Time.y*.77);
    float spread=smoothstep(0,.21,age);
    float x=abs(i.uv.x+(.13*billow+.049*spun)*spread);
    float hot=exp2(-42*age);
    float profile=exp2(-x*x*(6.2+hot*9.5+billow*1.7))*(1-smoothstep(.69,1.,x));
    float thickness=near*i.uv.z*smoothstep(-2.07,-1.92,i.world.y)*(1-smoothstep(.05,1,age));
    float veil=exp2(-x*x*3.3)*(1-smoothstep(.64,1.,x));
    float haze=thickness*(profile*(.205+.069*billow)+veil*(.074+.039*spun)*spread);
    float3 tint=lerp(float3(.64,.74,.87),float3(1.,.79,.53),exp2(-9*age));
    float3 flame=float3(1.45,.50,.081)*hot*profile*thickness;
    return half4(tint*haze+flame,haze);
 }
 ENDHLSL
 }
 }
}
