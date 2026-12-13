Shader "Orbit/RallyHabitat"
{
    Properties
    {
        _Stone ("Coastal aggregate", 2D) = "gray" {}
        _Loam ("Soil and grass", 2D) = "gray" {}
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry+11"
        }
        Pass
        {
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FieldWeather.hlsl"
            TEXTURE2D(_Stone);
            SAMPLER(sampler_Stone);
            TEXTURE2D(_Loam);
            SAMPLER(sampler_Loam);
            struct A
            {
                float4 p : POSITION;
                float2 uv : TEXCOORD0;
                float4 c : COLOR;
            };
            struct V
            {
                float4 p : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 c : TEXCOORD1;
                float3 w : TEXCOORD2;
            };
            V vert(A a)
            {
                V o;
                o.w = TransformObjectToWorld(a.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.uv = a.uv;
                o.c = a.c;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 rock = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, i.uv * .235).rgb;
                float3 pebble = SAMPLE_TEXTURE2D(_Loam, sampler_Loam, i.uv * .38 + rock.rg * .065).rgb;
                float broad = SAMPLE_TEXTURE2D(_Loam, sampler_Loam, i.uv * .023).g;
                float mixmask = smoothstep(.23, .72, rock.r * .92 + pebble.r * .65 + i.c.g * .25);
                float3 drysand = lerp(float3(.31, .245, .141), float3(.69, .58, .37),
                                      saturate(pebble.r * 1.15 + broad * .40));
                float3 damp = lerp(float3(.098, .136, .105), float3(.36, .43, .25),
                                   saturate(rock.g * 1.6 + pebble.g * .41));
                float3 color = lerp(drysand, damp, saturate(i.c.x * .72 + mixmask * .49));
                color *= lerp(.72, 1.18, saturate(pebble.r + rock.g * .69));
                float3 n = normalize(cross(ddy(i.w), ddx(i.w)));
                float3 up = TransformObjectToWorldDir(float3(0, 1, 0));
                if (dot(n, up) < 0)
                    n = -n;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.w));
                color *= SampleSH(n) +
                         sun.color * (.39 + .61 * saturate(dot(n, sun.direction))) * sun.shadowAttenuation;
                color *= FrontShadow(i.w);
                float alpha = i.c.a * saturate(.60 + mixmask * .54);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
