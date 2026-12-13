TEXTURE2D(_PortPaving);
SAMPLER(sampler_PortPaving);

float PortRectangle(float2 p, float2 center, float2 extent)
{
    float2 q = abs(p - center) - extent;
    return max(q.x, q.y);
}

void PaintDawnport(float3 planetLocal, float broad, float grain, inout half3 albedo,
                   inout half smoothness)
{
    float facing = dot(planetLocal, _PortUp.xyz);
    if (_Dawnport < .5 || facing < _Radius * .99)
        return;

    float2 p = float2(dot(planetLocal, _PortRight.xyz), dot(planetLocal, _PortForward.xyz));
    p *= _Radius / facing;
    if (abs(p.x) > 63 || p.y < -56 || p.y > 146)
        return;

    float mainLane = PortRectangle(p, float2(0, 41), float2(4.85, 84));
    float crossLane = PortRectangle(p, float2(0, 28), float2(48, 4.0));
    float serviceLane = PortRectangle(p, float2(0, -20), float2(43, 3.95));
    float roadDistance = min(mainLane, min(crossLane, serviceLane));
    float plazaDistance = min(PortRectangle(p, float2(-16.0, 62.5), float2(16, 27.5)),
                              PortRectangle(p, float2(16.0, 71.5), float2(17, 15.5)));
    float forecourt = PortRectangle(p, float2(0, 48), float2(29, 12));
    float pad = length(p - float2(0, 116)) - 11;
    float pavedDistance = min(min(roadDistance - 5.2, pad), min(plazaDistance, forecourt));
    float paving = 1 - smoothstep(-.04, .25, pavedDistance + (grain - .5) * .13);
    if (paving <= 0)
        return;

    float asphalt = 1 - smoothstep(-.055, .085, roadDistance);
    float masonry = 1 - asphalt;
    float3 photo = SAMPLE_TEXTURE2D(_PortPaving, sampler_PortPaving, p / 3.0).rgb;
    float3 aggregate = photo * lerp(.78, 1.18, broad);
    float2 cell = abs(frac((p + float2(43.2, 28.7)) * float2(.74, .97)) - .5);
    float grooves = smoothstep(.457, .492, max(cell.x, cell.y));
    float3 footway = aggregate * float3(1.60, 1.49, 1.30) * (1 - grooves * .43);
    float3 surface = lerp(footway, aggregate * float3(.88, .97, 1.05), asphalt);

    float aa = clamp(max(length(ddx(p)), length(ddy(p))), .025, .35);
    float edge = 1 - smoothstep(.05 - aa * .3, .095 + aa * .2, abs(abs(p.x) - 4.52));
    float center = 1 - smoothstep(.045, .11 + aa, abs(p.x));
    center *= step(frac(p.y * .155), .43);
    float crossingDistance =
        min(min(abs(p.y - 76), abs(p.y - 91)), min(abs(p.y - 38), abs(p.y + 18)));
    float crossing = (1 - smoothstep(.88, .98 + aa, crossingDistance)) *
                     step(frac((p.x + 31.4) * 1.32), .57) * (1 - smoothstep(4.22, 4.32, abs(p.x)));
    float mainMask = step(-47, p.y) * step(p.y, 105);
    float curb = (1 - smoothstep(.07, .20 + aa, abs(roadDistance - .28))) * masonry;
    float ring = 1 - smoothstep(.075, .16 + aa, abs(pad + 1.13));
    float2 landing = p - float2(0, 116);
    float landingH =
        max((1 - smoothstep(.17, .22 + aa, abs(abs(landing.x) - 2.1))) * step(abs(landing.y), 2.8),
            (1 - smoothstep(.18, .24 + aa, abs(landing.y))) * step(abs(landing.x), 2.1));
    float wear = lerp(.57, .98, saturate(grain * 1.35));
    surface = lerp(surface, float3(.64, .48, .12), max(edge * .58, center) * mainMask * wear);
    surface =
        lerp(surface, float3(.69, .72, .65), max(max(crossing, ring), max(landingH, curb)) * wear);

    // Broad damp footprints and wheel-polished tracks catch light without making the road a mirror.
    float track = exp(-abs(abs(p.x) - 2.26) * 5) * asphalt * mainMask;
    float moisture = smoothstep(.56, .82, broad + (grain - .5) * .18) * asphalt;
    surface *= 1 - track * .17 - moisture * .15;
    albedo = lerp(albedo, surface, paving);
    smoothness = lerp(smoothness, .29 + track * .14 + moisture * .26, paving);
}
