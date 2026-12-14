Shader "Fairy/FairyWater"
{
    Properties
    {
        _DeepColor ("Deep Color (center)", Color) = (0.10, 0.16, 0.35, 1)
        _ShallowColor ("Shallow Color (edge)", Color) = (0.35, 0.65, 0.75, 1)
        _SkyColor ("Sky Reflection Color", Color) = (0.85, 0.55, 0.85, 1)
        [HDR] _GlowColor ("Glow Color", Color) = (0.55, 0.9, 1.0, 1)
        _Tiling ("Ripple Tiling", Float) = 6
        _ScrollSpeed ("Scroll Speed", Float) = 0.15
        _GlowStrength ("Glow Strength", Float) = 0.6
        _FresnelPower ("Fresnel Power", Float) = 3
        _Alpha ("Water Opacity", Range(0,1)) = 0.85
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _DeepColor;
                float4 _ShallowColor;
                float4 _SkyColor;
                float4 _GlowColor;
                float _Tiling;
                float _ScrollSpeed;
                float _GlowStrength;
                float _FresnelPower;
                float _Alpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            // Small pseudo-random number from a 2D point
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // Smooth value noise (blends random values between grid corners)
            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionWS = positionWS;
                OUT.positionCS = TransformWorldToHClip(positionWS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Animated UV: two noise layers scroll in different directions
                float t = _Time.y * _ScrollSpeed;
                float2 p = IN.uv * _Tiling;
                float n1 = vnoise(p + float2(t, t * 0.6));
                float n2 = vnoise(p * 1.7 - float2(t * 0.8, t * 0.5));

                // Where the two layers match we get bright glowing ripple lines
                float ripple = pow(1.0 - abs(n1 - n2), 6.0) * _GlowStrength;

                // Distance from the disc center (uv 0.5, 0.5): 0 = center, 1 = edge
                float dist = distance(IN.uv, float2(0.5, 0.5)) * 2.0;

                // Deep in the middle, shallow near the shore
                float3 col = lerp(_DeepColor.rgb, _ShallowColor.rgb, smoothstep(0.2, 1.0, dist));
                col += _GlowColor.rgb * ripple;

                // Twinkling fairy sparkles
                float sparkle = step(0.93, vnoise(IN.uv * _Tiling * 8.0 + t * 0.3));
                sparkle *= 0.5 + 0.5 * sin(_Time.y * 4.0 + n1 * 20.0);
                col += _GlowColor.rgb * sparkle;

                // Fresnel: more sky color when looking at the water at a low angle
                float3 viewDir = normalize(_WorldSpaceCameraPos - IN.positionWS);
                float fres = pow(1.0 - saturate(dot(viewDir, float3(0, 1, 0))), _FresnelPower);
                col = lerp(col, _SkyColor.rgb, saturate(fres * 0.7));

                // Soft transparent edge
                float alpha = _Alpha * (1.0 - smoothstep(0.85, 1.0, dist));

                col = MixFog(col, IN.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}