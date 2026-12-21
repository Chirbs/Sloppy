Shader "Ga/Sky"
{
    Properties
    {
        _Valley ("Valley", 2D) = "grey" {}
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        DepthTest Always

        Pass
        {
            Name "GaSky"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.direction = input.positionOS;
                return output;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float VNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.55;
                for (int i = 0; i < 4; i++)
                {
                    v += amp * VNoise(p);
                    p = p * 2.13 + 17.7;
                    amp *= 0.5;
                }
                return v;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 p = normalize(input.direction);
                float h = asin(clamp(p.y, -1.0, 1.0));
                half3 zenith = half3(0.045, 0.165, 0.30);
                half3 horizon = half3(0.42, 0.54, 0.66);
                half3 below = half3(0.28, 0.28, 0.18);
                half3 col = lerp(horizon, zenith, smoothstep(0.0, 0.55, h));
                col = lerp(col, below, 1.0 - smoothstep(-0.25, 0.0, h));
                // Warm sun glow toward the west-northwest, as in the valley panorama.
                float glow = pow(max(0.0, dot(p, normalize(float3(-0.70, 0.20, -0.69)))), 18.0);
                col += glow * half3(0.30, 0.20, 0.08);
                // Slow drifting procedural clouds.
                if (h > 0.005)
                {
                    float2 cuv = p.xz / max(h + 0.22, 0.08) * 0.8 + float2(_Time.x * 0.006, _Time.x * 0.002);
                    float n = Fbm(cuv);
                    float cover = smoothstep(0.54, 0.74, n)
                        * smoothstep(0.01, 0.09, h)
                        * (1.0 - smoothstep(0.75, 1.35, h));
                    float shade = Fbm(cuv * 1.7 + 4.3);
                    half3 cloudCol = lerp(half3(0.40, 0.45, 0.54), half3(0.92, 0.91, 0.88), shade);
                    cloudCol += glow * half3(0.20, 0.12, 0.04);
                    col = lerp(col, cloudCol, cover * 0.9);
                }
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
