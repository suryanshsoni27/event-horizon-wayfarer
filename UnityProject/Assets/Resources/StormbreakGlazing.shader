Shader "Orbit/StormbreakGlazing"
{
    // Dedicated transparent pass so runtime-instantiated aircraft retain their glazing in stripped players.
    Properties
    {
        _VehicleGlass ("Automotive coating", Range (0, 1)) = 0
        _Tint ("Passenger privacy laminate", Range (0, 1)) = 0
    }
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
            float _VehicleGlass, _Tint;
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
                if (_VehicleGlass > .01)
                {
                    float3 r = TransformWorldToObjectDir(reflection);
                    float level = r.y;
                    float silhouette = .047 + .224 * frac(sin(floor(atan2(r.z, r.x) * 9.2) * 15.21) * 163.83);
                    float horizon = smoothstep(silhouette - .036, silhouette + .051, level);
                    float3 sky = lerp(float3(.028, .061, .067), float3(.26, .37, .42), horizon);
                    sky *= 1 - .63 * smoothstep(.15, .92, level);
                    float daylight = saturate(dot(key.color, half3(.32, .52, .16)));
                    float3 laminate = half3(.013, .033, .045) + sky * (.19 + .33 * daylight);
                    laminate += probe * .183 + key.color * solar * .46;
                    laminate += half3(.19, .18, .14) * exp2(-abs(level - .19) * 61);
                    laminate *= lerp(half3(1, 1, 1), half3(.31, .44, .53), _Tint);
                    color = lerp(color, laminate, _VehicleGlass);
                    return half4(color,
                                 saturate(.48h + .392h * _Tint + .30h * grazing + .05 * horizon + .09 * solar));
                }
                // Show the pilots at head-on angles and the sky along the sill.
                return half4(color, saturate(0.17h + 0.59h * grazing + 0.23h * solar));
            }
            ENDHLSL
        }
    }
}
