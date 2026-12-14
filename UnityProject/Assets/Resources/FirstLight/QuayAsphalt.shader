Shader "Orbit/Quay Asphalt"
{
    Properties
    {
        _Aggregate ("Weathered pavement scan", 2D) = "gray" {}
        _Chip ("Stone chips", 2D) = "gray" {}
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry+8"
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../FieldWeather.hlsl"
            TEXTURE2D(_Aggregate);
            SAMPLER(sampler_Aggregate);
            TEXTURE2D(_Chip);
            SAMPLER(sampler_Chip);
            struct A
            {
                float4 p : POSITION;
                float3 n : NORMAL;
                float2 uv : TEXCOORD0;
                float2 profile : TEXCOORD1;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float3 w : TEXCOORD0;
                float3 n : TEXCOORD1;
                float2 road : TEXCOORD2;
                float width : TEXCOORD3;
                float junction : TEXCOORD4;
            };
            V vert(A a)
            {
                V o;
                o.w = TransformObjectToWorld(a.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(a.n);
                o.road = a.uv;
                o.width = a.profile.x;
                o.junction = a.profile.y;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float across = i.road.x, metre = i.road.y;
                float2 tile = i.road * float2(.29, .24);
                float grit = SAMPLE_TEXTURE2D(_Aggregate, sampler_Aggregate, tile).g;
                float aggregate = SAMPLE_TEXTURE2D(_Aggregate, sampler_Aggregate, tile * .32 + .113).r;
                float intensity = .42 + grit * 1.35 + aggregate * .65;
                float rim = abs(across) - i.width, aa = clamp(fwidth(across) * .75, .012, .20);
                float3 base = float3(.089, .109, .111) * intensity;
                base *= 1 - .20 * exp(-pow((abs(across) - 2.04) * 2, 2));
                float chips = SAMPLE_TEXTURE2D(_Chip, sampler_Chip, i.road * .83).g;
                float deposit = SAMPLE_TEXTURE2D(_Chip, sampler_Chip, i.road * .105 + float2(.151, .327)).r;
                base *= .76 + .55 * sqrt(chips) + .57 * deposit;
                // Narrow tarred settlement cracks and two unevenly weathered resurfacing panels.
                float acrossAA = max(.016, aa);
                float transverse =
                    abs(frac((metre + .32 * sin(across * 1.63) + .18 * sin(across * 3.7 + metre * .12)) /
                             19.7) -
                        .5) *
                    19.7;
                float tar = (1 - smoothstep(.018, .040 + acrossAA, transverse)) *
                            smoothstep(.25, 1.6, abs(across + .5));
                float panelA = max(abs(across - 2.07) - 1.58, abs(metre - 25.2) - 2.42);
                float panelB = max(abs(across + 2.14) - 1.38, abs(metre - 52.1) - 3.15);
                float patchEdge = min(panelA, panelB) + (deposit - .18) * .055;
                float laid = 1 - smoothstep(-.021, .021 + acrossAA, patchEdge);
                float seam = 1 - smoothstep(.018, .045 + acrossAA, abs(patchEdge));
                base = lerp(base, base * float3(.66, .72, .76), laid * .70);
                base *= 1 - .34 * tar - .31 * seam;
                float shoulder = smoothstep(.04, .65, rim);
                base = lerp(base, float3(.27, .26, .203) * (.54 + grit + aggregate * .75), shoulder);
                float stripe = 1 - smoothstep(.065 - aa, .065 + aa, abs(rim + .31));
                float dash = (1 - smoothstep(.072 - aa, .072 + aa, abs(across))) *
                             (1 - smoothstep(.22, .25, abs(frac(metre / 7.5) - .5)));
                float wear = saturate(.34 + grit * 1.42 + chips * .96) * (1 - i.junction);
                float joints = 1 - smoothstep(.022, .052 + aa, abs(frac(metre / 32) - .5) * 32);
                base *= 1 - .42 * joints;
                float ribs = smoothstep(.6, .86, frac(metre * 1.6));
                base *= 1 - .24 * ribs * (1 - smoothstep(.09, .17, abs(rim + .59)));
                float cats = (1 - smoothstep(.07, .1 + aa, abs(across))) *
                             (1 - smoothstep(.08, .12 + aa, abs(frac(metre / 7.5) - .1) * 7.5));
                base = lerp(base, float3(.86, .84, .70), stripe * wear);
                base = lerp(base, float3(.91, .62, .23), dash * wear);
                float wet = WeatherAt(i.w);
                SurfaceData s = (SurfaceData)0;
                s.albedo = base * (1 - .18 * wet);
                s.smoothness = lerp(.24 + grit * .08 + seam * .16, .47 + .23 * deposit + .13 * laid, wet);
                s.normalTS = half3(0, 0, 1);
                s.occlusion = 1;
                s.emission = half3(1, .69, .28) * cats * wear;
                s.alpha = 1;
                InputData d = (InputData)0;
                d.positionWS = i.w;
                d.positionCS = i.p;
                d.normalWS = normalize(i.n);
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.w);
                d.shadowCoord = TransformWorldToShadowCoord(i.w);
                d.bakedGI = SampleSH(d.normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p);
                d.shadowMask = 1;
                half4 lit = UniversalFragmentPBR(d, s);
                lit.rgb *= FrontShadow(i.w);
                return lit;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
