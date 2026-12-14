Shader "Orbit/CoastalWater"
{
    Properties
    {
        _Shallow ("Shallow water", Color) = (.045, .21, .18, 1)
        _Deep ("Basin water", Color) = (.012, .060, .082, 1)
        _SeaSlopes ("Wave slopes and crests", 2D) = "gray" {} [HideInInspector]
        _SwellCentre ("Nearshore patch", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-20"
        }
        Pass
        {
            Name "CoastalWater"
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile _ WAYFARER_CUTTER_WASH
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "FieldWeather.hlsl"
            #include "TidePortSky.hlsl"
            #include "SoundReflection.hlsl"
            #include "FirstLightWash.hlsl"
            #include "Sidereal.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Shallow, _Deep, _SwellCentre;
            CBUFFER_END
            float4x4 _LanternToQuay;
            float4 _FerryWake;
            TEXTURE2D(_SeaSlopes);
            SAMPLER(sampler_SeaSlopes);
            struct A
            {
                float4 p : POSITION;
                float3 n : NORMAL;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 local : TEXCOORD1;
                float3 normal : TEXCOORD2;
            };
            // Sum deep-water phases in planet space. Analytic gradients drive the normal;
            // droplets, capillary texture and wash remain separate from the large swells.
            void swell(float2 dir, float wavelength, float amplitude, float2 x, float t, inout float3 shift,
                       inout float2 gradient)
            {
                float k = 6.2831853 / wavelength;
                float s, c;
                sincos(k * dot(dir, x) - sqrt(9.81 * k) * t, s, c);
                shift.xz += .57 * amplitude * c * dir;
                shift.y += amplitude * s;
                gradient += k * amplitude * c * dir;
            }
            V vert(A a)
            {
                V o;
                float3 delta = a.p.xyz - _SwellCentre.xyz;
                if (dot(delta, delta) < 151 * 151 && _TidePortUp.w > .5)
                {
                    float gain = (1 - smoothstep(113., 151., length(delta))) * (.42 + .98 * _StraitWeather.x);
                    float3 shift = 0;
                    float2 gradient = 0;
                    float2 wind = normalize(float2(.91, .41) + .43 * _WayfarerWind.xz);
                    float2 x = delta.xz;
                    swell(wind, 38, .255, x, _Time.y, shift, gradient);
                    swell(float2(-.41, .912), 21, .103, x, _Time.y, shift, gradient);
                    swell(float2(.46, .888), 12, .059, x, _Time.y, shift, gradient);
                    a.p.xyz += shift * gain;
                    a.n.xz -= gradient * gain;
                }
                o.world = TransformObjectToWorld(a.p.xyz);
                o.p = TransformWorldToHClip(o.world);
                o.local = a.p.xyz;
                o.normal = TransformObjectToWorldNormal(a.n);
                return o;
            }
            // A continuous directional spectrum in metres on each cube axis. Near the poles
            // the XZ patch supplies the waves without a longitude singularity.
            void SeaPlane(float2 metres, float time, float wind, float midField, float nearField,
                          out float2 slope, out float2 crests)
            {
                float2 drift = time * float2(-.0035, .0022);
                float3 swell = SAMPLE_TEXTURE2D(_SeaSlopes, sampler_SeaSlopes, metres / 117. + drift).rgb;
                slope = (swell.rg - .5) * (.25 + .18 * wind);
                crests = float2(swell.b, .5);
                if (midField > .008)
                {
                    float2 uv = metres.yx / 25. + (swell.rg - .5) * .24 + time * float2(.0065, -.012);
                    float3 chop = SAMPLE_TEXTURE2D(_SeaSlopes, sampler_SeaSlopes, uv).rgb;
                    slope += (chop.gr - .5) * (.15 + .12 * wind) * midField;
                    crests.y = chop.b;
                    if (nearField > .008)
                    {
                        float2 micro = SAMPLE_TEXTURE2D(_SeaSlopes, sampler_SeaSlopes,
                                                        metres / 5. + chop.rg * .32 + time * .018)
                                           .rg;
                        slope += (micro - .5) * (.055 + .047 * wind) * nearField;
                    }
                }
            }
            half4 frag(V i) : SV_Target
            {
                float3 radial = normalize(i.normal), view = SafeNormalize(_WorldSpaceCameraPos - i.world);
                float3 p = i.local;
                float t = _Time.y;
                float storm = WeatherAt(i.world);
                float3 delta = i.local - _SwellCentre.xyz;
                float port = _TidePortUp.w * (1 - smoothstep(227., 385., length(delta)));
                storm = max(storm, port * _StraitWeather.x);
                float distance = length(_WorldSpaceCameraPos - i.world);
                float nearField = 1 - smoothstep(22., 110., distance);
                float midField = 1 - smoothstep(140., 680., distance);
                float3 weight = pow(abs(radial), 6);
                weight /= max(.001, weight.x + weight.y + weight.z);
                float3 perturb = 0;
                float2 crestPair = 0, slope, crests;
                if (weight.x > .005)
                {
                    SeaPlane(p.yz + float2(2.1, 7.4), t, storm, midField, nearField, slope, crests);
                    perturb.yz += weight.x * slope;
                    crestPair += weight.x * crests;
                }
                if (weight.y > .005)
                {
                    SeaPlane(p.xz, t, storm, midField, nearField, slope, crests);
                    perturb.xz += weight.y * slope;
                    crestPair += weight.y * crests;
                }
                if (weight.z > .005)
                {
                    SeaPlane(p.xy + float2(6.7, 3.9), t, storm, midField, nearField, slope, crests);
                    perturb.xy += weight.z * slope;
                    crestPair += weight.z * crests;
                }
                float jetFoam = 0;
            #if defined(WAYFARER_CUTTER_WASH)
                float3 outward;
                float metres, pressure;
                CutterWashAt(i.world, outward, metres, pressure);
                float phase = metres * 1.97 - _CutterWashTime * 7.2;
                float resolved = 1 - smoothstep(.35, 1.40, fwidth(metres));
                float forwardCrest = sin(phase + .24 * sin(metres * .47)) * resolved;
                float broad = sin(phase * .49 + .8);
                perturb += outward * pressure * (.24 * forwardCrest + .085 * broad);
                jetFoam = pressure * (.085 + .27 * smoothstep(.50, .985, forwardCrest)) *
                          (.64 + .36 * crestPair.y) * resolved;
            #endif
                float wake = 0;
                if (port > .01)
                {
                    float2 quay = mul(_LanternToQuay, float4(i.world, 1)).xz;
                    float2 d = quay - _FerryWake.xy;
                    float speed = length(_FerryWake.zw);
                    float2 f = _FerryWake.zw / max(.001, speed);
                    float behind = -dot(d, f);
                    float across = dot(d, float2(-f.y, f.x));
                    float flank = abs(across) - .277 * behind - 2.45;
                    float energy = smoothstep(-4., 3., behind) * (1 - smoothstep(10., 43., behind)) * speed;
                    float crest = exp(-abs(flank) * .55) * energy;
                    wake = crest * (.42 + .56 * sin(flank * 2.2 + t * 2.7)) +
                           energy * exp(-abs(across) * .18) * (.21 + crestPair.y * .61);
                    perturb.xz += float2(-f.y, f.x) * crest * .123 * sin(flank * 2 + t * 2);
                    float pier = length(quay - float2(29, 96));
                    wake += exp(-abs(pier - 3) * .82) * (.5 + .28 * sin(pier * 3 + t * 3));
                }
                float3 n = normalize(radial + perturb - radial * dot(perturb, radial));
                float crest = smoothstep(.68, .87, crestPair.x) * smoothstep(.59, .78, crestPair.y);
                float cap = crest * smoothstep(.28, .91, storm) * .34 * midField;
                float2 uv = GetNormalizedScreenSpaceUV(i.p);
                float raw = SampleSceneDepth(uv);
                float bottom = LinearEyeDepth(raw, _ZBufferParams), top = -TransformWorldToView(i.world).z;
                float depth = max(0, (bottom - top) * max(.08, abs(dot(radial, view))));
                float shore = 1 - smoothstep(.07, .59, depth);
                float foam =
                    shore * (.065 + .22 * smoothstep(.36, .83, crestPair.y)) * (.62 + .38 * crestPair.x);
                foam = saturate(foam * (1 + storm * .41) + cap + jetFoam + max(0, wake));
                float fresnel = pow(1 - saturate(dot(n, view)), 5);
                float3 tint = lerp(_Shallow.rgb, _Deep.rgb, saturate(depth / 1.3));
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(tint, float3(.55, .64, .59), foam);
                surface.metallic = 0;
                // Unresolved capillary waves widen the distant highlight instead of sparkling.
                surface.smoothness = lerp(.59 + .13 * midField - .055 * storm, .34, foam);
                surface.normalTS = half3(0, 0, 1);
                surface.occlusion = 1;
                surface.alpha = 1;
                InputData input = (InputData)0;
                input.positionWS = i.world;
                input.positionCS = i.p;
                input.normalWS = n;
                input.viewDirectionWS = view;
                input.shadowCoord = TransformWorldToShadowCoord(i.world);
                input.bakedGI = SampleSH(n);
                input.normalizedScreenSpaceUV = uv;
                input.shadowMask = half4(1, 1, 1, 1);
                half4 lit = UniversalFragmentPBR(input, surface);
                float sky = saturate(dot(reflect(-view, n), radial));
                float daylight = smoothstep(-.32, .40, dot(radial, GetMainLight().direction));
                float3 reflectedSky =
                    lerp(float3(.071, .119, .141), float3(.20, .29, .31), sky) * lerp(.27, 1, daylight);
                if (_TidePortUp.w > .5)
                {
                    float sunHeight = dot(_TidePortSun.xyz, radial);
                    float daylightPlate =
                        smoothstep(-.10, .05, sunHeight) * (1 - smoothstep(.22, .78, sunHeight));
                    reflectedSky = lerp(reflectedSky, TideDaylight(reflect(-view, n), 2.7),
                                        _TidePortSun.w * max(daylightPlate, _LanternEvening) *
                                            smoothstep(.93, .99, dot(radial, _TidePortUp.xyz)));
                }
                // Rippling negative silhouettes of the two banks and their quay lights.
                if (port > .01)
                {
                    float3 gaze = mul((float3x3)_LanternToQuay, reflect(-view, n));
                    float2 quay = mul(_LanternToQuay, float4(i.world, 1)).xz;
                    float path = (117. - quay.y) / max(.01, gaze.z);
                    float bank = quay.x + path * gaze.x;
                    float y = gaze.y * path;
                    float bankMask = (1 - smoothstep(31., 41., min(abs(bank - 98), abs(bank + 22)))) *
                                     step(.1, gaze.z) * step(.0, path) * step(.0, y);
                    float high = 21. + 31. * abs(sin(bank * .093));
                    float shade = bankMask * (1 - smoothstep(high - 3, high, y)) * port;
                    reflectedSky = lerp(reflectedSky, half3(.039, .069, .09), shade * .81);
                    float streak = pow(abs(sin(bank * .8)), 14) * (1 - smoothstep(1., 20., abs(y - 5)));
                    reflectedSky += half3(.84, .41, .12) * streak * shade * (.28 + _LanternEvening);
                }
                if (_KestrelBasin.w > 0)
                {
                    float3 reflected = reflect(-view, n);
                    reflectedSky = SoundBank(p, reflected, radial, reflectedSky);
                    float3 warm = half3(1.0, .52, .25) * pow(saturate(dot(reflected, _TidePortSun.xyz)), 105.) *
                                  _TidePortSun.w;
                    lit.rgb += 0.43 * warm;
                    lit.rgb += reflectedSky * (.1 + .72 * fresnel);
                }
                else
                    lit.rgb += reflectedSky * fresnel * .55;
                lit.rgb *= FrontShadow(i.world);
                // Replace the small-scale coastal reflection approximation as
                // the water becomes subpixel from space. Keep the real coast geometry.
                float farSea =
                    smoothstep(1.08, 1.49,
                               length(_WorldSpaceCameraPos - TransformObjectToWorld(float3(0, 0, 0))) /
                                   max(1., length(i.local)));
                if (farSea > .001)
                {
                    float3 key = GetMainLight().direction;
                    float day = smoothstep(-.12, .87, dot(key, radial));
                    float3 current = Veils(radial, 1.62, .781, 1.);
                    float3 wave = Veils(radial, 4.67, .198, 1.9);
                    float shoal = saturate(current.r * .92 + .68 * wave.r + .45 * current.b - .44);
                    float3 sea = lerp(float3(.004, .026, .127), float3(.015, .35, .509), shoal * shoal);
                    float glint = pow(saturate(dot(view, reflect(-key, radial))), 61.);
                    sea = sea * (.051 + day * 1.16) + glint * float3(.99, .8, .51) * (.23 + .74 * wave.g);
                    sea += float3(.028, .194, .75) * pow(1 - saturate(dot(view, radial)), 3.) * (.24 + day);
                    lit.rgb = lerp(lit.rgb, sea, farSea);
                }
                return lit;
            }
            ENDHLSL
        }
    }
}
