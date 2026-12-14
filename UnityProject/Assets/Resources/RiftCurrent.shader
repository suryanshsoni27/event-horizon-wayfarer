Shader "Wayfarer/Rift Current"
{
    Properties
    {
        _Biome ("Climate", Float) = 0
        _Clock ("Simulation clock", Float) = 0
        _Draft ("Forward and draw", Vector) = (0,0,1,0)
        _Crown ("Up and release", Vector) = (0,1,0,0)
        _Muzzle ("Throat and scale", Vector) = (0,0,0,1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-6" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Clock, _Biome;
                float4 _Draft, _Crown, _Muzzle;
            CBUFFER_END
            struct A
            {
                float3 position : POSITION;
                float2 uv : TEXCOORD0;
                float4 seed : TEXCOORD1;
            };
            struct V
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };
            V Vert(A a)
            {
                V o;
                float4 s=a.seed;
                float t=_Clock;
                bool forest=_Biome<.5;
                bool frost=_Biome>1.5;
                bool pull=a.position.x>.5;
                float3 center;
                float width;
                float aspect=1.;
                float angle=s.z*TWO_PI+t*(1.+s.y);
                half fade;
                half3 pigment;
                if(pull)
                {
                    if(_Draft.w<=.01)
                    {
                        o.clip=float4(2.,2.,2.,1.);
                        o.uv=0;
                        o.tint=0;
                        return o;
                    }
                    // Two mirrored vortices curl inwards along the jaws. On release
                    // their momentum carries them out in the head's local direction.
                    half3 light=forest ? half3(1.81,.17,.083) :
                        frost ? half3(.371,1.27,2.27) : half3(3.23,.514,.063);
                    float age=frac(t*(.78+.37*s.x)+s.y);
                    float side=s.z>.5 ? -1. : 1.;
                    float kick=_Crown.w;
                    float progress=saturate(_Draft.w*1.44);
                    float reach=(1.-age)*(.51+s.w*.74)+kick*.83;
                    float pitch=side*(t*3.8+s.w*11+age*4.1);
                    float3 u=cross(_Crown.xyz,_Draft.xyz);
                    float3 bend=(u*side*(.69+.37*sin(pitch)) + _Crown.xyz*(.55*cos(pitch)-.18));
                    float advance=-.37+age*.48+kick*(.62+.8*s.y);
                    center=_Muzzle.xyz+_Muzzle.w*(bend*reach+advance*_Draft.xyz);
                    width=_Muzzle.w*(.004+.011*s.x*s.z)*(.61+age);
                    angle=side*.47+pitch*.18;
                    aspect=1.9+1.68*s.y;
                    fade=progress*sin(PI*age)*(.98-.96*kick);
                    pigment=light*(.68+.53*s.z);
                }
                else
                {
                    // Wrap out of sight. Snow falls across the wind, ash rises on hot air
                    // and seed cases tumble and rock as they cross the canopy.
                    float speed=(.42+1.14*s.z)*(frost?1.86:1.);
                    float drift=t*speed;
                    float y=frac(s.w+(forest?-.024:frost?-.031:.029)*drift);
                    center=float3(62.*frac(s.x+.014*drift)-31., y*21.-3., 62.*frac(s.y+.007*drift)-31.);
                    center.xz+=float2(sin(angle),cos(angle*.79))*(forest?.82:.34);
                    fade=smoothstep(0.,.18,y)*(1.-smoothstep(.73,1.,y));
                    fade*=1.-smoothstep(21.,30.,max(abs(center.x),abs(center.z)));
                    width=(.014+.036*s.z)*(forest?1.56:1.);
                    aspect=forest?1.87:frost?1.27:1.94;
                    if(forest)
                    {
                        width*=.38+.62*abs(sin(2.*angle));
                        pigment=lerp(half3(.079,.163,.053),half3(1.43,.741,.203),s.x*s.x);
                    }
                    else if(frost)
                    {
                        angle=.43;
                        pigment=half3(.74,.937,1.12);
                    }
                    else
                    {
                        pigment=lerp(half3(.161,.034,.012),half3(2.47,.619,.084),s.x);
                    }
                    fade*=.44+.33*s.z;
                }
                float3 eye=TransformWorldToView(TransformObjectToWorld(center));
                float sine,cosine;
                sincos(angle,sine,cosine);
                half visibility=smoothstep(1.78,5.,-eye.z)*(1.-smoothstep(28.,45.,-eye.z));
                float2 halfSize=min(width,-eye.z*.006)*float2(1.,aspect);
                eye.xy+=mul(float2x2(cosine,-sine,sine,cosine),a.uv*halfSize);
                o.clip=mul(UNITY_MATRIX_P,float4(eye,1.));
                o.uv=a.uv;
                o.tint=half4(pigment,visibility*fade);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half r2=dot(i.uv,i.uv);
                half coverage=saturate(1.-r2);
                return half4(i.tint.rgb*(.61+.82*coverage),i.tint.a*coverage);
            }
            ENDHLSL
        }
    }
}
