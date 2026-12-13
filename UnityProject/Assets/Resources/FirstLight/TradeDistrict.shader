Shader "Orbit/Quay Trade District"
{
    Properties
    {
        _Pigment ("Saltglass material scans", 2D) = "white" {}
        _Grain ("Saltglass surface normals and roughness", 2D) = "gray" {}
        _Prints ("Port lettering", 2D) = "white" {}
        _Aggregate ("Stone aggregate", 2D) = "gray" {}
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "../FieldWeather.hlsl"
            #include "LanternPaving.hlsl"
            TEXTURE2D(_Pigment);
            SAMPLER(sampler_Pigment);
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            TEXTURE2D(_Prints);
            SAMPLER(sampler_Prints);
            TEXTURE2D(_Aggregate);
            SAMPLER(sampler_Aggregate);
            struct A
            {
                float4 p : POSITION;
                float3 n : NORMAL;
                float4 c : COLOR;
                float2 uv : TEXCOORD0;
                float4 m : TEXCOORD1;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float3 w : TEXCOORD0;
                float3 l : TEXCOORD1;
                half3 n : TEXCOORD2;
                float4 c : COLOR;
                float4 m : TEXCOORD3;
                float2 uv : TEXCOORD4;
            };
            V vert(A a)
            {
                V o;
                o.p = TransformObjectToHClip(a.p.xyz);
                o.w = TransformObjectToWorld(a.p.xyz);
                o.l = a.p.xyz;
                o.n = a.n;
                o.c = a.c;
                o.m = a.m;
                o.uv = a.uv;
                return o;
            }
            float brickTone(float2 cell)
            {
                float3 h = frac(float3(cell.xyx) * float3(.1031, .1099, .1173));
                h += dot(h, h.yzx + 31.32);
                return frac((h.x + h.y) * h.z);
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), an = abs(n);
                float axis = an.y > max(an.x, an.z) ? 1 : an.x > an.z ? 0 : 2;
                float2 q = axis == 0 ? i.l.zy : axis == 1 ? i.l.xz : i.l.xy;
                float tag = round(i.m.w), sm = i.m.y;
                float3 base = SRGBToLinear(i.c.rgb);
                float2 photo = q * (tag == 1 ? .55 : tag == 3 ? 1.8 : .60);
                float2 sub = (tag == 1)   ? float2(0, 0)
                             : (tag == 3) ? float2(0, 1)
                             : tag == 4   ? float2(1, 1)
                                          : float2(1, 0);
                float2 st = (sub + lerp(.003, .997, frac(photo))) * .5;
                float2 dx = ddx(photo) * .497, dy = ddy(photo) * .497;
                float3 pigment = SAMPLE_TEXTURE2D_GRAD(_Pigment, sampler_Pigment, st, dx, dy).rgb;
                float3 channels = SAMPLE_TEXTURE2D_GRAD(_Grain, sampler_Grain, st, dx, dy).rgb;
                float stone = SAMPLE_TEXTURE2D(_Aggregate, sampler_Aggregate, q * .23 + float2(.217, .109)).r;
                float macro = SAMPLE_TEXTURE2D(_Aggregate, sampler_Aggregate, q * .059 + float2(.271, .391)).g;
                float2 bump = (channels.rg * 2 - 1) * .28;
                float3 grainNormal = axis == 0   ? float3(0, bump.y, bump.x)
                                     : axis == 1 ? float3(bump.x, 0, bump.y)
                                                 : float3(bump.x, bump.y, 0);
                if (tag == 2 || tag == 9 || tag == 7)
                {
                    float2 dimension = tag == 2   ? float2(.42, .187)
                                       : tag == 7 ? float2(.193, .193)
                                                  : float2(.71, .42);
                    float2 grid = q / dimension;
                    grid.x += tag == 7 ? 0 : .50 * fmod(abs(floor(grid.y)), 2);
                    float2 edge = (.5 - abs(frac(grid) - .5)) * dimension;
                    float distanceToJoint = min(edge.x, edge.y) + (stone - .22) * .008;
                    float aa = max(.0008, .7 * fwidth(distanceToJoint));
                    float width = tag == 7 ? .004 : .007;
                    float brick = smoothstep(width - aa, width + aa, distanceToJoint);
                    float variation = brickTone(floor(grid));
                    base *= (tag == 7 ? lerp(.96, 1.045, variation) : lerp(.78, 1.19, variation)) *
                            clamp(.46 + pigment.r * 1.46 + .30 * stone, .45, 1.47);
                    float3 mortar = tag == 7 ? lerp(base, float3(.17, .17, .14), .55)
                                             : float3(.18, .158, .127) * (.68 + stone * .66);
                    base = lerp(mortar, base, brick);
                    float ledge = smoothstep(width, width + .012, distanceToJoint);
                    float2 bevel = (edge.x < edge.y ? float2(sign(.5 - frac(grid.x)), 0)
                                                    : float2(0, sign(.5 - frac(grid.y)))) *
                                   (1 - ledge) * .28;
                    grainNormal += axis == 0   ? float3(0, bevel.y, bevel.x)
                                   : axis == 1 ? float3(bevel.x, 0, bevel.y)
                                               : float3(bevel.x, bevel.y, 0);
                    sm = lerp(.18, sm + .06 * variation, brick);
                }
                else if (tag == 11)
                {
                    float3 paint = SAMPLE_TEXTURE2D(_Prints, sampler_Prints, i.uv).rgb;
                    float faded = smoothstep(.13, .48, stone + macro * .34);
                    base = paint * (.72 + pigment * .45 + stone * .36);
                    base = lerp(base, float3(.39, .31, .21) * (.78 + pigment * .53), faded * .30);
                }
                else if (tag == 5)
                    base = SAMPLE_TEXTURE2D(_Prints, sampler_Prints, i.uv).rgb;
                else if (tag == 8)
                {
                    float3 nw = normalize(TransformObjectToWorldNormal(n));
                    float3 eyes = GetWorldSpaceNormalizeViewDir(i.w);
                    float glancing = pow(1 - abs(dot(nw, eyes)), 3);
                    float band = smoothstep(.26, .82, reflect(-eyes, nw).y * .5 + .50);
                    base = lerp(base * .66, float3(.11, .19, .205), .30 * band + .54 * glancing);
                    sm = .81;
                }
                else
                {
                    base *= tag == 6   ? .77 + .50 * macro + .54 * stone
                            : tag == 0 ? .86 + .29 * stone
                                       : clamp(.44 + pigment * 1.53, .45, 1.46);
                    if (tag == 6)
                        base = lerp(base, base * float3(.51, .77, .61),
                                    smoothstep(.28, .68, macro + .40 * stone) * .42);
                }
                float wet = WeatherAt(i.w);
                if (tag != 5 && tag != 8)
                {
                    base *= 1 - wet * (.075 + .11 * max(n.y, 0));
                    sm = lerp(sm, .68, wet * (.14 + .52 * max(n.y, 0)));
                }
                n = normalize(n + grainNormal - n * dot(n, grainNormal));
                float3 normalWS = normalize(TransformObjectToWorldNormal(n));
                SurfaceData s = (SurfaceData)0;
                s.albedo = base;
                s.normalTS = half3(0, 0, 1);
                s.occlusion = 1;
                s.smoothness = saturate(sm);
                s.metallic = i.m.x;
                s.alpha = 1;
                s.emission = base * i.m.z;
                InputData d = (InputData)0;
                d.positionWS = i.w;
                d.positionCS = i.p;
                d.normalWS = normalWS;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.w);
                d.shadowCoord = TransformWorldToShadowCoord(i.w);
                d.bakedGI = SampleSH(normalWS);
                d.vertexLighting = VertexLighting(i.w, normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p);
                d.shadowMask = 1;
                half4 lit = UniversalFragmentPBR(d, s);
                lit.rgb *= FrontShadow(i.w);
                lit.rgb = WetQuay(i.w, normalWS, d.viewDirectionWS, lit.rgb);
                return lit;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
