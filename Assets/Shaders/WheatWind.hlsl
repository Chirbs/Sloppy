#ifndef WHEAT_WIND_INCLUDED
#define WHEAT_WIND_INCLUDED

// Procedural wind for the wheat: the sway grows with stalk height and travels
// as a slow gust field so neighbouring stalks move in waves, with a fine
// flutter on the heads. Applied in object space (band meshes keep their own
// transforms); world position only drives the phase so every band sways with
// a different offset. The global wind strength/direction are set every frame
// by AtmosphereSystem from the live weather state (calm morning -> storm).
float4 _GoldenFieldPlayerPos;
float _GoldenFieldWindStrength;
float2 _GoldenFieldWindDirection;

void ApplyWheatWind(inout float3 positionOS)
{
    float3 positionWS = mul(unity_ObjectToWorld, float4(positionOS, 1.0)).xyz;
    float height = saturate(positionOS.y * 0.72);
    float gust = sin(positionWS.x * 0.30 + positionWS.z * 0.20 + _Time.y * 1.5);
    float gust2 = sin(positionWS.x * 0.08 - positionWS.z * 0.13 + _Time.y * 0.7);
    float gust3 = sin(positionWS.x * 0.021 - positionWS.z * 0.033 + _Time.y * 0.23);
    float ripple = sin(positionWS.x * 1.7 - positionWS.z * 0.9 + _Time.y * 3.4);
    float flutter = sin(positionWS.x * 6.1 + positionWS.z * 4.3 + _Time.y * 7.0);
    float windScale = _GoldenFieldWindStrength > 0.001 ? _GoldenFieldWindStrength : 1.0;
    float sway = (gust * 0.62 + gust2 * 0.33 + gust3 * 0.45 + ripple * 0.18) * height * height * windScale;
    float2 windDir = normalize(_GoldenFieldWindDirection + float2(1e-4, 0.0));
    positionOS.xz += windDir * sway * 0.16;
    positionOS.x += flutter * 0.012 * height * height * windScale;
    positionOS.z += flutter * 0.008 * height * height * windScale;

    // Whoever walks (or rides) through the field parts the stalks around them.
    float2 away = positionWS.xz - _GoldenFieldPlayerPos.xz;
    float dist = length(away);
    float push = saturate(1.0 - dist / 1.9);
    if (push > 0.0)
    {
        float2 dir = dist > 1e-4 ? away / dist : float2(0.0, 1.0);
        positionOS.xz += dir * (push * push * 0.42 * height);
        positionOS.y -= push * push * 0.11 * height;
    }
}

#endif
