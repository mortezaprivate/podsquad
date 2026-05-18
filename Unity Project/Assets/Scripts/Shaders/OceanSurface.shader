Shader "Custom/OceanSurface_StableStylised"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.4,0.7,0.85,0.5)
        _DeepColor    ("Deep Color", Color)    = (0.1,0.3,0.6,0.7)
        _FoamColor    ("Foam Color", Color)    = (1,1,1,1)

        _WaveHeight ("Wave Height", Float) = 0.4
        _FoamThreshold ("Foam Threshold", Range(0,1)) = 0.6
        _SurfaceOpacity ("Surface Opacity", Range(0,1)) = 0.78

        _UnderwaterObscureColor ("Underwater Obscure Color", Color) = (0.22,0.42,0.56,1)
        _UnderwaterObscureDistance ("Underwater Obscure Distance", Float) = 90
        _UnderwaterObscureStrength ("Underwater Obscure Strength", Range(0,1)) = 0.75
        _UnderwaterObscureAlpha ("Underwater Obscure Alpha", Range(0,1)) = 0.75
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _ShallowColor, _DeepColor, _FoamColor, _UnderwaterObscureColor;
            float _WaveHeight, _FoamThreshold, _SurfaceOpacity;
            float _UnderwaterObscureDistance, _UnderwaterObscureStrength, _UnderwaterObscureAlpha;
            CBUFFER_END

            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings {
                float4 positionHCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                float localY : TEXCOORD4; // Added local height
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);

                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.posWS = posWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                
                // Store local wave height so placement in the world doesn't break colors
                OUT.localY = IN.positionOS.y; 

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 normal = normalize(IN.normalWS);

                // --- BASIC WATER COLOUR (stable) ---
                // Using localY ensures moving the object up/down in the scene doesn't ruin colors
                float heightFactor = saturate((IN.localY + _WaveHeight) / (_WaveHeight * 2));
                float4 waterColor = lerp(_DeepColor, _ShallowColor, heightFactor);

                waterColor.a = _SurfaceOpacity;

                // Crest detection (using local height)
                float crest = saturate(IN.localY / (_WaveHeight * 0.6));

                // --- BREAK THE LINES ---
                // Added _Time.y so the foam pattern animates instead of staying frozen
                float breakup = sin(IN.posWS.x * 0.8 + IN.posWS.z * 0.6 + _Time.y * 1.5);
                breakup = breakup * 0.5 + 0.5;

                float patchMask = step(0.55, breakup);
                float crestFoam = step(_FoamThreshold, crest) * patchMask;

                // --- SAFE SHORELINE FOAM ---
                float2 uv = IN.screenPos.xy / IN.screenPos.w;

                float sceneDepth = SampleSceneDepth(uv);
                float sceneLinear = LinearEyeDepth(sceneDepth, _ZBufferParams);
                float waterLinear = LinearEyeDepth(IN.screenPos.z / IN.screenPos.w, _ZBufferParams);

                float depthDiff = max(0, sceneLinear - waterLinear);
                float shoreFoam = saturate(1.0 - depthDiff * 2.0);
                shoreFoam = smoothstep(0.3, 0.8, shoreFoam);

                // --- COMBINE ---
                float foamMask = max(crestFoam * 0.5, shoreFoam);
                float4 col = lerp(waterColor, _FoamColor, foamMask);

                // --- LIGHTING ---
                Light mainLight = GetMainLight();
                // Half-lambert wrap for softer stylised lighting
                float NdotL = saturate(dot(normal, mainLight.direction) * 0.5 + 0.5);
                col.rgb = col.rgb * mainLight.color.rgb * NdotL;

                // --- ABOVE-WATER WATER COLUMN HAZE ---
                // Transparent water does not apply underwater fog to objects behind it.
                // Use the sampled scene depth below the surface to fade that view into
                // the underwater fog color before the regular scene fog pass.
                float obscureDistance = max(0.001, _UnderwaterObscureDistance);
                float waterColumnT = saturate(depthDiff / obscureDistance) * _UnderwaterObscureStrength;
                col.rgb = lerp(col.rgb, _UnderwaterObscureColor.rgb, waterColumnT);
                col.a = saturate(max(col.a, waterColumnT * _UnderwaterObscureAlpha));

                col.rgb = MixFog(col.rgb, IN.fogFactor);

                return col;
            }
            ENDHLSL
        }
    }
}
