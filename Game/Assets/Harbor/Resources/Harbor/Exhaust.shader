Shader "Iron Legacy/Exhaust"
{
    Properties { _MainTex ("Flow noise", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Back
            ZTest LEqual
            ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Flow; // animation time, intensity, engine load
            CBUFFER_END

            struct Varyings {
                float4 position : SV_POSITION;
                float3 local : TEXCOORD0;
                float4 eye : TEXCOORD1;
            };

            Varyings vert(float3 position : POSITION, float3 local : TEXCOORD0, float4 eye : TEXCOORD1)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.local = local;
                o.eye = eye;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (i.eye.w < 0) {
                    float falloff = saturate(1-dot(i.local.xy,i.local.xy));
                    float spark = i.eye.x*falloff*falloff;
                    return half4(half3(2.45,1.04,.28)*spark, .2*spark);
                }

                // Trace from the visible box face to its exit. XY are measured
                // in nozzle radii, Z is the distance down the expanding plume.
                float3 ray = normalize(i.local - i.eye.xyz);
                float3 end = lerp(float3(-3,-3,-.12),float3(3,3,1),step(0,ray));
                float3 travel = abs(end-i.local)/max(abs(ray),.00001);
                float span = min(min(travel.x,travel.y),travel.z);
                const int count = 16;
                float3 delta = ray * (span/count);
                float3 p = i.local + .5*delta;
                float clock = _Flow.x*1.32;
                float seed = .2417*i.eye.w;
                float4 density = 0;
                [loop] for (int k=0; k<count; k++)
                {
                    float t = saturate(p.z);
                    float stream = t - clock;
                    float2 uv = float2(p.x+.57*p.y,stream*5) + seed*64;
                    float4 n = SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,uv/64,0) - .5;
                    float2 curl = p.xy + (.075+t*t*1.12)*n.xy;
                    float2 grain = float2(curl.y-.61*curl.x,stream*3.7+t);
                    float4 f = SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,(grain*4.6+n.zw)/64+seed,0) - .5;
                    float radius = length(curl);
                    float turbulence = (.18 + 1.16*t)*(n.z+.45*f.x+.23*f.y);
                    float ignition = smoothstep(-.012,.008,p.z);
                    float heat = saturate(1-t + t*turbulence);
                    float fade = ignition*(1-smoothstep(.67,1,t));
                    float rings = cos(41*t-7*t*t+.8*n.w);
                    float throat = (.85+.15*rings)*(1-.66*t);
                    float edge = radius - turbulence*.68 + .26*t*t;
                    float strand = saturate(1-8*abs(edge-.67-.21*f.w));
                    float core = 1-smoothstep(.07,.55,edge/throat);
                    float shell = 1-smoothstep(.34,1.06,edge/(.46+.72*heat));
                    float flame = saturate(.62+1.8*f.z+1.3*n.y);
                    float wisps = exp2(-6*abs(edge-.93)) * flame;
                    float glow = exp2(-.83*radius*radius-3*t);
                    float base = exp2(-4.6*radius*radius-1180*p.z*p.z);
                    density += float4(
                        core*heat*heat*fade*1.4 + base*1.08,
                        (shell*(.67+.19*rings)+.59*core+.82*strand*flame)*heat*fade,
                        (shell+1.13*wisps)*fade*heat,
                        glow*smoothstep(-.12,.01,p.z)*(1-smoothstep(.55,1,t)) + base);
                    p += delta;
                }

                float4 d = density * (span/count) * _Flow.y;
                // Premultiplied amber absorption keeps the flame visible against
                // bright skies. The white jet and surrounding bloom emit light.
                float4 hot = 1-exp2(-d*float4(4.2,1.64,2.05,.83));
                half3 rgb = half3(2.2,1.94,1.63)*hot.x*hot.x
                          + half3(1.44,.59,.085)*hot.y*hot.y
                          + half3(1.49,.135,.009)*hot.z
                          + half3(.96,.23,.018)*hot.w;
                return half4(rgb,.85*hot.z);
            }
            ENDHLSL
        }
    }
}
