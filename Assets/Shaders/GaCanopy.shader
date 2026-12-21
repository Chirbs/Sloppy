Shader "Ga/Canopy"
{
    Properties
    {
        _MainTex ("Cover", 2D) = "white" {}
        _Color ("Tint", Color) = (0.953, 0.831, 0.573, 1)
        _HarvestTex ("Harvest Map", 2D) = "black" {}
        _NearFade ("Near Fade", Float) = 49.0
        _FarFade ("Far Fade", Float) = 82.0
    }
    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite On

        Pass
        {
            Name "GaCanopy"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_HarvestTex);
            SAMPLER(sampler_HarvestTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float _NearFade;
                float _FarFade;
                float _FogStart;
                float _FogEnd;
                float _FogDensity;
                float3 _FogColor;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float depth : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(worldPos);
                float viewZ = mul(unity_MatrixV, float4(worldPos, 1.0)).z;
                output.depth = -viewZ;
                output.uv = input.uv;
                output.worldPos = worldPos;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // input.uv is the field UV (u across, v along the 512 m field).
                if (SAMPLE_TEXTURE2D(_HarvestTex, sampler_HarvestTex, input.uv).r > 0.5) discard;
                float distanceToEye = length(_WorldSpaceCameraPos.xyz - input.worldPos);
                float coverage = smoothstep(_NearFade, _FarFade, distanceToEye);
                float dither = frac(sin(dot(floor(input.worldPos.xz * 19.0), float2(12.9898, 78.233))) * 43758.5453);
                if (dither > coverage) discard;
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv * 192.0);
                float waves = sin(input.worldPos.x * 0.14 + input.worldPos.z * 0.19 + _Time.y * 0.73) * 0.035;
                float broadRows = cos(input.uv.x * 6.2831853 * 64.0) * 0.055;
                float rows = cos(input.uv.x * 6.2831853 * 256.0) * 0.024;
                float patches = sin(input.worldPos.x * 0.031 + sin(input.worldPos.z * 0.025)) * 0.036;
                half3 col = tex.rgb * _Color.rgb * (0.93 + waves + rows + broadRows + patches);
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
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
