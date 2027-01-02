Shader "Iron Legacy/Eyes"
{
    Properties
    {
        _Skin ("Character", 2D) = "white" {}
        _Gaze ("Angles, closure, radius", Vector) = (0,0,0,16.5)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Skin); SAMPLER(sampler_Skin);
            CBUFFER_START(UnityPerMaterial)
                float4 _Gaze;
                float _OnLink;
            CBUFFER_END
            struct Varyings {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 socket : TEXCOORD1;
                float4 skin : TEXCOORD2;
            };

            Varyings vert(float3 vertex:POSITION, float3 socket:TEXCOORD0, float4 skin:TEXCOORD1)
            {
                Varyings o;
                o.world = TransformObjectToWorld(vertex);
                o.pos = TransformWorldToHClip(o.world);
                o.socket = socket;
                o.skin = skin;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.socket.xy;
                float side = i.socket.z;
                float pixel = clamp(length(fwidth(p))*.45,.12,1.1);
                float blink = _Gaze.z;
                float2 radiansXY = radians(_Gaze.xy - float2(.85*side,0));
                // A shared fixation direction, with a slight inward angle for each eye.
                float3 forward = float3(sin(radiansXY.x)*cos(radiansXY.y),
                    sin(radiansXY.y),cos(radiansXY.x)*cos(radiansXY.y));
                float3 right = float3(cos(radiansXY.x),0,-sin(radiansXY.x));
                float3 up = cross(forward,right);
                float3 sphere = float3(p,sqrt(max(0,_Gaze.w*_Gaze.w-dot(p,p))));
                float2 iris = float2(dot(sphere,right),dot(sphere,up));
                float r = length(iris);

                // The inner corner sits lower. The lower lid rises slightly as
                // the upper lid travels over the cornea. Both meet on one curve.
                float u = (p.x*side+.55)/14.45;
                float arc = saturate(1-u*u);
                float corner = .52*u-.29 + .08*side;
                float seam = corner-2.45*arc;
                float follow = _Gaze.y*.135;
                float top = lerp(corner+arc*(3.96+follow-.94*u+.12*side),seam,blink);
                float bottom = lerp(corner-arc*(3.6-.4*follow+.63*u),seam,blink);
                float gap = min(min(top-p.y,p.y-bottom),14.45*(1-abs(u)));
                half aperture = smoothstep(-pixel,pixel,gap)*saturate((top-bottom)/pixel);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 normal = TransformObjectToWorldNormal(half3(.16*side,.03,1));
                half3 fill = max(SampleSH(normal),.045);
                half3 diffuse = fill + sun.color*sun.shadowAttenuation*saturate(dot(normal,sun.direction));
                // The face receives local lights indoors. Match that illumination
                // on the curved lids and sclera, including in clustered forward.
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.world;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light lamp = GetAdditionalLight(lightIndex,i.world);
                    diffuse += LightingLambert(lamp.color*lamp.distanceAttenuation,lamp.direction,normal);
                LIGHT_LOOP_END
                #endif
                half3 upper = SAMPLE_TEXTURE2D(_Skin,sampler_Skin,i.skin.xy).rgb;
                half3 lower = SAMPLE_TEXTURE2D(_Skin,sampler_Skin,i.skin.zw).rgb;
                half3 lid = lerp(lower,upper,smoothstep(-4,3,p.y));
                float lashes = 1-smoothstep(.28,1.17+pixel,abs(top-p.y));
                float lashesOuter = smoothstep(-.7,.4,u);
                float fold = 1-smoothstep(.22,.72+pixel,abs(top+1.9+.49*arc+.35*u+blink*1.7-p.y));
                float rim = 1-smoothstep(.08,.43+pixel,abs(bottom-p.y-.11));
                lid *= lerp(.64,.77,smoothstep(-4,8,p.y));
                lid *= 1-arc*((.70+.17*lashesOuter)*lashes+.26*fold+.26*rim);
                lid *= 1-.35*exp(-abs(top-p.y)*.48);
                lid *= .82+.18*arc;
                lid *= half3(1,.948,.932);

                // Dark brown iris, radial fibres, limbal ring and a wet catchlight.
                float angle = atan2(iris.y,iris.x+.00001);
                float fibre = sin(41*angle+sin(17*angle)+r*.68)*cos(23*angle-r*.4);
                half3 pigment = lerp(half3(.026,.012,.008),half3(.135,.07,.039),
                    saturate(.56-.09*iris.y+.28*fibre*(1-smoothstep(.2,.7,pixel))));
                pigment *= 1-.62*smoothstep(4.55,5.58,r);
                pigment = lerp(half3(.014,.012,.012),pigment,smoothstep(2.35-pixel,2.35+pixel,r));
                half3 white = lerp(half3(.405,.371,.366),half3(.185,.084,.066),pow(saturate(abs(u)),3));
                half3 eye = lerp(pigment,white,smoothstep(5.94-pixel,6.42+pixel,r));
                eye *= .26+.74*smoothstep(.01,4.4,top-p.y);
                eye *= .82+.18*saturate(sphere.z/_Gaze.w);
                eye = lerp(eye,half3(.165,.068,.057),smoothstep(.72,.96,-u));
                float3 view = TransformWorldToObjectDir(GetWorldSpaceNormalizeViewDir(i.world));
                float3 highlight = normalize(view+normalize(float3(.33,.64,1)));
                float spec = length(p-highlight.xy*_Gaze.w*.77);
                float sparkle = 1-smoothstep(.18,.67+pixel,spec);
                if(_OnLink>.5) diffuse=half3(.39,.69,.87);
                half3 light = lerp(lid,eye,aperture)*diffuse;
                float film = 1-smoothstep(.02,.18+pixel,abs(bottom+.34-p.y));
                light += aperture*(.28*sparkle+.036*film*arc)*saturate(1.5-pixel);
                float2 edge = p/float2(20,10.8);
                float alpha = 1-smoothstep(.48,1,dot(edge,edge));
                return half4(light,alpha);
            }
            ENDHLSL
        }
    }
}
