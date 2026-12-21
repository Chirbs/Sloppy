Shader "Ga/Breeze"
{
    Properties
    {
        _MainTex ("Map", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _AlphaClip ("Alpha Clip", Range(0, 1)) = 0.0
        _WindScale ("Wind Scale", Float) = 0.0
        _LeanX ("Lean X", Float) = 0.0
        _LeanY ("Lean Z", Float) = 0.0
        _WheatGradient ("Wheat Gradient", Float) = 0.0
    }
    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite On

        Pass
        {
            Name "GaBreeze"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float _AlphaClip;
                float _WindScale;
                float _LeanX;
                float _LeanY;
                float _WheatGradient;
                float _FogStart;
                float _FogEnd;
                float _FogDensity;
                float3 _FogColor;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float depth : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS);
                float gust = sin(_Time.y * 1.23 + worldPos.x * 0.41 + worldPos.z * 0.19) * 0.70
                             + sin(_Time.y * 2.15 + worldPos.z * 1.11) * 0.20;
                // uv1.y carries the precomputed flex weight pow(localHeight, 1.65)
                // (the farm_html prototype reads it from the geometry position).
                float flex = input.uv1.y;
                worldPos.x += flex * (_WindScale * gust + _LeanX);
                worldPos.z += flex * (_WindScale * 0.53 * gust + _LeanY);
                output.positionCS = TransformWorldToHClip(worldPos);
                float viewZ = mul(unity_MatrixV, float4(worldPos, 1.0)).z;
                output.depth = -viewZ;
                output.uv = input.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float alpha = tex.a * _Color.a;
                clip(alpha - _AlphaClip);
                half3 col = tex.rgb * _Color.rgb * input.color.rgb;
                if (_WheatGradient > 0.5)
                {
                    half3 gradient = lerp(half3(0.29, 0.29, 0.21), half3(1.16, 1.03, 0.84), smoothstep(0.0, 0.94, input.uv.y));
                    col *= gradient;
                }
                float fogFactor = 0.0;
                #if defined(FOG_LINEAR)
                    fogFactor = saturate((input.depth - _FogStart) / max(_FogEnd - _FogStart, 0.0001));
                #elif defined(FOG_EXP)
                    fogFactor = 1.0 - exp(-_FogDensity * input.depth);
                #elif defined(FOG_EXP2)
                    float d = _FogDensity * input.depth;
                    fogFactor = 1.0 - exp(-d * d);
                #endif
                col = lerp(col, _FogColor.rgb, fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
