#ifndef WHEAT_WIND_SOFT_INCLUDED
#define WHEAT_WIND_SOFT_INCLUDED

// Gentle procedural wind for trees, grass and stubble. The material-driven
// _WindStrength is multiplied by the live global weather wind set by
// AtmosphereSystem, so a calm dawn and a storm front bend the same trees by
// very different amounts. Applied in object space; world position drives the
// phase so neighbouring objects sway out of sync.
float _WindStrength; // material-driven amplitude (trees, grass, stubble)
float4 _GoldenFieldPlayerPos;
float _GoldenFieldWindStrength;
float2 _GoldenFieldWindDirection;

void ApplyWheatWind(inout float3 positionOS)
{
    float3 positionWS = mul(unity_ObjectToWorld, float4(positionOS, 1.0)).xyz;
    float height = saturate(positionOS.y * 0.85);
    float gust = sin(positionWS.x * 0.32 + positionWS.z * 0.21 + _Time.y * 1.6);
    float gustSlow = sin(positionWS.x * 0.05 - positionWS.z * 0.07 + _Time.y * 0.5);
    float ripple = sin(positionWS.x * 1.7 - positionWS.z * 0.9 + _Time.y * 3.4);
    float windScale = _GoldenFieldWindStrength > 0.001 ? _GoldenFieldWindStrength : 1.0;
    float sway = (gust * 0.72 + gustSlow * 0.38 + ripple * 0.2) * height * height * _WindStrength * windScale;
    float2 windDir = normalize(_GoldenFieldWindDirection + float2(1e-4, 0.0));
    positionOS.xz += windDir * sway * 0.14;

    // Whoever walks (or rides) through the field parts the stalks around them.
    float2 away = positionWS.xz - _GoldenFieldPlayerPos.xz;
    float dist = length(away);
    float push = saturate(1.0 - dist / 1.7);
    if (push > 0.0)
    {
        float2 dir = dist > 1e-4 ? away / dist : float2(0.0, 1.0);
        positionOS.xz += dir * (push * push * 0.38 * height * _WindStrength);
        positionOS.y -= push * push * 0.10 * height * _WindStrength;
    }
}

#endif
