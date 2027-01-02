Shader "Iron Legacy/Helmet link skin"
{
    Properties {
        _MainTex("Tailoring",2D)="white" {}
        _Tint("Colour",Color)=(1,1,1,1)
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _Tint;
            struct V { float4 h:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            V vert(float3 p:POSITION, float3 n:NORMAL, float2 uv:TEXCOORD0)
            {
                V o;
                o.h=TransformObjectToHClip(p);
                o.n=TransformObjectToWorldNormal(n);
                o.p=TransformWorldToView(TransformObjectToWorld(p));
                o.uv=uv;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.n);
                float3 skin=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                float fill=saturate(dot(n,normalize(float3(.12,.62,1))));
                float key=saturate(dot(n,normalize(float3(.96,.25,.41))));
                float side=saturate(dot(n,normalize(float3(-.88,-.26,.33))));
                float3 c=skin*(float3(.28,.33,.39)*fill+float3(.12,.93,1.6)*key+float3(.12,.68,1.17)*side+.045);
                float spec=pow(saturate(dot(n,normalize(float3(.48,.21,1)))),24);
                c+=float3(.05,.41,.63)*(spec*.19+.16*pow(1-saturate(n.z),2)*key);
                float2 edge=i.p.xy*float2(9.6,7.65);
                float weight=(1-smoothstep(.38,1.15,dot(edge,edge)))*smoothstep(-.121,-.064,i.p.y);
                return half4(c*weight*_Tint.rgb,1);
            }
            ENDHLSL
        }
    }
}
