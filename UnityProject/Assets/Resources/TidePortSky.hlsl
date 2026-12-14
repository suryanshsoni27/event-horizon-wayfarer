#ifndef WAYFARER_TIDE_PORT_SKY
#define WAYFARER_TIDE_PORT_SKY
TEXTURE2D(_TideDawnSky);
SAMPLER(sampler_TideDawnSky);
float4 _TidePortUp, _TidePortSun;
float _LanternEvening;
float4 _StraitWeather;
TEXTURE2D(_WayfarerWeatherSky);
SAMPLER(sampler_WayfarerWeatherSky);

half3 StormLight(float3 direction, float h, float bearing, half3 clear, float lod)
{
    float wet = smoothstep(.15, .95, _StraitWeather.x);
    if (wet < .002)
        return clear;
    float2 uv =
        float2(bearing * .159155 + .5 + _StraitWeather.y * .0018, clamp(.07 + h * .64, .03, .94));
    half3 lower =
        SAMPLE_TEXTURE2D_LOD(_WayfarerWeatherSky, sampler_WayfarerWeatherSky, uv, lod).rgb;
    half3 upper = SAMPLE_TEXTURE2D_LOD(_WayfarerWeatherSky, sampler_WayfarerWeatherSky,
                                       float2(1 - uv.x, .075 + uv.y * .85), lod + 1)
                      .rgb;
    half cloud = dot(lower, half3(.44, .46, .1));
    half shadow = saturate(cloud * 1.26 - .04);
    float front = .034 + .2 * shadow + .084 * upper.b + .045 * exp(-abs(h) * 10);
    half3 thunder = half3(.48, .70, .84) * front;
    thunder += half3(.095, .12, .115) * smoothstep(.43, .86, cloud);
    thunder *= lerp(1, .30, _LanternEvening);
    thunder += half3(.55, .75, .94) * _StraitWeather.z * (.13 + .82 * shadow) *
               exp(-abs(bearing + .33) * 1.8);
    float slit = exp(-abs(h - .045) * 15) * pow(saturate(dot(direction, _TidePortSun.xyz)), 9);
    return lerp(clear, thunder, wet * (1 - .24 * slit));
}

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
    return StormLight(direction, elevation, bearing, lerp(dawn, afterglow, _LanternEvening), lod);
}
#endif
