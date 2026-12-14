Shader "Orbit/DawnportPeople"
{
    Properties
    {
        _BaseColor ("Garment dye or complexion", Color) = (1, 1, 1, 1)
        _Accent ("Woven shoulder panel", Color) = (.53, .64, .64, 1)
        _BaseMap ("Face colour", 2D) = "white" {} [Normal]
        _BumpMap ("Skin pores", 2D) = "bump" {}
        _Mode ("Facial hair, face, jacket, trousers or boots", Float) = 0
        _Pack ("Sewn shoulder straps", Float) = 0
        _Features ("Fitted facial fibers and complexion", Vector) = (0, .3, .2, .52)
        _Livery ("Exchange vest", 2D) = "white" {}
        _Hem ("Uniform trouser seam", Color) = (0, 0, 0, 0)
        _EyePlane ("Eye position and performer height", Vector) = (0, 0, 0, 1)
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
                float4 _BaseColor, _Accent, _EyePlane, _Hem, _Features;
                float _Mode, _Pack;
            CBUFFER_END
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_Livery);
            SAMPLER(sampler_Livery);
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
            float _LanternPortrait;
            #include "HarbourPortrait.hlsl"
            half4 frag(Fragment i) : SV_Target
            {
                half3 n = normalize(i.normal), view = GetWorldSpaceNormalizeViewDir(i.world);
                half3 color = _BaseColor.rgb;
                half gloss = .26h;
                half metallicAmount = 0;
                if (_Mode < -4.5)
                    return half4(Iris(i.uv, n, view, color), 1);
                else if (i.pattern.w < -.5)
                {
                    float side = abs(i.pattern.x);
                    float span = i.pattern.y;
                    float tag = -i.pattern.w;
                    float aa = 1 - smoothstep(.0018, .006, fwidth(span));
                    float stitches = thread(side - .78, .048) * (.61 + .39 * cos(span * 1110) * aa);
                    if (tag > 4.5)
                    {
                        color = tag > 5.5 ? half3(.076, .015, .011) : half3(.321, .257, .194);
                        color *= 1 - .69 * i.pattern.y;
                        gloss = .25;
                    }
                    else if (tag < 1.5)
                    {
                        color = half3(.029, .024, .022) * (.86 + .16 * sin(span * 1880) * aa);
                        color += stitches * half3(.212, .114, .044);
                        gloss = .19;
                    }
                    else if (tag > 3.5)
                    {
                        color = half3(.41, .174, .064) * (.81 + .18 * cos(span * 2070) * aa);
                        gloss = .28;
                    }
                    else
                    {
                        float teeth =
                            tag < 2.5 ? 1 : .64 + .35 * cos(span * 1424 + 3.1 * step(0, i.pattern.x)) * aa;
                        color = (tag < 2.5 ? half3(.51, .273, .109) : half3(.273, .255, .215)) * teeth;
                        gloss = .49;
                        metallicAmount = .54;
                    }
                    color *= 1 - .39 * side * side;
                }
                else if (_Mode < .5)
                {
                    Dermis(i, view, n, color, gloss);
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
                    if (_Mode > 3.5)
                    {
                        // Lantern Steps residents wear striped knits, checked shirts or a
                        // single-colour field coat. Each pattern follows the skinned surface.
                        float stripe = sin(y * 181 + .17 * sin(p.x * 36));
                        float warp = sin(p.x * 147 + z * 58 + .12 * sin(y * 43));
                        float weave = _Mode < 4.5   ? smoothstep(.27, .47, stripe)
                                      : _Mode < 5.5 ? (.36 * step(.58, stripe) + .56 * step(.30, warp))
                                                    : .19 * (1 - yoke);
                        color = lerp(color, _Accent.rgb, weave * .63);
                        float collar = smoothstep(.757, .765, y) * trunk;
                        color = lerp(color, _Accent.rgb, .70 * collar);
                        clothline = thread(y - .50, .003) * .24 + .33 * thread(x - .115, .0013) * trunk;
                    }
                    else if (_Mode < 1.5)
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
                    if (_Mode > 6.5)
                    {
                        // Use the garment's bind coordinates, so Oran's pockets and insignia
                        // bend with him and never expose a flat panel through the collar.
                        float2 at = float2(.5 + 3.55 * p.x, (y - .504) * 3.34);
                        float vest = smoothstep(.492, .513, y) * (1 - smoothstep(.758, .812, y));
                        vest *= 1 - smoothstep(.106, .129, x);
                        float throat = 1 - smoothstep(.074, .095, y - .695 - abs(p.x) * .83);
                        float3 cotton = SAMPLE_TEXTURE2D(_Livery, sampler_Livery, saturate(at)).rgb;
                        color = lerp(color, lerp(_BaseColor.rgb * .52, cotton, front), vest * throat);
                        clothline *= 1 - vest;
                    }
                    if (_Hem.a > .5)
                    {
                        float edge = .515 + sin(p.x * 21) * .003 + sin(z * 29) * .002;
                        float belt = smoothstep(edge - .007, edge - .005, y) *
                                     (1 - smoothstep(edge + .009, edge + .011, y));
                        float lower = 1 - smoothstep(edge - .002, edge + .002, y);
                        color = lerp(color, _Hem.rgb * (.96 + .04 * sin(p.x * 65)), lower);
                        color = lerp(color, half3(.048, .037, .024), belt);
                        clothline *= 1 - lower;
                    }
                    if (_Pack > .5)
                    {
                        // The webbing is sewn to the cloth in bind space. The return strap,
                        // edge stitching and buckles flex with the shoulder of each wearer.
                        float drop = saturate((.715 - y) * 6.7);
                        float at = x - (.071 + .052 * drop * drop + .003 * sin(23 * y));
                        float height = smoothstep(.552, .586, y) * (1 - smoothstep(.831, .873, y));
                        float strap = thread(at, .0125) * height;
                        float piping = thread(abs(at) - .009, .00085);
                        float glint = 1 - smoothstep(.001, .004, abs(at + .009));
                        half3 weave = half3(.057, .048, .041) + piping * half3(.221, .134, .065) + .038 * glint;
                        float clasp = thread(y - .684, .009) * thread(at, .014);
                        clasp -= thread(y - .684, .005) * thread(at, .009);
                        color *= 1 - .32 * thread(at + .003, .015) * height;
                        color = lerp(color, weave, strap);
                        color = lerp(color, half3(.65, .40, .19), saturate(clasp) * front);
                        clothline *= (1 - strap);
                    }
                    float2 cloth = float2((p.x + p.z * .8) * 718, p.y * 970 + p.z * 175);
                    float filter = 1 - smoothstep(.2, .9, max(fwidth(cloth.x), fwidth(cloth.y)));
                    float twill = sin(cloth.y * 3.14159) * cos((cloth.x + cloth.y * .37) * 3.14159);
                    float fade = .99 + .044 * sin(p.y * 132 + p.z * 81 + sin(p.x * 141)) +
                                 .025 * sin(p.x * 191 + p.y * 63);
                    color *= fade * (1 + filter * twill * .085);
                    color += clothline * (_Accent.rgb * .52 + half3(.043, .038, .028));
                    gloss = _Mode > 2.5 && _Mode < 3.5 ? .36h : .22h;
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
                half outline = 1 - saturate(dot(n, view));
                half softKey = saturate(dot(n, normalize(view + half3(.45, .62, -.14))));
                d.bakedGI += _LanternPortrait * (half3(.32, .215, .14) * softKey * (.38 + .62 * skin) +
                                                 half3(.12, .22, .31) * outline * outline);
                s.smoothness = gloss;
                s.metallic = metallicAmount;
                // The forehead and cheeks see the sky and warm bounce from the quay
                // even in short-distance view. Temper direct backscatter in silhouette.
                d.bakedGI += skin * half3(.105, .064, .048) * saturate(dot(n, view) + .12h);
                // Local diffusion fills concave sockets and the neck with a little
                // bounced skin colour. Scale it with irradiance for night scenes.
                if (skin > .5 && i.pattern.w >= 0)
                {
                    float3 local = i.pattern.xyz * float3(1, 1, -1) * _EyePlane.w - _EyePlane.xyz;
                    float plane = 1 - smoothstep(.008, .050, local.z);
                    float orbital = BellFall(float2((abs(local.x) - .023) / .035, local.y / .016));
                    float cervical = BellFall(float2(local.x / .072, (local.y + .142) / .029));
                    float field = (orbital * .78 + cervical * .33) * plane;
                    s.emission = color * field * min(1.4h, .46h + d.bakedGI.g);
                }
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
