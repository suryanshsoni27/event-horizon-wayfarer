Shader "Wayfarer/SkyrayPlume"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
        }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float4 p : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(p.xyz);
                o.uv = uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = i.uv.y;
                float shock = sin(42 * t - _Time.y * 18);
                float filament = sin(16 * t + _Time.y * 15) * 0.08 * t;
                float r = abs((i.uv.x - 0.5) * 4.8 + filament);
                float plume = 1.0 - t;
                float d = r / (0.31 + plume * (0.78 + 0.1 * shock));
                half core = exp2(-7 * d * d) * plume * plume;
                half mist = exp2(-1.8 * d * d) * plume * (0.85 + 0.15 * shock);
                return half4(half3(1.6, 2.7, 3.1) * core +
                                 lerp(half3(0.02, 0.96, 1.35), half3(0.11, 0.22, 1.1), t) * mist,
                             1);
            }
            ENDHLSL
        }
    }
}
