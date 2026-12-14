Shader "Wayfarer/Crush Wake"
{
    Properties
    {
        _Dust ("Mineral", Color) = (1,1,1,1)
        _Clock ("Hunt clock", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-8" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Dust;
                float _Clock;
            CBUFFER_END
            struct InVert { float3 start : POSITION; float2 corner : TEXCOORD0; float4 data : TEXCOORD1; };
            struct OutVert { float4 clip : SV_POSITION; float4 uv : TEXCOORD0; float depth : TEXCOORD1; };
            OutVert Vert(InVert v)
            {
                OutVert o;
                float age = max(0,_Clock-v.data.x);
                float time = saturate(age / (1.04+.66*v.data.w));
                float size = v.data.y;
                float s,c;
                sincos(v.data.z,s,c);
                float2 dir = float2(s,c);
                float3 p = v.start;
                p.xz += dir*size*(.25+1.31*(1-exp(-3.7*age))) + age*float2(.62,-.13);
                p.y += size*(.053 + (.45+.94*v.data.w)*age*exp(-age*1.19));
                float3 eye = TransformWorldToView(TransformObjectToWorld(p));
                eye.xy += v.corner * size * float2(.94,.69) * (.18+.85*sqrt(time)) * step(time,.999);
                o.clip = mul(UNITY_MATRIX_P,float4(eye,1));
                o.depth = -eye.z;
                o.uv = float4(v.corner,time,v.data.w);
                return o;
            }
            float hash(float2 p)
            {
                float3 h=frac(p.xyx*float3(.113,.149,.151));
                h+=dot(h,h.yzx+19.13);
                return frac((h.x+h.y)*h.z);
            }
            float noise(float2 p)
            {
                float2 f=frac(p), i=floor(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            half4 Frag(OutVert i) : SV_Target
            {
                float t=i.uv.z;
                float2 q=i.uv.xy;
                float2 p=q*2.12 + i.uv.w*41 - t*float2(.21,1.5);
                float curl=noise(p)*.57+noise(2.6*p-t)*.29+noise(p*6.4)*.14;
                float edge=saturate(1-dot(q,q)-.65+curl);
                float z=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.clip)),_ZBufferParams);
                float fade=saturate((z-i.depth)*1.36)*smoothstep(1.8,5.,i.depth);
                float density=edge*fade*(1-t)*(1-t)*smoothstep(0,.068,t);
                return half4(_Dust.rgb*(.78+q.y*.28+curl*.48), density*_Dust.a);
            }
            ENDHLSL
        }
    }
}
