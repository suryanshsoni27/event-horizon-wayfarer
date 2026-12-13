Shader "Orbit/BlackHoleDistant"
{
    Properties
    {
        _Inclination ("Disk inclination", Float) = .3
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent-30"
            "RenderType" = "Transparent"
        }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Accretion.hlsl"
            struct A
            {
                float4 p : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            float _Inclination, _ViewAzimuth;
            V vert(A i)
            {
                V o;
                o.p = TransformObjectToHClip(i.p.xyz);
                o.uv = i.uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float2 p = (i.uv - .5) * 18;
                float r = length(p);
                if (r > 8.8)
                    discard;
                // Angular LOD only: nearby views use the numerical Schwarzschild solver.
                float tilt = max(.14, abs(_Inclination));
                float diskR = length(float2(p.x, p.y / tilt));
                float phi = atan2(-p.y / tilt, p.x) + _ViewAzimuth;
                float projected = sqrt(saturate(1 - tilt * tilt));
                float side = sign(_Inclination);
                float apparentPixel = max(.004, length(fwidth(p)));
                float mip = clamp(log2(max(1., apparentPixel * 44.)), 0., 5.);
                float4 gas =
                    AccretionGas(max(3.0001, diskR), phi, -projected * p.x / max(1., diskR), tilt, mip);
                gas.a *= smoothstep(2.95, 3.15, diskR) * (1 - smoothstep(7.65, 8.1, diskR));
                float front = step(p.y * side, 0);
                float silhouette = 1 - smoothstep(2.565 - apparentPixel, 2.565 + apparentPixel, r);
                gas.a *= 1 - silhouette * (1 - front);
                float lensR = length(float2(p.x, p.y * 1.02));
                float angle = atan2(p.y, p.x);
                float rimWidth = max(.037, apparentPixel * .68);
                float photon = exp(-pow((r - 2.60) / rimWidth, 2)) * min(1., .10 / rimWidth);
                float backArc = exp(-pow((lensR - 3.03) / (.29 + tilt * .16), 2)) *
                                smoothstep(.05, 1.24, p.y * side) * projected;
                float4 ring = AccretionGas(4.5 + .38 * cos(angle * 2), angle + _ViewAzimuth,
                                           -projected * p.x / max(1., r), .55, mip + .4);
                float arc = (backArc * .86 + photon * .51);
                float3 premul = gas.rgb * gas.a + (1 - gas.a) * arc * ring.rgb;
                float alpha = saturate(gas.a + (1 - gas.a) * max(silhouette, arc));
                return half4(premul / max(.005, alpha), alpha);
            }
            ENDHLSL
        }
    }
}
