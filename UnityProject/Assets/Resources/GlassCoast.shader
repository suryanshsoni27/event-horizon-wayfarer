Shader "Orbit/Glass Coast"
{
    Properties
    {
        _Chip ("Weathering", 2D) = "white" {}
        _Plate ("Brushed cladding", 2D) = "white" {}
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
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "FieldWeather.hlsl"
            #include "TidePortSky.hlsl"
            TEXTURE2D(_Chip);
            SAMPLER(sampler_Chip);
            TEXTURE2D(_Plate);
            SAMPLER(sampler_Plate);
            struct Attributes
            {
                float4 p : POSITION;
                half3 normal : NORMAL;
                half4 paint : COLOR;
                half4 finish : TEXCOORD1;
            };
            struct Varyings
            {
                float4 p : SV_POSITION;
                float3 w : TEXCOORD0;
                half3 n : TEXCOORD1;
                half4 paint : COLOR;
                half4 finish : TEXCOORD2;
                float3 local : TEXCOORD3;
                half3 axis : TEXCOORD4;
            };
            Varyings vert(Attributes i)
            {
                Varyings o;
                o.w = TransformObjectToWorld(i.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(i.normal);
                o.paint = i.paint;
                o.finish = i.finish;
                o.local = i.p.xyz;
                o.axis = i.normal;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.n);
                half3 v = GetWorldSpaceNormalizeViewDir(i.w);
                half3 base = SRGBToLinear(i.paint.rgb);
                half wet = WeatherAt(i.w);
                half3 axis = abs(i.axis);
                float2 uv = axis.y > max(axis.x, axis.z)
                                ? i.local.xz
                                : float2(axis.x > axis.z ? i.local.z : i.local.x, i.local.y);
                float grit = SAMPLE_TEXTURE2D(_Chip, sampler_Chip, uv * .29).r;
                float steel = SAMPLE_TEXTURE2D(_Plate, sampler_Plate, uv * .09).r;
                float3 light = base * i.finish.z;
                float material = i.finish.w;
                if (material > 4.5 && material < 5.5 && axis.y > .8)
                {
                    float2 stones = uv * float2(.78, 1.54);
                    stones.x += .5 * frac(floor(stones.y) * .5);
                    float2 seam = abs(frac(stones) - .5);
                    float border = max(seam.x, seam.y);
                    float chip = saturate(grit * 1.4);
                    float tile = frac(dot(floor(stones), float2(.7362, .6284)));
                    float fade = 1 - smoothstep(20., 89., length(i.w - _WorldSpaceCameraPos));
                    float mortar = smoothstep(.48 - .013 * chip, .496, border);
                    base *= .68 + .32 * chip + .17 * tile;
                    base *= 1 - .59 * fade * mortar;
                    float grooves = smoothstep(.457, .478, border) * (1 - mortar);
                    base += .046 * grooves * fade;
                    float puddle = smoothstep(.47, .62, steel + wet * .38) * wet;
                    base *= 1 - .35 * wet - .17 * puddle;
                    i.finish.y = lerp(.34, .88, puddle);
                    light += float3(.066, .109, .147) * puddle * pow(1 - saturate(dot(v, n)), 2);
                }
                else if (material > 7.5)
                {
                    // Slab shadows, room partitions and narrow mullions use local
                    // facade metres so they stay attached through origin changes.
                    float3 look = TransformWorldToObjectDir(v);
                    float3 normalOS = normalize(i.axis);
                    float2 along = normalize(float2(-normalOS.z, normalOS.x) + .00001);
                    float horizontal = dot(i.local.xz, along);
                    float vertical = i.local.y;
                    bool residence = material > 10.5;
                    bool retail = material > 9.5 && !residence;
                    float bay = residence ? 2.64 : retail ? 3.72 : 1.83;
                    float2 grid = float2(horizontal / bay, vertical / 3.49);
                    float2 panel = frac(grid);
                    float2 aa = min(.18, fwidth(grid));
                    float2 edge = min(panel, 1 - panel);
                    float2 aperture = smoothstep(float2(.021, .061) - aa, float2(.044, .103) + aa, edge);
                    float hash = frac(52.982 * frac(dot(floor(grid), float2(.06711, .005837))));
                    float floorLight = frac(45.381 * frac(floor(grid.y) * .0731 + floor(grid.x * .21) * .371));
                    float opening = aperture.x * aperture.y;
                    float2 ray = float2(dot(look.xz, along), look.y) / max(.42, dot(n, v));
                    float2 room = panel - ray * .22;
                    float partition = smoothstep(.02, .21, min(room.x, 1 - room.x));
                    float blind = smoothstep(.74, .83, room.y + .17 * hash);
                    float fres = pow(1 - saturate(dot(v, n)), 3);
                    float3 r = reflect(-v, n);
                    float h = dot(r, TransformObjectToWorldDir(float3(0, 1, 0)));
                    float3 sky = lerp(float3(.058, .07, .105), float3(.34, .46, .62), smoothstep(-.37, .35, h));
                    if (_TidePortUp.w > .5)
                    {
                        float2 key = reflect(-look, normalOS).xz;
                        float street = atan2(key.x, key.y);
                        float roof = .095 + frac(sin(floor(street * 8.61)) * 81.37) * .35;
                        float free = smoothstep(roof - .03, roof + .03, h + vertical * .0027);
                        half3 daylight = TideDaylight(r, 2.2);
                        float sun = pow(saturate(dot(r, _TidePortSun.xyz)), 48) * _TidePortSun.w;
                        sky = lerp(float3(.062, .077, .114), daylight, free) + sun * float3(.8, .37, .11);
                    }
                    // Floor-by-floor occupancy; a quiet office is mostly reflected
                    // sky. Only the recessed, occupied rooms have warm interior light.
                    float occupation =
                        retail ? .63 : smoothstep(.64, .79, floorLight) * smoothstep(.32, .49, hash);
                    float interior =
                        occupation * partition * (.15 + .35 * blind) * (.58 + .9 * _LanternEvening);
                    float3 warmth = lerp(float3(1, .485, .205), float3(.52, .703, .9), step(.84, floorLight));
                    float rowShade = smoothstep(.0, .2, 1 - panel.y);
                    float3 glaze = sky * lerp(.21, .38, hash) * (.75 + 1.28 * fres);
                    glaze *= lerp(float3(.89, .94, 1.0), float3(1.02, .82, .69), residence ? .65 : .0);
                    float3 shadow = lerp(float3(.031, .037, .057), float3(.07, .084, .11), rowShade);
                    light += lerp(shadow, glaze + warmth * interior, opening);
                    base = lerp(base * .56, base * (.25 + .33 * rowShade), opening);
                    float rib = 1 - smoothstep(.016, .025 + aa.x, edge.x);
                    base += rib * (.032 + .082 * saturate(dot(n, _MainLightPosition.xyz)));
                }
                else
                {
                    base *= .78 + min(.58, grit * .94) + min(.22, steel * .59);
                    base *= 1 - wet * .20;
                }
                SurfaceData s = (SurfaceData)0;
                s.albedo = base;
                s.metallic = i.finish.x;
                s.smoothness = min(.94h, i.finish.y + wet * .23h);
                s.normalTS = half3(0, 0, 1);
                s.alpha = 1;
                s.occlusion = 1;
                s.emission = light;
                InputData d = (InputData)0;
                d.positionWS = i.w;
                d.positionCS = i.p;
                d.normalWS = n;
                d.viewDirectionWS = v;
                d.shadowCoord = TransformWorldToShadowCoord(i.w);
                d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p);
                d.shadowMask = 1;
                half4 lit = UniversalFragmentPBR(d, s);
                float mist = 1 - exp2(-length(i.w - _WorldSpaceCameraPos) * (.00096 + wet * .00142));
                float3 haze = half3(.45, .545, .595) * (.75 + .25 * saturate(_MainLightColor.r));
                if (_TidePortUp.w > .5)
                {
                    float east = pow(saturate(dot(-v, _TidePortSun.xyz)), 3);
                    haze = lerp(float3(.317, .35, .46), float3(.84, .466, .303), east * _TidePortSun.w);
                    haze = lerp(haze, float3(.056, .079, .152), _LanternEvening);
                }
                lit.rgb = lerp(lit.rgb, haze, mist);
                return lit;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
