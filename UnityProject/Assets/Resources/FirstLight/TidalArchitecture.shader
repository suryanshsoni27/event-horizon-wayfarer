Shader "Orbit/Tidal Architecture"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../TidePortSky.hlsl"
            struct A
            {
                float4 pos : POSITION;
                float3 n : NORMAL;
                float4 c : COLOR;
                float2 uv : TEXCOORD0;
                float4 m : TEXCOORD1;
            };
            struct V
            {
                float4 pos : SV_POSITION;
                float3 w : TEXCOORD0;
                half3 n : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 m : TEXCOORD3;
                half3 c : COLOR;
                float3 local : TEXCOORD4;
            };

            V vert(A v)
            {
                V o;
                o.local = v.pos.xyz;
                o.w = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = v.uv * max(1, v.m.xy);
                o.m = v.m;
                o.c = SRGBToLinear(v.c.rgb);
                return o;
            }
            float noise21(float2 v)
            {
                float3 h = frac(float3(v.xyx) * float3(.1731, .11369, .1847));
                h += dot(h, h.zyx + 33.3);
                return frac((h.x + h.y) * h.z);
            }
            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                float3 view = GetWorldSpaceNormalizeViewDir(i.w);
                float3 R = reflect(-view, n);
                Light sun = GetMainLight();
                float distance = length(_WorldSpaceCameraPos - i.w);
                float rain = _StraitWeather.x;
                float dusk = _LanternEvening;
                float inc = saturate(dot(n, sun.direction));
                float up = dot(n, _TidePortUp.xyz);
                float horizon = saturate(.34 + dot(R, _TidePortUp.xyz) * .85);
                half3 sky = lerp(half3(.096, .154, .19), half3(.63, .77, .84), horizon);
                sky = lerp(sky, half3(.052, .105, .185), dusk);
                float grazing = pow(1 - saturate(dot(n, view)), 4);
                half3 body = i.c * (lerp(.26, .105, dusk) + .15 * up + sun.color * inc * .43);
                if (i.m.w > .5)
                {
                    float2 aa = max(fwidth(i.uv), .0001);
                    float2 pane = floor(i.uv);
                    float2 f = frac(i.uv);
                    float random = noise21(pane + floor(i.local.xz * .005) * 41);
                    float crown = smoothstep(.09, .73, abs(dot(R, _TidePortUp.xyz)));
                    float stripe = (.4 + .6 * pow(abs(sin(R.x * 8 + R.z * 12)), 7));
                    float occlusion = smoothstep(.03, .26, horizon + stripe * .18 - .28);
                    sky *= lerp(.16, 1.04, occlusion) * (.51 + .46 * crown);
                    float band = frac(random * 16.136);
                    float2 borders = min(f, 1 - f);
                    float2 lines =
                        smoothstep(float2(.024, .063) - aa * .55, float2(.024, .063) + aa * .55, borders);
                    float recess = saturate(lines.x * lines.y);
                    float room = step(random, .26 + .32 * dusk + .28 * rain);
                    float blind = lerp(.46, .99, frac(random * 26.3));
                    float glass = smoothstep(.08, .15, f.y) * (1 - smoothstep(blind - .11, blind, f.y));
                    float ceiling = smoothstep(.77, .87, f.y) * (1 - smoothstep(.9, 1, f.y));
                    float level = smoothstep(.06, .24, f.y);
                    half3 warm = lerp(half3(1, .46, .18), half3(.31, .73, .85), step(.78, frac(random * 73)));
                    float detail = 1 - smoothstep(.28, .91, max(aa.x, aa.y));
                    half3 lit = warm * room * (.66 + dusk * .72 + rain * .54) *
                                lerp(.42, glass * .47 + ceiling * .8, detail);
                    half3 reflection = sky * lerp(.19, .38, level) + i.c * .19;
                    reflection *= .74 + random * .36 + grazing;
                    float3 paneColor =
                        reflection + lit + sun.color * pow(saturate(dot(R, sun.direction)), 158) * .54;
                    body = lerp(i.c * .33 + .07 * inc, paneColor, lerp(.84, recess, detail));
                }
                else
                {
                    float gloss = saturate(dot(sun.direction, R));
                    body += sky * (.038 + grazing * .17) * i.m.y + i.c * i.m.z;
                    body += sun.color * pow(gloss, 49) * i.m.y * .29;
                }
                float altitude = saturate(i.local.y * .006);
                half3 air = lerp(half3(.60, .71, .77), half3(.037, .069, .127), dusk);
                air += _StraitWeather.z * half3(.44, .63, .84);
                air += pow(saturate(dot(-view, sun.direction)), 6) * half3(.54, .32, .12) * (1 - dusk) *
                       (1 - rain);
                float veil = 1 - exp(-distance * (.00045 + rain * .00147) * (1.12 - altitude * .71));
                air *= 1 - .51 * rain;
                body *= .68 + .32 * smoothstep(0, 15, i.local.y);
                return half4(lerp(body, air, saturate(veil)), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
