#ifndef WAYFARER_SOUND_REFLECTION
#define WAYFARER_SOUND_REFLECTION

float4x4 _KestrelFrame;
float4 _KestrelBasin;
TEXTURE2D(_KestrelHeights);
SAMPLER(sampler_KestrelHeights);

half3 SoundBank(float3 planet, float3 gaze, float3 radial, half3 sky)
{
    if (_KestrelBasin.w <= 0)
        return sky;
    float3 p = mul((float3x3)_KestrelFrame, planet);
    float2 coast = p.xz * (_KestrelBasin.z / max(1., p.y)) - _KestrelBasin.xy;
    if (max(abs(coast.x), abs(coast.y)) > 724. || p.y < 0)
        return sky;
    float angle = max(0.03, dot(gaze, radial));
    float2 slope = mul((float3x3)_KestrelFrame, gaze).xz;
    float2 location = 0;
    float travel = 5;
    float high = -1;
    // Expanding steps resolve the nearest piers first. Drop samples which leave
    // the map rather than smearing the last tower along the texture boundary.
    [loop] for (int stepIndex = 0; stepIndex < 17; stepIndex++)
    {
        location = coast + travel * slope;
        float2 st = location * _KestrelBasin.w + 0.5;
        if (any(abs(st - 0.5) > 0.498))
            break;
        float roof = SAMPLE_TEXTURE2D_LOD(_KestrelHeights, sampler_KestrelHeights, st, 0).r * 255;
        high = roof - travel * angle;
        if (high > 0)
            break;
        travel += 4.5 + travel * 0.184;
    }
    float shade = smoothstep(0., 3., high) * (1 - smoothstep(210., 550., travel));
    float s = location.x + location.y * 0.775;
    float level = travel * angle;
    float suite =
        frac(sin(dot(floor(float2(s * 0.33, level * 0.27)), float2(13.18, 3.26))) * 440.11);
    float store = smoothstep(0.4, 0.9, sin(s * 0.69)) * (1 - smoothstep(4., 13., level));
    half3 bank = half3(0.024, 0.034, 0.068) + sky * 0.094;
    bank += half3(1.0, 0.41, 0.12) * (0.9 * store + 0.35 * smoothstep(0.91, 0.98, suite)) *
            (0.55 + _LanternEvening);
    return lerp(sky, bank, shade);
}
#endif
