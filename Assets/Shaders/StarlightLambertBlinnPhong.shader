// Starlight/LambertBlinnPhong  (URP)
// Custom shader that computes its OWN lighting instead of using URP's Lit model:
//   diffuse  = Lambert        albedo * lightColor * max(N.L, 0)
//   specular = Blinn-Phong    specColor * pow(max(N.H, 0), shininess)
// plus: sampled ambient (light probes / SH), fresnel rim, emission, and optional
// transparency (the jar glass uses it with a rim-boosted alpha).
Shader "Starlight/LambertBlinnPhong"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor]   _BaseColor ("Base Color", Color) = (1,1,1,1)
        _SpecColor    ("Specular Color", Color) = (1,0.95,0.85,1)
        _Shininess    ("Shininess (Blinn-Phong exponent)", Range(1,256)) = 48
        _SpecStrength ("Specular Strength", Range(0,3)) = 1
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        _RimColor     ("Rim Color", Color) = (0.65,0.85,1,1)
        _RimPower     ("Rim Power", Range(0.5,8)) = 3
        _RimStrength  ("Rim Strength", Range(0,2)) = 0

        [HideInInspector] _Cull     ("Cull", Float) = 2
        [HideInInspector] _SrcBlend ("Src Blend", Float) = 1
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 0
        [HideInInspector] _ZWrite   ("ZWrite", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _SpecColor;
                half   _Shininess;
                half   _SpecStrength;
                half4  _EmissionColor;
                half4  _RimColor;
                half   _RimPower;
                half   _RimStrength;
                half   _Cull;
                half   _SrcBlend;
                half   _DstBlend;
                half   _ZWrite;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs   n = GetVertexNormalInputs(v.normalOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS   = n.normalWS;
                o.uv         = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            // Lambert diffuse + Blinn-Phong specular for ONE light
            half3 ShadeLight(Light l, half3 N, half3 V, half3 albedo)
            {
                half3 radiance = l.color * (l.distanceAttenuation * l.shadowAttenuation);

                half NdotL   = saturate(dot(N, l.direction));
                half3 diffuse = albedo * radiance * NdotL;                       // Lambert

                half3 H      = SafeNormalize(l.direction + V);                   // half vector
                half  spec   = pow(saturate(dot(N, H)), _Shininess) * (NdotL > 0.0h ? 1.0h : 0.0h);
                half3 specular = _SpecColor.rgb * _SpecStrength * radiance * spec; // Blinn-Phong

                return diffuse + specular;
            }

            half4 frag(Varyings i, bool isFront : SV_IsFrontFace) : SV_Target
            {
                half4 baseCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;

                half3 N = normalize(i.normalWS);
                if (!isFront) N = -N;                                   // double-sided glass
                half3 V = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half3 color = SampleSH(N) * baseCol.rgb;                // ambient / light probes
                color += ShadeLight(mainLight, N, V, baseCol.rgb);

                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint li = 0u; li < count; ++li)
                {
                    Light l = GetAdditionalLight(li, i.positionWS);
                    color += ShadeLight(l, N, V, baseCol.rgb);
                }
                #endif

                half rim = pow(1.0h - saturate(dot(N, V)), _RimPower) * _RimStrength;
                color += _RimColor.rgb * rim + _EmissionColor.rgb;

                half alpha = saturate(baseCol.a + rim * 0.9h);          // fresnel-boosted glass edges
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
