Shader "Orbit/RoverCoachwork"
{
    Properties
    {
        [NoScaleOffset]
        _Marks ("Manufacturing marks", 2D) = "white" {} [NoScaleOffset]
        _Deck ("Aggregate surface", 2D) = "gray" {} [NoScaleOffset]
        _FieldWear ("Field enamel abrasion, dust and roughness", 2D) = "black" {}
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
            TEXTURE2D(_Deck);
            SAMPLER(sampler_Deck);
            TEXTURE2D(_FieldWear);
            SAMPLER(sampler_FieldWear);
            CBUFFER_START(UnityPerMaterial)
                float _Brake, _Reverse, _Wet;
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
                if (v.material.w < -.5h)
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
                s.emission = ink * v.material.z * signal;
                InputData d = (InputData)0;
                d.positionWS = v.world;
                d.positionCS = v.pos;
                d.normalWS = n;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(v.world);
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
