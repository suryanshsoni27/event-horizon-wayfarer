Shader "Orbit/Saltglass Interior"
{
    Properties
    {
        _Materials ("Wood, plaster, linen and terrazzo", 2D) = "white" {}
        _Surface ("Material scan normals and roughness", 2D) = "gray" {}
        _Prints ("Prints and enamel signs", 2D) = "white" {}
        _Curtains ("Daylight admitted", Range (0, 1)) = 1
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "LanternPaving.hlsl"
            TEXTURE2D(_Materials);
            SAMPLER(sampler_Materials);
            TEXTURE2D(_Surface);
            SAMPLER(sampler_Surface);
            TEXTURE2D(_Prints);
            SAMPLER(sampler_Prints);
            CBUFFER_START(UnityPerMaterial)
                float _Curtains;
            CBUFFER_END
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
                float4 pos : SV_POSITION;
                float3 w : TEXCOORD0;
                float3 p : TEXCOORD1;
                half3 n : TEXCOORD2;
                float4 c : COLOR;
                float2 uv : TEXCOORD3;
                float4 m : TEXCOORD4;
            };
            V vert(A a)
            {
                V o;
                o.w = TransformObjectToWorld(a.p.xyz);
                o.pos = TransformWorldToHClip(o.w);
                o.p = a.p.xyz;
                o.c = a.c;
                o.uv = a.uv;
                o.n = a.n;
                o.m = a.m;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float tag = round(i.m.w);
                float3 n = normalize(i.n);
                float3 col = SRGBToLinear(i.c.rgb);
                float sm = i.m.y;
                float3 an = abs(n);
                if (tag > .5 && tag < 4.5)
                {
                    float axis = an.y > max(an.x, an.z) ? 1 : an.x > an.z ? 0 : 2;
                    float2 surfaceUV = axis == 0 ? i.p.zy : axis == 1 ? i.p.xz : i.p.xy;
                    float scale = tag < 1.5 ? .46 : tag < 2.5 ? .47 : tag < 3.5 ? 2.15 : .82;
                    surfaceUV *= scale;
                    float id = tag - 1;
                    float2 offset = float2(fmod(id, 2), floor(id * .5));
                    float2 uv = (offset + lerp(.002, .998, frac(surfaceUV))) * .5;
                    float2 dx = ddx(surfaceUV) * .499, dy = ddy(surfaceUV) * .499;
                    float3 surface = SAMPLE_TEXTURE2D_GRAD(_Surface, sampler_Surface, uv, dx, dy).rgb;
                    float3 pigment = SAMPLE_TEXTURE2D_GRAD(_Materials, sampler_Materials, uv, dx, dy).rgb;
                    col *= clamp(.37 + 1.58 * pigment, .32, 1.75);
                    float2 slope = (surface.rg * 2 - 1) * (tag < 1.5   ? .28
                                                           : tag < 2.5 ? .22
                                                           : tag < 3.5 ? .36
                                                                       : .25);
                    float3 grain = axis == 0   ? float3(0, slope.y, slope.x)
                                   : axis == 1 ? float3(slope.x, 0, slope.y)
                                               : float3(slope.x, slope.y, 0);
                    n = normalize(n + grain - n * dot(n, grain));
                    sm = saturate(sm + (surface.b - .55) * -.24);
                }
                else if (tag > 4.5)
                    col = SAMPLE_TEXTURE2D(_Prints, sampler_Prints, i.uv).rgb;
                float3 nw = normalize(TransformObjectToWorldNormal(n));
                SurfaceData s = (SurfaceData)0;
                s.albedo = col;
                s.metallic = i.m.x;
                s.smoothness = sm;
                s.normalTS = half3(0, 0, 1);
                s.occlusion = 1;
                s.alpha = 1;
                s.emission = col * i.m.z;
                InputData d = (InputData)0;
                d.positionWS = i.w;
                d.positionCS = i.pos;
                d.normalWS = nw;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.w);
                d.shadowCoord = TransformWorldToShadowCoord(i.w);
                float inside = smoothstep(12.5, 14.3, i.p.y) * (1 - smoothstep(6, 8, abs(i.p.x))) *
                               (1 - smoothstep(5.5, 7, abs(i.p.z)));
                d.bakedGI = SampleSH(nw) + inside * float3(.13, .116, .089) * (.51 + .88 * _Curtains);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos);
                d.shadowMask = 1;
                d.vertexLighting = VertexLighting(i.w, nw);
                half4 lit = UniversalFragmentPBR(d, s);
                lit.rgb = WetQuay(i.w, nw, d.viewDirectionWS, lit.rgb);
                return lit;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
