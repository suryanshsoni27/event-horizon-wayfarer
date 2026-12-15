// Four-way dual quaternion blend, with sign correction for the two equivalent
// quaternion representations. The body and armor share the same rest coordinates.
float4 _JointReal[38];
float4 _JointDual[38];
float4 _Effort[9];
float4 _BodyLoad;

float3 MoveAxis(float4 q, float3 v)
{
    return v + 2 * cross(q.xyz, cross(q.xyz, v) + q.w * v);
}

float4 MusclePose(inout A a)
{
    uint4 bone = (uint4)round(a.ids * 255.);
    float4 q = _JointReal[bone.x];
    float4 d = _JointDual[bone.x];
    // The plate tips and keratin talons have one rigid influence.
    if (a.weights.x < .999)
    {
        float4 reference = q;
        q *= a.weights.x;
        d *= a.weights.x;
        [unroll] for (uint i = 1; i < 4; ++i)
        {
            float4 current = _JointReal[bone[i]];
            float w = dot(reference,current) < 0 ? -a.weights[i] : a.weights[i];
            q += w * current;
            d += w * _JointDual[bone[i]];
        }
        float inverseLength = rsqrt(max(1e-8,dot(q,q)));
        q *= inverseLength;
        d *= inverseLength;
    }
    // The three painted signed distances describe contraction of the flexors,
    // elbow extension and pad compression. Joints can load independently.
    float3 stress = _Effort[(uint)round(a.offset.x)].xyz;
    a.p += a.n * dot(stress,a.offset.yzw);
    float torso = dot(a.weights,1 - saturate((float4)bone));
    float chest = torso * exp(-3.85 * (a.p.z-.14)*(a.p.z-.14));
    a.p.xy *= 1 + chest * (float2(.046,.071)*_BodyLoad.x + float2(.063,.038)*_BodyLoad.y);
    // Anchor the base of each lock. Its painted tip follows the turn of
    // the load-bearing joint, including in shadow and depth passes.
    if (a.uv.w>0)
    {
        float lag=a.uv.w;
        float wave=sin(4.93*_BodyLoad.z + a.p.z*9.1 + a.p.x*4.3);
        float flow=sin(2.41*_BodyLoad.z + a.p.y*5.71 + a.p.x*3.);
        float3 drift=float3(.022*flow,.017*wave,-.057*_BodyLoad.w+.032*wave);
        drift.y+=.043*_BodyLoad.y;
        a.p+=lag*drift;
        a.n=normalize(a.n+float3(0,dot(a.n,drift)*lag,0));
    }
    float3 offset = 2 * (q.w * d.xyz - d.w * q.xyz + cross(q.xyz,d.xyz));
    a.p = MoveAxis(q,a.p) + offset;
    a.n = MoveAxis(q,a.n);
    return q;
}
