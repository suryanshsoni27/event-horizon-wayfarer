Shader "Orbit/BasinGrove"
{
    Properties
    {
        _CanopyMap ("Branch shadows", 2D) = "black" {}
        _Scars("Flattened ground", 2D) = "black" {}
        _Mottle("Leaf variation", 2D) = "white" {}
        _Field("Habitat", Float) = 0
        _Mist("Air", Color) = (.41,.59,.61,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+5" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "RiftLighting.hlsl"
        TEXTURE2D(_Scars);
        SAMPLER(sampler_Scars);
        TEXTURE2D(_Mottle);
        SAMPLER(sampler_Mottle);
        CBUFFER_START(UnityPerMaterial)
            float4 _Footfall, _Slipstream, _Mist;
            float _Field;
        CBUFFER_END
        struct A
        {
            float3 p : POSITION;
            float3 n : NORMAL;
            float4 leaf : TEXCOORD0;
        };
        struct V
        {
            float4 clip : SV_POSITION;
            float4 leaf : TEXCOORD0;
            float3 p : TEXCOORD1;
            half3 normal : TEXCOORD2;
            float3 world : TEXCOORD3;
        };
        V Blade(A a)
        {
            V o;
            float3 p=a.p;
            float t=a.leaf.y;
            float root=t*t;
            float wave=sin(dot(p.xz,float2(.73,.42))-_Time.y*1.81)+.42*sin(p.x*1.82+p.z*2.9-_Time.y*3.41);
            float weight=a.leaf.z<.5?.067:a.leaf.z<1.5?.043:.026;
            p.xz+=float2(.87,.44)*weight*root*wave;
            if(a.leaf.z>.5)
            {
                float3 gap=p-_Footfall.xyz;
                float foot=saturate(1.-dot(gap.xz,gap.xz)*.82)*saturate(2.65-abs(gap.y));
                float3 d=(p-_Slipstream.xyz)*_Slipstream.w;
                float gust=saturate(1.-dot(d,d)*.167)*step(.0001,_Slipstream.w);
                float3 offset=float3(gap.x,0,gap.z)*foot + float3(d.x,0,d.z)*gust;
                float bent=saturate(.77*gust+.89*foot);
                p.xz+=offset.xz*root*(.135+.04*wave);
                p.y-=root*bent*.114;

                // Part fronds along the camera-to-pilot corridor. Preserve
                // planted roots, depth and the canopy beyond the actor.
                float3 camera=TransformWorldToObject(_WorldSpaceCameraPos);
                float3 boom=camera-_Footfall.xyz;
                float along=saturate(dot(gap,boom)/max(dot(boom,boom),.001));
                float3 crossway=gap-boom*along;
                float width=lerp(.92,1.42,along);
                float clear=(1.-smoothstep(.03,width*width,dot(crossway,crossway)))*
                    smoothstep(0.,.14,along);
                p.y-=min(1.33,max(.0,p.y-_Footfall.y+1.06))*clear*t;
                p.xz+=crossway.xz*clear*t*.74;
            }
            o.leaf=a.leaf;
            o.p=a.p;
            o.normal=TransformObjectToWorldNormal(a.n);
            o.world=TransformObjectToWorld(p);
            o.clip=TransformWorldToHClip(o.world);
            return o;
        }
        void Cutout(V i)
        {
            if(i.leaf.z>.5)
            {
                half scar=SAMPLE_TEXTURE2D(_Scars,sampler_Scars,i.p.xz/80+.5).r;
                clip(.29-scar);
                clip(distance(i.world,_WorldSpaceCameraPos)-.73);
            }
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Blade
            #pragma fragment Leaf
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 Leaf(V i) : SV_Target
            {
                Cutout(i);
                float3 v=SafeNormalize(_WorldSpaceCameraPos-i.world);
                float3 n=SafeNormalize(i.normal);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half light=saturate(dot(n,sun.direction)*.7+.3)*sun.shadowAttenuation;
                float3 key=TransformObjectToWorldDir(BasinSun(_Field));
                half rim=pow(saturate(dot(-v,key)),3.);
                float t=i.leaf.y;
                float x=abs(i.leaf.x);
                float canopy=1.-step(.5,i.leaf.z);
                float vigor=i.leaf.w;
                half3 tex=SAMPLE_TEXTURE2D(_Mottle,sampler_Mottle,i.p.xz*.31+i.p.y*.14).rgb;
                half fleck=saturate(tex.g*2.2+.18);
                half value=saturate(vigor*.59+fleck*.37+t*.22-.33);
                half3 base=lerp(half3(.006,.036,.034),half3(.261,.388,.073),pow(value,2.6));
                if(_Field>.5)
                    base=_Field<1.5?lerp(half3(.088,.026,.033),half3(.75,.323,.056),value):
                        lerp(half3(.021,.082,.13),half3(.34,.64,.66),value);
                half3 gold=half3(1.57,1.15,.47);
                half back=saturate(dot(n,-key)*.55+.45);
                float phase=47*(t-.25*x)+2*fleck;
                half vein=(.5+.5*cos(phase))*(1-smoothstep(.37,1.74,fwidth(phase)));
                half rib=(1-smoothstep(.0,.091+fwidth(x),x))*.23;
                half gloss=pow(saturate(dot(n,SafeNormalize(v+key))),32.);
                half rake=saturate(dot(key,n)*.69+.31);
                half sky=saturate((i.p.y-2)*.049);
                half shade=lerp(.36+.73*t,.28+.56*sky+.24*t,canopy);
                half sunlit=_Field<.5?Dapple(i.p):1;
                half margin=smoothstep(.76,.99,x);
                half3 col=base*(.86+.37*fleck+.18*vein+rib);
                col+=half3(.046,.052,.009)*(margin+rib*1.19)*t;
                col=lerp(col*half3(.61,.8,.85),col,sunlit);
                gold*=.37+.63*sunlit;
                col*=shade*(half3(.29,.45,.43)+.81*light*sunlit+rake*gold*.55+(.17+rim*1.31)*back*gold);
                col+=gold*gloss*.079*shade;
                if(i.leaf.z>2.5)
                    col=lerp(half3(.41,.047,.016),half3(1.63,.54,.072),t)*(.57+vigor*.78);
                float d=distance(i.world,_WorldSpaceCameraPos);
                float fog=1.-exp(-max(d-15.,0.)*(.0047+.007*exp(-max(0.,i.p.y)*.118)));
                return half4(lerp(col,_Mist.rgb*.71,fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Blade
            #pragma fragment Depth
            half4 Depth(V i):SV_Target { Cutout(i);return 0; }
            ENDHLSL
        }
    }
}
