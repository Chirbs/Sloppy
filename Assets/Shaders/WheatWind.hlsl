#ifndef WHEAT_WIND_INCLUDED
#define WHEAT_WIND_INCLUDED

// Gentle procedural wind for the wheat: the sway grows with stalk height and
// travels as a slow gust field so neighbouring stalks move in waves. Applied in
// object space (band meshes keep their own transforms); world position only
// drives the phase so every band sways with a different offset.
void ApplyWheatWind(inout float3 positionOS)
{
    float3 positionWS = mul(unity_ObjectToWorld, float4(positionOS, 1.0)).xyz;
    float height = saturate(positionOS.y * 0.85);
    float gust = sin(positionWS.x * 0.32 + positionWS.z * 0.21 + _Time.y * 1.6);
    float ripple = sin(positionWS.x * 1.7 - positionWS.z * 0.9 + _Time.y * 3.4);
    float sway = (gust * 0.8 + ripple * 0.2) * height * height;
    positionOS.x += sway * 0.14;
    positionOS.z += sway * 0.05;
}

#endif
