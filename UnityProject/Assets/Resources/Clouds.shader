Shader "Orbit/Clouds"
{
    Properties
    {
        _Seed ("Seed", Float) = 4
        _Coverage ("Cloud coverage", Float) = 1
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent-20"
        }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma target 3.5
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Sidereal.hlsl"
            struct A
            {
                float4 p : POSITION;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float3 dir : TEXCOORD0;
                float3 world : TEXCOORD1;
            };
            float _Seed, _Coverage;
            V vert(A a)
            {
                V o;
                o.p = TransformObjectToHClip(a.p.xyz);
                o.dir = a.p.xyz;
                o.world = TransformObjectToWorld(a.p.xyz);
                return o;
            }
            float hash(float3 p)
            {
                return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453);
            }
            float noise(float3 p)
            {
                float3 a = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(hash(a), hash(a + float3(1, 0, 0)), f.x),
                                 lerp(hash(a + float3(0, 1, 0)), hash(a + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(hash(a + float3(0, 0, 1)), hash(a + float3(1, 0, 1)), f.x),
                                 lerp(hash(a + float3(0, 1, 1)), hash(a + 1), f.x), f.y),
                            f.z);
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.dir), p = n * 13 + float3(_Time.y * .006, 0, _Seed);
                float cloud = noise(p) * .55 + noise(p * 2.1) * .28 + noise(p * 4.3) * .12 + noise(p * 9) * .05;
                float range = length(TransformWorldToObject(_WorldSpaceCameraPos)) * 2;
                float space = smoothstep(1.0, 1.38, range);
                float3 vapour = Veils(n, 1.34, _Seed * .037 + _Time.y * .004, clamp(log2(range), 0., 4.));
                float3 cirrus = Veils(n, 3.8, _Seed * .059 - _Time.y * .003, clamp(1. + log2(range), 0., 5.));
                float breakup = (vapour.x - .5) * .54 + (cirrus.x - .5) * .25 + (vapour.z - .35) * .15;
                cloud += breakup * (.35 + .65 * space);
                float surface = smoothstep(.493, .693, cloud);
                float alpha = surface * .78 * _Coverage;
                float3 cameraLocal = TransformWorldToObject(_WorldSpaceCameraPos);
                float worldScale = length(UNITY_MATRIX_M[0].xyz);
                alpha *= smoothstep(2, 25, abs(length(cameraLocal) - .5) * worldScale);
                Light sun = GetMainLight();
                float sunlight = smoothstep(-.12, .46, dot(n, sun.direction));
                float3 tangentLight = sun.direction - n * dot(sun.direction, n);
                float3 windward = p + tangentLight * .24;
                float litLobe = noise(windward) * .55 + noise(windward * 2.1) * .28 +
                                noise(windward * 4.3) * .12 + noise(windward * 9) * .05;
                float depth = saturate((cloud - .48) * 3.8);
                float lighting = saturate(.63 - depth * .43 + (cloud - litLobe) * 4.2);
                float3 shadowColor = lerp(float3(.018, .03, .064), float3(.21, .28, .37), sunlight);
                float3 cloudLight = lerp(float3(.09, .12, .18), float3(1.05, .98, .85), sunlight);
                float3 color = lerp(shadowColor, cloudLight, lighting);
                float towards = saturate(dot(normalize(i.world - _WorldSpaceCameraPos), sun.direction));
                color += sunlight * pow(towards, 12) * (1 - depth) * float3(.57, .35, .16);
                float ridge = saturate(.45 + 1.81 * (vapour.y - .5) + .75 * (cirrus.y - .5));
                float scatter = pow(1 - saturate(abs(dot(n, normalize(_WorldSpaceCameraPos - i.world)))), 3.);
                float3 relief =
                    lerp(float3(.003, .009, .028), float3(.61, .81, 1.13), sunlight) * (.38 + ridge);
                relief += float3(.185, .38, 1.27) * scatter * (.24 + .73 * sunlight);
                return half4(lerp(color, relief, space), alpha * (1. - space * .24));
            }
            ENDHLSL
        }
    }
}
