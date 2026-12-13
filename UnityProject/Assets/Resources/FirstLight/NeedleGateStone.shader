Shader "Orbit/Needle Gate Intertidal Limestone"
{
    Properties
    {
        _BaseMap ("Exposed limestone", 2D) = "white" {}
        _Relief ("Scanned normal XY and height", 2D) = "gray" {}
        _Datum ("Water level", Float) = 0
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Relief);
            SAMPLER(sampler_Relief);
            CBUFFER_START(UnityPerMaterial)
                float _Datum;
            CBUFFER_END
            struct A
            {
                float4 p : POSITION;
                float3 n : NORMAL;
            };
            struct V
            {
                float4 pos : SV_POSITION;
                float3 p : TEXCOORD0;
                float3 w : TEXCOORD1;
                half3 n : TEXCOORD2;
            };
            V vert(A a)
            {
                V o;
                o.w = TransformObjectToWorld(a.p.xyz);
                o.pos = TransformWorldToHClip(o.w);
                o.n = a.n;
                o.p = a.p.xyz;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 weights = pow(abs(n), 4);
                weights /= max(.001, dot(weights, 1));
                float3 p = i.p;
                p.y -= _Datum;
                float3 uv = p * .119;
                float3 stone = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv.zy).rgb * weights.x +
                               SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv.xz).rgb * weights.y +
                               SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv.xy).rgb * weights.z;
                float4 r1 = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, uv.zy);
                float4 r2 = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, uv.xz);
                float4 r3 = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, uv.xy);
                float grit = dot(stone, float3(.26, .52, .22));
                float fold = sin(p.x * .13 + p.z * .1) + .52 * sin(p.z * .29 - p.x * .07);
                float bed = p.y * .62 + p.x * .12 + p.z * .09 + fold * .83 + grit * 2.4;
                float seam = smoothstep(.23, .77, abs(sin(bed + .31 * sin(bed * 1.72))));
                float pocket =
                    SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, (p.xy + p.zx * float2(.36, .17)) * .044).r;
                float layer = saturate(.32 + .22 * seam + (pocket - .24) * 1.42 + .14 * fold);
                float moss = smoothstep(.45, .90, n.y) * smoothstep(.07, .24, grit);
                float wet = 1 - smoothstep(.5, 2.25, p.y + .35 * sin(p.x * 1.8 + p.z * .7));
                float3 alb = lerp(float3(.39, .33, .269), float3(.61, .53, .419), layer) * (.49 + grit * 1.48);
                alb = lerp(alb, alb * float3(.59, .78, .41), moss * .52);
                alb *= lerp(1, .49, wet);
                float2 a = r1.rg * 2 - 1, b = r2.rg * 2 - 1, c = r3.rg * 2 - 1;
                float3 detail = float3(0, a.y, a.x) * weights.x + float3(b.x, 0, b.y) * weights.y +
                                float3(c.x, c.y, 0) * weights.z;
                float3 nw =
                    normalize(TransformObjectToWorldNormal(normalize(n + .32 * (detail - n * dot(n, detail)))));
                SurfaceData s = (SurfaceData)0;
                s.albedo = alb;
                s.normalTS = half3(0, 0, 1);
                s.occlusion = .85 + .15 * layer;
                s.alpha = 1;
                s.smoothness = lerp(.20, .57, wet);
                InputData d = (InputData)0;
                d.positionWS = i.w;
                d.positionCS = i.pos;
                d.normalWS = nw;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.w);
                d.shadowCoord = TransformWorldToShadowCoord(i.w);
                d.bakedGI = SampleSH(nw) + float3(.093, .119, .143) * (.42 + .58 * saturate(n.y + .43));
                d.shadowMask = 1;
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos);
                return UniversalFragmentPBR(d, s);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
