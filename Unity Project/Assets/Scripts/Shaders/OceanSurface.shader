Shader "Custom/OceanSurface_StableStylised"
{
    Properties
    {
        // Main water colours used from low/deep wave areas to high/shallow wave areas.
        _ShallowColor ("Shallow Color", Color) = (0.4,0.7,0.85,0.5)
        _DeepColor    ("Deep Color", Color)    = (0.1,0.3,0.6,0.7)
        _FoamColor    ("Foam Color", Color)    = (1,1,1,1)

        // These are tuned from scripts/materials to control the stylised surface look.
        _WaveHeight ("Wave Height", Float) = 0.4
        _FoamThreshold ("Foam Threshold", Range(0,1)) = 0.6
        _SurfaceOpacity ("Surface Opacity", Range(0,1)) = 0.78

        // Above-water haze makes looking through deep water fade toward underwater fog.
        _UnderwaterObscureColor ("Underwater Obscure Color", Color) = (0.22,0.42,0.56,1)
        _UnderwaterObscureDistance ("Underwater Obscure Distance", Float) = 90
        _UnderwaterObscureStrength ("Underwater Obscure Strength", Range(0,1)) = 0.75
        _UnderwaterObscureAlpha ("Underwater Obscure Alpha", Range(0,1)) = 0.75
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        // Transparent blending lets the ocean surface show the world underneath.
        Blend SrcAlpha OneMinusSrcAlpha
        // Draw both sides because the camera can see the surface from above or below.
        Cull Off
        // Do not write depth, otherwise transparent water can hide later transparent effects.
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
                // Object-space vertex position and normal come from the ocean mesh.
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings {
                // Varyings are values passed from the vertex shader to the fragment shader.
                float4 positionHCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                // Local height keeps colour/foam stable even if the ocean object moves.
                float localY : TEXCOORD4;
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
                
                // Store local wave height so placement in the world does not break colours.
                OUT.localY = IN.positionOS.y; 

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 normal = normalize(IN.normalWS);

                // --- BASIC WATER COLOUR (stable) ---
                // Using localY ensures moving the object up/down in the scene does not ruin colours.
                float heightFactor = saturate((IN.localY + _WaveHeight) / (_WaveHeight * 2));
                float4 waterColor = lerp(_DeepColor, _ShallowColor, heightFactor);

                // Alpha comes from the material property so designers can tune water opacity.
                waterColor.a = _SurfaceOpacity;

                // Crest detection uses local height so only high parts of waves get foam.
                float crest = saturate(IN.localY / (_WaveHeight * 0.6));

                // --- BREAK THE LINES ---
                // Added _Time.y so the foam pattern animates instead of staying frozen
                float breakup = sin(IN.posWS.x * 0.8 + IN.posWS.z * 0.6 + _Time.y * 1.5);
                breakup = breakup * 0.5 + 0.5;

                float patchMask = step(0.55, breakup);
                float crestFoam = step(_FoamThreshold, crest) * patchMask;

                // --- SAFE SHORELINE FOAM ---
                // Screen UV lets us sample the camera depth texture at this pixel.
                float2 uv = IN.screenPos.xy / IN.screenPos.w;

                float sceneDepth = SampleSceneDepth(uv);
                float sceneLinear = LinearEyeDepth(sceneDepth, _ZBufferParams);
                float waterLinear = LinearEyeDepth(IN.screenPos.z / IN.screenPos.w, _ZBufferParams);

                // Small depth difference means geometry is close to the water surface, so add foam.
                float depthDiff = max(0, sceneLinear - waterLinear);
                float shoreFoam = saturate(1.0 - depthDiff * 2.0);
                shoreFoam = smoothstep(0.3, 0.8, shoreFoam);

                // --- COMBINE ---
                // Use whichever foam source is stronger: wave crests or shoreline depth foam.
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
                // Blend the colour and alpha toward underwater fog as the water column gets deeper.
                col.rgb = lerp(col.rgb, _UnderwaterObscureColor.rgb, waterColumnT);
                col.a = saturate(max(col.a, waterColumnT * _UnderwaterObscureAlpha));

                // Apply Unity's regular scene fog last.
                col.rgb = MixFog(col.rgb, IN.fogFactor);

                return col;
            }
            ENDHLSL
        }
    }
}
