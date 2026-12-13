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
                return UniversalFragmentPBR(d, s);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
