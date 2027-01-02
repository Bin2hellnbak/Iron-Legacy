Shader "Iron Legacy/Breath" {
SubShader {
 Tags {"Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _QuayCycle;
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0) {
    V o; o.world=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.world);o.uv=uv;return o;
 }
 half4 frag(V i):SV_Target {
    float2 p=i.uv;
    float r=length(p);
    float aa=max(.025,fwidth(r));
    float cover=1.-smoothstep(1.-aa,1.+aa,r);
    float z=sqrt(saturate(1.-r*r));
    float rim=smoothstep(.60,.95,r);
    float crest=pow(saturate(dot(float3(p,z),float3(-.42,.67,.61))),36.);
    float base=exp2(-28.*abs(r-.79))*saturate(-p.y*2.);
    float3 tint=lerp(float3(.009,.08,.10),float3(.45,.87,.97),saturate(.58+p.y*.65-z*.38));
    tint+=float3(.83,1.,1.)*(crest*1.55+base*.84+rim*.22);
    float fade=1.-smoothstep(5.,19.,distance(_WorldSpaceCameraPos,i.world));
    return half4(tint*(1.-.56*_QuayCycle.x),cover*fade*saturate(.10+.62*rim+.76*crest+.53*base));
 }
 ENDHLSL
 }
}
}
