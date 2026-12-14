Shader "Orbit/Nivalis ice bands"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+35"
        }
        Pass
        {
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct V
            {
                float4 p : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 world : TEXCOORD1;
            };
            V vert(float4 local : POSITION)
            {
                V o;
                o.local = local.xyz;
                o.world = TransformObjectToWorld(local.xyz);
                o.p = TransformWorldToHClip(o.world);
                return o;
            }
            float gap(float r, float centre, float halfSize, float aa)
            {
                return smoothstep(halfSize - aa, halfSize + aa, abs(r - centre));
            }
            half4 frag(V i) : SV_Target
            {
                float r = length(i.local.xz);
                float aa = clamp(fwidth(r), .0006, .028);
                float3 sun = TransformWorldToObjectDir(GetMainLight().direction);
                float3 eye = TransformWorldToObjectDir(GetWorldSpaceNormalizeViewDir(i.world));
                // The planet occults the part of the disk opposite the light.
                float chord = dot(sun, i.local);
                float penumbra = smoothstep(.93, 1.057, length(i.local - sun * min(0., chord)));
                float coarse = .61 + .16 * sin(r * 66.) + .11 * cos(r * 113.) + .087 * sin(217. * r);
                float fine = sin(591. * r + sin(91. * r) * 2.) * .16 + .11 * cos(r * 1187.);
                float structure = coarse + fine * (1. - smoothstep(.001, .011, aa));
                float body = smoothstep(1.236, 1.39, r) * (1. - smoothstep(2.19, 2.37, r));
                float groups = gap(r, 1.78, .052, aa) * gap(r, 1.974, .009, aa) * gap(r, 1.453, .016, aa);
                float tau = max(.0, structure) * groups * body;
                float opacity = (1 - exp(-tau * .82 / max(.19, abs(eye.y)))) *
                                smoothstep(.003, .054, length(i.world - _WorldSpaceCameraPos) * .001);
                float forward = pow(saturate(dot(-eye, sun)), 6.);
                float3 salt = lerp(float3(.33, .32, .42), float3(1.18, .91, .59), saturate(structure * .83));
                float3 radiance = salt * (.54 + structure * .32 + forward) * lerp(.073, 1., penumbra);
                return half4(radiance, opacity);
            }
            ENDHLSL
        }
    }
}
