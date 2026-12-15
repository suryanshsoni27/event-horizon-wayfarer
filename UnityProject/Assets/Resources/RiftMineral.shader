Shader "Orbit/RiftMineral"
{
    Properties
    {
        _CanopyMap ("Branch shadows", 2D) = "black" {}
        _Scars ("Surface damage", 2D) = "black" {}
        _Ground ("Regional surface", 2D) = "white" {}
        _Rock ("Strata", 2D) = "white" {}
        _Breakup ("Basalt", 2D) = "white" {}
        _Bark ("Wood", 2D) = "white" {}
        _SoilNormal ("Regional relief", 2D) = "bump" {}
        _RockNormal ("Strata relief", 2D) = "bump" {}
        _Vein ("Core", Color) = (1, .13, .033, 1)
        _Atmosphere ("Horizon", Color) = (.5, .21, .15, 1)
        _Stone ("Stone", Color) = (.2, .1, .1, 1)
        _Zenith ("Zenith", Color) = (.1, .1, .1, 1)
        _Field ("Region", Float) = 0
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "RiftLighting.hlsl"
            TEXTURE2D(_Scars);
            SAMPLER(sampler_Scars);
            TEXTURE2D(_Ground);
            SAMPLER(sampler_Ground);
            TEXTURE2D(_Rock);
            SAMPLER(sampler_Rock);
            TEXTURE2D(_Breakup);
            SAMPLER(sampler_Breakup);
            TEXTURE2D(_Bark);
            SAMPLER(sampler_Bark);
            TEXTURE2D(_SoilNormal);
            SAMPLER(sampler_SoilNormal);
            TEXTURE2D(_RockNormal);
            SAMPLER(sampler_RockNormal);
            CBUFFER_START(UnityPerMaterial)
                float4 _Vein, _Atmosphere, _Stone, _Zenith, _Rim;
                float _Field;
                int _PadCount;
                float4 _Pads[6];
            CBUFFER_END
            #if defined(WF_FRAGMENTS)
                float4 _ShardRotation[176];
                float4 _ShardOffset[176];
                float3 RotateSection(float4 q,float3 p)
                {
                    return p+2*cross(q.xyz,cross(q.xyz,p)+q.w*p);
                }
            #endif
            struct A
            {
                float3 p : POSITION;
                float3 n : NORMAL;
                float2 uv : TEXCOORD0;
                #if defined(WF_FRAGMENTS)
                    float2 part : TEXCOORD1;
                #endif
            };
            float hash(float2 p)
            {
                float3 z = frac(p.xyx * float3(.1031, .11369, .13787));
                z += dot(z, z.yzx + 19.19);
                return frac((z.x + z.y) * z.z);
            }
            float lattice(float2 p)
            {
                float2 i = floor(p), s = frac(p);
                s = s * s * (3. - 2. * s);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), s.x),
                            lerp(hash(i + float2(0, 1)), hash(i + 1), s.x), s.y);
            }
            void MoveMaterial(inout A a)
            {
                #if defined(WF_FRAGMENTS)
                    uint index = (uint)round(a.part.x);
                    float4 rotation=_ShardRotation[index];
                    a.p=RotateSection(rotation,a.p)+_ShardOffset[index].xyz;
                    a.n=RotateSection(rotation,a.n);
                #endif
                // Let the young coils unwind as they break the soil. Apply the
                // same displacement to the shadow, depth and forward passes.
                if(a.uv.x>7.5 && a.uv.x<9.5 && _Field<.5)
                {
                    float3x3 basis=(float3x3)GetObjectToWorldMatrix();
                    float2 sz=float2(length(mul(basis,float3(1,0,0))),length(mul(basis,float3(0,1,0))));
                    float opening=1.-saturate(sz.y/max(sz.x,.0001));
                    float twist=opening*.74*smoothstep(-.08,1.2,a.p.y);
                    float ss,cc;
                    sincos(twist,ss,cc);
                    a.p.xz=cc*a.p.xz+ss*float2(-a.p.z,a.p.x);
                    a.n.xz=cc*a.n.xz+ss*float2(-a.n.z,a.n.x);
                }
                if (a.uv.x==12 && _Field<.5)
                {
                    float flutter = sin(dot(a.p.xz,float2(1.73,.91)) + _Time.y*2.61);
                    a.p.xz += flutter * float2(.057,.021) * a.uv.y*a.uv.y;
                }
                if (a.uv.x > 5.5 && a.uv.x < 7.5)
                {
                    float w = sin(dot(a.p.xz,float2(.67,.31)) + _Time.y * 1.72);
                    a.p.xz += w * float2(.075,.033) * a.uv.y;
                }
            }
            struct DepthV
            {
                float4 clip:SV_POSITION;
                float3 rest:TEXCOORD0;
                float3 world:TEXCOORD1;
                float tag:TEXCOORD2;
            };
            float3 _LightDirection;
            DepthV DepthVertex(A a)
            {
                DepthV o;
                o.rest=a.p;
                o.tag=a.uv.x;
                MoveMaterial(a);
                o.world=TransformObjectToWorld(a.p);
                o.clip=TransformWorldToHClip(o.world);
                return o;
            }
            half4 DepthPixel(DepthV i):SV_Target
            {
                if(i.tag>7.5)clip(distance(i.world,_WorldSpaceCameraPos)-1.25);
                else if(i.tag>6.5)
                {
                    clip(.37-SAMPLE_TEXTURE2D(_Scars,sampler_Scars,i.rest.xz/80+.5).r);
                    clip(distance(i.world,_WorldSpaceCameraPos)-lerp(2.68,1.37,hash(floor(i.rest.xz*16.))));
                }
                else if(i.tag>5.5)
                    clip(lattice(i.rest.xz*2.7+i.rest.y*.54)+.58*lattice(i.rest.xz*13.71+i.rest.y*8.27)-.52);
                return 0;
            }
        ENDHLSL
        Pass
        {
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma multi_compile_local_vertex _ WF_FRAGMENTS
            #pragma fragment Pixel
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma target 3.5
            struct V
            {
                float4 clip : SV_POSITION;
                float3 p : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 n : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };
            V Vert(A a)
            {
                V o;
                float3 rest=a.p;
                MoveMaterial(a);
                o.world = TransformObjectToWorld(a.p);
                o.clip = TransformWorldToHClip(o.world);
                o.p = rest;
                o.n = a.n;
                o.uv = a.uv;
                return o;
            }
            // Project a moon on a fixed direction in the landing frame. Compute the
            // sphere intersection and ring plane separately so the far arc can set behind it.
            float3 companion(float3 sky, float3 d)
            {
                float3 origin = normalize(_Field<.5 ? float3(.39,.47,1)
                               : _Field<1.5 ? float3(-.47,.386,1) : float3(.437,.398,1));
                float radius = _Field<.5 ? .116 : _Field<1.5 ? .163 : .197;
                float z=dot(d,origin);
                float3 r=d*z-origin;
                float rho=length(r)/radius;
                float haze=exp(-abs(rho-1.)*18.);
                float3 warm=_Field>.5 && _Field<1.5 ? float3(1.48,.732,.386) : float3(.671,.851,1.13);
                float3 N=normalize(float3(-.322,.918,-.139));
                float reach=dot(origin,N)/max(.0001,dot(d,N));
                float ring=length(reach*d-origin)/radius;
                float fade=smoothstep(0,.24,d.y);
                if (z<0) return sky;
                float3 before=sky;
                if (rho<1.025)
                {
                    float3 n=r/radius-d*sqrt(saturate(1.-rho*rho));
                    float lat=dot(n,N);
                    float storm=lattice(n.xy*7.8+n.zz*3.);
                    float stripe=.51+.24*sin(37*lat+storm*2.)+.16*sin(129*lat+storm*5.7);
                    float terrain=lattice(n.xy*11.2+n.zz*8.5);
                    float relief=_Field<1.5? .6*terrain+.4*storm:stripe;
                    float lambert=saturate(dot(n,BasinSun(_Field)));
                    float light=smoothstep(.019,.78,lambert);
                    float3 body=lerp(_Zenith.rgb*.51, warm*(.62+relief*1.03),light);
                    body+=warm*(.25+.67*lambert)*pow(saturate(rho),11.);
                    sky=lerp(sky,body,.886*(1-smoothstep(.993,1.004,rho)));
                }
                if(_Field>1.5 && ring<2.21 && (rho>1. || reach<z))
                {
                    float dust=smoothstep(1.28,1.36,ring)*(1.-smoothstep(1.87,2.21,ring));
                    dust*=.68+.17*sin(ring*98)+.11*cos(ring*244);
                    dust*=.25+.75*smoothstep(.009,.023,abs(ring-1.74));
                    sky=lerp(sky,warm*1.38,dust*.71);
                }
                return lerp(before,sky+warm*.214*haze,fade);
            }
            half3 clouds(float3 d)
            {
                float2 uv = d.xz / (max(.06, d.y) + .15) * 1.31 + _Time.y * float2(.003, .007);
                float warp=lattice(uv*.77);
                uv += float2(.54,-.2)*warp;
                float f = .51 * lattice(uv) + .24 * lattice(uv * 2.4) + .14 * lattice(uv * 5.9) +
                          .07 * lattice(uv * 14) + .04*lattice(uv * 32);
                float celestial = saturate(dot(d, BasinSun(_Field)));
                float3 sky = lerp(_Atmosphere.rgb, _Zenith.rgb, smoothstep(-.115, .681, d.y + f * .117));
                sky += _Atmosphere.rgb * (pow(celestial, 17)*1.19 + pow(celestial, 321)*3.3);
                sky=companion(sky,d);
                float cloud=smoothstep(.435,.698,f)*smoothstep(.015,.284,d.y);
                float rim=1.-smoothstep(.017,.114,abs(f-.527));
                float3 shadow=_Zenith.rgb*.47+_Atmosphere.rgb*(.077+.14*warp);
                float3 light=_Atmosphere.rgb*(.431+.967*pow(celestial,6.));
                float3 sunlight=_Field<.5 ? float3(1.43,.927,.49):_Field<1.5?float3(1.48,.795,.344):float3(.72,.866,1.);
                float3 stratus=lerp(shadow,light,rim);
                float scattering=pow(celestial,9.);
                stratus+=sunlight*scattering*(.32+rim*.42);
                sky=lerp(sky,stratus,cloud*.84);
                float disc=smoothstep(.99953,.99988,celestial);
                return sky+sunlight*(.21*scattering+disc*4.+pow(celestial,155.)*1.4)*(1.-.75*cloud);
            }
            half4 Pixel(V i) : SV_Target
            {
                float3 v = SafeNormalize(_WorldSpaceCameraPos - i.world);
                float3 p = i.p;
                if (i.uv.x > 3.5 && i.uv.x < 4.5)
                    return half4(clouds(normalize(TransformWorldToObjectDir(-v))), 1);
                float range = distance(_WorldSpaceCameraPos, i.world);
                float mist = saturate((.63 + .37 * lattice(p.xz * .092 + _Time.y * .018))
                    * exp(-max(0.,p.y) * .12));
                float depthRate=_Field<.5?.0071:_Field<1.5?.0094:.0081;
                float fog = 1. - exp(-max(range-13.,0.) * (depthRate + .008 * mist));
                // Chips and broken sections can be thrown directly into the lens.
                // Cull just the near fragments, leaving the floor and sky untouched.
                if(i.uv.x>7.5)
                    clip(range-1.25);
                if(i.uv.x>9.5)
                {
                    float3 n = TransformObjectToWorldNormal(i.n);
                    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                    half wrap=(.61+.45*dot(n,sun.direction))*(.67+.33*sun.shadowAttenuation);
                    half grain=SAMPLE_TEXTURE2D(_Rock,sampler_Rock,(p.xy+p.z*.56)*1.83).r;
                    if(i.uv.x>11.5)
                    {
                        half fresnel=pow(1-saturate(abs(dot(v,n))),2.);
                        half facet=pow(saturate(dot(n,SafeNormalize(v+sun.direction))),32.);
                        half3 color;
                        if(_Field<.5)
                        {
                            float vein=.5+.5*cos(p.y*41.+p.x*11.+grain*2.);
                            half3 frond=lerp(half3(.008,.047,.038),half3(.214,.389,.059),
                                         saturate(i.uv.y*.55+grain*.66));
                            half back=saturate(dot(-sun.direction,v));
                            color=i.uv.x<12.5?frond*(.71+vein*.145+.48*fresnel+.45*back)*wrap*i.uv.y
                                  : half3(1.63,.278,.027)*(.31+grain+fresnel+.33*back)*i.uv.y;
                        }
                        else if(_Field<1.5)
                        {
                            color=i.uv.x>12.5 && i.uv.x<13.5?
                                _Vein.rgb*(.48+grain*1.75+.25*fresnel)*i.uv.y :
                                half3(.107,.053,.077)*wrap*(.76+grain*2.17)+
                                half3(.97,.365,.141)*(.062+fresnel*.32+facet*.86);
                        }
                        else
                        {
                            half3 core=lerp(half3(.021,.15,.29),half3(.364,.79,.916),
                                            saturate(grain*1.18+.54*i.uv.y));
                            color=core*(wrap*.89+fresnel*.38)+facet*.98;
                            if(i.uv.x>12.5 && i.uv.x<13.5) color+=half3(.41,.572,.684)*i.uv.y;
                        }
                        return half4(lerp(color,_Atmosphere.rgb,fog*.62),1);
                    }
                    half mining=i.uv.x>10.5 ? 1 : 0;
                    half3 rind=_Field<.5 ? half3(.22,.133,.056) : _Field<1.5 ?
                        half3(.52,.175,.057) : half3(.23,.54,.68);
                    half3 core=_Field<.5 ? half3(.67,.46,.17) : _Field<1.5 ?
                        half3(.94,.38,.13) : half3(.72,.94,1.05);
                    half rim=pow(1-saturate(abs(dot(n,v))),3);
                    return half4(lerp(rind,core,mining)*(.42+grain*2.33)*wrap*i.uv.y+rim*.084,1);
                }
                if (i.uv.x > 7.5)
                {
                    float3 n = TransformObjectToWorldNormal(i.n);
                    Light source=GetMainLight(TransformWorldToShadowCoord(i.world));
                    float3 l=source.direction;
                    if(_Field<.5)
                    {
                        float t=saturate(i.uv.y);
                        half tip=step(8.5,i.uv.x);
                        float2 rootUV=float2(p.x+p.z*.715,p.y*.367);
                        half3 bark=SAMPLE_TEXTURE2D(_Bark,sampler_Bark,rootUV*3.41).rgb;
                        half grain=SAMPLE_TEXTURE2D(_Rock,sampler_Rock,rootUV*4.17).g;
                        float wave=dot(p.xz,float2(41,-28))+p.y*16+grain*7;
                        half twist=.5+.5*sin(wave);
                        half rindVein=(1.-smoothstep(.05,.103+fwidth(wave)*.083,twist))*smoothstep(.11,.58,t);
                        half rim=pow(1-saturate(abs(dot(n,v))),2.4);
                        half sheen=pow(saturate(dot(SafeNormalize(l+v),n)),26.);
                        half3 stalk=lerp(half3(.061,.021,.013),half3(.116,.21,.058),t);
                        half3 hook=lerp(half3(.123,.017,.032),half3(.884,.516,.176),t*t);
                        half3 surface=lerp(stalk,hook,tip)*(.43+.51*bark+grain+twist*.23);
                        half3 key=half3(1.38,.946,.596);
                        half3 col=surface*(half3(.23,.321,.376)+key*(.08+.92*saturate(dot(n,l))*source.shadowAttenuation));
                        col+=key*(.23*sheen+rim*(.042+.216*t))+.057*bark;
                        col+=half3(1.61,.139,.017)*(rindVein*.39+tip*pow(t,5.)*.75);
                        return half4(col,1);
                    }
                    float edge = pow(1-saturate(abs(dot(v,n))),3);
                    float grit = SAMPLE_TEXTURE2D(_Breakup,sampler_Breakup,p.zy+.61*p.x).r;
                    float3 base = _Field<.5 ? float3(.26,.133,.064)
                        : _Field<1.5 ? float3(.136,.069,.046) : float3(.19,.455,.63);
                    float3 glow = _Field<.5 ? float3(.98,.352,.087) : _Vein.rgb;
                    float3 color=base*(.32+1.25*saturate(dot(l,n)))*(grit*2+.76)*i.uv.y;
                    color += glow * (edge*.38 + (i.uv.x>8.5 ? .87 : .014));
                    if(_Field>1.5)
                    {
                        float facet = pow(saturate(abs(dot(n,SafeNormalize(l+v)))),12.);
                        color += float3(.18,.36,.53)*saturate(p.y+.25) + .38*facet;
                    }
                    return half4(color,1);
                }
                if (i.uv.x > 4.5)
                {
                    float3 radial=SafeNormalize(i.n);
                    float2 barkUV=float2(p.x+p.z*.667,p.y*.53);
                    half3 bark=SAMPLE_TEXTURE2D(_Bark,sampler_Bark,barkUV*.367).rgb;
                    half ridges=SAMPLE_TEXTURE2D(_Rock,sampler_Rock,barkUV*float2(1.41,.26)).r;
                    half grain=lattice(barkUV*float2(11.,.94));
                    half3 wood=half3(.122,.059,.021)*(.21+bark.r*1.4+grain*.56+ridges);
                    half damp=saturate(.65*radial.y+.35+.51*grain-.13*p.y);
                    wood=lerp(wood,half3(.043,.102,.034)*(.39+ridges+grain),damp);
                    half raking=saturate(dot(radial,BasinSun(0))*.73+.27);
                    half3 color=wood*(half3(.214,.38,.41)+raking*half3(1.38,.995,.62)*(.29+.71*Dapple(p)))*i.uv.y;
                    return half4(lerp(color,_Atmosphere.rgb*.73,fog*.81),1);
                }
                float3 normal = SafeNormalize(i.n);
                float3 weights = pow(abs(normal), 4);
                weights /= max(.0001, weights.x + weights.y + weights.z);
                float scale = i.uv.x < .5 ? .225 : .232;
                float3 grain = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, p.zy * scale).rgb * weights.x +
                               SAMPLE_TEXTURE2D(_Rock, sampler_Rock, p.xz * scale).rgb * weights.y +
                               SAMPLE_TEXTURE2D(_Rock, sampler_Rock, p.xy * scale).rgb * weights.z;
                float2 plane = p.xz + float2(.49, .67) * p.y;
                float3 fine = SAMPLE_TEXTURE2D(_Breakup, sampler_Breakup, plane * .55).rgb;
                float sediment = lattice(plane * .16) * .78 + lattice(plane * .33) * .22;
                float h = dot(grain + fine * .38, float3(.3, .6, .1));
                float3 n = TransformObjectToWorldNormal(normal);
                float3 dpdx = ddx(i.world), dpdy = ddy(i.world);
                float3 r = cross(dpdy, n), s = cross(n, dpdx);
                float det = dot(dpdx, r);
                n = normalize(
                    n - .068 * clamp(sign(det) * (r * ddx(h) + s * ddy(h)) / max(.00001, abs(det)), -4, 4));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half daylight=_Field<.5?Dapple(p):1.;
                half lit = saturate(dot(n, sun.direction) * .71 + .31) * sun.shadowAttenuation;
                lit*=.22+.78*daylight;
                float rim = pow(1 - saturate(abs(dot(v, n))), 3);
                float vein = abs(sediment - .55);
                float band = .63 + .37 * smoothstep(.12, .32,
                                                    frac((p.y + p.x * .54 + p.z * .35) * .56 + sediment * .91));
                float3 mineral = _Stone.rgb * (.24 + grain * 2.55 + fine * .69) * (.56 + sediment) * i.uv.y;
                float3 light = BasinSun(_Field);
                float rake = saturate(dot(normal,light)*.78+.22);
                float3 col = mineral * (.338 + lit * .79 + .59*rake) * lerp(.82,1.,band);
                if (i.uv.x > .5)
                    col *= .58 + .84 * grain + rim * .34;
                float glint = pow(saturate(dot(normalize(v + sun.direction), n)), 28.);
                col += _Atmosphere.rgb * rim * .098 + glint * lit * .27;
                if (i.uv.x < .5)
                {
                    float cracks = 1 - smoothstep(.001, .006 + fwidth(vein) * .47, vein);
                    float2 uv = p.xz * .194;
                    half3 turf = SAMPLE_TEXTURE2D(_Ground,sampler_Ground,uv).rgb;
                    half3 hills = SAMPLE_TEXTURE2D(_Ground,sampler_Ground,float2(-uv.y,uv.x)*.431).rgb;
                    // Rotate a second tile, including the tangent of its normal.
                    half2 soil=SAMPLE_TEXTURE2D(_SoilNormal,sampler_SoilNormal,uv).rg*2.-1.;
                    half2 broken=SAMPLE_TEXTURE2D(_RockNormal,sampler_RockNormal,p.xz*.52).rg*2.-1.;
                    half2 bump=lerp(broken,soil,.56);
                    half3 detail=TransformObjectToWorldDir(float3(bump.x,0,bump.y),false);
                    half3 bumped=SafeNormalize(n+detail*.47);
                    half direct=saturate(dot(bumped,sun.direction));
                    half glitter=pow(saturate(dot(bumped,SafeNormalize(sun.direction+v))),61.);
                    float apron = smoothstep(.32,.72,sediment+.19*(grain.r-.2));
                    half3 deposit = (.71*turf + .29*hills) * (.62 + .55*lit+.29*rake);
                    if (_Field<.5)
                    {
                        float moss = smoothstep(.26,.57,sediment+.084*fine.r);
                        col=lerp(col*half3(.68,.71,.79),deposit*half3(.83,1.08,.76),moss*.96);
                        float pools=(1-smoothstep(.12,.35,sediment))*smoothstep(.89,.999,normal.y);
                        col=lerp(col,_Atmosphere.rgb*rim*.52+col*.42+glint*.28,pools);
                    }
                    else if (_Field>1.5)
                    {
                        col=lerp(col*half3(.61,.72,.84),deposit*half3(.76,.93,1.11),.28+.64*apron);
                        col += _Atmosphere.rgb * cracks * .044;
                    }
                    else
                    {
                        col=lerp(col,deposit*half3(1.14,.68,.49),apron*.71);
                        col+=_Vein.rgb*(cracks*smoothstep(.2,.61,lattice(plane*.27))*.54+.029*exp(-vein*16));
                    }
                    half shade=lerp(.10,1.,sun.shadowAttenuation)*(.09+.91*daylight);
                    half mottled=saturate(.28+.94*sediment+.28*soil.r);
                    if(_Field<.5)
                    {
                        half3 gold=half3(1.32,1.,.61);
                        half slope=saturate(3.6*(normal.y-.71));
                        half3 loam=half3(.103,.059,.028)*(.45+fine.rgb*2.36+.47*grain.rgb);
                        half3 moss=col*lerp(half3(.51,.674,.55),half3(.74,.931,.43),mottled);
                        half soilMask=smoothstep(.12,.55,sediment+.08*soil.r)*slope;
                        half3 pigment=lerp(loam,moss,soilMask);
                        half puddle=smoothstep(.57,.85,1.-sediment+.11*broken.g)*smoothstep(.911,.998,normal.y);
                        half horizon=pow(1.-saturate(dot(n,v)),3.);
                        half3 mirror=lerp(half3(.029,.063,.062),half3(.25,.392,.418),horizon);
                        pigment*=half3(.317,.516,.57)+gold*shade*(.62+1.12*direct);
                        col=lerp(pigment,mirror+glitter*gold*shade*1.4,puddle*.74);
                        col+=gold*glitter*.29*shade;
                    }
                    else if(_Field>1.5)
                    {
                        float2 wind=p.xz*float2(.57,2.74);
                        half wave=lattice(wind+.42*sediment);
                        half glaze=smoothstep(.53,.82,sediment+.2*wave)*smoothstep(.74,1.,normal.y);
                        half veinlet=(1.-smoothstep(.004,.009+fwidth(vein),vein))*.36;
                        half3 ice=half3(.035,.158,.246)*(.71+grain*1.61)+rim*half3(.18,.34,.51);
                        col*=half3(.481,.66,.836)+.53*direct*shade+.176*wave;
                        col=lerp(col,ice+veinlet*.61+glitter*.58,glaze*.8);
                    }
                    else
                    {
                        half ridge=.5+.5*sin(dot(p.xz,float2(3.,31.))+sediment*17.+4.*fine.r);
                        half ripples=lerp(.5,ridge,1.-smoothstep(.67,2.,fwidth(p.z*31.)));
                        col*=half3(.676,.573,.61)+.58*direct*shade+.137*ripples;
                        col+=_Vein.rgb*glitter*.18;
                    }
                    float occlusion=0;
                    for(int foot=0;foot<_PadCount;foot++)
                    {
                        float3 delta=(p-_Pads[foot].xyz)*_Pads[foot].w;
                        occlusion=max(occlusion,saturate(1.-dot(delta,delta)*4.9));
                    }
                    float damage = SAMPLE_TEXTURE2D(_Scars,sampler_Scars,p.xz/80+.5).r;
                    float seam = (1-smoothstep(.025,.122,abs(damage-.63))) * saturate(fine.r*4);
                    float3 crust = _Field<.5 ? float3(.072,.036,.014)
                        : _Field<1.5 ? float3(.081,.026,.019) : float3(.025,.108,.18);
                    float3 fracture = _Field<.5 ? float3(.33,.155,.032)
                        : _Field<1.5 ? float3(1.18,.125,.016) : float3(.201,.418,.63);
                    col=lerp(col,crust*(.44+grain*2.21+fine),damage*.89)+seam*fracture;
                    col*=1.-.61*occlusion*occlusion;
                    // A broken seam only in the outer ground near the pilot.
                    if (_Rim.w>0.)
                    {
                        float2 nearEdge=p.xz-_Rim.xy;
                        float trace=abs(length(p.xz)-_Rim.z+.17*(sediment-.5));
                        float width=.06+fwidth(trace);
                        float reach=saturate(1.-dot(nearEdge,nearEdge)*.017);
                        float marking=1.-smoothstep(.02,width,trace);
                        col+=(_Vein.rgb+.24)*marking*reach*_Rim.w*(.51+fine.r);
                    }
                }
                if (i.uv.x > 1.5)
                    col += _Vein.rgb * (.16 + rim * .81 + grain * .92) * saturate(.24 + p.y * .074);
                if (i.uv.x > 2.5)
                    col = _Vein.rgb * i.uv.y * (1.1 + .18 * sin(p.x + _Time.y * 2));
                if(i.uv.x>.5 && i.uv.x<1.5)
                {
                    float vertical=dot(p.xz,float2(.88,.47))*.365+sediment*1.88;
                    float fault=lattice(float2(vertical,p.y*.082));
                    col*=.51+.53*fault+.38*sediment;
                    float slope=smoothstep(.37,.91,normal.y + .13*sediment);
                    if(_Field>1.5)
                    {
                        float snow=saturate(slope*.77+.5*smoothstep(8,26,p.y+11*fault)) * (.48 + grain.g);
                        col*=lerp(float3(.36,.53,.72),float3(1.1,1.18,1.17),smoothstep(.26,.65,fault));
                        col=lerp(col,half3(.72,.844,.98)*(.59+.46*rake+.29*grain), snow);
                    }
                    else if (_Field<.5)
                        col=lerp(col,col*float3(.45,.92,.39)+half3(.032,.061,.01),slope);
                    else
                        col*=lerp(half3(.72,.48,.43),half3(1.45,1.03,.74),
                            smoothstep(.07,.2,frac(.174*p.y+.115*sediment)));
                }
                return half4(lerp(col, _Atmosphere.rgb, fog * .89), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_local_vertex _ WF_FRAGMENTS
            #pragma vertex CastVertex
            #pragma fragment DepthPixel
            DepthV CastVertex(A a)
            {
                DepthV o=DepthVertex(a);
                MoveMaterial(a);
                float3 biased=ApplyShadowBias(o.world,TransformObjectToWorldNormal(a.n),_LightDirection);
                o.clip=ApplyShadowClamping(TransformWorldToHClip(biased));
                return o;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_local_vertex _ WF_FRAGMENTS
            #pragma vertex DepthVertex
            #pragma fragment DepthPixel
            ENDHLSL
        }
    }
}
