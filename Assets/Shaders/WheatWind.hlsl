#ifndef WHEAT_WIND_INCLUDED
#define WHEAT_WIND_INCLUDED

// Procedural wind for the wheat: the sway grows with stalk height and travels
// as a slow gust field so neighbouring stalks move in waves, with a fine
// flutter on the heads. Applied in object space (band meshes keep their own
// transforms); world position only drives the phase so every band sways with
// a different offset.
float4 _GoldenFieldPlayerPos;

void ApplyWheatWind(inout float3 positionOS)
{
    float3 positionWS = mul(unity_ObjectToWorld, float4(positionOS, 1.0)).xyz;
    float height = saturate(positionOS.y * 0.72);
    float gust = sin(positionWS.x * 0.30 + positionWS.z * 0.20 + _Time.y * 1.5);
    float gust2 = sin(positionWS.x * 0.08 - positionWS.z * 0.13 + _Time.y * 0.7);
    float ripple = sin(positionWS.x * 1.7 - positionWS.z * 0.9 + _Time.y * 3.4);
    float flutter = sin(positionWS.x * 6.1 + positionWS.z * 4.3 + _Time.y * 7.0);
    float sway = (gust * 0.65 + gust2 * 0.35 + ripple * 0.18) * height * height;
    positionOS.x += sway * 0.16 + flutter * 0.012 * height * height;
    positionOS.z += sway * 0.06 + flutter * 0.008 * height * height;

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
