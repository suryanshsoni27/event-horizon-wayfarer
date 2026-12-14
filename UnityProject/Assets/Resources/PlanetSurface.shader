Shader "Orbit/PlanetSurface"
{
    Properties
    {
        _Radius ("Radius", Float) = 1200
        _Seed ("Seed", Float) = 4
        _Climate ("Temperate, arid, ice", Float) = 0
        _Land ("Land", Color) = (.2, .3, .16, 1)
        _Ocean ("Ocean", Color) = (.01, .07, .10, 1)
        _GrassTex ("Grass surface", 2D) = "white" {}
        _RockTex ("Rock surface", 2D) = "white" {}
        _GrassNormal ("Grass detail normals", 2D) = "bump" {}
        _RockNormal ("Rock detail normals", 2D) = "bump" {}
        _RegionColor ("Local mineral and vegetation tint", Color) = (.5, .5, .5, 1)
        _RegionAxis ("Bedding direction and scale", Vector) = (0, 1, 0, 1)
        _RegionDetail ("Regional geology", Float) = 0
        _FieldGround ("Climate scan present", Float) = 0
        _Dawnport ("Dawnport road painting", Float) = 0
        _PortPaving ("Basalt paving", 2D) = "white" {} [NoScaleOffset]
        _PortHeadland ("Pelagos bedrock and runoff", 2D) = "gray" {}
        _PortUp ("Port up", Vector) = (0, 1, 0, 0)
        _PortRight ("Port right", Vector) = (1, 0, 0, 0)
        _PortForward ("Port forward", Vector) = (0, 0, 1, 0)
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Sidereal.hlsl"
    CBUFFER_START(UnityPerMaterial)
        float _Radius, _Seed, _Climate, _Dawnport, _RegionDetail, _FieldGround;
        float4 _Land, _Ocean, _PortUp, _PortRight, _PortForward, _RegionColor, _RegionAxis;
    CBUFFER_END
    // The playable mountain heights are exaggerated on small worlds. Blend
    // displacement down progressively at orbital scale, preserving shorelines.
    float3 ScaledCrust(float3 local)
    {
        float observer = length(_WorldSpaceCameraPos - TransformObjectToWorld(float3(0, 0, 0)));
        float weight = smoothstep(1.15, 1.387, observer / max(1., _Radius)) * step(100., _Radius);
        float r = length(local);
        return local * (1. - weight * .956 * saturate((r - _Radius - .9) / max(r, 1.)));
    }
    ENDHLSL
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }
        Pass
        {
            Name "ForwardLit"
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "DawnportGround.hlsl"
            #include "FieldWeather.hlsl"
            TEXTURE2D(_GrassTex);
            SAMPLER(sampler_GrassTex);
            TEXTURE2D(_RockTex);
            SAMPLER(sampler_RockTex);
            #include "DawnportHeadland.hlsl"
            TEXTURE2D(_GrassNormal);
            SAMPLER(sampler_GrassNormal);
            TEXTURE2D(_RockNormal);
            SAMPLER(sampler_RockNormal);
            struct A
            {
                float4 p : POSITION;
                float3 n : NORMAL;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 local : TEXCOORD2;
            };
            V vert(A a)
            {
                V o;
                o.p = TransformObjectToHClip(ScaledCrust(a.p.xyz));
                o.world = TransformObjectToWorld(ScaledCrust(a.p.xyz));
                o.normal = TransformObjectToWorldNormal(a.n);
                o.local = a.p.xyz;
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
            float3 triColor(TEXTURE2D_PARAM(tex, samp), float3 p, float3 w)
            {
                return SAMPLE_TEXTURE2D(tex, samp, p.yz).rgb * w.x +
                       SAMPLE_TEXTURE2D(tex, samp, p.xz).rgb * w.y +
                       SAMPLE_TEXTURE2D(tex, samp, p.xy).rgb * w.z;
            }
            float4 triDetail(TEXTURE2D_PARAM(tex, samp), float3 p, float3 w)
            {
                float3 x = SAMPLE_TEXTURE2D(tex, samp, p.yz).rgb, y = SAMPLE_TEXTURE2D(tex, samp, p.xz).rgb,
                       z = SAMPLE_TEXTURE2D(tex, samp, p.xy).rgb;
                float roughness = dot(float3(x.b, y.b, z.b), w);
                x.xy = x.xy * 2 - 1;
                y.xy = y.xy * 2 - 1;
                z.xy = z.xy * 2 - 1;
                return float4(float3(0, x.x, x.y) * w.x + float3(y.x, 0, y.y) * w.y + float3(z.x, z.y, 0) * w.z,
                              roughness);
            }
            half4 frag(V i) : SV_Target
            {
                float3 radial = normalize(i.local), n = normalize(i.normal),
                       view = SafeNormalize(_WorldSpaceCameraPos - i.world);
                float height = length(i.local) - _Radius, scaledHeight = height * 1200 / max(100, _Radius);
                float broad = noise(i.local * .012 + _Seed), grain = noise(i.local * .16),
                      slope = 1 - saturate(dot(n, radial));
                float water = 1 - smoothstep(.08, .7, height),
                      snow = smoothstep(140, 195, scaledHeight + abs(radial.y) * 20);
                float arid = step(.5, _Climate) * (1 - step(1.5, _Climate)), ice = step(1.5, _Climate);
                float seaLevel = water;
                water *= 1 - arid;
                water *= 1 - ice;
                snow = lerp(snow, 0, arid);
                snow = lerp(snow, saturate(.68 + scaledHeight * .004), ice);
                if (_Radius < 100)
                {
                    water = 1 - smoothstep(-.24, -.03, height);
                    snow = smoothstep(.8, 1.4, height + abs(radial.y) * .25);
                }
                float3 weights = pow(abs(n), 4);
                weights /= max(.0001, weights.x + weights.y + weights.z);
                float3 grassPhoto =
                           triColor(TEXTURE2D_ARGS(_GrassTex, sampler_GrassTex), i.local * .28, weights),
                       rockPhoto = triColor(TEXTURE2D_ARGS(_RockTex, sampler_RockTex), i.local * .12, weights);
                grassPhoto = lerp(grassPhoto,
                                  triColor(TEXTURE2D_ARGS(_GrassTex, sampler_GrassTex),
                                           i.local * .071 + float3(.37, .61, .12), weights),
                                  .36);
                float rockAmount = saturate(slope * 3.4 + smoothstep(80, 160, scaledHeight) * .3);
                float3 sand = lerp(float3(.27, .22, .135), float3(.43, .285, .15), arid),
                       stone = rockPhoto * lerp(.85, 1.05, broad);
                float mineral = dot(grassPhoto, float3(.3, .55, .15));
                sand *= lerp(.76, 1.16, saturate(mineral * 1.8));
                stone = lerp(stone, stone * float3(1.1, .7, .45), arid * .65);
                float3 grass = grassPhoto * (_Land.rgb * 3.1) * lerp(.82, 1.12, broad);
                float3 land = lerp(sand, grass, smoothstep(.5, 4, scaledHeight) * (1 - arid));
                land = lerp(land, stone, rockAmount);
                land = lerp(land, float3(.64, .70, .73) * lerp(.88, 1.06, grain),
                            snow * (1 - saturate(slope * 2.1)));
                // The survey zones inherit their local riverbed or wind-packed snow at measured ground scale.
                float3 riverbed = grassPhoto * lerp(float3(1.20, .73, .48), float3(1.50, 1.24, .93), broad);
                float3 snowpack = grassPhoto * lerp(float3(.67, .79, .88), float3(.98, 1.0, 1.01), grain);
                land = lerp(land, lerp(riverbed, snowpack, ice), _FieldGround * (.89 - rockAmount * .75));
                land *= .94 + .06 * grain;
                land =
                    lerp(land, land * .72,
                         (1 - arid) * (1 - ice) * (1 - water) * (1 - smoothstep(.3, 2.2, scaledHeight)) * .5);
                // Deposits follow elevation, while wind and glacial streaks follow a local bearing.
                float bearing = dot(i.local, _RegionAxis.xyz);
                float bed = (height + broad * 11 + grain * .65) * (.23 * _RegionAxis.w);
                float layer = .5 + .5 * sin(bed + sin(bed * .37));
                float drift = sin(bearing * .65 + broad * 8 + height * .08);
                float crevice = smoothstep(.74, .98, drift) * smoothstep(.18, .73, broad);
                float lichen = smoothstep(.35, .71, broad + grain * .18) * (.31 + rockAmount * .4);
                float3 tint = lerp(.47, 1.65, _RegionColor.rgb);
                float3 deposit = land * tint;
                deposit = lerp(deposit, _RegionColor.rgb * (.38 + .42 * grain),
                               arid * (.26 + .38 * layer) + ice * crevice * .49);
                float weight = lerp(lichen, .27 + .44 * layer, arid);
                weight = lerp(weight, .19 + crevice * .58, ice);
                land = lerp(land, deposit, weight * _RegionDetail * (1 - water));
                // Wind lays sediment along the province bearing. Wide coherent beds frame the
                // scanned outcrops, with shallow ripples that disappear as their pixels get smaller.
                float distance = length(_WorldSpaceCameraPos - i.world);
                float inField = (1 - smoothstep(190, 880, distance)) * (1 - water) * _RegionDetail;
                float sweep = bearing * .083 + height * .071 + broad * 5.7;
                float fan = smoothstep(.21, .83, .54 + .40 * sin(sweep) + (grain - .5) * .20);
                float channel = abs(sin(sweep * .81 + sin(sweep * .39) + broad * 2.6));
                float driftEdge = 1 - smoothstep(.09, .38, channel);
                float ripplePhase = bearing * 4.7 + broad * 13 + sin(sweep) * 1.8;
                float rippleBand = sin(ripplePhase) * (1 - smoothstep(.4, 2.8, fwidth(ripplePhase)));
                float pebble = saturate(dot(rockPhoto, float3(.31, .54, .15)) * 1.8);
                if (arid > .5)
                {
                    float3 fanColor = lerp(land * float3(.66, .60, .54), land * float3(1.30, 1.19, .97), fan);
                    fanColor += lerp(float3(.042, .020, .010), float3(.100, .064, .032), pebble) * driftEdge *
                                (1 - rockAmount);
                    land = lerp(land, fanColor * (1 + .041 * rippleBand), inField);
                }
                else if (ice > .5)
                {
                    float blue = driftEdge * (.42 + .58 * (1 - fan)) * (1 - rockAmount);
                    float3 firn = land * lerp(float3(.82, .91, 1.01), float3(1.045, 1.045, 1.035), fan);
                    firn =
                        lerp(firn, float3(.15, .34, .41) * (.66 + .44 * pebble), blue * (.23 + seaLevel * .15));
                    land = lerp(land, firn * (1 + .038 * rippleBand), inField);
                }
                else
                {
                    float beach = 1 - smoothstep(.45, 4.3, scaledHeight + (broad - .5) * 1.6);
                    float marsh = beach * smoothstep(.21, .67, broad) * (1 - rockAmount);
                    float3 strand =
                        lerp(float3(.17, .14, .096), float3(.35, .27, .17), fan * .65 + pebble * .35);
                    float3 shore = lerp(land, strand * (.75 + mineral * .64), beach * .54);
                    shore = lerp(shore, land * float3(.61, .76, .57), marsh * .63);
                    land = lerp(land, shore, inField);
                }
                float detailFade = 1 - smoothstep(30, 130, distance);
                float4 fieldSurface =
                    lerp(triDetail(TEXTURE2D_ARGS(_GrassNormal, sampler_GrassNormal), i.local * .28, weights),
                         triDetail(TEXTURE2D_ARGS(_RockNormal, sampler_RockNormal), i.local * .12, weights),
                         rockAmount);
                float3 detail = fieldSurface.xyz;
                detail -= n * dot(n, detail);
                n = normalize(n + detail * lerp(.15 * (1 - snow * .7), .60, _FieldGround) * detailFade *
                                      (1 - water));
                float3 ripple = float3(cos(i.local.x * 5.8 + sin(i.local.z * .48)), sin(i.local.y * 5.3),
                                       cos(i.local.z * 5.8));
                ripple -= n * dot(n, ripple);
                n = normalize(n + ripple * .045 * arid * detailFade * (1 - rockAmount));
                // The coastal mesh shades the moving surface. The shallow seabed stays diffuse.
                // Small legacy planets keep their remote ocean glint without a repeating normal grid.
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(land, _Ocean.rgb * (.8 + grain * .2), water);
                surface.metallic = 0;
                surface.smoothness =
                    lerp(.16 + snow * .16 + ice * seaLevel * .32, _Radius < 100 ? .61 : .34, water);
                surface.smoothness = lerp(surface.smoothness, clamp(1 - fieldSurface.w + ice * .12, .08, .78),
                                          _FieldGround * (1 - rockAmount));
                PaintDawnport(i.local, broad, grain, surface.albedo, surface.smoothness);
                float passingFront = WeatherAt(i.world);
                float wet =
                    passingFront * (1 - arid) * (1 - ice) * (1 - water) * (1 - smoothstep(.15, .50, slope));
                surface.albedo *= 1 - wet * .22;
                surface.smoothness = lerp(surface.smoothness, .69, wet * .74);
                surface.occlusion = 1;
                PaintDawnportHeadland(i.local, height, distance, rockPhoto, surface.albedo, n,
                                      surface.smoothness, surface.occlusion);
                surface.normalTS = half3(0, 0, 1);
                surface.alpha = 1;
                InputData input = (InputData)0;
                input.positionWS = i.world;
                input.positionCS = i.p;
                input.normalWS = n;
                input.viewDirectionWS = view;
                input.shadowCoord = TransformWorldToShadowCoord(i.world);
                input.bakedGI = SampleSH(n);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p);
                input.shadowMask = half4(1, 1, 1, 1);
                input.vertexLighting = VertexLighting(i.world, n);
                half4 color = UniversalFragmentPBR(input, surface);
                float day = saturate(dot(radial, GetMainLight().direction) * 3 + .2);
                color.rgb *= FrontShadow(i.world);
                float haze = (1 - exp(-distance / max(250, _Radius * 1.1))) * .20 * day;
                color.rgb = lerp(
                    color.rgb,
                    lerp(lerp(float3(.12, .21, .29), float3(.31, .22, .14), arid), float3(.23, .32, .40), ice) *
                        (.3 + day),
                    haze);
                float blowingDust = passingFront * (1 - exp(-distance / 460)) * (.06 + .18 * arid + .13 * ice);
                float3 airborne =
                    lerp(lerp(float3(.14, .23, .29), float3(.53, .30, .15), arid), float3(.51, .67, .77), ice);
                color.rgb = lerp(color.rgb, airborne * (.48 + .52 * day), blowingDust);
                float rangeFromCentre =
                    length(_WorldSpaceCameraPos - TransformObjectToWorld(float3(0, 0, 0))) / max(_Radius, 1.);
                float orbit = smoothstep(1.10, 1.45, rangeFromCentre) * step(100., _Radius);
                if (orbit > .001)
                {
                    float3 folds = Veils(radial, 1.58, _Seed, clamp(log2(rangeFromCentre), 0., 5.));
                    float3 fluvial =
                        Veils(radial, 3.66, _Seed * .48, clamp(1. + log2(rangeFromCentre), 0., 6.));
                    float3 stellar = GetMainLight().direction;
                    float noon = dot(stellar, radial);
                    float lambert = smoothstep(-.09, .83, noon);
                    float relief = saturate(.63 + (folds.g - .5) * 1.55 + (fluvial.g - .5) * .83 +
                                            (dot(n, stellar) - noon) * .39);
                    float coast = saturate(1. - scaledHeight * .058);
                    float3 mineral = lerp(float3(.117, .29, .19), float3(.70, .438, .094),
                                          smoothstep(.3, .74, folds.r + .18 * fluvial.z));
                    mineral =
                        lerp(mineral, lerp(float3(.29, .073, .021), float3(.93, .46, .105), folds.r), arid);
                    mineral = lerp(mineral, float3(.36, .67, .85), ice);
                    mineral = lerp(mineral, float3(.90, .95, 1.), snow);
                    float3 pelagic = lerp(float3(.011, .078, .235), float3(.041, .46, .61),
                                          saturate(folds.r + .43 * folds.z - .12));
                    mineral = lerp(mineral, pelagic, coast * (1. - arid) * (1. - ice));
                    float3 orbital =
                        lerp(min(color.rgb, .88), mineral, .81) * (.019 + lambert * 1.07) * (.28 + relief);
                    // Installations follow the coast and river mouths on populated
                    // temperate worlds. Keep highlands and open sea dark.
                    float settled = smoothstep(.48, .72, folds.r * .47 + fluvial.b * .66);
                    float lights = smoothstep(.64, .93, fluvial.g + folds.b * .34) * settled;
                    orbital += lights * float3(1.63, .74, .28) * (1. - lambert) * (1. - ice) * (1. - arid) *
                               saturate(scaledHeight * .48) * (1. - smoothstep(17., 67., scaledHeight));
                    float river = pow(saturate(folds.b + .41 * fluvial.b), 3.);
                    orbital += lerp(float3(.058, .29, .33), float3(.45, .108, .018), arid) * river * lambert;
                    orbital *= .72 + .36 * fluvial.r;
                    orbital += float3(.002, .009, .031) * (1. - lambert) * (.22 + .66 * folds.r);
                    float specular = pow(saturate(dot(view, reflect(-stellar, radial))), 38.);
                    orbital += float3(1., .78, .39) * specular * coast * (1. - arid) * (.54 + folds.z);
                    float edge = pow(1. - saturate(dot(radial, view)), 3.);
                    orbital +=
                        lerp(float3(.06, .26, .94), float3(1., .33, .074), arid) * edge * (.17 + lambert);
                    color.rgb = lerp(color.rgb, orbital, orbit);
                }
                return color;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags
            {
                "LightMode" = "DepthOnly"
            }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex depthVert
            #pragma fragment depthFrag
            float4 depthVert(float4 p : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(ScaledCrust(p.xyz));
            }
            half4 depthFrag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags
            {
                "LightMode" = "ShadowCaster"
            }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct ShadowA
            {
                float4 p : POSITION;
                float3 n : NORMAL;
            };
            float4 shadowVert(ShadowA a) : SV_POSITION
            {
                return ApplyShadowClamping(
                    TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(ScaledCrust(a.p.xyz)),
                                                          TransformObjectToWorldNormal(a.n), _LightDirection)));
            }
            half4 shadowFrag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
