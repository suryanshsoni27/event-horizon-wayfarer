#ifndef WAYFARER_ACCRETION
#define WAYFARER_ACCRETION
TEXTURE2D(_WayfarerAccretion);
SAMPLER(sampler_WayfarerAccretion);
float _DiskClock, _DiskSeed;

// r is in Schwarzschild radii. The seed changes the gas pattern, not the orbital geometry.
float4 AccretionGas(float r, float azimuth, float lineOfSight, float viewHeight, float lod)
{
    float distanceFromInner = saturate((r - 3.0) / 5.0);
    float radiusFraction = 3.0 / max(r, 3.0);
    float orbital = pow(radiusFraction, 1.5);
    // Cross-fade advected fields at staggered phases so shear stays bounded on long voyages.
    float t = _DiskClock * .032 + _DiskSeed;
    float phaseA = frac(t), phaseB = frac(t + .5);
    float2 uv = float2(azimuth / 6.2831853 + _DiskSeed + .29 * distanceFromInner,
                       distanceFromInner * .89 + .055);
    float3 first = SAMPLE_TEXTURE2D_LOD(_WayfarerAccretion, sampler_WayfarerAccretion,
                                        uv - float2(phaseA * orbital * 1.85, 0), lod)
                       .rgb;
    float3 second = SAMPLE_TEXTURE2D_LOD(_WayfarerAccretion, sampler_WayfarerAccretion,
                                         uv + float2(.389 - phaseB * orbital * 1.85, 0), lod)
                        .rgb;
    float3 gas = lerp(first, second, abs(phaseA * 2 - 1));
    float striae = smoothstep(.25, .78, gas.g);
    float lumps = smoothstep(.20, .78, gas.r);
    float taper = smoothstep(3.0, 3.32, r) * (1 - smoothstep(6.25, 8.0, r));
    float orbitalSpeed = sqrt(.5 / max(1.01, r - 1.0));
    float doppler = sqrt(1 - 1 / r) * sqrt(1 - orbitalSpeed * orbitalSpeed) /
                    max(.35, 1 + orbitalSpeed * lineOfSight);
    float temperature = pow(radiusFraction, .75) * pow(max(.0001, 1 - sqrt(radiusFraction)), .25);
    float observed = temperature * doppler * (.9 + .19 * lumps + .13 * striae);
    float3 heat =
        lerp(float3(.90, .10, .018), float3(1.52, .52, .115), smoothstep(.13, .38, observed));
    heat = lerp(heat, float3(2.20, 1.53, .72), smoothstep(.29, .49, observed));
    heat = lerp(heat, float3(2.55, 2.40, 2.08), smoothstep(.48, .65, observed));
    float optical = taper * (.46 + 1.15 * lumps) / max(.32, abs(viewHeight));
    float alpha = 1 - exp(-optical * 1.42);
    float power = pow(doppler, 3) * (.46 + 2.08 * lumps + .89 * striae) * pow(radiusFraction, 1.15);
    return float4(heat * power, alpha);
}
#endif
