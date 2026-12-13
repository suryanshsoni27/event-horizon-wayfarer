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
                float stepSize = (exit - entry) / 12;
                float airColumn = 0, aerosolColumn = 0, litAir = 0, litAerosol = 0;
                Light sun = GetMainLight();
                [unroll] for (int k = 0; k < 12; k++)
                {
                    float3 samplePos = camera + direction * (entry + (k + .5) * stepSize);
                    float h = max(0, length(samplePos) - _GroundRadius) / thickness;
                    float air = exp(-h * 4.4) * stepSize / thickness;
                    float aerosol = exp(-h * 13.5) * stepSize / thickness;
                    float cosZenith = dot(normalize(samplePos), sun.direction);
                    // At altitude the geometric horizon drops below the local tangent.
                    float horizonDip =
                        sqrt(saturate(1 - _GroundRadius * _GroundRadius / max(dot(samplePos, samplePos), 1)));
                    float daylight = smoothstep(-.085, .22, cosZenith + horizonDip);
                    airColumn += air;
                    aerosolColumn += aerosol;
                    litAir += air * daylight;
                    litAerosol += aerosol * daylight;
                }
                float mu = dot(direction, sun.direction);
                float rayleighPhase = .75 * (1 + mu * mu);
                float forwardPhase = .23 / pow(max(.09, 1.52 - 1.44 * mu), 1.25);
                float transmission = exp(-airColumn * 4.3 - aerosolColumn * 1.8);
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
                scatter += horizonTint * forwardPhase * min(litAerosol * 2.5, .60) * sun.color;
                // Only the unobstructed ray can see the star through the local atmosphere.
                float skyRay = step(-b + sqrt(disc) - .1, scene);
                float discEdge = max(fwidth(mu), .000016);
                float discLight = smoothstep(.999955 - discEdge, .999955 + discEdge, mu);
                scatter += float3(1, .83, .60) * skyRay * daylight * discLight * 4.8;
                return half4(scatter, alpha);
            }
            ENDHLSL
        }
    }
}
