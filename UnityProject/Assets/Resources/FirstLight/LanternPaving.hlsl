#ifndef WAYFARER_LANTERN_PAVING
#define WAYFARER_LANTERN_PAVING
float4x4 _LanternToQuay;
float4 _StraitWeather;
float RainSeed(float2 p)
{
    float3 h = frac(p.xyx * float3(.1031, .11369, .13787));
    h += dot(h, h.yzx + 19.19);
    return frac((h.x + h.y) * h.z);
}
float2 RainContact(float2 uv, float t)
{
    float2 cell = floor(uv);
    float seed = RainSeed(cell);
    float phase = frac(t * (1.36 + .61 * seed) + seed * 9.7);
    float2 d = frac(uv) - .5 + (float2(frac(seed * 7.9), frac(seed * 14.21)) - .5) * .31;
    float x = length(d) - phase * .344;
    float wave = sin(x * 121) * saturate(1 - abs(x) * 11) * (1 - phase);
    return d * wave;
}
float _LanternEvening, _LanternPower;

// Analytic elongated reflections of the nearest luminous storefronts on wet paving.
// The streak moves with the view vector. World-aligned rain ripples split its edges.
half3 QuayLightTrace(float3 p, float3 ray, float3 emitter, half3 light, float spread)
{
    float3 offset = emitter - p;
    float distanceSquared = max(.01, dot(offset, offset));
    float3 towards = offset * rsqrt(distanceSquared);
    float2 axis = normalize(towards.xz + float2(.0001, .0001));
    float transverse = dot(ray.xz, float2(-axis.y, axis.x));
    float concentric =
        transverse * transverse * spread + (ray.y - towards.y) * (ray.y - towards.y) * 3.6;
    float grazing = saturate(dot(ray.xz, axis));
    float ridge = rcp(1 + concentric * 14);
    return light * ((.27 * ridge + ridge * ridge) * grazing * rcp(1 + distanceSquared * .009));
}

half3 WetQuay(float3 w, float3 normalWS, float3 view, half3 diffuse)
{
    float front = smoothstep(.10, .88, _StraitWeather.x);
    float water = max(_LanternEvening, front);
    if (water < .01)
        return diffuse;
    float3 p = mul(_LanternToQuay, float4(w, 1)).xyz;
    float3 n = mul((float3x3)_LanternToQuay, normalWS);
    float stair = clamp((-7.50 - p.z) * .3, 0, 5.1);
    if (n.y < .78 || abs(p.y - stair) > .24 || p.z > 47 || p.z < -39)
        return diffuse;
    // The serving counter and its ceramic floor sit beneath a deep canopy.
    float2 under = min(p.xz - float2(15.68, 6.92), float2(24.42, 16.1) - p.xz);
    water *= 1 - smoothstep(-.13, .23, min(under.x, under.y));
    float2 uv = p.xz;
    float puddle = sin(.72 * uv.x + .48 * uv.y) * cos(1.08 * uv.y - .17 * uv.x) +
                   .29 * sin(uv.x * 2.48 + 1.59 * cos(uv.y * 1.7));
    float2 joints = abs(frac(uv * 1.83) - .5);
    float groove = smoothstep(.475, .499, max(joints.x, joints.y));
    float coverage = smoothstep(.61 - .89 * water, .93 - .83 * water, puddle + .085 * groove);
    float2 grid = uv * 1.08;
    float2 drop = frac(grid) - .5;
    float phase = frac(_Time.y * 1.35 + frac(dot(floor(grid), float2(.387, .611))));
    float d = length(drop);
    float ring = (d - phase * .46);
    float wave = sin(ring * 76) * saturate(1 - abs(ring) * 12) * (1 - phase);
    float2 slope =
        n.xz * .47 + drop * wave * .082 + float2(sin(uv.y * 48 + uv.x), cos(uv.x * 39)) * .004;
    slope +=
        front * (RainContact(uv * 1.64, _Time.y) + RainContact(uv * 2.89 + 1.61, _Time.y)) * .32;
    float3 ray =
        reflect(-mul((float3x3)_LanternToQuay, view), normalize(float3(slope.x, 1, slope.y)));
    float3 colour;
    if (p.z < -6)
    {
        colour = QuayLightTrace(p, ray, float3(-1.5, 8.8, -38.4), half3(.96, .44, .14), 18);
        colour += QuayLightTrace(p, ray, float3(10.9, 8.1, -36.8), half3(.29, .78, .95), 8);
        colour += QuayLightTrace(p, ray, float3(17.6, 4.5, -10.2), half3(.95, .51, .14), 14);
        colour += QuayLightTrace(p, ray, float3(10.8, 5, -14.8), half3(.91, .26, .095), 14);
    }
    else
    {
        colour = QuayLightTrace(p, ray, float3(19.8, 2.3, 12.7), half3(.92, .42, .12), 11);
        colour += QuayLightTrace(p, ray, float3(8, 3.9, 31.3), half3(.15, .48, .65), 6) *
                  (.38 + _LanternPower);
        colour += QuayLightTrace(p, ray, float3(-11, 2.5, 42.0), half3(.14, .75, .85), 26);
        colour += QuayLightTrace(p, ray, float3(17.8, 4.1, 6.8), half3(.76, .29, .13), 8);
    }
    float wet = water * saturate(.31 + .65 * coverage + wave * .77);
    float grazing = 1 - saturate(dot(normalWS, view));
    float fresnel = .09 + .91 * grazing * grazing * grazing;
    float exposed = 1 - smoothstep(.46, .70, ray.y);
    float3 sky = lerp(float3(.40, .55, .69), float3(.055, .103, .18), _LanternEvening);
    sky += _StraitWeather.z * float3(.42, .65, .89);
    float3 sheen = sky * (.33 + exposed * .67) * fresnel * wet;
    colour += QuayLightTrace(p, ray, float3(16.3, 2.93, 9.61), half3(1, .52, .20), 9);
    colour += QuayLightTrace(p, ray, float3(16.3, 2.93, 14.88), half3(1, .48, .22), 12);
    return diffuse * (1 - .24 * water - .36 * wet) + sheen + colour * (.046 * water + .61 * wet);
}
#endif
