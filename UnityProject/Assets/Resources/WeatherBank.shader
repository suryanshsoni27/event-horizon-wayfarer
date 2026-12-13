Shader "Orbit/WeatherBank"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+6"
            "RenderType" = "Transparent"
        }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FieldWeather.hlsl"
            TEXTURE2D(_WayfarerWeatherSky);
            SAMPLER(sampler_WayfarerWeatherSky);
            float _WeatherDetail, _WeatherHorizon;
            float4 _WeatherShell;
            struct Vary
            {
                float4 position : SV_POSITION;
                float3 ray : TEXCOORD0;
            };
            Vary vert(float3 pos : POSITION)
            {
                Vary o;
                // Intersect the view ray with the cloud deck above this small, curved planet.
                // Nearby ridgelines occlude the clouds. Orbiting bodies sit behind the deck.
                float3 ray = normalize(pos);
                float vertical = ray.y * _WeatherShell.x;
                float travel = sqrt(max(0., vertical * vertical + _WeatherShell.y)) - vertical;
                float3 position =
                    _WorldSpaceCameraPos + TransformObjectToWorldDir(ray) * min(travel, _WeatherShell.z);
                o.position = TransformWorldToHClip(position);
                o.ray = pos;
                return o;
            }

            float Fork(float3 ray, float time, float strength)
            {
                // Intracloud discharge covers a narrow angular sector at the far edge of the front.
                // The sky and camera exposure remain steady.
                float interval = 19;
                float eventId = floor(time / interval);
                float within = time - eventId * interval;
                if (within > .54 || strength < .68)
                    return 0;
                float attack = smoothstep(.015, .055, within) * (1 - smoothstep(.11, .26, within));
                float after = smoothstep(.25, .28, within) * (1 - smoothstep(.32, .51, within)) * .50;
                float bearing = eventId * 2.39996 + 1.13;
                float2 axis = float2(sin(bearing), cos(bearing));
                float2 horizontal = normalize(ray.xz + float2(.00001, 0));
                float alignment = dot(horizontal, axis);
                float side = axis.x * horizontal.y - axis.y * horizontal.x;
                float elevation = ray.y;
                float zig = .012 * sin(elevation * 52 + eventId) + .006 * sin(elevation * 129 - eventId) +
                            .002 * sin(elevation * 259);
                float main = 1 - smoothstep(.001, .005, abs(side - zig));
                float branch = (1 - smoothstep(.0008, .0032, abs(side - zig - (.23 - elevation) * .24))) *
                               smoothstep(.085, .14, elevation) * (1 - smoothstep(.22, .24, elevation));
                return (main + branch * .67) * (attack + after) * smoothstep(.94, .99, alignment) *
                       smoothstep(.015, .076, elevation) * (1 - smoothstep(.33, .41, elevation)) * strength;
            }

            half4 frag(Vary i) : SV_Target
            {
                float3 ray = normalize(i.ray);
                float strength = _WayfarerWeather.x;
                float arid = step(.5, _WayfarerWeather.y) * (1 - step(1.5, _WayfarerWeather.y));
                float ice = step(1.5, _WayfarerWeather.y);
                Light sun = GetMainLight();
                float sunBearing = atan2(dot(sun.direction, _WayfarerWeatherAcross.xyz),
                                         dot(sun.direction, _WayfarerWeatherAlong.xyz));
                float horizonElevation = asin(clamp(ray.y, -1.0, 1.0)) + _WeatherHorizon;
                float elevation = saturate(horizonElevation * .6366198);
                float azimuth = (atan2(ray.x, ray.z) - sunBearing) / 6.2831853 + .61;
                // Panoramic cloud profiles have perspective all the way to the horizon.
                // Lower decks move faster. Their angular drift meets at the pole without a seam.
                float2 advect = FrontDrift();
                float2 origin = float2(_WayfarerWeatherAcross.w, _WayfarerWeatherAlong.w) * .008;
                float2 bend = SAMPLE_TEXTURE2D(_WayfarerWeatherMap, sampler_WayfarerWeatherMap,
                                               ray.xz * .53 + origin + advect * .23)
                                  .rg -
                              .5;
                float2 panorama = float2(azimuth + _WayfarerWeather.z * .00075, elevation);
                panorama += bend * float2(.024, .019) * (1 - elevation);
                panorama.y = saturate(panorama.y);
                float3 photo = SAMPLE_TEXTURE2D(_WayfarerWeatherSky, sampler_WayfarerWeatherSky, panorama).rgb;
                float overcast = smoothstep(.25, .92, strength);
                float cloud = saturate(photo.g * (1 - overcast * .68) + overcast * (.34 + .48 * (1 - photo.r)));
                float2 bodyUV = ray.xz * .75 + origin + advect * .44;
                float shape = SAMPLE_TEXTURE2D(_WayfarerWeatherMap, sampler_WayfarerWeatherMap, bodyUV).r;
                float optical = saturate(cloud * .91 + (shape - .5) * .15);
                float3 worldDir = TransformObjectToWorldDir(ray);
                float3 up = TransformObjectToWorldDir(float3(0, 1, 0));
                float day = smoothstep(-.32, .40, dot(up, sun.direction));
                float towards = saturate(dot(worldDir, sun.direction));
                float clearHorizon = smoothstep(-.07, .24, horizonElevation);
                float horizon = exp(-abs(horizonElevation - .014) * 5);
                float sunlit = _WeatherDetail > .5 ? (photo.b - .5) * .35 : 0;
                float detail = saturate(photo.r * 1.05 + sunlit);
                float3 base = lerp(float3(.085, .137, .169), float3(.23, .113, .055), arid);
                base = lerp(base, float3(.195, .295, .37), ice);
                float3 top = lerp(float3(.56, .64, .67), float3(.65, .43, .22), arid);
                top = lerp(top, float3(.68, .82, .87), ice);
                float3 cloudColor = lerp(base, top, smoothstep(.025, .94, detail));
                float3 haze = lerp(float3(.24, .34, .37), float3(.48, .27, .133), arid);
                haze = lerp(haze, float3(.39, .53, .58), ice);
                float cloudOpacity = lerp(.28 + optical * .64, .10 + optical * .33, arid);
                float veil = lerp(.23, .58, arid) + ice * .10;
                float opacity = strength * saturate(cloudOpacity * clearHorizon + horizon * veil);
                // Below the apparent skyline the rain shadow dissolves. The sampled panorama
                // contains no land or clamped columns extending toward the ground.
                opacity *= smoothstep(-.17, -.025, horizonElevation);
                float3 tint = lerp(haze, cloudColor, clearHorizon) * lerp(.37, 1, day);
                tint += sun.color * (.023 * pow(towards, 15)) * day;
                float discharge = 0;
                if (_WayfarerWeather.w > .5 && _WayfarerWeather.y < .5)
                    discharge = Fork(ray, _WayfarerWeather.z, strength);
                tint = lerp(tint, float3(.78, .88, 1.0), discharge);
                return half4(tint, max(opacity, discharge * .84));
            }
            ENDHLSL
        }
    }
}
