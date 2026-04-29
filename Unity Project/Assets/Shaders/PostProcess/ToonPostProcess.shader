Shader "Hidden/ToonPostProcess"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "ToonOutlineAndCel"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // Depth + normal texture from URP
            TEXTURE2D_X(_CameraDepthTexture);
            SAMPLER(sampler_CameraDepthTexture);
            TEXTURE2D_X(_CameraDepthNormalsTexture);
            SAMPLER(sampler_CameraDepthNormalsTexture);

            // Tuning
            float  _OutlineThickness;   // texel offset scale
            float  _OutlineDepthThresh; // depth difference threshold
            float  _OutlineNormThresh;  // normal difference threshold
            float4 _OutlineColor;       // outline tint
            float  _CelSteps;           // number of cel shading luminance bands
            float  _CelStrength;        // blend strength of posterisation [0-1]

            // ---------------------------------------------------------------
            // Helpers
            // ---------------------------------------------------------------

            // Decode view-space normal from the depth-normals buffer
            float3 DecodeNormal(float4 enc)
            {
                // URP encodes normals as octahedron in RG + depth in BA
                float2 f = enc.rg * 2.0 - 1.0;
                float3 n = float3(f, 1.0 - abs(f.x) - abs(f.y));
                float  t = saturate(-n.z);
                n.xy += (n.xy >= 0.0) ? -t : t;
                return normalize(n);
            }

            float SampleDepth(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_CameraDepthTexture, sampler_CameraDepthTexture, uv).r;
            }

            // Luminance helper
            float Luminance3(float3 c)
            {
                return dot(c, float3(0.2126, 0.7152, 0.0722));
            }

            // ---------------------------------------------------------------
            // Fragment
            // ---------------------------------------------------------------
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 texelSize = _BlitTexture_TexelSize.xy; // (1/w, 1/h)

                // --- Original colour ---
                half4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                // -------------------------------------------------------
                // 1. EDGE DETECTION (Sobel on depth + normals)
                // -------------------------------------------------------
                float2 off = texelSize * _OutlineThickness;

                // Sample a 3x3 neighbourhood for depth
                float d00 = SampleDepth(uv + float2(-off.x,  off.y));
                float d10 = SampleDepth(uv + float2( 0.0,    off.y));
                float d20 = SampleDepth(uv + float2( off.x,  off.y));
                float d01 = SampleDepth(uv + float2(-off.x,  0.0));
                float d21 = SampleDepth(uv + float2( off.x,  0.0));
                float d02 = SampleDepth(uv + float2(-off.x, -off.y));
                float d12 = SampleDepth(uv + float2( 0.0,   -off.y));
                float d22 = SampleDepth(uv + float2( off.x, -off.y));

                // Sobel
                float sobelX = -d00 - 2.0*d01 - d02 + d20 + 2.0*d21 + d22;
                float sobelY = -d00 - 2.0*d10 - d20 + d02 + 2.0*d12 + d22;
                float edgeDepth = sqrt(sobelX*sobelX + sobelY*sobelY);

                // Normal-based edges — just compare centre vs diagonal
                float4 n0 = SAMPLE_TEXTURE2D_X(_CameraDepthNormalsTexture, sampler_CameraDepthNormalsTexture, uv);
                float4 n1 = SAMPLE_TEXTURE2D_X(_CameraDepthNormalsTexture, sampler_CameraDepthNormalsTexture, uv + off);
                float3 nA = DecodeNormal(n0);
                float3 nB = DecodeNormal(n1);
                float edgeNorm = 1.0 - saturate(dot(nA, nB));

                float edge = step(_OutlineDepthThresh, edgeDepth) + step(_OutlineNormThresh, edgeNorm);
                edge = saturate(edge);

                // -------------------------------------------------------
                // 2. CEL / POSTERISE
                // -------------------------------------------------------
                float lum = Luminance3(col.rgb);
                float celLum = floor(lum * _CelSteps) / _CelSteps;
                float scale  = (lum > 0.001) ? (celLum / lum) : 1.0;
                float3 celCol = col.rgb * lerp(1.0, scale, _CelStrength);

                // -------------------------------------------------------
                // 3. COMPOSITE — overlay outline on top of cel colour
                // -------------------------------------------------------
                float3 outlineRGB = _OutlineColor.rgb;
                float3 finalCol   = lerp(celCol, outlineRGB, edge * _OutlineColor.a);

                return half4(finalCol, col.a);
            }
            ENDHLSL
        }
    }
}
