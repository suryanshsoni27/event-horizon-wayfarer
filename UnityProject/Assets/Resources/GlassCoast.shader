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
                if (material > 7.5)
                {
                    // Parallax through the glass. Mullions, shadow boxes, pulled blinds and
                    // occupied floors are fixed to the building, even during an origin shift.
                    float3 look = TransformWorldToObjectDir(v);
                    float2 grid = float2(uv.x * .388, uv.y * .291);
                    float2 pane = frac(grid);
                    float2 aa = min(.23, fwidth(grid));
                    float2 open = smoothstep(.035 - aa, .065 + aa, min(pane, 1 - pane));
                    float hash = frac(52.982 * frac(dot(floor(grid), float2(.06711, .005837))));
                    float2 room = pane - float2(look.x + look.z, look.y) * .26;
                    float blind = smoothstep(.64, .66, room.y + .22 * hash);
                    float side = smoothstep(.012, .18, min(room.x, 1 - room.x));
                    float occupied = smoothstep(.44, .49, hash);
                    float fres = pow(1 - saturate(dot(v, n)), 3);
                    float3 sky = lerp(
                        float3(.038, .098, .123), float3(.46, .66, .72),
                        saturate(dot(reflect(-v, n), TransformObjectToWorldDir(float3(0, 1, 0))) * 1.6 + .45));
                    float3 apartment = lerp(float3(1, .51, .25), float3(.49, .84, .96), step(.82, hash));
                    light += open.x * open.y *
                             (sky * (.21 + .53 * fres) + apartment * occupied * side * (.14 + .55 * blind));
                    base *= .42 + .58 * open.x * open.y;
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
                lit.rgb =
                    lerp(lit.rgb, half3(.45, .545, .595) * (.75 + .25 * saturate(_MainLightColor.r)), mist);
                return lit;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
