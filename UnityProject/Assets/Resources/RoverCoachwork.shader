Shader "Orbit/RoverCoachwork"
{
    Properties
    {
        [NoScaleOffset]
        _Marks ("Manufacturing marks", 2D) = "white" {} [NoScaleOffset]
        _Deck ("Aggregate surface", 2D) = "gray" {} [NoScaleOffset]
        _FieldWear ("Field enamel abrasion, dust and roughness", 2D) = "black" {} [NoScaleOffset]
        _MotorPrint ("Vehicle markings", 2D) = "black" {}
        _TravelL ("Left suspension and steering", Vector) = (0, 0, 0, 0)
        _TravelR ("Right suspension", Vector) = (0, 0, 0, 0)
        _Drive ("Dashboard speed", Float) = 0
        _Brake ("Brake pedal", Float) = 0
        _Reverse ("Reverse gear", Float) = 0
        _Wet ("Wet finish", Float) = 0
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Marks);
            SAMPLER(sampler_Marks);
            TEXTURE2D(_MotorPrint);
            SAMPLER(sampler_MotorPrint);
            float4 _StraitWeather;
            TEXTURE2D(_Deck);
            SAMPLER(sampler_Deck);
            TEXTURE2D(_FieldWear);
            SAMPLER(sampler_FieldWear);
            CBUFFER_START(UnityPerMaterial)
                float _Brake, _Reverse, _Wet, _Drive;
                float4 _TravelL, _TravelR;
            CBUFFER_END
            struct A
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 material : TEXCOORD1;
            };
            struct V
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 n : TEXCOORD1;
                half4 color : COLOR;
                float2 uv : TEXCOORD2;
                half4 material : TEXCOORD3;
                float3 local : TEXCOORD4;
            };
            V vert(A a)
            {
                V o;
                o.world = TransformObjectToWorld(a.vertex.xyz);
                o.pos = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(a.normal);
                o.color = a.color;
                o.material = a.material;
                o.uv = a.uv;
                o.local = a.vertex.xyz;
                return o;
            }
            half4 frag(V v) : SV_Target
            {
                half3 n = normalize(v.n);
                half3 ink = SRGBToLinear(v.color.rgb);
                half lacquerRoughness = 0;
                // Vehicle-only finishes share a single opaque pass with the older props.
                half coating = -v.material.w;
                half specFilm = 0;
                half3 response = 0;
                float3 unitView = GetWorldSpaceNormalizeViewDir(v.world);
                half rain = saturate(max(_Wet, _StraitWeather.x * .76h));
                if (coating > 6.5h)
                {
                    if (coating < 7.5h)
                    {
                        ink = SAMPLE_TEXTURE2D(_MotorPrint, sampler_MotorPrint, v.uv).rgb;
                        // The atlas origin is at the top left of the source artwork.
                        float2 tile = float2(v.uv.x, 1 - v.uv.y) * 4;
                        float2 px = frac(tile) * float2(512, 256);
                        if (floor(tile.y) == 1 && floor(tile.x) == 0)
                        {
                            int row = clamp((int)floor((px.y - 74) / 54), 0, 2);
                            float compression = px.x > 256 ? _TravelR[row] : _TravelL[row];
                            float localX = px.x - (px.x > 256 ? 396 : 38);
                            float level = saturate((compression + .21) / .44);
                            if (abs(px.y - 100 - row * 54) < 12 && localX >= 0 && localX < 78 &&
                                frac(localX / 13) < .69)
                                ink = level < .05           ? half3(.96, .15, .02)
                                      : localX < level * 78 ? half3(.21, .78, .83)
                                                            : half3(.028, .076, .099);
                        }
                        if (floor(tile.y) == 1 && floor(tile.x) == 1)
                        {
                            // Steering cue follows the real front knuckles, with reverse and brake annunciators.
                            float t = saturate((206 - px.y) / 128);
                            float edge = abs(px.x - 256 - _TravelL.w * t * t * 145);
                            float lane = abs(edge - lerp(82, 38, t));
                            if (px.y > 78 && px.y < 206 && lane < 5)
                                ink = lerp(_Reverse > .5 ? half3(1, .43, .02) : half3(.18, .83, .86), ink,
                                           smoothstep(2, 5, lane));
                            if (px.y > 168 && px.y < 212)
                            {
                                if (px.x < 117 && ((px.x > 75) != (_Reverse > .5)))
                                    ink *= .14;
                                if (px.x > 347)
                                    ink *= _Brake > .5 ? half3(1, .25, .09) : half3(.14, .14, .14);
                            }
                        }
                    }
                    else
                    {
                        float level = saturate((coating - 8.0) * 3.55);
                        ink = lerp(half3(.022, .071, .083),
                                   level > .79 ? half3(1, .32, .08) : half3(.16, .80, .81),
                                   step(level, _Drive + .041));
                    }
                }
                else if (coating > 1.5h)
                {
                    float3 localNormal = TransformWorldToObjectDir(n);
                    float3 axis = abs(localNormal);
                    float2 p = axis.y > max(axis.x, axis.z) ? v.local.xz
                               : axis.x > axis.z            ? v.local.zy
                                                            : v.local.xy;
                    float distance = length(_WorldSpaceCameraPos - v.world);
                    half3 patina = SAMPLE_TEXTURE2D(_FieldWear, sampler_FieldWear, p * .81).rgb;
                    half damp = (.42 + .58 * patina.g) * rain;
                    half falloff = saturate(1 - distance * .094);
                    if (coating < 2.5h)
                    {
                        specFilm = .33 + .16 * damp;
                        half dust = saturate(.12 - v.local.y * .13) * (.35 + patina.g) * (1 - damp * .63);
                        ink = lerp(ink, half3(.29, .24, .194), dust);
                        ink = lerp(ink, half3(.31, .33, .34), .59 * patina.r);
                        lacquerRoughness = (patina.b - .5) * .09 + .07 * damp;
                    }
                    else if (coating < 3.5h)
                    {
                        float2 weave = (p + float2(p.y, -p.x)) * 178;
                        half twill = sin(weave.x) * sin(weave.y);
                        ink *= 1. + .21 * falloff * twill;
                        lacquerRoughness = .061 * falloff * twill;
                        specFilm = .075;
                    }
                    else if (coating < 4.5h)
                        specFilm = .28;
                    else if (coating < 5.5h)
                    {
                        ink *= .97 + .034 * sin(1394 * p.y + patina.r * 45) * falloff;
                        specFilm = .23;
                    }
                    else
                    {
                        ink *= .74 + .35 * patina.b;
                        ink = lerp(ink, half3(.152, .141, .122), patina.g * .28 * (1 - damp));
                    }
                    if (specFilm > .01)
                    {
                        float3 sky = reflect(-unitView, n);
                        float3 r = TransformWorldToObjectDir(sky);
                        half grazing = pow(1 - saturate(dot(n, unitView)), 4);
                        float h = saturate(r.y * .54 + .5);
                        half3 upper =
                            lerp(half3(.16, .28, .38), half3(.65, .76, .77), 1 - smoothstep(.49, 1, h));
                        half3 ray = lerp(half3(.044, .051, .055), upper, smoothstep(.43, .555, h));
                        // Long softbox reflection along the shoulder and rolled trim.
                        half band = exp2(-abs(h - .51) * 46) * .235 + exp2(-abs(h - .73) * 67) * .106;
                        Light sun = GetMainLight();
                        half intensity = saturate(dot(sun.color, half3(.27, .61, .12)));
                        response = specFilm * (ray * (.21 + .44 * grazing) + band) * (.18 + .82 * intensity);
                    }
                }
                else if (v.material.w < -.5h)
                {
                    half3 localN = abs(TransformWorldToObjectDir(n));
                    float2 panel = localN.y > max(localN.x, localN.z) ? v.local.xz
                                   : localN.x > localN.z              ? v.local.zy
                                                                      : v.local.xy;
                    half3 wear = SAMPLE_TEXTURE2D(_FieldWear, sampler_FieldWear, panel * .65).rgb;
                    half settled = wear.g * (.16h + .18h * saturate(.7h - v.local.y)) * (1 - _Wet * .72h);
                    ink = lerp(ink, half3(.33h, .285h, .21h), settled);
                    ink = lerp(ink, half3(.27h, .29h, .26h), wear.r * .64h);
                    lacquerRoughness = (wear.b - .5h) * .12h - settled * .30h;
                }
                if (v.material.w > 3.5h)
                {
                    float2 yard = v.local.xz;
                    half grit = SAMPLE_TEXTURE2D(_Deck, sampler_Deck, yard * .23).r;
                    float soot =
                        (1.0 - smoothstep(1.2, 4.8, abs(yard.x))) * (1.0 - smoothstep(2.2, 13.8, abs(yard.y)));
                    ink *= (.68h + 3.3h * grit) * (1.0h - .60h * soot);
                }
                else if (v.material.w > 2.5h)
                    ink = SAMPLE_TEXTURE2D(_Marks, sampler_Marks, v.uv).rgb;
                half signal = v.material.w < .5h || v.material.w > 2.5h ? 1
                              : v.material.w < 1.5h                     ? lerp(.14h, 1.0h, _Brake)
                                                                        : _Reverse;
                float3 p = v.local * 42.0;
                float gr = frac(sin(dot(floor(p), float3(13.1, 27.8, 10.6))) * 1451.0);
                float fade = 1.0 - smoothstep(.3, 1.2, length(fwidth(p)));
                half smoothness =
                    saturate(v.material.y + (gr - .5) * .105 * fade + _Wet * .21 + lacquerRoughness);
                SurfaceData s = (SurfaceData)0;
                s.albedo = ink * (1.0 - .04 * fade * (1.0 - gr));
                s.smoothness = smoothness;
                s.metallic = v.material.x;
                s.occlusion = 1;
                s.normalTS = half3(0, 0, 1);
                s.alpha = 1;
                s.emission = ink * v.material.z * signal + response;
                InputData d = (InputData)0;
                d.positionWS = v.world;
                d.positionCS = v.pos;
                d.normalWS = n;
                d.viewDirectionWS = unitView;
                d.shadowCoord = TransformWorldToShadowCoord(v.world);
                d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(v.pos);
                d.shadowMask = half4(1, 1, 1, 1);
                d.vertexLighting = VertexLighting(v.world, n);
                return UniversalFragmentPBR(d, s);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
