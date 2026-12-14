Shader "Orbit/Tide Service Pressure Suit"
{
    Properties
    {
        [NoScaleOffset]
        _Patch ("Woven Tide Service crest", 2D) = "white" {} [NoScaleOffset]
        _Weave ("Pressure garment weave", 2D) = "gray" {}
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
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float4 _TidePortUp, _TidePortSun, _StraitWeather;
            float _LanternEvening;
            float4x4 _LanternToQuay;
            TEXTURE2D(_Patch);
            SAMPLER(sampler_Patch);
            TEXTURE2D(_Weave);
            SAMPLER(sampler_Weave);
            struct A
            {
                float4 p : POSITION;
                half3 n : NORMAL;
                half4 c : COLOR;
                float2 uv : TEXCOORD0;
                float4 material : TEXCOORD1;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float3 w : TEXCOORD0;
                half3 n : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 c : COLOR;
                half4 material : TEXCOORD3;
                float3 local : TEXCOORD4;
            };
            V Vert(A a)
            {
                V o;
                o.w = TransformObjectToWorld(a.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(a.n);
                o.c = a.c;
                o.uv = a.uv;
                o.material = a.material;
                o.local = a.p.xyz;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                half3 ink = SRGBToLinear(i.c.rgb);
                half tag = i.material.w;
                half roughDetail = 0;
                half3 environment = 0;
                if (tag > .5h && tag < 1.5h)
                {
                    ink = SAMPLE_TEXTURE2D(_Patch, sampler_Patch, i.uv).rgb;
                }
                else if (tag > 1.5h && tag < 2.5h)
                {
                    float3 view = GetWorldSpaceNormalizeViewDir(i.w);
                    float3 r = reflect(-view, n);
                    float3 up = TransformObjectToWorldDir(float3(0, 1, 0));
                    half h = dot(r, up);
                    half fresnel = pow(1 - saturate(dot(n, view)), 4);
                    Light sun = GetMainLight();
                    // A broad horizon film reads on the dark laminate, even outside
                    // reflection-probe coverage; scene highlights still come from URP.
                    environment =
                        lerp(half3(.012, .024, .025), half3(.13, .205, .218), smoothstep(-.12, .34, h)) *
                        (.38h + fresnel * .64h);
                    environment += half3(.14, .105, .061) * exp2(-10 * abs(h + .03)) *
                                   lerp(.28, 1, saturate(dot(r, sun.direction)));
                    // Warm interference coating over smoked glass. The horizon follows
                    // Pelagos up independently of head pitch. No reflection camera.
                    if (_TidePortUp.w > .5)
                    {
                        float altitude = dot(r, _TidePortUp.xyz);
                        float3 polar = mul((float3x3)_LanternToQuay, r);
                        float angle = atan2(polar.x, polar.z);
                        float band = floor(angle * 8.5);
                        float roof = .082 + .35 * frac(sin(band * 33.7) * 705.2);
                        half aperture = smoothstep(roof - .032, roof + .027, altitude);
                        half3 sky = lerp(half3(.43, .56, .62), half3(.084, .19, .28), saturate(altitude));
                        sky *= 1 - .68 * _LanternEvening;
                        sky += .26 * pow(saturate(dot(r, _TidePortSun.xyz)), 32) * _TidePortSun.w;
                        sky += .05 * _StraitWeather.z;
                        half3 tone = lerp(half3(1.0, .59, .22), half3(.42, .79, .91), saturate(fresnel * 2));
                        half3 glare = sky * tone * aperture;
                        float light =
                            smoothstep(.85, .997, frac(angle * 71)) * smoothstep(.84, .99, frac(altitude * 52));
                        glare += half3(1, .47, .11) * (1 - aperture) * light * step(.02, altitude) * .36;
                        environment += glare * (.43 + .36 * fresnel);
                    }
                }
                else
                {
                    // Local projection is attached to the moving piece. Mip levels
                    // integrate the cloth grain and clearcoat marks at chase distance.
                    float3 surfNormal = abs(TransformWorldToObjectNormal(n));
                    float2 uv = surfNormal.x > surfNormal.z && surfNormal.x > surfNormal.y ? i.local.zy
                                : surfNormal.y > surfNormal.z                              ? i.local.xz
                                                                                           : i.local.xy;
                    half2 weave = SAMPLE_TEXTURE2D(_Weave, sampler_Weave, uv * (tag > 2.5 ? 3.8 : 1.9)).rg - .5;
                    roughDetail = weave.x * (tag > 2.5 ? .19 : .10);
                    ink *= 1 + weave.y * (tag > 2.5 ? .18 : .06);
                }
                SurfaceData s = (SurfaceData)0;
                s.albedo = ink;
                s.normalTS = half3(0, 0, 1);
                s.occlusion = 1;
                s.alpha = 1;
                s.metallic = i.material.x;
                s.smoothness = saturate(i.material.y + roughDetail);
                s.emission = ink * i.material.z + environment;
                InputData d = (InputData)0;
                d.positionWS = i.w;
                d.positionCS = i.p;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.w);
                d.normalWS = n;
                d.shadowCoord = TransformWorldToShadowCoord(i.w);
                d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p);
                d.shadowMask = 1;
                d.vertexLighting = VertexLighting(i.w, n);
                half4 lit = UniversalFragmentPBR(d, s);
                // The dielectric outer coating covers a tinted polarizer. Bound specular
                // energy on this material before HDR bloom (also on small sensor lenses).
                if (tag > 1.5h && tag < 2.5h)
                    lit.rgb = min(lit.rgb, half3(.76h, .83h, .88h));
                // Limit the other machined parts to the response of the coat and
                // prevent single-sample grazing highlights on the sub-pixel fittings.
                return half4(clamp(lit.rgb, 0.0h, 2.1h), 1.0h);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
