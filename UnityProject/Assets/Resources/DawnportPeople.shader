Shader "Orbit/DawnportPeople"
{
    Properties
    {
        _BaseColor ("Garment dye or complexion", Color) = (1, 1, 1, 1)
        _Accent ("Woven shoulder panel", Color) = (.53, .64, .64, 1)
        _BaseMap ("Face colour", 2D) = "white" {} [Normal]
        _BumpMap ("Skin pores", 2D) = "bump" {}
        _Mode ("Face, jacket, trousers or boots", Float) = 0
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
            Name "Moving skinned textiles and face"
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _Accent;
                float _Mode;
            CBUFFER_END
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            struct Vertex
            {
                float4 position : POSITION;
                half3 normal : NORMAL;
                half4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                float4 pattern : TEXCOORD2;
            };
            struct Fragment
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 tangent : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float4 pattern : TEXCOORD4;
            };
            Fragment vert(Vertex i)
            {
                Fragment o;
                o.world = TransformObjectToWorld(i.position.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.tangent =
                    half4(TransformObjectToWorldDir(i.tangent.xyz), i.tangent.w * GetOddNegativeScale());
                o.uv = i.uv;
                o.pattern = i.pattern;
                return o;
            }
            float thread(float x, float radius)
            {
                return 1 - smoothstep(radius, radius + max(fwidth(x), .00035), abs(x));
            }
            half4 frag(Fragment i) : SV_Target
            {
                half3 n = normalize(i.normal), view = GetWorldSpaceNormalizeViewDir(i.world);
                half3 color = _BaseColor.rgb;
                half gloss = .26h;
                if (_Mode < .5)
                {
                    color *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                    half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), .61h);
                    half3 t = normalize(i.tangent.xyz), b = cross(n, t) * i.tangent.w;
                    n = normalize(t * normalTS.x + b * normalTS.y + n * normalTS.z);
                    gloss = .35h;
                }
                else
                {
                    float3 p = i.pattern.xyz;
                    float x = abs(p.x), y = p.y, z = p.z;
                    float front = smoothstep(-.012, .034, z);
                    float yokeHeight = .747 - .046 * saturate(x / .135) + .014 * cos(13 * z);
                    float yoke = 1 - smoothstep(yokeHeight - .004, yokeHeight + .004, y);
                    float trunk = 1 - smoothstep(.125, .161, x);
                    float clothline = 0;
                    if (_Mode < 1.5)
                    {
                        color = lerp(_Accent.rgb, color, yoke);
                        float side = thread(x - (.075 + .018 * cos(16 * y)), .0018) * front * trunk;
                        float placket = thread(p.x, .0070) * front;
                        float stitch = thread(x - .0088, .00085) * front;
                        float shoulder = thread(y - yokeHeight, .0037);
                        float lower = thread(y - (.532 + .009 * cos(16 * p.x)), .0028) * trunk;
                        float reflective = thread(x - .185, .005) * smoothstep(.648, .692, y) *
                                           step(.5, frac(i.pattern.w * .5));
                        color = lerp(color, half3(.59, .57, .41), reflective * .73);
                        color *= 1 - placket * .34;
                        clothline = side * .37 + stitch * .36 + shoulder * .39 + lower * .35;
                    }
                    else if (_Mode < 2.5)
                    {
                        float knee = .283 + .018 * sin(p.x * 38);
                        float reinforced =
                            smoothstep(.103, .122, y) * (1 - smoothstep(knee + .052, knee + .057, y)) * front;
                        color *= 1 - reinforced * .18;
                        clothline = thread(y - knee, .0025) * front * .37 + thread(x - .114, .0018) * .27;
                    }
                    float2 cloth = float2((p.x + p.z * .8) * 718, p.y * 970 + p.z * 175);
                    float filter = 1 - smoothstep(.2, .9, max(fwidth(cloth.x), fwidth(cloth.y)));
                    float twill = sin(cloth.y * 3.14159) * cos((cloth.x + cloth.y * .37) * 3.14159);
                    float fade = .99 + .044 * sin(p.y * 132 + p.z * 81 + sin(p.x * 141)) +
                                 .025 * sin(p.x * 191 + p.y * 63);
                    color *= fade * (1 + filter * twill * .085);
                    color += clothline * (_Accent.rgb * .52 + half3(.043, .038, .028));
                    gloss = _Mode > 2.5 ? .36h : .22h;
                }
                InputData d = (InputData)0;
                d.positionWS = i.world;
                d.positionCS = i.clip;
                d.normalWS = n;
                d.viewDirectionWS = view;
                d.shadowCoord = TransformWorldToShadowCoord(i.world);
                d.shadowMask = half4(1, 1, 1, 1);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                d.vertexLighting = VertexLighting(i.world, n);
                Light sun = GetMainLight(d.shadowCoord);
                half wrap = saturate((dot(n, sun.direction) + .45h) / 1.45h) - saturate(dot(n, sun.direction));
                half skin = 1 - step(.5h, _Mode);
                // Daylight reflected by the quay and water still reaches the shadowed face and folds.
                d.bakedGI = max(SampleSH(n), half3(.22h, .23h, .25h));
                d.bakedGI += skin * (half3(.09h, .065h, .052h) +
                                     sun.color * half3(.54h, .28h, .19h) * wrap * sun.shadowAttenuation);
                SurfaceData s = (SurfaceData)0;
                s.albedo = color;
                s.normalTS = half3(0, 0, 1);
                s.occlusion = 1;
                s.smoothness = gloss;
                s.alpha = 1;
                return UniversalFragmentPBR(d, s);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
