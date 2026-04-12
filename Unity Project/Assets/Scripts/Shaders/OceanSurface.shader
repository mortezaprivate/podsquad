Shader "Custom/OceanSurface"
{
    Properties
    {
        _ShallowColor  ("Shallow Color",  Color)       = (0.15, 0.55, 0.65, 0.75)
        _DeepColor     ("Deep Color",     Color)       = (0.02, 0.12, 0.25, 0.95)
        _FoamColor     ("Foam Color",     Color)       = (0.95, 0.98, 1.0,  1.0)

        _FoamThreshold ("Foam Threshold", Range(0,1))  = 0.6
        _FoamSoftness  ("Foam Softness",  Range(0,1))  = 0.05

        _WaveHeight    ("Wave Height",    Float)       = 0.4
        _FresnelPower  ("Fresnel Power",  Range(0,5))  = 2.0

        _FoamScale     ("Foam Noise Scale", Float)     = 4.0
        _FoamStrength  ("Foam Strength",   Range(0,2)) = 1.0
        _FoamSpeed     ("Foam Speed",      Float)      = 0.3
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float  _FoamThreshold;
                float  _FoamSoftness;
                float  _WaveHeight;
                float  _FresnelPower;

                float  _FoamScale;
                float  _FoamStrength;
                float  _FoamSpeed;
            CBUFFER_END

            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings {
                float4 positionHCS : SV_POSITION;
                float  height      : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float3 viewDirWS   : TEXCOORD2;
                float3 posWS       : TEXCOORD3;
                float  fogFactor   : TEXCOORD4;
            };

            // Cheap hash noise
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float noise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);

                float a = hash21(i);
                float b = hash21(i + float2(1,0));
                float c = hash21(i + float2(0,1));
                float d = hash21(i + float2(1,1));

                float2 u = f * f * (3.0 - 2.0 * f);

                return lerp(a, b, u.x) +
                       (c - a) * u.y * (1.0 - u.x) +
                       (d - b) * u.x * u.y;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);

                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.height = (IN.positionOS.y + _WaveHeight) / (_WaveHeight * 2.0);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = normalize(GetCameraPositionWS() - posWS);
                OUT.posWS = posWS;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 normal = normalize(IN.normalWS);

                // Base water color
                float4 waterColor = lerp(_DeepColor, _ShallowColor, saturate(IN.height));

                // Fresnel
                float fresnel = pow(1.0 - saturate(dot(normal, IN.viewDirWS)), _FresnelPower);
                waterColor.a = saturate(waterColor.a + fresnel * 0.4);

                // --- FOAM IMPROVEMENTS ---

                // Crest bias (only upward-facing surfaces)
                float crest = saturate(normal.y);

                // Animated noise
                float2 uv = IN.posWS.xz * _FoamScale + _Time.y * _FoamSpeed;
                float n = noise(uv);

                // Combine height + crest + noise
                float foamBase = IN.height * crest;

                float foamMask = smoothstep(
                    _FoamThreshold - _FoamSoftness,
                    _FoamThreshold + _FoamSoftness,
                    foamBase + (n - 0.5) * 0.3
                );

                // Optional stylised banding (low-poly feel)
                foamMask = floor(foamMask * 3.0) / 3.0;

                foamMask *= _FoamStrength;

                float4 col = lerp(waterColor, _FoamColor, foamMask);

                col.rgb = MixFog(col.rgb, IN.fogFactor);

                return col;
            }
            ENDHLSL
        }
    }
}