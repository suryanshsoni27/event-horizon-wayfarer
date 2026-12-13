Shader "Orbit/WheelImpressions"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent-5"
            "RenderType" = "Transparent"
        }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A
            {
                float4 p : POSITION;
                float2 uv : TEXCOORD0;
                float2 stamp : TEXCOORD1;
                float4 ink : COLOR;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 stamp : TEXCOORD1;
                float4 ink : COLOR;
            };
            float _TrackClock;
            V vert(A v)
            {
                V o;
                o.p = TransformObjectToHClip(v.p.xyz);
                o.uv = v.uv;
                o.stamp = v.stamp;
                o.ink = v.ink;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float edge = smoothstep(0, .12, min(i.uv.x, 1 - i.uv.x));
                float tread =
                    .45 + .55 * smoothstep(.15, .42, abs(frac(i.uv.y * 4.2 + abs(i.uv.x - .5) * .87) - .5));
                float alpha = edge * i.ink.a * (1 - smoothstep(48., 80., _TrackClock - i.stamp.x)) *
                              lerp(.9, tread, i.stamp.y);
                return half4(i.ink.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
