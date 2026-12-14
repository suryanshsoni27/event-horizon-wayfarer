Shader "Orbit/Schwarzschild"
{
    Properties
    {
        _Steps ("Ray budget", Float) = 220
        _StepScale ("Affine step scale", Float) = 0.045
        _Rs ("Schwarzschild radius", Float) = 1
        _RayEnabled ("Trace nearby hole", Float) = 1
        _HoleCenter ("Hole center", Vector) = (0, 0, 0, 0)
        _CaptureMatterDepth ("Illustrative capture foreground", Float) = 0
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background-100"
            "RenderType" = "Opaque"
        }
        Pass
        {
            ZWrite On
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Accretion.hlsl"
            #include "Sidereal.hlsl"
            struct A
            {
                float4 positionOS : POSITION;
            };
            struct V
            {
                float4 positionCS : SV_POSITION;
                float3 sight : TEXCOORD0;
            };
            struct O
            {
                half4 color : SV_Target;
                float depth : SV_Depth;
            };
            float _Steps, _StepScale, _Rs, _RayEnabled, _CaptureMatterDepth;
            float4 _HoleCenter;
            V vert(A i)
            {
                V o;
                // The ray quad is exactly one metre in front of the lens.
                // Subtracting two world positions here loses subpixel precision
                // when an observatory camera is many kilometres from the origin.
                o.sight = mul((float3x3)UNITY_MATRIX_M, i.positionOS.xyz) - UNITY_MATRIX_V[2].xyz;
                o.positionCS = mul(UNITY_MATRIX_P, float4(mul((float3x3)UNITY_MATRIX_V, o.sight), 1));
                return o;
            }
            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }
            float h3(float3 p)
            {
                p = frac(p * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }
            float n3(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(h3(i), h3(i + float3(1, 0, 0)), f.x),
                                 lerp(h3(i + float3(0, 1, 0)), h3(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(h3(i + float3(0, 0, 1)), h3(i + float3(1, 0, 1)), f.x),
                                 lerp(h3(i + float3(0, 1, 1)), h3(i + 1), f.x), f.y),
                            f.z);
            }
            float fbm(float3 p)
            {
                return n3(p) * .57 + n3(p * 2.03 + 7) * .28 + n3(p * 4.11 + 19) * .15;
            }

            float3 starSpiral(float3 d, float3 axis, float radius)
            {
                float face = dot(axis, d);
                if (face < .84)
                    return 0;
                float3 right = normalize(cross(axis, float3(0, 1, 0)));
                float2 plane = float2(dot(right, d), dot(cross(right, axis), d) * 1.63) / (face * radius);
                float r = length(plane);
                if (r > 1.35)
                    return 0;
                float3 veins = SAMPLE_TEXTURE2D_LOD(_SiderealFlow, sampler_SiderealFlow, plane * .69, 1).rgb;
                float angle = atan2(plane.y, plane.x + .000001) + 2.02 * log(r + .089);
                float3 knots =
                    SAMPLE_TEXTURE2D_LOD(_SiderealFlow, sampler_SiderealFlow, plane * 2.18 + .142, 0).rgb;
                float phase = 2 * angle + veins.x * 2 + (knots.x - .5) * .88;
                float arms = pow(saturate(.5 + .5 * cos(phase)), 3);
                float ribbon = pow(saturate(.5 + .5 * cos(phase * 2 - .78)), 3) * .31;
                float sparks = smoothstep(.54, .84, veins.y * .38 + knots.y * .72);
                float3 cool = lerp(float3(.095, .22, 1.1), float3(1., .106, .37), saturate(veins.z * 1.26));
                float3 warm = float3(1.27, .42, .193);
                float3 nebula = lerp(warm, cool, smoothstep(.08, .58, r));
                float dust = smoothstep(.18, .51, veins.x * .76 + knots.z * .45);
                float3 disk = (.105 + arms + .45 * ribbon) * nebula * (.23 + veins.x * veins.x + sparks * 2.8) *
                              exp(-r * 2.37) * (.21 + dust);
                float3 core = float3(5.2, 2.1, .91) * exp(-r * 17) + float3(.42, .089, .045) * exp(-r * 4.1);
                return (disk * 1.62 + core) * (1 - smoothstep(.77, 1.35, r));
            }

            float3 sky(float3 d)
            {
                d = normalize(d);
                float lod = clamp(log2(1050. / _ScaledScreenParams.y), 0., 2.);
                float3 curl = Veils(d, .54, 4.87, lod);
                float3 filaments = Veils(d, 1.42, 9.13, lod + .5);
                float w =
                    dot(d, normalize(float3(.23, 1, .31))) + .37 * (curl.x - .5) + .075 * (filaments.x - .5);
                float band = exp(-abs(w) * 8.1);
                float2 uv = float2(atan2(d.z, d.x) / 6.2831853 + .5, asin(clamp(d.y, -1, 1)) / 3.14159265 + .5);
                float knots = saturate(.52 + .45 * sin(dot(d, float3(7, -2, 4)) + curl.r * 3.1) +
                                       .37 * (filaments.x - .5));
                float cavities = smoothstep(.26, .61, curl.r * .55 + filaments.r * .45);
                float ridge = pow(saturate(curl.b * .68 + filaments.b * .55), 2.);
                float3 dust =
                    lerp(float3(.021, .066, .52), float3(.38, .04, .37), smoothstep(.35, .75, curl.g));
                dust += ridge * lerp(float3(.21, .37, .92), float3(1.08, .08, .21), knots);
                float3 c =
                    float3(.0015, .0029, .009) + dust * (.068 + .75 * knots) * band * (.08 + 1.23 * cavities);
                c += float3(.017, .058, .12) * exp(-3.3 * abs(w)) * (1. - knots) * curl.r;
                [unroll] for (int l = 0; l < 3; l++)
                {
                    // Positions are fixed to the sky, not the camera. Keep a minimum
                    // footprint on 720p screens without brightening the whole star field.
                    float density = l == 0 ? 348 : l == 1 ? 852 : 1540;
                    float2 grid = uv * float2(density, density * .5);
                    float2 cell = floor(grid);
                    float h = h3(float3(cell, 7 + l * 17));
                    float2 f = frac(grid) - .16 - .68 * float2(h3(float3(cell, 71)), h3(float3(cell, 106)));
                    float rr = dot(f, f);
                    float footprint = clamp(density * .142 / _ScaledScreenParams.y, .042, .18);
                    float starCore = exp(-rr / (footprint * footprint));
                    float halo = exp(-rr / (footprint * footprint * 8));
                    float intensity = l == 0 ? 2.25 : l == 1 ? .53 : .17;
                    float star = step(.974 - .049 * band, h) * (starCore + .054 * halo);
                    c +=
                        star * intensity * lerp(float3(.42, .69, 1), float3(1, .81, .54), h3(float3(cell, 34)));
                }
                c += starSpiral(d, normalize(float3(-.7, .4, .6)), .196);
                c += starSpiral(d, normalize(float3(.75, .21, -.6)), .115);
                return c;
            }
            // Spatial Schwarzschild null geodesic in affine parameter:
            // r'' vector = -(3/2) Rs L² r / |r|^5, L = r cross r'.
            // Equivalent to u''(phi)+u = (3/2) Rs u². No Newtonian light-force approximation.
            float3 acceleration(float3 p, float L2)
            {
                float r2 = dot(p, p);
                return -1.5 * _Rs * L2 * p / (r2 * r2 * sqrt(r2));
            }
            O frag(V i)
            {
                O o;
                float3 start = _WorldSpaceCameraPos - _HoleCenter.xyz, p = start, d = normalize(i.sight);
                float r0 = max(length(p), _Rs * 1.01);
                float3 radial = p / r0;
                if (_RayEnabled < .5)
                {
                    o.color = half4(sky(d), 1);
            #if UNITY_REVERSED_Z
                    o.depth = 0;
            #else
                    o.depth = 1;
            #endif
                    return o;
                }
                float radialV = dot(d, radial);
                // Static-observer tetrad at finite camera radius, with conserved energy E=1.
                float3 v = radialV * radial + (d - radialV * radial) / sqrt(1 - _Rs / r0);
                float3 L = cross(p, v);
                float L2 = dot(L, L);
                float3 color = 0;
                float transmittance = 1;
                float diskLod = clamp(log2(max(1., r0 * 90. / (_Rs * _ScaledScreenParams.y))), 0., 4.);
                float3 hit = 0;
                bool surface = false, finished = false, capturedRay = false;
                [loop] for (int j = 0; j < 320; j++)
                {
                    if (j >= (int)_Steps)
                        break;
                    float r = length(p);
                    if (r < _Rs * 1.002)
                    {
                        capturedRay = true;
                        finished = true;
                        surface = true;
                        if (transmittance > .97)
                            hit = normalize(start) * 2.3 * _Rs;
                        break;
                    }
                    if (r > r0 + 12 * _Rs && dot(p, v) > 0)
                    {
                        color += sky(v) * transmittance;
                        finished = true;
                        break;
                    }
                    float h = clamp(r * _StepScale, .025 * _Rs, 2.4 * _Rs);
                    float3 old = p;
                    float3 a = acceleration(p, L2);
                    p += v * h + .5 * a * h * h;
                    v += .5 * (a + acceleration(p, L2)) * h;
                    if (old.y * p.y < 0)
                    {
                        float t = old.y / (old.y - p.y);
                        float3 q = lerp(old, p, t);
                        float rr = length(q.xz);
                        if (rr >= 3 * _Rs && rr <= 8 * _Rs)
                        {
                            float3 direction = normalize(v);
                            float3 tangent = float3(-q.z, 0, q.x) / rr;
                            float4 gas = AccretionGas(rr / _Rs, atan2(q.z, q.x), dot(tangent, direction),
                                                      direction.y, diskLod);
                            if (!surface && gas.a > .025)
                            {
                                hit = q;
                                surface = true;
                            }
                            color += transmittance * gas.rgb * gas.a;
                            transmittance *= 1 - gas.a;
                            if (transmittance < .035)
                            {
                                finished = true;
                                break;
                            }
                        }
                    }
                }
                // Finite ray budget is a quality limitation; unresolved near-critical rays are dark.
                if (!finished)
                {
                    capturedRay = true;
                    surface = true;
                    if (transmittance > .97)
                        hit = normalize(start) * 2.3 * _Rs;
                }
                // Direct and secondary images retain their solved depth. A narrow
                // corona collects stray light at the critical impact parameter.
                float critical = abs(sqrt(L2) / max(_Rs, .0001) - 2.598076);
                float gleam = exp(-critical * 35.) * .55 + exp(-critical * 7.) * .088;
                color += float3(1.85, .57, .086) * gleam * step(radialV, 0.) * transmittance;
                o.color = half4(color, 1);
            #if UNITY_REVERSED_Z
                o.depth = 0;
            #else
                o.depth = 1;
            #endif
                if (_CaptureMatterDepth > .5 && capturedRay)
                {
                    float b = dot(start, d), disc = b * b - dot(start, start) + _Rs * _Rs;
                    if (disc > 0)
                    {
                        float nearHit = -b - sqrt(disc);
                        surface = nearHit > 0;
                        hit = start + d * nearHit;
                    }
                    else
                        surface = false;
                }
                if (surface)
                {
                    float4 clip = TransformWorldToHClip(hit + _HoleCenter.xyz);
                    o.depth = clip.z / clip.w;
                }
                return o;
            }
            ENDHLSL
        }
    }
}
