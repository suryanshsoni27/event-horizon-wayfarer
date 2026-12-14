Shader "Orbit/Saltglass Glazing"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }
        Pass
        {
            Tags
            {
                "LightMode" = "SRPDefaultUnlit"
            }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../TidePortSky.hlsl"
            float4x4 _LanternToQuay;
            float HashPane(float2 v)
            {
                float3 h = frac(float3(v.xyx) * float3(.1731, .11369, .1847));
                h += dot(h, h.zyx + 33.3);
                return frac((h.x + h.y) * h.z);
            }
            // A travelling bead leaves a narrow channel and a broken trail of smaller drops.
            float3 Beads(float2 p, float clock, float scale)
            {
                p *= scale;
                float lane = floor(p.x);
                float k = HashPane(float2(lane, scale));
                p.y += clock * (.7 + k * .46) + k * 7.;
                float2 id = floor(p);
                float r = HashPane(id);
                float2 q = frac(p) - .5;
                float meander = .082 * sin((p.y - clock) * 1.35 + r * 21);
                q.x -= .58 * (r - .5) + meander;
                float trail = smoothstep(.00, .056, q.y) * smoothstep(.0, .42, .48 - q.y);
                float2 bulb = q * float2(1, 1.51);
                float d = length(bulb);
                float bead = 1 - smoothstep(.026, .105, d);
                float tail = trail * (1 - smoothstep(.012, .039, abs(q.x))) * .79;
                return float3(bulb * bead * 5.7 + float2(q.x * tail * 34, 0), bead + tail);
            }
            struct A
            {
                float4 p : POSITION;
                float3 n : NORMAL;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float3 w : TEXCOORD0;
                float3 n : TEXCOORD1;
            };
            V vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 v = GetWorldSpaceNormalizeViewDir(i.w);
                float3 local = mul(_LanternToQuay, float4(i.w, 1)).xyz;
                float3 n = normalize(i.n);
                float3 ln = mul((float3x3)_LanternToQuay, n);
                float wet = smoothstep(.14, .85, _StraitWeather.x) * saturate(1 - abs(ln.y));
                float2 pane = float2(dot(local.xz, normalize(ln.zx * float2(1, -1) + .001)), local.y);
                float3 drops = 0;
                if (wet > .01)
                {
                    float2 q = pane * float2(1, .29);
                    q.x += q.y * .086;
                    drops = Beads(q, _StraitWeather.y * 1.26, 7) +
                            Beads(q + .741, _StraitWeather.y * 2.13, 17) * .76;
                    float2 teardrop = pane * float2(42, 36);
                    float seed = HashPane(floor(teardrop));
                    float2 bead = frac(teardrop) - .5 + (seed - .5) * .42;
                    float rim = (1 - smoothstep(.078, .139, length(bead))) * step(.63, seed);
                    drops += float3(bead * 4, 1) * rim;
                    float2 speck = pane * 88;
                    float mist = HashPane(floor(speck));
                    float duty = step(.78, mist) * (1 - smoothstep(.04, .25, length(frac(speck) - .5)));
                    drops.z += duty * .55;
                    n = normalize(n + wet * float3(drops.x, drops.y, drops.x) * .55);
                }
                float grazing = pow(1 - saturate(abs(dot(v, n))), 4);
                float3 reflected = reflect(-v, n);
                float sky = saturate(.48 + dot(reflected, _TidePortUp.xyz) * .62);
                half3 shade = lerp(half3(.056, .111, .14), half3(.39, .595, .69), sky);
                if (_TidePortUp.w > .5)
                    shade = lerp(shade, TideDaylight(reflected, 2.9), .51);
                float streak = wet * saturate(drops.z);
                shade *= 1 - streak * .83;
                shade += streak * (.07 + .91 * max(0, drops.y)) * half3(.67, .87, 1.);
                shade += streak * pow(saturate(1 - abs(drops.y - .26) * 6), 3) * .7;
                return half4(shade, saturate(.038 + .42 * grazing + .78 * streak));
            }
            ENDHLSL
        }
    }
}
