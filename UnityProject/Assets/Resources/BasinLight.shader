Shader "Orbit/BasinLight"
{
    Properties { _CanopyMap ("Crown opacity",2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-90" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite Off ZTest Always Cull Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Air
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "RiftLighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                int _Samples;
            CBUFFER_END
            float4 Vert(float3 vertex : POSITION) : SV_POSITION
            {
                return float4(vertex.xy,0,1);
            }
            half4 Air(float4 clipPos : SV_POSITION) : SV_Target
            {
                float2 uv=clipPos.xy/_ScaledScreenParams.xy;
                float depth=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth=lerp(UNITY_NEAR_CLIP_VALUE,1.,depth);
                #endif
                float3 end=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
                float3 eye=TransformWorldToObject(_WorldSpaceCameraPos);
                float3 ray=TransformWorldToObject(end)-eye;
                float len=length(ray);
                float3 d=ray/max(len,.01);
                float start=min(5.,len);
                float stepSize=(min(49.,len)-start)/max(1,_Samples);
                // Stationary blue-noise-like interleaving softens the integration bands.
                float jitter=frac(52.982*frac(dot(clipPos.xy,float2(.06711,.005837))));
                float3 p=eye+d*(start+jitter*stepSize);
                float light=0.,vapour=0.;
                float forward=pow(saturate(dot(d,BasinSun(0))),6.);
                [loop] for(int k=0;k<_Samples;k++)
                {
                    float2 q=ThroughCrown(p);
                    float shade=SAMPLE_TEXTURE2D_LOD(_CanopyMap,sampler_CanopyMap,q,2.25).r;
                    float lit=1.-smoothstep(.04,.69,shade);
                    float weight=saturate(1.-abs(p.y-4.)*.066)*saturate(1.52-dot(p.xz,p.xz)*.00105);
                    light+=lit*weight;
                    vapour+=weight*saturate(1.-abs(p.y-1.)*.181);
                    p+=d*stepSize;
                }
                float dust=light*stepSize*(.0032+.007*forward);
                float mist=vapour*stepSize*.0032;
                return half4(half3(1.19,.79,.354)*dust+half3(.164,.274,.292)*mist,saturate(dust*.33+mist));
            }
            ENDHLSL
        }
    }
}
