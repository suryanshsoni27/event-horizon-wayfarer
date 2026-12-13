// This watershed is registered to Pelagos' native tangent chart. The channels store rock
// exposure, damp hollows and two tangent-space relief slopes measured against the drainage.
TEXTURE2D(_PortHeadland);
SAMPLER(sampler_PortHeadland);

void PaintDawnportHeadland(float3 planet, float elevation, float distanceToEye, float3 photograph,
                           inout half3 albedo, inout float3 normal, inout half smoothness,
                           inout half occlusion)
{
    if (_Dawnport < .5 || distanceToEye > 4200)
        return;
    float facing = dot(planet, _PortUp.xyz);
    if (facing < _Radius * .93)
        return;
    float2 chart =
        float2(dot(planet, _PortRight.xyz), dot(planet, _PortForward.xyz)) * (_Radius / facing);
    float2 uv = (chart - float2(-550, -900)) / float2(2050, 1800);
    float edge = min(min(uv.x, uv.y), min(1 - uv.x, 1 - uv.y));
    float patchWeight = smoothstep(.008, .09, edge) * smoothstep(9, 56, elevation) *
                        smoothstep(92, 228, length(chart - float2(0, 56))) *
                        (1 - smoothstep(2500, 4200, distanceToEye));
    if (patchWeight <= .001)
        return;
    float4 watershed = SAMPLE_TEXTURE2D(_PortHeadland, sampler_PortHeadland, uv);
    float3 cap = SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex,
                                  chart * float2(.031, .045) + chart.yx * float2(.011, -.009))
                     .rgb;
    float salt = saturate(dot(cap, float3(.29, .56, .15)) * 3.1);
    float exposure = watershed.r + (salt - .36) * .57;
    float facets = smoothstep(.51, .86, exposure);
    float beds = smoothstep(.31, .78, exposure);
    float stain = saturate(watershed.g * 1.48);
    float luma = dot(photograph, float3(.29, .56, .15));
    // Exposed sediment grades from blue-grey shales to pale weathered ledges. Moss and
    // moisture darken the narrow tributaries where cells drain into each other.
    float3 rock = lerp(float3(.068, .093, .088), float3(.265, .254, .190), facets) *
                  clamp(.57 + 2.15 * luma + .33 * salt, .56, 1.32);
    float3 moss = lerp(albedo, float3(.038, .078, .049) * (.65 + luma), .47 + .37 * stain);
    float3 geology = lerp(moss, rock, beds * (1 - .63 * stain)) * (1 - .23 * stain);
    albedo = lerp(albedo, geology, patchWeight * .91);
    float2 gradient = (watershed.ba * 2 - 1) * .76;
    float3 fall = _PortRight.xyz * gradient.x + _PortForward.xyz * gradient.y;
    normal = normalize(normal - (fall - normal * dot(normal, fall)) * patchWeight);
    smoothness = lerp(smoothness, lerp(.23, .38, stain), patchWeight * .59);
    occlusion *= 1 - patchWeight * (.18 * stain + .09 * (1 - facets));
}
