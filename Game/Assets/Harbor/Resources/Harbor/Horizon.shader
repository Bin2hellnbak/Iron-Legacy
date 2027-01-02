Shader "Iron Legacy/Horizon" {
Properties { _MainTex ("Panorama",2D) = "white" {} }
SubShader {
Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
Cull Off ZWrite Off
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
float4 _QuayCycle, _QuaySun;
struct V {float4 pos:SV_POSITION; float3 dir:TEXCOORD0;};
V vert(float4 p:POSITION) {V o; o.pos=TransformObjectToHClip(p.xyz); o.dir=p.xyz; return o;}
half4 frag(V i):SV_Target {
 float3 d=normalize(i.dir);
 float2 uv=float2(.5-atan2(d.z,d.x)*.159154943,.5+asin(clamp(d.y,-1.,1.))*.318309886);
 // Wrap longitude derivatives across the seam to avoid a bright mip stripe.
 float2 dx=ddx(uv),dy=ddy(uv);
 dx.x-=round(dx.x);
 dy.x-=round(dy.x);
 float3 sky=SAMPLE_TEXTURE2D_GRAD(_MainTex,sampler_MainTex,uv,dx,dy).rgb;
 float3 day=lerp(float3(.61,.735,.78),min(sky*1.1,5.),smoothstep(-.04,.24,d.y));
 float h=saturate(d.y);
 float3 toward=normalize(_QuaySun.xyz);
 float alignment=dot(d,toward);
 float3 twilight=lerp(float3(1,.20,.052),float3(.098,.081,.24),smoothstep(0,.46,h));
 twilight *= (.52+.93*saturate(alignment))*(.57+.75*sqrt(saturate(sky.b)));
 float3 midnight=lerp(float3(.012,.033,.084),float3(.001,.003,.012),smoothstep(-.06,.78,h));
 midnight += min(.65,sky.b)*float3(.008,.012,.029);
 // Pin stars to the celestial sphere, including across the panorama seam.
 float3 cell=d*152;
 float3 index=floor(cell);
 float3 random=frac(index*float3(.11369,.13787,.09987));
 random+=dot(random,random.yzx+19.19);
 random=frac((random.xxy+random.yzz)*random.zyx);
 float dist=length(frac(cell)-(.16+.68*random));
 float star=(1-smoothstep(.012,.155,dist))*smoothstep(.944,1,random.y);
 midnight+=star*float3(.8,1,1.4)*smoothstep(.04,.42,h)*saturate(1.27-sky.b);

 float3 colour=lerp(day,midnight,_QuayCycle.x);
 colour=lerp(colour,twilight,_QuayCycle.y*.88);
 float separation=length(d-toward);
 colour+=float3(1,.52,.21)*(.68*exp(-6*separation)+4*(1-smoothstep(.022,.026,separation)))*smoothstep(-.06,.04,toward.y);
 float arc=length(d+toward);
 float fleck=.82+.12*sin(d.y*280+sin(d.x*370))*sin(d.z*196);
 float disc=fleck*(1-smoothstep(.029,.032,arc));
 colour+=float3(.46,.72,1.2)*(3.4*disc+.38*exp(-14*arc)+.095*exp(-4*arc))*_QuayCycle.z;
 return half4(colour,1);
}
ENDHLSL
}
}
}
