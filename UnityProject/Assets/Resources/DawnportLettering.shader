Shader "Orbit/DawnportLettering"
{
    Properties
    {
        _MainTex ("Font atlas", 2D) = "white" {}
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest+10"
        }
        Pass
        {
            Tags
            {
                "LightMode" = "SRPDefaultUnlit"
            }
            ZWrite On
            ZTest LEqual
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct A
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 ink : COLOR;
            };
            struct V
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 ink : COLOR;
                float facing : TEXCOORD1;
            };
            V vert(A i)
            {
                V o;
                float3 world = TransformObjectToWorld(i.position.xyz);
                o.clip = TransformWorldToHClip(world);
                o.uv = i.uv;
                o.ink = i.ink;
                // TextMesh lays out left to right when seen from its local -Z. Test the
                // physical face explicitly because dynamic fonts may use either triangle winding.
                o.facing = dot(GetCameraPositionWS() - world, TransformObjectToWorldDir(float3(0, 0, -1)));
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                clip(i.facing);
                half coverage = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                clip(coverage - .12h);
                return half4(i.ink.rgb, coverage * i.ink.a);
            }
            ENDHLSL
        }
    }
}
