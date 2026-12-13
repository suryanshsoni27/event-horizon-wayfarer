#ifndef WAYFARER_TIDE_PORT_SKY
#define WAYFARER_TIDE_PORT_SKY
TEXTURE2D(_TideDawnSky);
SAMPLER(sampler_TideDawnSky);
float4 _TidePortUp, _TidePortSun;
float _LanternEvening;

// The plate contains only sky. It rotates with the planet's solar azimuth.
// The angular offset puts the photographed sun at the actual local elevation.
half3 TideDaylight(float3 direction, float lod)
{
    float3 up = _TidePortUp.xyz;
    float elevation = asin(clamp(dot(up, direction), -.9999, .9999));
    float solar = dot(_TidePortSun.xyz, up);
    float3 north = normalize(_TidePortSun.xyz - up * solar + float3(.00001, 0, .00001));
    float bearing = atan2(dot(direction, cross(up, north)), dot(direction, north));
    float height = saturate((elevation + .132 - asin(clamp(solar, -.96, .96))) * .63662);
    float2 uv = float2(.5 + bearing * .159155, height);
    half3 dawn = SAMPLE_TEXTURE2D_LOD(_TideDawnSky, sampler_TideDawnSky, uv, lod).rgb;
    float2 blueUV = float2(uv.x, saturate(.12 + elevation * .56));
    half3 cloud = SAMPLE_TEXTURE2D_LOD(_TideDawnSky, sampler_TideDawnSky, blueUV, lod).rgb;
    float west = pow(saturate(dot(north, direction)), 8);
    half3 afterglow =
        lerp(half3(.124, .204, .354), half3(.009, .024, .076), smoothstep(-.04, .58, elevation));
    afterglow *= .43 + 1.04 * cloud.g;
    afterglow += half3(.48, .117, .071) * west * exp(-abs(elevation) * 7.5);
    return lerp(dawn, afterglow, _LanternEvening);
}
#endif
