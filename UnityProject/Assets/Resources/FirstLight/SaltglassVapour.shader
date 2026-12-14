Shader "Orbit/Saltglass Vapour"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+5"
        }
        Pass
        {
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half2 seedWeight : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 view = GetWorldSpaceNormalizeViewDir(positionWS);
                float weight = dot(TransformObjectToWorldNormal(v.normalOS), view);
                o.uv = v.uv;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.seedWeight = half2(v.color.r * 31.0, weight * weight);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float height = i.uv.y;
                float phase = i.seedWeight.x + height * 8.0 - _Time.y * 2.86;
                float eddy = sin(phase * 1.72 + sin(phase * .34)) + .63 * sin(phase * 2.41 + height);
                float drift = (eddy * .043 + sin(phase * .71) * .13) * height;
                float width = .049 + height * .126;
                float q = (i.uv.x - .5 - drift) / width;
                float curl = sin(q * 2.86 + eddy + phase);
                float density = exp2(-q * q) * saturate(.64 + .19 * curl + .17 * sin(phase));
                density *= smoothstep(0.0, .045, height) * (1.0 - smoothstep(.19, 1.0, height));
                density *= 1.0 - smoothstep(.38, .5, abs(i.uv.x - .5));
                return half4(.89, .82, .75, density * i.seedWeight.y * .42);
            }
            ENDHLSL
        }
    }
}
