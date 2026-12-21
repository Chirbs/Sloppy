Shader "Ga/Ridge"
{
    Properties
    {
        _FogStart ("Fog Start", Float) = 430.0
        _FogEnd ("Fog End", Float) = 1800.0
        _FogColor ("Fog Color", Color) = (0.663, 0.647, 0.549, 1)
        _FogAmount ("Fog Amount", Float) = 0.62
    }
    SubShader
    {
        Tags { "Queue" = "Opaque" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite On

        Pass
        {
            Name "GaRidge"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _FogStart;
                float _FogEnd;
                float3 _FogColor;
                float _FogAmount;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float3 worldPos : TEXCOORD1;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 wp = TransformObjectToWorld(input.positionOS);
                output.worldPos = wp;
                output.positionCS = TransformWorldToHClip(wp);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float dist = length(_WorldSpaceCameraPos.xyz - input.worldPos);
                float f = saturate((dist - _FogStart) / max(_FogEnd - _FogStart, 1.0)) * _FogAmount;
                float band = 0.94 + 0.06 * sin(input.uv.y * 21.0);
                half3 col = input.color.rgb * band;
                col = lerp(col, _FogColor.rgb, f);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
