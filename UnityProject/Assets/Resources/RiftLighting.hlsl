#ifndef RIFT_LIGHTING_INCLUDED
#define RIFT_LIGHTING_INCLUDED
TEXTURE2D(_CanopyMap);
SAMPLER(sampler_CanopyMap);

float3 BasinSun(float biome)
{
    return normalize(biome<.5?float3(-.469,.473,.785):biome<1.5?float3(-.661,.434,.614):float3(-.71,.621,.361));
}
float2 ThroughCrown(float3 p)
{
    float3 sun=BasinSun(0);
    return (p.xz-p.y*sun.xz/sun.y)*(1./96.)+.5;
}
float Dapple(float3 p)
{
    float2 q=ThroughCrown(p);
    float2 flex=sin(p.zx*1.6+p.y+_Time.y*1.1);
    float shade=SAMPLE_TEXTURE2D_LOD(_CanopyMap,sampler_CanopyMap,q+.0019*flex,1.3).r;
    return lerp(1.-smoothstep(.06,.77,shade),1.,smoothstep(8.,20.,p.y));
}
#endif
