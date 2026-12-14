Shader "Orbit/RiftMineral"
{
    Properties
    {
        _Rock ("Strata", 2D) = "white" {}
        _Breakup ("Basalt", 2D) = "white" {}
        _Vein ("Core", Color) = (1, .13, .033, 1)
        _Atmosphere ("Horizon", Color) = (.5, .21, .15, 1)
        _Stone ("Stone", Color) = (.2, .1, .1, 1)
        _Zenith ("Zenith", Color) = (.1, .1, .1, 1)
        _Field ("Region", Float) = 0
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }
        Pass
        {
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Pixel
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Rock);
            SAMPLER(sampler_Rock);
            TEXTURE2D(_Breakup);
            SAMPLER(sampler_Breakup);
            CBUFFER_START(UnityPerMaterial)
                float4 _Vein, _Atmosphere, _Stone, _Zenith;
                float _Field;
            CBUFFER_END
            struct A
            {
                float3 p : POSITION;
                float3 n : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct V
            {
                float4 clip : SV_POSITION;
                float3 p : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 n : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };
            V Vert(A a)
            {
                V o;
                o.world = TransformObjectToWorld(a.p);
                o.clip = TransformWorldToHClip(o.world);
                o.p = a.p;
                o.n = a.n;
                o.uv = a.uv;
                return o;
            }
            float hash(float2 p)
            {
                float3 z = frac(p.xyx * float3(.1031, .11369, .13787));
                z += dot(z, z.yzx + 19.19);
                return frac((z.x + z.y) * z.z);
            }
            float lattice(float2 p)
            {
                float2 i = floor(p), s = frac(p);
                s = s * s * (3. - 2. * s);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), s.x),
                            lerp(hash(i + float2(0, 1)), hash(i + 1), s.x), s.y);
            }
            half3 clouds(float3 d)
            {
                float2 uv = d.xz / (max(.06, d.y) + .15) * 1.2 + _Time.y * float2(.003, .007);
                float f = .54 * lattice(uv) + .26 * lattice(uv * 2.4) + .14 * lattice(uv * 5.9) +
                          .06 * lattice(uv * 14);
                float celestial = saturate(dot(d, normalize(float3(-.41, .34, .76))));
                float3 sky = lerp(_Atmosphere.rgb, _Zenith.rgb, smoothstep(-.07, .9, d.y + f * .16));
                sky += _Atmosphere.rgb * (pow(celestial, 17) * 1.37 + pow(celestial, 320) * 3.1);
                return lerp(sky, sky * .29 + _Vein.rgb * .037,
                            smoothstep(.34, .73, f) * smoothstep(.01, .3, d.y));
            }
            half4 Pixel(V i) : SV_Target
            {
                float3 v = SafeNormalize(_WorldSpaceCameraPos - i.world);
                float3 p = i.p;
                if (i.uv.x > 3.5)
                    return half4(clouds(normalize(TransformWorldToObjectDir(-v))), 1);
                float3 normal = normalize(i.n);
                float3 weights = pow(abs(normal), 4);
                weights /= max(.0001, weights.x + weights.y + weights.z);
                float scale = i.uv.x < .5 ? .225 : .232;
                float3 grain = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, p.zy * scale).rgb * weights.x +
                               SAMPLE_TEXTURE2D(_Rock, sampler_Rock, p.xz * scale).rgb * weights.y +
                               SAMPLE_TEXTURE2D(_Rock, sampler_Rock, p.xy * scale).rgb * weights.z;
                float2 plane = p.xz + float2(.49, .67) * p.y;
                float3 fine = SAMPLE_TEXTURE2D(_Breakup, sampler_Breakup, plane * .55).rgb;
                float sediment = lattice(plane * .16) * .78 + lattice(plane * .33) * .22;
                float h = dot(grain + fine * .38, float3(.3, .6, .1));
                float3 n = TransformObjectToWorldNormal(normal);
                float3 dpdx = ddx(i.world), dpdy = ddy(i.world);
                float3 r = cross(dpdy, n), s = cross(n, dpdx);
                float det = dot(dpdx, r);
                n = normalize(
                    n - .068 * clamp(sign(det) * (r * ddx(h) + s * ddy(h)) / max(.00001, abs(det)), -4, 4));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float lit = saturate(dot(n, sun.direction) * .71 + .31) * sun.shadowAttenuation;
                float rim = pow(1 - saturate(abs(dot(v, n))), 3);
                float vein = abs(sediment - .55);
                float band = .63 + .37 * smoothstep(.12, .32,
                                                    frac((p.y + p.x * .54 + p.z * .35) * .56 + sediment * .91));
                float3 mineral = _Stone.rgb * (.24 + grain * 2.55 + fine * .69) * (.56 + sediment) * i.uv.y;
                float3 col = mineral * (.39 + lit * 1.18) * band;
                if (i.uv.x > .5)
                    col *= .58 + .84 * grain + rim * .34;
                float glint = pow(saturate(dot(normalize(v + sun.direction), n)), 28.);
                col += _Atmosphere.rgb * rim * .098 + glint * lit * .27;
                if (i.uv.x < .5)
                {
                    float cracks = 1 - smoothstep(.001, .006 + fwidth(vein) * .47, vein);
                    col += _Vein.rgb * cracks * smoothstep(.08, .47, lattice(plane * .24)) * 1.27;
                    col += _Vein.rgb * .035 * exp(-vein * 16);
                }
                if (i.uv.x > 1.5)
                    col += _Vein.rgb * (.16 + rim * .81 + grain * .92) * saturate(.24 + p.y * .074);
                if (i.uv.x > 2.5)
                    col = _Vein.rgb * i.uv.y * (1.1 + .18 * sin(p.x + _Time.y * 2));
                float fog = 1 - exp(-max(distance(_WorldSpaceCameraPos, i.world) - 21, 0) * .0069);
                return half4(lerp(col, _Atmosphere.rgb, fog * .89), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
