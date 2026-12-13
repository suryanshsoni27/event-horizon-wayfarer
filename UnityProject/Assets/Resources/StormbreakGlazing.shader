Shader "Orbit/StormbreakGlazing"
{
    // Dedicated transparent pass so runtime-instantiated aircraft retain their glazing in stripped players.
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-10"
        }
        Pass
        {
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.vertex.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normal);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 eye = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half grazing = Pow4(1 - saturate(dot(normal, eye)));
                half3 reflection = reflect(-eye, normal);
                half3 probe = GlossyEnvironmentReflection(reflection, input.positionWS, 0.13h, 1.0h,
                                                          GetNormalizedScreenSpaceUV(input.positionCS));
                Light key = GetMainLight();
                half solar = pow(saturate(dot(reflection, key.direction)), 96);
                half3 color = half3(0.16, 0.30, 0.32) + 0.40h * probe + key.color * solar;
                // Show the pilots at head-on angles and the sky along the sill.
                return half4(color, saturate(0.17h + 0.59h * grazing + 0.23h * solar));
            }
            ENDHLSL
        }
    }
}
