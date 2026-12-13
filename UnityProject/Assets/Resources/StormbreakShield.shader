Shader "Orbit/StormbreakShield"
{
    Properties
    {
        _Charge ("Shield charge", Range (0, 1)) = 0
        _Strain ("Relay strain", Range (0, 1)) = 0
        _Clock ("Mission time", Float) = 0
        _Motion ("Allow moving charge front", Range (0, 1)) = 1
    }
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
            Blend SrcAlpha One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Charge, _Strain, _Clock, _Motion;
            CBUFFER_END
            struct A
            {
                float4 p : POSITION;
                float3 n : NORMAL;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 n : TEXCOORD1;
                float3 local : TEXCOORD2;
            };
            V vert(A v)
            {
                V o;
                o.world = TransformObjectToWorld(v.p.xyz);
                o.p = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(v.n);
                o.local = v.p.xyz;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), v = SafeNormalize(_WorldSpaceCameraPos.xyz - i.world);
                float rim = pow(1 - saturate(dot(n, v)), 2.8);
                float aft = saturate(i.local.z + 0.5);
                float reach = 1 - smoothstep(_Charge - 0.035, _Charge + 0.035, aft);
                float front = 1 - smoothstep(0.0, 0.055, abs(aft - _Charge));
                float interval = frac(_Clock / 4.8);
                float sweep = (1 - smoothstep(0, 0.045, abs(aft - interval * 1.65 + 0.2))) * _Motion;
                float shell =
                    rim * (0.085 + _Strain * 0.13 + sweep * 0.27) + front * (1 - step(0.985, _Charge)) * 0.25;
                half3 color =
                    lerp(half3(0.23, 0.87, 1.0), half3(1.0, 0.58, 0.20), smoothstep(0.34, 0.95, _Strain));
                return half4(color * 1.25, saturate(shell * reach * min(_Charge * 7, 1)));
            }
            ENDHLSL
        }
    }
}
