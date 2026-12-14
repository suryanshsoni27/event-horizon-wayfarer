Shader "Wayfarer/SkyrayWake"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+9"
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
                float4 p : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 energy : COLOR;
            };
            Varyings Vert(float4 p : POSITION, float2 uv : TEXCOORD0, half4 energy : COLOR)
            {
                Varyings o;
                o.p = TransformObjectToHClip(p.xyz);
                o.uv = uv;
                o.energy = energy.rgb;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half r = abs(i.uv.y * 2 - 1);
                half trail = 1 - i.uv.x;
                half soft = exp2(-6 * r * r) * trail * trail;
                half core = exp2(-74 * r * r) * trail;
                return half4(i.energy * (soft + core * 0.76), 1);
            }
            ENDHLSL
        }
    }
}
