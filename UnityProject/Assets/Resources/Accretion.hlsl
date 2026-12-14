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
    // Differential shear rolls short luminous filaments through the disk. Angular
    // harmonics keep the pattern continuous across the atan2 seam.
    float winding = log(max(1., r / 3.0));
    float arc = azimuth * 3.0 + winding * 18. - _DiskClock * .42 + _DiskSeed * 6.2831853;
    float knot = pow(saturate(.50 + .50 * sin(arc + gas.b * 1.36)), 5.);
    float eddy = sin(8. * azimuth + 31. * winding - _DiskClock * .77 + .81 * cos(arc));
    float braid = sin(103. * winding + 2. * eddy + 2.6 * gas.g);
    float resolved = 1. - smoothstep(.95, 3.45, lod);
    float striae = smoothstep(.25, .78, gas.g);
    float lumps = smoothstep(.20, .78, gas.r);
    lumps = saturate(lumps * (.83 + .34 * knot) + .06 * eddy * resolved);
    striae = saturate(striae + (.215 * braid + .092 * eddy) * resolved);
    float taper = smoothstep(3.0, 3.32, r) * (1 - smoothstep(6.25, 8.0, r));
    float orbitalSpeed = sqrt(.5 / max(1.01, r - 1.0));
    float doppler = sqrt(1 - 1 / r) * sqrt(1 - orbitalSpeed * orbitalSpeed) /
                    max(.35, 1 + orbitalSpeed * lineOfSight);
    float temperature = pow(radiusFraction, .75) * pow(max(.0001, 1 - sqrt(radiusFraction)), .25);
    float observed = temperature * doppler * (.9 + .19 * lumps + .13 * striae);
    float3 heat =
        lerp(float3(1.28, .062, .006), float3(1.78, .36, .046), smoothstep(.13, .38, observed));
    heat = lerp(heat, float3(2.44, 1.18, .205), smoothstep(.29, .49, observed));
    heat = lerp(heat, float3(2.71, 2.41, 1.82), smoothstep(.48, .65, observed));
    float optical = taper * (.46 + 1.15 * lumps) / max(.32, abs(viewHeight));
    float alpha = 1 - exp(-optical * 1.42);
    float power = pow(doppler, 3) * (.46 + 2.08 * lumps + .89 * striae) * pow(radiusFraction, 1.15);
    // Compress the hottest zone before the final filmic display transform.
    // Ray integration and the impact parameter remain in Schwarzschild.shader.
    float inner = smoothstep(3.06, 3.54, r) * (1 - smoothstep(3.54, 5.57, r));
    float flare = knot * inner * max(0., eddy);
    float3 radiance = heat * power * (.79 + .17 * striae + .31 * flare);
    radiance += float3(.25, .095, .025) * inner * (.15 + .77 * striae);
    float wisps = pow(saturate(.48 + .52 * sin(winding * 164. + eddy * 1.7 + 5. * gas.g)), 6.);
    radiance += resolved * float3(1.75, .46, .059) * wisps * (.31 + lumps) * (.46 + inner);
    radiance /= 1. + max(0., radiance - 2.5) * .095;
    return float4(radiance, alpha);
}
#endif
