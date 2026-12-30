Shader "Titanium/Armour" {
Properties {
    _Plate ("Panel mask", 2D) = "white" {}
    _Relief ("Tangent normal", 2D) = "bump" {}
    _Alloy ("Occlusion, roughness, metal", 2D) = "white" {}
    _Sky ("Quay panorama", 2D) = "white" {}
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
        CBUFFER_START(UnityPerMaterial)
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
            half3 sky = SAMPLE_TEXTURE2D_LOD(_Sky,sampler_Sky,uv,roughness*7.+.65).rgb;
            half3 ground = lerp(half3(.19,.18,.17),half3(.044,.059,.071),smoothstep(-.85,-.09,d.y));
            return lerp(ground,min(sky*.97,2.4),smoothstep(-.13,.13,d.y));
        }

        half4 frag(Varyings i) : SV_Target {
            // The three source maps are imported as linear data. Separate painted
            // panels from the inlays before applying colour, leaving the seams dark.
            half3 panel = SAMPLE_TEXTURE2D(_Plate,sampler_Plate,i.uv).rgb;
            half3 orm = SAMPLE_TEXTURE2D(_Alloy,sampler_Alloy,i.uv).rgb;
            half trim = smoothstep(.13,.48,panel.g) * smoothstep(.005,.09,panel.g-panel.b);
            half lightMask = smoothstep(.64,.90,min(panel.r,min(panel.g,panel.b)));
            half detail = saturate(panel.r / lerp(.57,.78,trim));
            half3 coat = lerp(_Shell.rgb,_Trim.rgb,trim);
            half3 paint = lerp(half3(.013,.018,.023),coat,detail*detail);
            half rough = clamp(orm.g,.21,.81);
            half metal = lerp(.63,.92,orm.b);
            half3 map = SAMPLE_TEXTURE2D(_Relief,sampler_Relief,i.uv).xyz * 2 - 1;
            half3 n = normalize(i.normal*max(map.z,.25) + .67*(map.x*i.tangent + map.y*i.bitangent));
            float3 v = GetWorldSpaceNormalizeViewDir(i.world);
            Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
            half ndl = saturate(dot(n,sun.direction));
            half ndv = saturate(dot(n,v));
            half3 halfDir = SafeNormalize(sun.direction+v);
            half gloss = exp2(9.-6.*rough);
            half highlight = pow(saturate(dot(n,halfDir)),gloss)*(gloss*.052);
            half3 spec = lerp(half3(.055,.055,.055),paint,metal);
            half3 fresnel = lerp(spec,half3(1,1,1),Pow4(1-ndv));
            half3 sky = environment(reflect(-v,n),rough);
            half3 ambient = paint*(.26+.13*n.y) + sky*fresnel*(1.-rough*.45);
            half3 direct = sun.color*sun.shadowAttenuation*ndl*(paint*(1.-metal)*.64 + highlight*spec);
            half3 glow = lightMask*half3(.38,1.36,2.4);
            return half4((ambient+direct)*orm.r + glow,1);
        }
        ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    UsePass "Universal Render Pipeline/Lit/DepthOnly"
    UsePass "Universal Render Pipeline/Lit/DepthNormals"
}
}
