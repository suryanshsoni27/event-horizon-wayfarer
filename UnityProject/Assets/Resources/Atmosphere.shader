Shader "Orbit/Atmosphere"
{
    Properties
    {
        _PlanetCenter ("Center", Vector) = (0, 0, 0, 0)
        _GroundRadius ("Ground", Float) = 22
        _AtmosRadius ("Atmosphere", Float) = 30
        _Tint ("Scattering", Color) = (.15, .4, 1, 1)
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent-10"
        }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "TidePortSky.hlsl"
            struct A
            {
                float4 p : POSITION;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float3 world : TEXCOORD0;
            };
            float4 _PlanetCenter, _Tint;
            float _GroundRadius, _AtmosRadius;
            V vert(A a)
            {
                V o;
                o.world = TransformObjectToWorld(a.p.xyz);
                o.p = TransformWorldToHClip(o.world);
                return o;
            }
            float4 AirDensity(float3 local, float thickness, float3 sunlight)
            {
                float radialSquared = max(1, dot(local, local));
                float inverseRadius = rsqrt(radialSquared);
                float height = max(0, radialSquared * inverseRadius - _GroundRadius) / thickness;
                float2 density = exp(-height * float2(4.4, 13.5));
                float horizonDip = sqrt(saturate(1 - _GroundRadius * _GroundRadius / radialSquared));
                float daylight = smoothstep(-.085, .22, dot(local, sunlight) * inverseRadius + horizonDip);
                return float4(density, density * daylight);
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 camera = _WorldSpaceCameraPos - _PlanetCenter.xyz;
                bool inside = length(camera) < _AtmosRadius;
                if (inside == front)
                    discard;
                float3 direction = normalize(i.world - _WorldSpaceCameraPos);
                float b = dot(camera, direction), c = dot(camera, camera) - _AtmosRadius * _AtmosRadius,
                      disc = b * b - c;
                if (disc < 0)
                    discard;
                float entry = max(0, -b - sqrt(disc)), exit = -b + sqrt(disc);
                float2 uv = i.p.xy / _ScaledScreenParams.xy;
                float depth = SampleSceneDepth(uv);
                float eye = LinearEyeDepth(depth, _ZBufferParams);
                float3 forward = -UNITY_MATRIX_V[2].xyz;
                float scene = eye / max(.001, dot(direction, forward));
                exit = min(exit, scene);
                if (exit <= entry)
                    discard;
                float groundDisc = b * b - dot(camera, camera) + _GroundRadius * _GroundRadius;
                if (groundDisc > 0)
                {
                    float groundHit = -b - sqrt(groundDisc);
                    if (groundHit > entry)
                        exit = min(exit, groundHit);
                }
                if (exit <= entry)
                    discard;
                float thickness = max(0.1, _AtmosRadius - _GroundRadius);
                float skyRay = step(-b + sqrt(disc) - .1, scene);
                float coast = _TidePortUp.w * (inside ? 1 : 0) *
                              smoothstep(.91, .99, dot(normalize(camera), _TidePortUp.xyz)) *
                              (1 - smoothstep(.035, .22, (length(camera) - _GroundRadius) / _GroundRadius));
                // The native hills can rise out of the scaled atmosphere shell. Opaque depth
                // still wins over the sky plate when that happens on the neighboring headland.
                float localGround = coast * (1 - smoothstep(1250, 2000, scene));
                skyRay *= 1 - localGround;
                if (localGround > .99 && scene < 4)
                    discard;
                Light sun = GetMainLight();
                float4 column = 0;
                float path = exit - entry;
                [branch] if (localGround > .99 && scene < 180)
                {
                    // Local air changes slowly over a street. Two midpoint samples suffice.
                    column = AirDensity(camera + direction * (entry + .25 * path), thickness, sun.direction) +
                             AirDensity(camera + direction * (entry + .75 * path), thickness, sun.direction);
                    column *= .5 * path / thickness;
                }
                else
                {
                    float stepSize = path / 12;
                    [unroll] for (int k = 0; k < 12; k++) column += AirDensity(
                        camera + direction * (entry + (k + .5) * stepSize), thickness, sun.direction);
                    column *= stepSize / thickness;
                }
                float airColumn = column.x, aerosolColumn = column.y;
                float litAir = column.z, litAerosol = column.w;
                float mu = dot(direction, sun.direction);
                float rayleighPhase = .75 * (1 + mu * mu);
                float forwardPhase = .23 / pow(max(.09, 1.52 - 1.44 * mu), 1.25);
                float extinction = airColumn * 4.3 + aerosolColumn * 1.8;
                // At port scale use a meteorological viewing distance for surface haze. The
                // orbital column is deliberately compressed to read from space; applying its
                // scale to a 500 m hillside hid its rock, its slopes and the foot of the ridge.
                float seaMist = lerp(.00145, .00032, saturate(_TidePortSun.w));
                float portExtinction = min(extinction, scene * seaMist);
                float transmission = exp(-lerp(extinction, portExtinction, coast * (1 - skyRay)));
                float alpha = 1 - transmission;
                float daylight = litAir / max(.0001, airColumn);
                float sunHeight = dot(normalize(camera), sun.direction);
                float twilight = (1 - smoothstep(.0, .34, abs(sunHeight))) * smoothstep(-.18, .04, sunHeight);
                float horizon = 1 - smoothstep(.04, .75, abs(dot(normalize(camera), direction)));
                float3 skyTint = _Tint.rgb * float3(.79, 1.05, 1.35);
                float3 scatter = skyTint * (.033 + daylight * (.72 + rayleighPhase * .42));
                float3 horizonTint = lerp(float3(.69, .77, .81), float3(1.0, .52, .27), twilight * .77);
                scatter = lerp(scatter, horizonTint * (.12 + daylight * .82),
                               saturate((1 - transmission) * horizon * .72));
                scatter +=
                    horizonTint * forwardPhase * min(litAerosol * 2.5, .60) * sun.color * lerp(1, .33, coast);
                // Only the unobstructed ray can see the star through the local atmosphere.
                if (skyRay * coast > .001)
                {
                    float height = dot(direction, normalize(camera));
                    float daylightPlate = smoothstep(-.095, .055, height) * smoothstep(-.10, .05, sunHeight) *
                                          (1 - smoothstep(.22, .78, sunHeight)) * coast;
                    daylightPlate = max(daylightPlate, _LanternEvening * coast);
                    scatter = lerp(scatter, TideDaylight(direction, 0) * 1.35,
                                   daylightPlate * lerp(.69 + .31 * _TidePortSun.w, 1,
                                                        max(_LanternEvening, _StraitWeather.x)));
                }
                float discEdge = max(fwidth(mu), .000016);
                float discLight = smoothstep(.999955 - discEdge, .999955 + discEdge, mu);
                scatter += float3(1, .83, .60) * skyRay * daylight * discLight * 4.8 *
                           (1 - max(_LanternEvening, _StraitWeather.x) * coast);
                // Limb optical depth depends on the closest approach along this
                // viewing ray. Thin the old opaque orbital veil over the visible land.
                float orbital = smoothstep(1.07, 1.43, length(camera) / _GroundRadius);
                float3 limb = camera + direction * max(0., -b);
                float tangentHeight = length(limb) / _GroundRadius - 1;
                float airLight = smoothstep(-.38, .57, dot(normalize(limb + 1e-5), sun.direction));
                float warm = saturate((_Tint.r - _Tint.b) * 6.);
                float3 high = lerp(float3(.064, .218, 1.43), float3(1.28, .27, .058), warm);
                float3 rim = lerp(float3(.22, .72, 1.54), float3(1.64, .65, .13), warm);
                float rimLine = exp(-abs(tangentHeight - .004) * 123.);
                float veil = exp(-abs(tangentHeight) * 27.);
                float skyGlow = saturate((rimLine + .64 * veil) * (.28 + .82 * airLight));
                float3 haze = high * (.052 + .22 * airLight) + rim * veil * (.14 + .67 * airLight);
                haze += float3(1.48, 1.08, .97) * rimLine * airLight * airLight;
                float opacity = max(alpha * .083, skyGlow * (.27 + .73 * airLight));
                float sunset = smoothstep(.14, .81, mu) * smoothstep(.12, .76, airLight);
                haze += float3(.26, .078, .72) * veil * sunset;
                haze += float3(.036, .095, .35) * sqrt(veil) * airLight;
                scatter = lerp(scatter, haze, orbital);
                alpha = lerp(alpha, opacity, orbital);
                return half4(scatter, alpha);
            }
            ENDHLSL
        }
    }
}
