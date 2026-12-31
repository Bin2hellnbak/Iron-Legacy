Shader "Titanium/Interior"
{
    SubShader
    {
        Tags { "Queue"="Transparent+100" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Back ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "SuitLining.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Optics, _Display;
            CBUFFER_END
            struct Varyings {
                float4 position:SV_POSITION;
                float3 mm:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float rim:TEXCOORD2;
                float3 view:TEXCOORD3;
            };
            Varyings vert(float3 p:POSITION, float3 n:NORMAL, float2 uv:TEXCOORD0, float3 rest:TEXCOORD1)
            {
                Varyings o;
                o.position=TransformObjectToHClip(p);
                o.mm=rest*1000;
                o.normal=TransformWorldToViewDir(TransformObjectToWorldNormal(n));
                o.rim=uv.y;
                o.view=-TransformWorldToView(TransformObjectToWorld(p));
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 mm=i.mm;
                float y;
                float edge=lensEdge(mm,y);
                float pixel=max(.09,.46*length(fwidth(mm)));
                float t=_Display.x;
                float alpha=smoothstep(-pixel,pixel,edge);
                half3 n=normalize(i.normal);
                half key=saturate(dot(n,normalize(half3(-.46,.65,.78))));
                float2 panelUV=float2(abs(mm.x-2.7)-.78*mm.z,mm.y+.26*mm.z);
                half3 sky=half3(.20,.29,.39)*(.4+key);
                half3 c=lining(panelUV,pixel,sky,key)*.37;
                if(i.rim>.3)c=half3(.22,.26,.33)*(.31+key)*i.rim;
                half3 steel=half3(.14,.21,.29)*(.4+key);
                c=lerp(c,steel,1-smoothstep(1.2,2.35,edge));
                c*=1-.9*lineMask(edge-2.1,.34,pixel);
                c+=steel*lineMask(edge-.42,.21,pixel);
                // Grazing reflections and recessed shadows on the real curved surface.
                float3 r=reflect(-normalize(i.view),n);
                float slotLight=exp(-max(0,edge)*.102);
                float sheen=pow(saturate(dot(r,normalize(float3(.21,.48,.89)))),12);
                float band=exp(-abs(r.y-.24)*12);
                float grain=sin(21*mm.y+sin(mm.x*1.42)+.32*mm.z);
                half3 alloy=half3(.49,.74,1);
                float occlusion=.055+.25*key*key+.61*slotLight;
                c*=occlusion*(.24+.76*saturate(n.z))*(1+.089*grain);
                c+=alloy*(.042*band+.019*sheen)*(.21+2.3*c);
                c+=alloy*(.008+.027*slotLight)*lineMask(edge-3.65,.095,pixel);
                c+=alloy*(.023+.24*slotLight)*lineMask(edge-.27,.08,pixel);
                c+=alloy*.013*slotLight;
                float light=smoothstep(.05,.15,t);
                c+=half3(.012,.34,1.1)*exp(-max(edge,0)*.32)*light;
                float2 p=i.position.xy/_Display.z-.5*_Optics.zw;
                float dist=length(float2(abs(p.x),p.y)-_Optics.xy);
                float wave=saturate((t-.114)/.43)*length(_Optics.zw)*.60;
                float clear=smoothstep(-75,48,wave-dist)*smoothstep(.116,.235,t);
                return half4(c,alpha*(1-clear)*_Display.y);
            }
            ENDHLSL
        }
    }
}
