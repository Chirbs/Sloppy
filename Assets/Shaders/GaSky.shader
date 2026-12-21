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

            TEXTURE2D(_Valley);
            SAMPLER(sampler_Valley);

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

            half4 frag(Varyings input) : SV_Target
            {
                float3 p = normalize(input.direction);
                float h = asin(p.y);
                float yaw = atan(p.x, -p.z);
                float u = 0.52 + yaw / 1.79 + sign(yaw) * 0.24492 * smoothstep(1.05, 3.14159265, abs(yaw));
                float v = 0.085 + h / 0.455;
                half3 col = SAMPLE_TEXTURE2D(_Valley, sampler_Valley, float2(u, clamp(v, 0.0, 0.999))).rgb;
                half3 zenith = half3(0.041, 0.160, 0.291);
                half3 nadir = half3(0.115, 0.119, 0.063);
                col = lerp(col, zenith, smoothstep(0.86, 1.40, v));
                col = lerp(col, nadir, 1.0 - smoothstep(-0.20, 0.02, v));
                float glow = pow(max(0.0, dot(p, normalize(float3(-0.70, 0.18, -0.69)))), 35.0);
                col += glow * half3(0.25, 0.116, 0.03);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
