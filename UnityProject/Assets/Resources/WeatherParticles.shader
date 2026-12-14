Shader "Orbit/WeatherParticles"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+38"
            "RenderType" = "Transparent"
        }
        Pass
        {
            ZWrite Off
            Cull Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "FieldWeather.hlsl"
            float4 _WeatherGrid;
            float _QuayRoofs;
            float4x4 _LanternToQuay;
            // Cull a streak by its centre, identically for all four corners. Rain outside
            // the window stays visible without a depth copy of a transparent roof.
            bool Roofed(float3 p)
            {
                bool apartment = p.y < 18.98 && p.x > -6.91 && p.x < 9.84 && p.z > -5.78 && p.z < 5.58;
                bool daybreak = p.y < 3.84 && p.x > 15.73 && p.x < 24.18 && p.z > 6.88 && p.z < 16.54;
                bool exchange = p.y < 12.5 && abs(p.x + 1.5) < 5.36 && p.z < -38.39 && p.z > -45.9;
                bool glassworks = p.y < 14.62 && abs(p.x + 132) < 12.63 && p.z < -30.1 && p.z > -49;
                return apartment || daybreak || exchange || glassworks;
            }
            struct Input
            {
                float3 seed : POSITION;
                float2 uv : TEXCOORD0;
                float4 variation : COLOR;
            };
            struct Vary
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 data : TEXCOORD1;
                float3 tint : TEXCOORD2;
            };
            Vary vert(Input v)
            {
                Vary o;
                float time = _WayfarerWeather.z;
                float strength = _WayfarerWeather.x;
                float3 variation = v.variation.rgb;
                float3 volume, velocity;
                float2 scale;
                float fall = _WayfarerWeather.y;
                if (fall < .5)
                {
                    volume = float3(29, 14, 29);
                    velocity = float3(3.2 + 5.1 * strength, -(10.3 + 4.4 * variation.y), 2.2 + 3.1 * strength);
                    scale = float2(.006 + .006 * variation.r, .045 + .084 * variation.b);
                    if (_QuayRoofs > .5)
                    {
                        float3 wind = TransformWorldToObjectDir(_WayfarerWind.xyz, false);
                        float gust = sin(time * 1.43 + variation.r * .62);
                        velocity.xz = lerp(velocity.xz, wind.xz * (4. + 6. * strength), .75);
                        velocity.xz += .12 * gust;
                        scale *= float2(1 + strength * .33, 1 + strength * .68);
                    }
                }
                else if (fall < 1.5)
                {
                    volume = float3(54, 9, 54);
                    velocity =
                        float3(3.1 + 3.2 * variation.y, .05 + .13 * variation.r, 2.2 + 1.9 * variation.b);
                    scale = float2(1.1 + 2.7 * variation.r, .18 + .65 * variation.b);
                }
                else
                {
                    volume = float3(27, 17, 27);
                    velocity = float3(1.8 + 4.2 * strength, -(.9 + 2.1 * variation.y), 1.1 + 2.7 * strength);
                    scale = float2(.023 + .059 * variation.r, .030 + .068 * variation.r);
                }
                float3 grid = _WeatherGrid.xyz;
                if (fall > .5 && fall < 1.5)
                {
                    // Dust hugs the surface below a walking observer and becomes suspended in flight.
                    grid.y = min(_WeatherGrid.w, 6.5) - volume.y * .5;
                }
                float3 local = (frac(v.seed + (velocity * time - grid) / volume) - .5) * volume;
                if (fall > .5)
                {
                    local.x += sin(time * (.32 + variation.y * .8) + v.seed.y * 26) * (.30 + variation.r * .36);
                    local.y += cos(time * .62 + v.seed.x * 28) * .26;
                }
                float3 center = TransformObjectToWorld(local);
                float3 cameraDirection = SafeNormalize(_WorldSpaceCameraPos - center);
                float3 cameraRight =
                    float3(UNITY_MATRIX_I_V._m00, UNITY_MATRIX_I_V._m10, UNITY_MATRIX_I_V._m20);
                float3 cameraUp = float3(UNITY_MATRIX_I_V._m01, UNITY_MATRIX_I_V._m11, UNITY_MATRIX_I_V._m21);
                float3 up = TransformObjectToWorldDir(float3(0, 1, 0));
                float3 wide = cameraRight, longAxis = cameraUp;
                if (fall < .5)
                {
                    longAxis = normalize(TransformObjectToWorldDir(velocity));
                    wide = SafeNormalize(cross(cameraDirection, longAxis) + cameraRight * .015);
                }
                else if (fall < 1.5)
                {
                    wide = normalize(TransformObjectToWorldDir(float3(.82, .04, .57)) + .22 * cameraRight);
                    longAxis = up;
                }
                else
                {
                    float angle = time * (.7 + variation.b) + v.seed.z * 30;
                    wide = cameraRight * cos(angle) + cameraUp * sin(angle);
                    longAxis = cameraUp * cos(angle) - cameraRight * sin(angle);
                }
                float2 corner = v.uv * 2 - 1;
                float3 world = center + wide * (corner.x * scale.x) + longAxis * (corner.y * scale.y);
                o.position = TransformWorldToHClip(world);
                o.uv = v.uv;
                float eye = -TransformWorldToView(center).z;
                float reach = length(center - _WorldSpaceCameraPos);
                float radius = fall > .5 && fall < 1.5 ? 24 : 13;
                float fade = smoothstep(.42, 1.6, reach) * (1 - smoothstep(radius * .67, radius * 1.12, reach));
                if (fall < .5)
                    fade *= smoothstep(1.8, 4.5, reach);
                if (_QuayRoofs > .5 && fall < .5 && Roofed(mul(_LanternToQuay, float4(center, 1)).xyz))
                    fade = 0;
                o.data = float3(eye, fade, variation.b);
                float day = smoothstep(-.32, .40, dot(up, GetMainLight().direction));
                if (fall < .5)
                    o.tint = lerp(float3(.12, .20, .29), float3(.35, .47, .56), day);
                else if (fall < 1.5)
                    o.tint = lerp(float3(.15, .085, .05), float3(.52, .32, .15), day);
                else
                    o.tint = lerp(float3(.24, .34, .45), float3(.74, .86, .94), day);
                return o;
            }
            half4 frag(Vary i) : SV_Target
            {
                float2 d = i.uv * 2 - 1;
                float strength = _WayfarerWeather.x;
                float profile;
                if (_WayfarerWeather.y < .5)
                    profile = (1 - smoothstep(.05, 1, abs(d.x))) * (1 - d.y * d.y) * (.15 + .16 * strength);
                else if (_WayfarerWeather.y < 1.5)
                {
                    float2 uv = i.uv * float2(.86, .51) + float2(i.data.z * 3.15, -_WayfarerWeather.z * .015);
                    float wisps = SAMPLE_TEXTURE2D(_WayfarerWeatherMap, sampler_WayfarerWeatherMap, uv).b;
                    profile = pow(saturate(1 - dot(d, d)), 1.5) * smoothstep(.18, .71, wisps) *
                              (.24 + .24 * strength);
                }
                else
                    profile = (1 - smoothstep(.13, 1, dot(d, d))) * (.43 + .28 * i.data.z);
                float scene =
                    LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.position)), _ZBufferParams);
                float soft = saturate((scene - i.data.x) /
                                      (_WayfarerWeather.y > .5 && _WayfarerWeather.y < 1.5 ? 1.5 : .50));
                return half4(i.tint, profile * i.data.y * soft);
            }
            ENDHLSL
        }
    }
}
