Shader "Orbit/RallyRoad"
{
    Properties
    {
        _Surface ("Quay aggregate", 2D) = "gray" {}
        _CourseLength ("Loop length", Float) = 794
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
            Name "Harbour asphalt"
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            Cull Back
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
            TEXTURE2D(_Surface);
            SAMPLER(sampler_Surface);
            CBUFFER_START(UnityPerMaterial)
                float _CourseLength;
            CBUFFER_END
            struct A
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float2 width : TEXCOORD1;
            };
            struct V
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 road : TEXCOORD2;
                float2 width : TEXCOORD3;
            };
            V vert(A a)
            {
                V o;
                o.world = TransformObjectToWorld(a.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(a.normal);
                o.road = a.uv;
                o.width = a.width;
                return o;
            }
            float band(float signedDistance, float aa)
            {
                return 1 - smoothstep(-aa, aa, signedDistance);
            }
            half4 frag(V i) : SV_Target
            {
                float across = i.road.x, s = i.road.y, halfWidth = i.width.x, edge = abs(across) - halfWidth;
                float2 tile = float2(across, s);
                float3 gravel = SAMPLE_TEXTURE2D(_Surface, sampler_Surface, tile * .31).rgb;
                float grit = dot(gravel, float3(.28, .56, .16));
                float macro = SAMPLE_TEXTURE2D(_Surface, sampler_Surface, tile * float2(.043, .022) + .27).g;
                float aggregate = saturate(.32 + grit * 2.1 + macro * .43);
                float aa = clamp(max(fwidth(across), fwidth(s)) * .53, .018, .42);
                float road = band(edge, aa), shoulder = 1 - road;
                float wheel =
                    exp(-pow((abs(across) - halfWidth * .42) * .88, 2)) * smoothstep(0, .55, aggregate);
                float3 asphalt =
                    lerp(float3(.038, .050, .053), float3(.090, .109, .111), aggregate) * lerp(1, .73, wheel);
                float broken = smoothstep(.22, .71, grit + .34 * macro);
                float3 verge = lerp(float3(.18, .135, .083), float3(.37, .315, .209), broken);
                float3 albedo = lerp(verge, asphalt, road);
                float white = band(abs(edge + .53) - .087, aa);
                float marker =
                    band(abs(across) - .065, aa) * band(abs(frac((s - 2.1) / 9.) - .5) - .18, aa * .09);
                float pitGrid = band(abs(abs(across) - halfWidth * .49) - .84, aa) *
                                band(abs(frac((s + 2.) / 5.) - .5) - .019, aa * .12) *
                                smoothstep(_CourseLength - 45., _CourseLength - 34., s);
                float wear = lerp(.64, .93, broken);
                albedo = lerp(albedo, float3(.78, .79, .69), white * wear);
                albedo = lerp(albedo, float3(.83, .54, .18), max(marker, pitGrid) * road * wear);
                float curb = band(abs(edge - .27) - .29, aa);
                float curbStripe = step(.5, frac(s / 3.5));
                albedo =
                    lerp(albedo,
                         lerp(float3(.73, .44, .14), float3(.69, .68, .57), curbStripe) * lerp(.67, 1, broken),
                         curb * .92);
                float checker = (floor((across + 10.) / .62) + floor((s + .93) / .62)) * .5;
                float start = band(min(abs(_CourseLength - s), abs(s)) - .70, aa) * road;
                albedo = lerp(albedo,
                              lerp(float3(.04, .064, .066), float3(.81, .812, .72), step(.45, frac(checker))),
                              start * wear);
                float rough =
                    saturate(.24 + wheel * .10 + WeatherAt(i.world) * (.11 + .18 * broken) - shoulder * .09);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.smoothness = rough;
                surface.normalTS = half3(0, 0, 1);
                surface.occlusion = 1;
                surface.alpha = 1;
                InputData input = (InputData)0;
                input.positionWS = i.world;
                input.positionCS = i.position;
                input.normalWS = normalize(i.normal);
                input.viewDirectionWS = SafeNormalize(_WorldSpaceCameraPos - i.world);
                input.bakedGI = SampleSH(input.normalWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.world);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.position);
                input.shadowMask = 1;
                half4 lit = UniversalFragmentPBR(input, surface);
                lit.rgb *= FrontShadow(i.world);
                return lit;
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
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 vert(float4 p : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(p.xyz);
            }
            half4 frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
