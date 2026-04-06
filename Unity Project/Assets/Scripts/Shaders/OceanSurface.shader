Shader "Custom/OceanSurface"
{
    Properties
    {
        _ShallowColor  ("Shallow Color",  Color)       = (0.15, 0.55, 0.65, 0.75)
        _DeepColor     ("Deep Color",     Color)       = (0.02, 0.12, 0.25, 0.95)
        _FoamColor     ("Foam Color",     Color)       = (0.95, 0.98, 1.0,  1.0)
        _FoamThreshold ("Foam Threshold", Range(0,1))  = 0.55
        _FoamSoftness  ("Foam Softness",  Range(0,1))  = 0.08
        _WaveHeight    ("Wave Height",    Float)       = 0.4
        _FresnelPower  ("Fresnel Power",  Range(0,5))  = 2.0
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float  _FoamThreshold;
                float  _FoamSoftness;
                float  _WaveHeight;
                float  _FresnelPower;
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
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.height = (IN.positionOS.y + _WaveHeight) / (_WaveHeight * 2.0);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = normalize(GetCameraPositionWS() - posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Flat shading — normal is per-face due to unshared verts
                float3 normal = normalize(IN.normalWS);

                // Water color by height
                float4 waterColor = lerp(_DeepColor, _ShallowColor, saturate(IN.height));

                // Fresnel — more opaque at glancing angles
                float fresnel = pow(1.0 - saturate(dot(normal, IN.viewDirWS)), _FresnelPower);
                waterColor.a = saturate(waterColor.a + fresnel * 0.4);

                // Foam at peaks
                float foamMask = smoothstep(
                    _FoamThreshold - _FoamSoftness,
                    _FoamThreshold + _FoamSoftness,
                    IN.height);

                float4 col = lerp(waterColor, _FoamColor, foamMask);
                return col;
            }
            ENDHLSL
        }
    }
}