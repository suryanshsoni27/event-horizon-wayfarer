Shader "Orbit/RiftPlasma"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+12"
            "RenderType" = "Transparent"
        }
        Pass
        {
            Blend One One
            Cull Off
            ZWrite Off
            ZTest LEqual
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input
            {
                float4 position : POSITION;
                float4 tint : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 tint : COLOR;
                float2 uv : TEXCOORD0;
            };
            Varyings vert(Input i)
            {
                Varyings o;
                o.position = TransformObjectToHClip(i.position.xyz);
                o.tint = i.tint;
                o.uv = i.uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float w = saturate(1 - abs(i.uv.x));
                float cap = saturate(min(i.uv.y, 1 - i.uv.y) * 13);
                float glow = w * w * (.14 + .59 * w);
                float core = pow(w, 13);
                half3 c = glow * i.tint.rgb + core * lerp(i.tint.rgb, half3(1, .94, .83), .59) * 1.65;
                return half4(c * (cap * i.tint.a), 0);
            }
            ENDHLSL
        }
    }
}
