Shader "Orbit/Saltglass Glazing"
{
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
            Tags
            {
                "LightMode" = "SRPDefaultUnlit"
            }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A
            {
                float4 p : POSITION;
                float3 n : NORMAL;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float3 w : TEXCOORD0;
                float3 n : TEXCOORD1;
            };
            V vert(A v)
            {
                V o;
                o.w = TransformObjectToWorld(v.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 v = GetWorldSpaceNormalizeViewDir(i.w);
                float grazing = pow(1 - abs(dot(v, normalize(i.n))), 3);
                float3 reflected = reflect(-v, normalize(i.n));
                float sky = saturate(.48 + reflected.y * .62);
                return half4(lerp(float3(.15, .29, .28), float3(.59, .74, .74), sky), .035 + .25 * grazing);
            }
            ENDHLSL
        }
    }
}
