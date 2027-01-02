Shader "Iron Legacy/Wind Blur"
{
    SubShader
    {
        Tags {"Queue"="Transparent-95" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float _Wind;
            half4 frag(Varyings input):SV_Target
            {
                float2 uv=input.texcoord;
                float2 p=uv-.5;
                float2 scale=float2(_ScreenParams.y/_ScreenParams.x,1);
                // Defocus the entire view. Off-axis samples also pull radially
                // outward. Fixed screen-space dither avoids temporal shimmer.
                float a=6.2831853*frac(52.982*frac(dot(floor(input.positionCS.xy),float2(.06711056,.00583715))));
                float2 d=float2(cos(a),sin(a));
                float lens=_Wind*(.006+.027*_Wind)*(1+.95*dot(p,p));
                float2 flow=p*_Wind*_Wind*.145;
                half3 sum=0;
                [unroll] for(int i=0;i<24;i++)
                {
                    float t=(i+.5)/24;
                    float2 at=uv+scale*d*(sqrt(t)*lens)+flow*(t-.38);
                    sum+=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,saturate(at));
                    d=mul(float2x2(-.737369,-.67549,.67549,-.737369),d);
                }
                return half4(lerp(SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv),sum/24,smoothstep(0,.25,_Wind)),1);
            }
            ENDHLSL
        }
    }
}
