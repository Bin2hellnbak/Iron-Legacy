Shader "Titanium/Armour" {
Properties {
    _Plate ("Panel mask", 2D) = "white" {}
    _Relief ("Tangent normal", 2D) = "bump" {}
    _Alloy ("Occlusion, roughness, metal", 2D) = "white" {}
    _Sky ("Quay panorama", 2D) = "white" {}
    _Quay ("Quay reflections", Cube) = "" {}
    _Reflections ("Local probe ready", Float) = 0
    _Portrait ("Title lighting", Float) = 0
    _Shell ("Shell", Color) = (1,1,1,1)
    _Trim ("Trim", Color) = (.6,.6,.6,1)
}
SubShader {
    Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
    Pass {
        Tags { "LightMode"="UniversalForwardOnly" }
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
        #pragma multi_compile_fragment _ _SHADOWS_SOFT
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Plate); SAMPLER(sampler_Plate);
        TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
        TEXTURE2D(_Alloy); SAMPLER(sampler_Alloy);
        TEXTURE2D(_Sky); SAMPLER(sampler_Sky);
        TEXTURECUBE(_Quay); SAMPLER(sampler_Quay);
        CBUFFER_START(UnityPerMaterial)
            half _Reflections, _Portrait;
            half4 _Shell, _Trim;
        CBUFFER_END

        struct Varyings {
            float4 position : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 world : TEXCOORD1;
            half3 normal : TEXCOORD2;
            half3 tangent : TEXCOORD3;
            half3 bitangent : TEXCOORD4;
        };

        Varyings vert(float3 p:POSITION, float3 n:NORMAL, float4 t:TANGENT, float2 uv:TEXCOORD0) {
            Varyings o;
            VertexNormalInputs frame = GetVertexNormalInputs(n,t);
            o.normal = frame.normalWS;
            o.tangent = frame.tangentWS;
            o.bitangent = frame.bitangentWS;
            o.world = TransformObjectToWorld(p);
            o.position = TransformWorldToHClip(o.world);
            o.uv = uv;
            return o;
        }

        half3 environment(float3 d, float roughness) {
            float2 uv = float2(.5-atan2(d.z,d.x)*.159155, .5+asin(clamp(d.y,-1.,1.))*.31831);
            half3 sky = SAMPLE_TEXTURE2D_LOD(_Sky,sampler_Sky,uv,roughness*6.).rgb;
            half3 ground = lerp(half3(.19,.18,.17),half3(.044,.059,.071),smoothstep(-.85,-.09,d.y));
            half3 horizon=lerp(ground,min(sky*1.24,3.),smoothstep(-.065,.065,d.y));
            if (_Reflections < .5) return horizon;
            half3 docks=SAMPLE_TEXTURECUBE_LOD(_Quay,sampler_Quay,d,roughness*5.).rgb;
            return lerp(horizon,min(docks*1.6,4.),.84);
        }

        half4 frag(Varyings i) : SV_Target {
            // The three source maps are imported as linear data. Separate painted
            // panels from the inlays before applying colour, leaving the seams dark.
            // Each cut surface has its own UV range so filtered red/gold
            // texels cannot ride across the seam as the mask opens.
            bool mask = i.uv.x > 1.5 && i.uv.x < 3.5;
            bool fixedCap = i.uv.x > 3.5;
            float2 uv = i.uv - float2(fixedCap ? 4 : mask ? 2 : 0, 0);
            half3 panel = SAMPLE_TEXTURE2D(_Plate,sampler_Plate,uv).rgb;
            half3 orm = SAMPLE_TEXTURE2D(_Alloy,sampler_Alloy,uv).rgb;
            half trim = smoothstep(.13,.48,panel.g) * smoothstep(.005,.09,panel.g-panel.b);
            half lightMask = smoothstep(.64,.90,min(panel.r,min(panel.g,panel.b)));
            half detail = saturate(panel.r / lerp(.57,.78,trim));
            if (mask) trim = 1;
            if (fixedCap) trim = 0;
            half3 coat = lerp(_Shell.rgb,_Trim.rgb,trim);
            half3 paint = lerp(half3(.013,.018,.023),coat,detail*detail);
            half rough = clamp(orm.g*.57,.115,.55);
            half metal = lerp(.86,.97,orm.b);
            half3 map = SAMPLE_TEXTURE2D(_Relief,sampler_Relief,uv).xyz * 2 - 1;
            half3 n = normalize(i.normal*max(map.z,.25) + .58*(map.x*i.tangent + map.y*i.bitangent));
            float3 v = GetWorldSpaceNormalizeViewDir(i.world);
            Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
            half ndl = saturate(dot(n,sun.direction));
            half ndv = saturate(dot(n,v));
            half3 halfDir = SafeNormalize(sun.direction+v);
            // Tinted conductor reflection beneath a narrow, colourless clear coat.
            half ndh = saturate(dot(n,halfDir));
            half a2 = max(.0014,rough*rough*rough*rough);
            half denom = ndh*ndh*(a2-1)+1;
            half lobe = min(12.,a2 / max(.00001,4*PI*denom*denom));
            half3 spec = lerp(half3(.04,.04,.04),paint,metal);
            half edge = Pow4(1-ndv)*(1-ndv);
            half3 fresnel = lerp(spec,half3(.97,.98,1),edge);
            half3 sky = environment(reflect(-v,n),rough);
            half3 ambient = paint*(.119+.064*n.y) + sky*(fresnel + .033 + .105*edge);
            half3 direct = sun.color*sun.shadowAttenuation*ndl*
                (paint*(.16+.11*(1-metal)) + (spec+.15)*lobe);
            half3 glow = lightMask*half3(.38,1.36,2.4);
            if (i.uv.x < -.5)
            {
                half3 chrome = lerp(half3(.016,.024,.034),half3(.46,.53,.61),i.uv.y*i.uv.y);
                return half4(chrome*(.36 + ndl*.5 + sky*.72 + lobe*.42),1);
            }
            half3 colour = (ambient+direct)*orm.r + glow;
            if (_Portrait > .5) {
                // Wide softboxes in camera space light the existing material on the title.
                half3 r = mul((half3x3)UNITY_MATRIX_V,reflect(-v,n));
                half3 vn = mul((half3x3)UNITY_MATRIX_V,n);
                half key = pow(saturate(dot(r,normalize(half3(-.72,.67,.34)))),12);
                half bounce = saturate(dot(vn,normalize(half3(-.9,.45,.2))));
                half rim = pow(saturate(1-ndv),2.3);
                half3 studio = half3(.6,.78,1.0)*(key*.64+bounce*.17) +
                    rim*lerp(half3(.28,.65,.95),half3(1.6,.74,.2),saturate(.5+vn.x*2));
                colour = (ambient*.51 + direct*.22 + studio*(.21+.72*paint))*orm.r;
                colour = max(colour-.024,0)*1.1 + 1.7*glow;
            }
            return half4(colour,1);
        }
        ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    UsePass "Universal Render Pipeline/Lit/DepthOnly"
    UsePass "Universal Render Pipeline/Lit/DepthNormals"
}
}
