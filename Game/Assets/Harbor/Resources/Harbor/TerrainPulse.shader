Shader "Iron Legacy/TerrainPulse"
{
    SubShader
    {
        Tags { "Queue"="Transparent+24" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Back ZWrite Off ZTest LEqual Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Sweep;
                float _Range;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; };
            V vert(float3 p:POSITION)
            {
                V o;
                o.world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.world);
                return o;
            }

            // Fade lines as the spacing approaches a single pixel. Flat paving
            // gets a survey grid, walls and hills get elevation contours.
            float contourLine(float v,float width)
            {
                float px=max(.00001,fwidth(v));
                float d=abs(frac(v+.5)-.5)/px;
                return (1-smoothstep(width-.5,width+.55,d))*(1-smoothstep(.18,.48,px));
            }

            half4 frag(V i):SV_Target
            {
                float3 p=i.world;
                float dist=distance(p,_Sweep.xyz);
                float lag=_Sweep.w-(sqrt(54*54+288*dist)-54)/144;
                float px=max(.0015,fwidth(lag));
                float front=1-smoothstep(.001,.006+px,abs(lag));
                float tail=smoothstep(-px,.012,lag)*(1-smoothstep(.05,.74,lag));
                float spread=exp(-abs(lag)*31);
                float nearGrid=max(contourLine(p.x*.5,.56),contourLine(p.z*.5,.56));
                float farGrid=max(contourLine(p.x*.1,.65),contourLine(p.z*.1,.65));
                float terrain=smoothstep(.002,.06,fwidth(p.y));
                float fine=contourLine((p.y+.19)/1.25,.58);
                float contour=contourLine((p.y+.19)/5,.95);
                float ink=lerp(.49*nearGrid+.32*farGrid,.58*fine+.84*contour+.13*farGrid,terrain);
                float trace=1-smoothstep(.0,.08,abs(lag-.115));
                float alpha=front*.86+spread*.31+tail*(.082+.83*ink)+.06*trace;
                alpha*=1-smoothstep(_Range-36,_Range,dist);
                clip(alpha-.004);
                float3 glow=lerp(float3(.018,.24,.39),float3(.09,.69,.95),saturate(ink+spread));
                return half4(lerp(glow,float3(.62,.96,1),front),saturate(alpha));
            }
            ENDHLSL
        }
    }
}
