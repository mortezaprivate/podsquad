Shader "Custom/UnderwaterVolume"
{
    Properties
    {
        [Header(Water Color)]
        // These colours are blended by depth: shallow near the surface, deep lower down.
        _ShallowColor   ("Shallow Color",       Color)       = (0.05, 0.40, 0.50, 0.14)
        _DeepColor      ("Deep Color",           Color)       = (0.00, 0.06, 0.18, 0.50)
        // UnderwaterEffect sets these based on the generated volume box.
        _SurfaceY       ("Surface Y",            Float)       = 0
        _MaxDepth       ("Max Depth",            Float)       = 30

        [Header(Caustics)]
        // Caustics are the moving bright water patterns near the surface.
        _CausticColor   ("Caustic Color",        Color)       = (0.50, 1.00, 0.90, 1.0)
        _CausticScale   ("Caustic Scale",        Float)       = 2.5
        _CausticSpeed   ("Caustic Speed",        Float)       = 0.4
        _CausticStrength("Caustic Strength",     Range(0,1))  = 0.20
        _CausticFalloff ("Caustic Depth Falloff",Float)       = 6

        [Header(Light Shafts)]
        // Light shafts are broader vertical streaks that fade more slowly with depth.
        _ShaftColor     ("Shaft Color",          Color)       = (0.30, 0.80, 0.70, 1.0)
        _ShaftScale     ("Shaft Scale",          Float)       = 0.4
        _ShaftSpeed     ("Shaft Speed",          Float)       = 0.08
        _ShaftStrength  ("Shaft Strength",       Range(0,1))  = 0.10
        _ShaftFalloff   ("Shaft Depth Falloff",  Float)       = 15
    }

    SubShader
    {
        Tags
        {
            "RenderType"     = "Transparent"
            "Queue"          = "Transparent+1"
            "RenderPipeline" = "UniversalPipeline"
        }

        // Cull Front so we see the inner surfaces when the camera is inside the box.
        // ZTest LEqual lets scene geometry (whale etc.) show through correctly.
        Cull   Front
        ZWrite Off
        ZTest  LEqual
        Blend  SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                // These names must match the Properties block above.
                float4 _ShallowColor;
                float4 _DeepColor;
                float  _SurfaceY;
                float  _MaxDepth;

                float4 _CausticColor;
                float  _CausticScale;
                float  _CausticSpeed;
                float  _CausticStrength;
                float  _CausticFalloff;

                float4 _ShaftColor;
                float  _ShaftScale;
                float  _ShaftSpeed;
                float  _ShaftStrength;
                float  _ShaftFalloff;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posWS       : TEXCOORD0;
            };

            // ---- Noise helpers ----

            float hash21(float2 p)
            {
                // Cheap pseudo-random number from a 2D position.
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float noise(float2 uv)
            {
                // Value noise: random grid corners blended smoothly between cells.
                float2 i = floor(uv);
                float2 f = frac(uv);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(a, b, u.x) + (c - a) * u.y * (1.0 - u.x) + (d - b) * u.x * u.y;
            }

            // Two-layer noise interference — bright spots where both layers peak,
            // mimicking real caustic light patterns.
            float caustics(float2 uv, float t)
            {
                float n1 = noise(uv       + float2( t * 0.31,  t * 0.17));
                float n2 = noise(uv * 1.4 + float2(-t * 0.23,  t * 0.38));
                return pow(saturate(n1 * n2 * 2.5), 1.8);
            }

            // Vertical shaft bands: animated noise shaped into columns.
            float shafts(float2 xz, float t)
            {
                float2 uv = xz * _ShaftScale + float2(t * _ShaftSpeed, 0);
                float  s  = noise(uv * 0.5) * noise(uv * 1.2 + 7.3);
                return pow(s, 2.2);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // Convert cube vertices into world and clip space for rendering.
                OUT.posWS       = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Depth is how far this pixel is below the ocean surface.
                float depth  = _SurfaceY - IN.posWS.y;
                float depthT = saturate(depth / _MaxDepth);

                // Base water colour gets darker/deeper as depth increases.
                float4 col = lerp(_ShallowColor, _DeepColor, depthT);

                float t = _Time.y;

                // Caustics are brightest just below the surface, then fade out with depth.
                float causticFade = saturate(1.0 - depth / _CausticFalloff);
                float c = caustics(IN.posWS.xz * _CausticScale, t * _CausticSpeed);
                col.rgb += _CausticColor.rgb * c * _CausticStrength * causticFade;

                // Light shafts fade over a greater range than caustics.
                float shaftFade = saturate(1.0 - depth / _ShaftFalloff);
                float sh = shafts(IN.posWS.xz, t);
                col.rgb += _ShaftColor.rgb * sh * _ShaftStrength * shaftFade;

                return col;
            }
            ENDHLSL
        }
    }
}
