Shader "Iron Legacy/ImpactDust"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 p:SV_POSITION; half4 c:COLOR; float2 uv:TEXCOORD0; };
            V vert(float3 position:POSITION,half4 color:COLOR,float2 uv:TEXCOORD0)
            {
                V o;
                o.p=TransformObjectToHClip(position);
                o.uv=uv;
                o.c=color;
                return o;
            }
            float hash(float2 p) {return frac(sin(dot(p,float2(27.41,43.67)))*14235.56);}
            float noise(float2 uv)
            {
                float2 p=floor(uv),f=frac(uv);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(p),hash(p+float2(1,0)),f.x),
                    lerp(hash(p+float2(0,1)),hash(p+1),f.x),f.y);
            }
            half4 frag(V i):SV_Target
            {
                float n=noise(i.uv*6)*.62+noise(i.uv*15)*.28+noise(i.uv*31)*.1;
                float edge=1-smoothstep(.06,.50,length(i.uv-.5));
                return half4(i.c.rgb*(.72+.42*n),i.c.a*edge*smoothstep(.13,.81,n));
            }
            ENDHLSL
        }
    }
}
