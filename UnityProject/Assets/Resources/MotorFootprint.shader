Shader "Orbit/MotorFootprint"
{
    // The enclosing volume is only a rasterization bound. Sample the opaque road
    // at the fragment so the falloff follows crowned asphalt, cobbles and curbs.
    Properties
    {
        _Axle ("Half track, wheelbase / 2, radius, stations", Vector) = (0.846, 1.246, 0.377, 2)
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent-60"
            "RenderType" = "Transparent"
        }
        Pass
        {
            Tags
            {
                "LightMode" = "SRPDefaultUnlit"
            }
            Cull Front
            ZTest Always
            ZWrite Off
            Blend DstColor Zero
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Axle;
            CBUFFER_END

            float4 vert(float3 p : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(p);
            }

            half4 frag(float4 p : SV_POSITION) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(p);
                float depth = SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
            #endif
                float3 hit = TransformWorldToObject(ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP));
                float h = abs(hit.y) / _Axle.z;
                float2 surface = abs(hit.xz);
                float2 chassis = surface / (_Axle.xy + float2(.82, 2.45) * _Axle.z);
                float2 edge = chassis * chassis;
                float floor = saturate(1 - dot(edge, edge));
                float2 tire = abs(surface - _Axle.xy);
                if (_Axle.w > 2.5)
                    tire.y = min(tire.y, surface.y);
                tire /= _Axle.z;
                float contact = _Axle.w > 0 ? exp2(-3.9 * dot(tire, tire)) : 0;
                float strength = _Axle.w > 0 ? .46 : .28;
                float shade = (strength * floor + contact * .59) * saturate(1 - h * h * 1.68);
                return half4(1 - min(.84, shade) * half3(1, .982, .92), 1);
            }
            ENDHLSL
        }
    }
}
