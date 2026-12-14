Shader "Orbit/HarbourTresses"
{
    Properties
    {
        _Color ("Hair root pigment", Color) = (.3, .21, .14, 1)
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry+2"
        }
        Pass
        {
            Name "Combed tresses"
            Cull Off
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FieldWeather.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct A
            {
                float4 p : POSITION;
                float3 tangent : NORMAL;
                float4 shape : TEXCOORD0;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 tangent : TEXCOORD1;
                float4 shape : TEXCOORD2;
            };
            V vert(A a)
            {
                V o;
                float3 w = TransformObjectToWorld(a.p.xyz);
                float phase = _WayfarerWeather.z * 4.52 + a.shape.z * .32 + a.shape.y * .9;
                float air = saturate(length(_WayfarerWind.xyz) * .12);
                float feed = a.shape.y * a.shape.y * a.shape.w;
                float3 gust = _WayfarerWind.xyz / max(1, length(_WayfarerWind.xyz));
                o.world = w + gust * (.0065 * air * feed * (.75 + .25 * sin(phase)));
                o.p = TransformWorldToHClip(o.world);
                o.tangent = TransformObjectToWorldDir(a.tangent);
                o.shape = a.shape;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half3 t = normalize(i.tangent);
                half3 v = GetWorldSpaceNormalizeViewDir(i.world);
                Light sun = GetMainLight();
                half3 h = normalize(v + sun.direction * .86);
                float core = 1 - abs(i.shape.x);
                float fibres = .69 + .20 * core + .075 * sin(11 * i.shape.x + 4 * i.shape.z + i.shape.y * 5);
                float variation = .70 + .49 * abs(sin(i.shape.z + 1.4));
                float lobe = pow(saturate(1 - abs(dot(h, t) + .10)), 18);
                float secondary = pow(saturate(1 - abs(dot(h, t) - .26)), 9);
                half3 light = max(SampleSH(v), half3(.31, .32, .35));
                half3 pigment = _Color.rgb * lerp(.82, 1.22, variation) * fibres;
                half3 colour = pigment * (light + .61 + .10 * sun.color);
                colour += (sun.color * .28 + .30) * (.036 * lobe + .015 * secondary) * core * variation;
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
