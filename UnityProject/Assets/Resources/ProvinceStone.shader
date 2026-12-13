Shader "Orbit/ProvinceStone"
{
    Properties
    {
        _Grain ("Grain and minerals", 2D) = "white" {}
        _Snow ("Wind-carved firn", 2D) = "white" {}
        _Relief ("Rock normal XY and displacement", 2D) = "gray" {}
        _Facies ("Provincial mineral facies", Float) = 0
        _SurveyPigment ("Local mineral", Color) = (.64, .37, .19, 1)
        _Ice ("Ice facies", Float) = 0
        _BedOffset ("Strike", Float) = 0
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }
        Cull Off
        Pass
        {
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FieldWeather.hlsl"
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            TEXTURE2D(_Relief);
            SAMPLER(sampler_Relief);
            TEXTURE2D(_Snow);
            SAMPLER(sampler_Snow);
            CBUFFER_START(UnityPerMaterial)
                float4 _SurveyPigment;
                float _Ice, _BedOffset, _Facies;
            CBUFFER_END
            struct A
            {
                float4 p : POSITION;
                float3 n : NORMAL;
                float4 c : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float3 w : TEXCOORD0;
                float3 local : TEXCOORD1;
                float3 n : TEXCOORD2;
                float4 c : TEXCOORD3;
                float2 uv : TEXCOORD4;
            };
            V vert(A a)
            {
                V o;
                o.w = TransformObjectToWorld(a.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(a.n);
                o.c = a.c;
                o.uv = a.uv;
                o.local = a.p.xyz;
                return o;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 up = normalize(i.local), n = normalize(i.n) * (front ? 1 : -1),
                       v = SafeNormalize(_WorldSpaceCameraPos - i.w);
                float3 weight = pow(abs(n), 4);
                weight /= max(.0001, weight.x + weight.y + weight.z);
                // The displaced photographic grain breaks the edges of each deposit across
                // exposed faces. Each projection is measured in metres on the planet.
                float3 p = i.local * .265;
                float3 stone = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, p.yz).rgb * weight.x +
                               SAMPLE_TEXTURE2D(_Grain, sampler_Grain, p.xz).rgb * weight.y +
                               SAMPLE_TEXTURE2D(_Grain, sampler_Grain, p.xy).rgb * weight.z;
                float3 sx = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, p.yz).rgb;
                float3 sy = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, p.xz).rgb;
                float3 sz = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, p.xy).rgb;
                float relief = dot(float3(sx.b, sy.b, sz.b), weight);
                float3 detail = float3(0, sx.r * 2 - 1, sx.g * 2 - 1) * weight.x +
                                float3(sy.r * 2 - 1, 0, sy.g * 2 - 1) * weight.y +
                                float3(sz.r * 2 - 1, sz.g * 2 - 1, 0) * weight.z;
                float top = smoothstep(.18, .86, dot(n, up) + .17 * (relief - .45));
                n = normalize(n + (detail - n * dot(n, detail)) * lerp(.80, .54, _Ice));
                float grain = dot(stone, float3(.29, .57, .14));
                float altitude = length(i.local);
                float strike = dot(i.local, float3(.22, -.18, .18));
                float dip = altitude * 1.68 + strike + _BedOffset + sin(strike * .61) * 1.35 +
                            sin(i.local.z * .24 - i.local.y * .13) * .84 + (relief - .5) * 2.2;
                float layer = .5 + .5 * sin(dip + sin(dip * .43) * .54);
                float fine = smoothstep(.74, .97, .5 + .5 * sin(dip * 3.13 + relief * 2.5));
                fine *= 1 - smoothstep(.55, 2.8, fwidth(dip * 3.13));
                float fracture =
                    smoothstep(.89, .985, .5 + .5 * sin(strike * 2.97 + altitude * .21 + relief * 4));
                float3 dust = lerp(float3(.61, .31, .16), .22 + _SurveyPigment.rgb * .83, .44);
                float3 earth =
                    (stone * float3(1.16, .86, .69) + dust * (.08 + .15 * layer)) * (.80 + .56 * layer);
                earth *= 1 - fracture * .18;
                earth += fine * (.035 + .062 * relief) * float3(1, .77, .52);
                if (_Facies > .5 && _Facies < 1.5)
                    earth = lerp(earth, earth * float3(1.32, 1.27, 1.14) + .043, .72);
                if (_Facies > 1.5 && _Facies < 2.5)
                    earth = lerp(earth, grain * float3(.73, .79, .81), .66);
                float snow = SAMPLE_TEXTURE2D(_Snow, sampler_Snow, p.xz * .84 + i.local.y * .032).r;
                float vein =
                    smoothstep(.915, .992, .5 + .5 * sin(dip * .65 + relief * 3.75 + sin(strike * 1.6)));
                float3 turquoise = lerp(float3(.052, .175, .25), float3(.33, .64, .73),
                                        saturate(.095 + .44 * relief + grain * .70 + i.uv.y * .19));
                turquoise = lerp(turquoise, float3(.66, .81, .83), vein * (.24 + .45 * relief));
                turquoise *= .80 + .39 * saturate((grain - .026) * 3.25) + .13 * fine;
                if (_Facies > .5 && _Facies < 1.5)
                    turquoise = lerp(turquoise, grain * float3(.83, .97, 1.1) + .19, .48);
                float windpacked = saturate(snow * .62 + relief * .36 + (grain - .18) * .31);
                float3 ice =
                    lerp(turquoise, lerp(float3(.38, .52, .61), float3(.89, .92, .95), windpacked), top);
                float3 color = lerp(earth, ice, _Ice);
                color *= lerp(.83, 1.08, max(i.c.r, i.c.g));
                bool leaf = i.c.a > .5 && i.c.a < .8 && _Ice < .5;
                if (leaf)
                    color = i.c.rgb * (.50 + 1.20 * grain);
                SurfaceData s = (SurfaceData)0;
                s.albedo = color;
                s.smoothness = leaf ? .24 : lerp(.25 + .06 * layer, .67 - .33 * top, _Ice);
                s.normalTS = half3(0, 0, 1);
                s.occlusion = 1;
                s.alpha = 1;
                float rim = pow(1 - saturate(dot(n, v)), 3);
                s.emission = _Ice * (1 - top) * float3(.021, .083, .112) * (.48 + .52 * rim);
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
                lit.rgb *= FrontShadow(i.w);
                return lit;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
