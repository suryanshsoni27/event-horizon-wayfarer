#ifndef WAYFARER_FIELD_WEATHER
#define WAYFARER_FIELD_WEATHER
// Intensity, local climate, presentation time and motion preference.
float4 _WayfarerWeather;
float4 _WayfarerWeatherOrigin;
float4 _WayfarerWeatherAcross;
float4 _WayfarerWeatherAlong;
float4 _WayfarerWind;
TEXTURE2D(_WayfarerWeatherMap);
SAMPLER(sampler_WayfarerWeatherMap);

float2 FrontCoordinates(float3 world)
{
    float3 offset = world - _WayfarerWeatherOrigin.xyz;
    float2 tangent =
        float2(dot(offset, _WayfarerWeatherAcross.xyz), dot(offset, _WayfarerWeatherAlong.xyz));
    return tangent / 550.0 + float2(_WayfarerWeatherAcross.w, _WayfarerWeatherAlong.w);
}

float2 FrontDrift()
{
    return _WayfarerWeather.z * float2(-.0031, -.0019);
}

float WeatherAt(float3 world)
{
    float3 d = world - _WayfarerWeatherOrigin.xyz;
    return _WayfarerWeather.x * (1 - smoothstep(750.0 * 750.0, 1650.0 * 1650.0, dot(d, d)));
}

float FrontShadow(float3 world)
{
    float strength = WeatherAt(world);
    if (strength < .015)
        return 1;
    float coverage = SAMPLE_TEXTURE2D(_WayfarerWeatherMap, sampler_WayfarerWeatherMap,
                                      FrontCoordinates(world) + FrontDrift())
                         .r;
    return 1 - strength * smoothstep(.29, .71, coverage) * .35;
}
#endif
