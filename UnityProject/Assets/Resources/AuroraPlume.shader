Shader "Orbit/AuroraPlume"
{
    Properties
    {
        _Clock ("Ignition", Float) = 0
        _Air ("Atmospheric load", Float) = 1
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+3"
            "RenderType" = "Transparent"
        }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Clock, _Air;
            CBUFFER_END
            struct A
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct V
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 n : TEXCOORD2;
            };
            V vert(A v)
            {
                float t = v.uv.y;
                v.vertex.xz +=
                    v.normal.xz * t *
                    (.04 * sin(t * 31 - _Clock * 19 + v.uv.x * 12.566) + .033 * sin(t * 46 - _Clock * 28));
                V o;
                o.world = TransformObjectToWorld(v.vertex.xyz);
                o.pos = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                return o;
            }
            half4 frag(V v) : SV_Target
            {
                float t = saturate(v.uv.y), a = v.uv.x * 6.283;
                float wave = .5 + .5 * cos(29 * t - 1.25 * _Clock + .65 * sin(a * 3));
                wave = wave * wave * wave;
                float grain = .81 + .19 * sin(a * 6 + 42 * t - _Clock * 23) * sin(t * 63 - _Clock * 31);
                float center =
                    .24 +
                    .76 * sqrt(saturate(abs(dot(normalize(v.n), GetWorldSpaceNormalizeViewDir(v.world)))));
                float alpha = (1 - smoothstep(.38, 1, t)) * (.40 + .40 * wave) * center * grain;
                half3 blue = lerp(half3(.16, .42, 1.65), half3(.92, 1.48, 2.10), wave * .73 + .15);
                half3 warm = lerp(half3(1.2, .28, .062), half3(2.1, 1.47, .67), wave * .70 + .22);
                half3 color =
                    lerp(blue, warm, _Air * smoothstep(.11, .72, t)) + half3(1.4, 1.23, .78) * pow(1 - t, 8);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
