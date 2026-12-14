#ifndef WAYFARER_SIDEREAL
#define WAYFARER_SIDEREAL
TEXTURE2D(_SiderealFlow);
SAMPLER(sampler_SiderealFlow);

// Blend overlapping projections in body coordinates. There is no longitude seam or
// collapsing polar cap. Explicit mip levels are safe inside the curved ray integration.
float3 Veils(float3 unit, float scale, float phase, float mip)
{
    float3 w = unit * unit;
    w *= w;
    w /= max(dot(w, float3(1, 1, 1)), .00001);
    float3 q = unit * scale + float3(.121, .541, .031) * phase;
    return w.x * SAMPLE_TEXTURE2D_LOD(_SiderealFlow, sampler_SiderealFlow, q.yz, mip).rgb +
           w.y * SAMPLE_TEXTURE2D_LOD(_SiderealFlow, sampler_SiderealFlow, q.zx, mip).rgb +
           w.z * SAMPLE_TEXTURE2D_LOD(_SiderealFlow, sampler_SiderealFlow, q.xy, mip).rgb;
}
#endif
