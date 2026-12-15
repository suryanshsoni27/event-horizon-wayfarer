Shader "Orbit/PredatorSkin"
{
    Properties
    {
        _Relief ("Scute relief", 2D) = "gray" {}
        _Brood ("Individual", Float) = 0
        _Hurt ("Hit", Float) = 0
        _Dissolve ("Dissolve", Float) = 0
        _Flare ("Agitation", Float) = 0
        _Breath ("Clock", Float) = 0
        _Gape ("Mandible angle", Float) = 0
        _Camber ("Wing flex", Float) = 0
        _Expression ("Head inertia and snarl", Vector) = (0,0,0,0)
        _Pupil ("Pupil tracking and lid", Vector) = (0, 0, 0, 0)
        _Habitat ("Local key and climate", Vector) = (0,0,0,0)
        _Keel ("Torso plane in wing coordinates", Vector) = (1,0,0,.41)
        _Tuck ("Membrane gathering", Float) = 0
        _Flex ("Tissue, effort, span, bias",Vector) = (0,0,0,0)
        _Morph ("Strain", Vector) = (1, 1, 1, 0)
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
        float _Brood, _Hurt, _Dissolve, _Flare, _Breath, _Gape;
        float4 _Expression, _Pupil, _Morph, _Habitat, _Flex;
        float4 _Keel;
        float _Camber, _Tuck;
    CBUFFER_END
    struct A
    {
        float3 p : POSITION;
        float3 n : NORMAL;
        float4 c : COLOR;
        float4 uv : TEXCOORD0;
        #if defined(WF_SKIN)
            float4 ids : TEXCOORD1;
            float4 weights : TEXCOORD2;
            float4 offset : TEXCOORD3;
        #elif defined(WF_FACE)
            float4 snarl : TEXCOORD1;
            float4 blink : TEXCOORD2;
        #endif
    };
    #if defined(WF_SKIN)
        #include "PredatorWeights.hlsl"
    #endif
    // Use the identical pose for colour, depth and shadows. The lining belongs to the skull
    // mesh and follows both the jaw hinge and the skull without a per-frame mesh upload.
    float4 pose(inout A a)
    {
        #if defined(WF_SKIN)
        return MusclePose(a);
        #else
        #if defined(WF_FACE)
            float lid = saturate(_Pupil.z);
            float pull = _Expression.w;
            if (abs(a.uv.z-22) < .1)
                pull *= 1-lid;
            a.p += a.snarl.xyz*pull + a.blink.xyz*lid;
            a.p += a.n*(.81*lid*(1-lid)*a.blink.w);
            if (a.snarl.w > 0)
            {
                float drift = sin(_Breath*3.85 + a.uv.w + 3*a.uv.y);
                float3 trail = float3(_Expression.xy, -_Expression.z);
                trail.xy += float2(.021*drift,.016*sin(6*_Breath+a.uv.w));
                trail.z += .34*_Expression.y + .029*drift;
                a.p += a.snarl.w*trail;
                a.n=normalize(a.n+float3(0,dot(a.n,trail)*a.snarl.w,0));
            }
        #endif
        if (_Flex.x == 2)
        {
            float z = a.p.z-.14;
            float band = exp(-3.85*z*z);
            float2 k = float2(.046*_Flex.z+.063*_Flex.y,.071*_Flex.z+.038*_Flex.y);
            float2 scale = 1+k*band;
            float2 grad = -7.7*z*band*a.p.xy*k;
            a.p.xy *= scale;
            a.n.xy /= scale;
            a.n.z -= dot(a.n.xy,grad);
            a.n=normalize(a.n);
        }
        else if (_Flex.x == 3 && a.uv.z < 2)
        {
            float2 d = a.p.yz-float2(.015,1.053);
            float puff = .084*_Flex.y*exp(-16*dot(d,d));
            float x=a.p.x;
            a.p.x*=1+puff;
            a.n.x/=1+puff;
            a.n.yz+=a.n.x*x*32*puff*d;
            a.n=normalize(a.n);
        }
        bool sail = abs(a.uv.z-17)<.1;
        if (a.uv.z > 9 && a.uv.z < 19.9)
        {
            a.uv.z -= 10;
            // Gather the trailing tissue between the wing fingers. Apply the
            // inverse transpose to its surface normal before the wrist twist.
            float stow = saturate(_Tuck);
            float aft = min(0,a.p.z);
            float pleat = sin(18*a.p.x)*.063*stow;
            a.p.y += pleat*aft;
            a.n.x -= a.n.y*(1.134*stow*cos(18*a.p.x)*aft);
            a.n.z = (a.n.z - a.n.y*pleat*step(a.p.z,0))/(1-stow*step(a.p.z,0));
            a.p.z -= aft*stow;
            // The wrist trails the main stroke. Fold a curved outer wing and rotate normals with it.
            float f = max(a.p.x - 1.45, 0);
            float s, c;
            sincos(_Camber * f * .39, s, c);
            a.p.xy = float2(1.45, 0) + mul(float2x2(c, -s, s, c), a.p.xy - float2(1.45, 0));
            sincos(_Camber * f * .78, s, c);
            a.n.xy = mul(float2x2(c, -s, s, c), a.n.xy);
            float keel = dot(float4(a.p,1),_Keel) - .086;
            float soft = sqrt(keel*keel+.012);
            float3 gradient = _Keel.xyz/max(1.e-5,dot(_Keel.xyz,_Keel.xyz));
            a.p += gradient*.5*(soft-keel);
            float slope = max(.08, .5+.5*keel/soft);
            a.n = normalize(a.n + gradient*(rcp(slope)-1)*dot(a.n,_Keel.xyz));
        }
        if (abs(a.uv.z - 6) < .1)
        {
            float s, c;
            sincos(_Gape * a.uv.w, s, c);
            float2x2 hinge = float2x2(c, -s, s, c);
            float2 pivot = float2(-.143, 1.02);
            a.p.yz = mul(hinge, a.p.yz - pivot) + pivot;
            a.n.yz = mul(hinge, a.n.yz);
        }
        if (abs(a.uv.z - 7) < .1)
        {
            a.p.z += sin(_Breath * 4.3 + a.p.y * 9 + a.p.x * 5) * .047 * a.uv.w;
            if (!sail) a.uv.w=0;
            // A travelling fold crosses the compliant skin between digits. The
            // span mask vanishes on the bones and the fold relaxes during stow.
            if (sail && a.uv.w>0 && _Tuck<.95)
            {
                float ripple=sin(29*a.uv.y-9.*_Breath+a.p.x*3.1);
                a.p.y+=ripple*(.014+.032*abs(_Camber))*a.uv.w*(1.-saturate(_Tuck));
            }
        }
        return float4(0,0,0,1);
        #endif
    }
    void dissolve(float3 p)
    {
        if (_Dissolve > 0)
            clip(frac(sin(dot(floor(p * 41), float3(12.93, 78.23, 33.1))) * 42342.5) - _Dissolve);
    }
    ENDHLSL
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }
        Pass
        {
            Name "Predator"
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_local _ WF_SKIN WF_FACE
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Relief);
            SAMPLER(sampler_Relief);
            struct V
            {
                float4 p : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 n : TEXCOORD2;
                float4 uv : TEXCOORD3;
                half4 c : COLOR;
                #if defined(WF_SKIN)
                    float4 rotation : TEXCOORD4;
                    half2 compression : TEXCOORD5;
                #endif
            };
            V vert(A a)
            {
                V o;
                o.local = a.p;
                #if defined(WF_SKIN)
                    o.n = a.n;
                    o.rotation = pose(a);
                    float3 strain = _Effort[(uint)round(a.offset.x)].xyz;
                    o.compression = half2(saturate(abs(a.offset.z)*29) * (strain.y+.53),
                                        saturate(a.offset.y*24)*strain.x);
                #else
                    pose(a);
                    o.n = a.n;
                #endif
                o.world = TransformObjectToWorld(a.p);
                o.p = TransformWorldToHClip(o.world);
                o.uv = a.uv;
                o.c = a.c;
                return o;
            }
            half3 iris(float2 uv, half3 c, float3 normal, float3 view)
            {
                // The wet outer surface moves with the head. The fibres behind it move
                // with the pupil. Suppress subpixel rings at the long hunting distance.
                float3 reflection=reflect(-view,normal);
                float2 q=uv-_Pupil.xy;
                float r=length(q);
                float px=max(.003,fwidth(r));
                float radial=atan2(q.y,q.x+.00001);
                float vein=radial*87+2.9*sin(radial*17.0+5*r)+sin(47*r);
                float fringe=cos(radial*31+3*r)*.5+.5;
                float strands=sin(vein)*(1-smoothstep(.012,.076,px));
                float edge=.326+.012*fringe;
                float disc=1-smoothstep(edge-px,edge+px,r);
                float density=1-smoothstep(.42,.51,abs(uv.y)+.25*abs(uv.x));
                float2 slit=q*float2(8.1+4.3*_Flare,3.68);
                float pupil=smoothstep(.83,1.09,length(slit));
                float corona=1-smoothstep(.98,1.54,length(slit));
                float stroma= .38+.43*fringe+.26*strands+.25*sin(r*27+strands);
                half3 orb=half3(.007,.006,.009)+c*.024;
                half3 irisColor=c*(stroma+.31)*(.93+1.13*_Flare);
                irisColor+=pow(c,half3(.5,.5,.5))*(.20+.65*corona);
                orb+=irisColor*disc*pupil*saturate( .58-q.y*2.17 );
                float3 sky=normalize(float3(-.48,.63,.51));
                float window=pow(saturate(dot(reflection,sky)),19);
                float spot=length(uv-float2(-.112,.112)-reflection.xy*.058);
                float bead=length(uv-float2(.108,-.12));
                orb+=half3(.106,.168,.224)*window+.074*saturate(.15+reflection.y);
                orb+=2.1*(1-smoothstep(.009,.032+px*.25,spot));
                orb+=.75*(1-smoothstep(.004,.012+px*.22,bead));
                #if !defined(WF_FACE)
                    density*=1-smoothstep(.18,.92,_Pupil.z);
                #endif
                return lerp(half3(.009,.006,.01),orb,density);
            }
            half4 frag(V i) : SV_Target
            {
                dissolve(i.local);
                int layer = (int)round(i.uv.z);
                float3 v = SafeNormalize(_WorldSpaceCameraPos - i.world);
                float3 N = normalize(i.n);
                if (layer == 5)
                    return half4(iris(i.uv.xy, i.c.rgb, TransformObjectToWorldNormal(N), v), 1);

                #if defined(WF_FACE)
                    if (layer==22)
                    {
                        // Restore the surface normal after the two lids roll over the eyeball.
                        float3 surface=SafeNormalize(cross(ddy(i.world),ddx(i.world)));
                        float3 local=TransformWorldToObjectNormal(surface);
                        N=SafeNormalize(lerp(N,local*sign(dot(local,N)),.77*_Pupil.z));
                    }
                #endif
                float3 w = N * N;
                w = w * w;
                w /= max(.001, w.x + w.y + w.z);
                // A single periodic material field, projected in each part's bind frame.
                float3 p = i.local * (layer == 0 ? 1.48 : .94);
                half4 X = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, p.yz);
                half4 Y = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, p.zx);
                half4 Z = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, p.xy);
                half4 h = X * w.x + Y * w.y + Z * w.z;
                X.rg = X.rg * 2 - 1;
                Y.rg = Y.rg * 2 - 1;
                Z.rg = Z.rg * 2 - 1;
                float3 bumps = float3(0, X.rg) * w.x + float3(Y.g, 0, Y.r) * w.y + float3(Z.rg, 0) * w.z;
                half4 etch = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, float2(i.uv.x * 2.7, i.uv.y * .519));
                bool keratin = layer == 2 || layer == 3;
                bool wet = layer == 4 || layer == 6 || (layer==22 && i.uv.y<.19);
                bool hide = layer == 0;
                half cavity = hide ? h.b : keratin ? etch.a : h.a;
                float wear = keratin ? .58 * etch.b + .42 * etch.a : h.a;
                float rings = sin(i.uv.y * 179 + sin(i.uv.x * 31) * 1.5 + etch.a * 5);
                float streak = sin(i.uv.x * 289 + sin(i.uv.y * 15) * .75 + etch.a * 2);
                float relief = hide ? .52 : wet ? .086 : layer==3 ? .087 : keratin ? .282 : .491;
                if (layer>=20) relief=.154;
                float3 mapped = normalize(N + bumps * relief);
                #if defined(WF_SKIN)
                    // Sample in bind space before rotating the detail normal. Avoid
                    // swimming scales as the wrist pivots or the foreleg retracts.
                    mapped = MoveAxis(normalize(i.rotation),mapped);
                #endif
                float3 n = TransformObjectToWorldNormal(mapped);
                float3 color = i.c.rgb * _Morph.rgb;
                float mottling = sin(dot(i.local, float3(11, 14, 21)) + 4 * h.a + _Brood * 11);
                color *= .69 + .36 * wear + .127 * mottling;
                #if defined(WF_SKIN)
                // The moving crease mask fades back out on the extended side.
                float groove = dot(i.local,float3(17,106,-24))+h.a*4;
                float lined = .5+.5*sin(groove);
                float wrinkles=i.compression.x*smoothstep(.63,.99,lined)*(1-smoothstep(.9,2.9,fwidth(groove)));
                color*=1.-.24*wrinkles+.095*i.compression.y;
                #endif
                if (layer==2)
                    color *= .937 + .054 * rings + .101 * streak;
                if (layer==3)
                    color *= 1.02+.042*streak;
                if (layer == 1 || layer==2)
                {
                    float shoulder = smoothstep(.12, .66, i.uv.y);
                    float pits = smoothstep(.14, .82, h.a + .17 * etch.a - .12);
                    float worn = smoothstep(.63, .97, etch.g + .24 * etch.a);
                    color *= lerp(half3(.39, .37, .42), half3(1.07, .98, .89), shoulder);
                    color *= .58 + .49 * pits + .125 * worn;
                    color *= .52 + .45 * smoothstep(.06, .25, h.b);
                    color += .045 * i.c.rgb * smoothstep(.86, .95, etch.a);
                }
                if (!wet)
                    color *= hide ? .45 + .84 * cavity : .71 + .48 * cavity;
                color = lerp(color, float3(.55, .063, .018), saturate(_Hurt) * .18);
                InputData input = (InputData)0;
                input.positionWS = i.world;
                input.positionCS = i.p;
                input.normalWS = n;
                input.viewDirectionWS = v;
                input.shadowCoord = TransformWorldToShadowCoord(i.world);
                input.bakedGI = SampleSH(n);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p);
                input.shadowMask = half4(1, 1, 1, 1);
                input.vertexLighting = VertexLighting(i.world, n);
                SurfaceData sd = (SurfaceData)0;
                sd.albedo = color;
                sd.metallic = layer == 1 ? .129 : .018;
                sd.normalTS = half3(0, 0, 1);
                sd.occlusion = .69 + .31 * cavity;
                sd.smoothness = (wet ? .81 : layer == 3 ? .68 : layer == 1 ? .521 : .399) + .172 * (wear - .46);
                #if defined(WF_FACE)
                if (layer == 20 || layer == 21)
                {
                    // Run the highlights down the combed length of each lock. Clamp
                    // their contrast at distance to avoid shimmer in the action camera.
                    float2 q = i.uv.xy;
                    float phase = i.uv.w;
                    float strand = (q.x+.038*sin(8*q.y+phase+q.x*4))*94;
                    float barbs = (q.y+abs(q.x-.5)*.39)*167+phase;
                    float fiberPhase = layer==20 ? strand : barbs;
                    float gain = 1-smoothstep(1.05,3.4,fwidth(fiberPhase));
                    float silk = .19*sin(fiberPhase)*gain + .138*sin(strand*.411)*(1-smoothstep(2.,8.,fwidth(strand)));
                    float spine=1-smoothstep(.003,.047,abs(q.x-.5));
                    sd.albedo *= (.84+silk+.21*spine)*lerp(.52,1.28,q.y);
                    sd.occlusion *= .64+.36*smoothstep(.06,.62,q.y);
                    sd.smoothness = layer==20 ? .26+.56*silk : .39+.31*silk;
                }
                #endif
                sd.alpha = 1;
                #if defined(WF_FACE)
                // Dark gingival margins and moving light from inside the gullet.
                if (layer==4 || layer==6)
                {
                    half fold=saturate(.3+.7*h.a+.15*sin(dot(i.local,float3(88,41,30))));
                    sd.albedo*=float3(.47,.39,.49)*(.51+.78*fold);
                    sd.smoothness=.59+.14*fold;
                    color=sd.albedo;
                }
                #endif
                float pulse = 1 + .26 * sin(_Breath * 2.9 - i.local.x * 7);
                sd.emission = i.c.rgb * i.c.a * pulse * (.85 + _Flare * 2.2);
                #if defined(WF_FACE)
                half3 fire = _Habitat.w>2.5 ? half3(.076,.56,1.36)
                    : _Habitat.w>1.5 ? half3(1.63,.181,.021) : half3(1.13,.046,.102);
                half heat = smoothstep(.38,1.,_Expression.w)*saturate(_Habitat.w);
                if (layer==6 || layer==4 || layer==3)
                {
                    half center = saturate(1.-3.7*abs(i.local.x));
                    half throat = layer==6 ? .256+center*1.13 :
                        layer==4 ? (.058+.41*center)*saturate(1.49-i.local.z) : .081;
                    sd.emission+=fire*(heat*throat*(.54+.46*h.a));
                }
                if(layer==20||layer==21)
                {
                    float r = i.uv.y-.74+.09*sin(i.uv.x*6+i.uv.w);
                    half glint = smoothstep(.85,.991,.5+.5*cos(51*r))*(1.-smoothstep(.01,.12,abs(r)));
                    sd.emission+=fire*heat*glint*.49;
                }
                #endif
                if (layer == 7 && i.uv.w>0)
                {
                    // Chordwise capillaries and transmitted light on the thin flight surface.
                    float2 m=i.uv.xy;
                    float arc=m.x+.036*sin(11*m.y+3*i.local.x)+.018*sin(19*m.y+7*h.a);
                    float capillary=abs(frac(arc*9.27)-.5);
                    float width=.034+min(.29,fwidth(arc)*6.3);
                    float network=(1.-smoothstep(.014,width,capillary))*saturate(i.uv.w*2.);
                    float sheen=saturate(dot(-v,_Habitat.xyz)*.63+.37);
                    half3 film=_Habitat.w>2.5 ? half3(.114,.73,1.03) :
                        _Habitat.w>1.5 ? half3(1.27,.259,.064) : half3(.911,.084,.114);
                    sd.albedo*=1.-.34*network;
                    sd.emission+=film*(.026+.148*sheen)*i.uv.w*(.6+.62*h.a);
                    sd.emission+=film*network*(.011+.071*_Flare);
                }
                #if defined(WF_SKIN)
                if(layer==13 || layer==14)
                {
                    // Conforming belly and forearm shields. The seam bends with the
                    // underlying joint. The weathered rim runs across the growth axis.
                    float2 q=i.uv.xy;
                    float shoulder=abs(2.*q.x-1.);
                    float edge=q.y+.069*(h.a-.53)+.033*sin(32*q.x+11*i.local.z);
                    float mid=1.-smoothstep(.018,.101,shoulder);
                    float wear=smoothstep(.63,.862,edge)*(1.-smoothstep(.866,.983,edge));
                    float divide=smoothstep(.036,.319,edge)*(1.-smoothstep(.826,1.,edge));
                    float cut=abs(edge-.675);
                    half seam=(1.-smoothstep(.006,.021+min(.064,fwidth(cut)),cut))*
                               smoothstep(.064,.133,shoulder)*(1.-smoothstep(.73,.97,shoulder));
                    half3 mineral=_Habitat.w>2.5 ? half3(.173,.708,1.16) : _Habitat.w>1.5 ?
                        half3(1.71,.212,.029) : half3(.867,.196,.056);
                    sd.albedo*=.54+.46*divide+.32*wear+.221*mid;
                    sd.occlusion*=.68+.32*divide;
                    sd.metallic=.127;
                    sd.smoothness=.35+.226*wear;
                    sd.emission=seam*mineral*(.187+1.17*_BodyLoad.y)*(.264+.86*h.a);
                }
                if(layer==9 || layer==10)
                {
                    float2 flow=i.uv.xy;
                    float comb=flow.x*97.+4.*sin(5.*flow.y+i.local.x*7.)+2.45*h.a;
                    float vein=(flow.y+.46*abs(flow.x-.5))*95.+5.3*h.b;
                    float fibre=layer==10?comb:vein;
                    float strand=sin(fibre)*(1.-smoothstep(1.3,3.2,fwidth(fibre)));
                    half scatter=pow(saturate(dot(-v,_Habitat.xyz)),3.);
                    half spine=1.-smoothstep(.007,.071,abs(flow.x-.5));
                    sd.albedo*=.856+.198*strand+.15*spine;
                    sd.smoothness=layer==10?.23+.11*strand:.47+.083*strand;
                    sd.emission+=color*scatter*flow.y*.5;
                }
                if(layer==11)
                {
                    float fringe=saturate(1.-abs(dot(n,v)));
                    half facet=smoothstep(.45,.93,etch.b+.16*etch.a);
                    float seam=abs(h.a-.49+.082*sin(9*i.local.y+6*i.local.x));
                    float fissure=(1.-smoothstep(.003,.077,seam))*smoothstep(.14,.74,i.uv.y);
                    sd.albedo*=.44+.57*facet;
                    sd.smoothness=.241+.346*facet;
                    sd.metallic=.168;
                    sd.emission+=color*(.102+.17*facet)*fringe*fringe;
                    if (_Habitat.w>1.5 && _Habitat.w<2.5)
                        sd.emission+=half3(1.573,.151,.021)*fissure*(.12+.89*_BodyLoad.y);
                }
                if(layer==12)
                {
                    half wave=.49+.31*sin(_BodyLoad.z*5.-i.local.z*11.+i.uv.y*4.);
                    sd.emission=i.c.rgb*i.c.a*(.37+wave+1.98*_BodyLoad.y);
                }
                #endif
                half4 col = UniversalFragmentPBR(input, sd);
                // Cool sky edge and a warm bounce under the jaw keep the eye socket readable at night.
                half rim = pow(1 - saturate(dot(n, v)), 3);
                half key = dot(n, normalize(v + float3(.56, .53, 0)));
                col.rgb +=
                    color * (.126 + .258 * saturate(key)) + rim * (.022 + .127 * color) * half3(.72, .84, 1);
                col.rgb += rim * _Flare * half3(.155, .036, .011);
                if (_Habitat.w > .5)
                {
                    // Low grazing light picks up the polished edges and the thin sail tissue.
                    half3 lightDir = _Habitat.xyz;
                    half3 tint = _Habitat.w < 1.5 ? half3(1.24,1.06,.74)
                        : _Habitat.w < 2.5 ? half3(1.5,.85,.48) : half3(.79,.97,1.34);
                    half wrap = saturate(.18 + dot(n,lightDir)*.82);
                    half3 H = SafeNormalize(lightDir + v);
                    half polish = pow(saturate(dot(n,H)),wet ? 54. : keratin ? 26. : 14.);
                    half scatter = pow(saturate(dot(v,-lightDir)),3);
                    half film = layer == 7 ? .64 : wet ? .29 : hide ? .12 : .04;
                    half3 bounce = .055 * half3(.68,.78,.91);
                    col.rgb += color * (tint * (wrap * .72 + scatter * film) + bounce);
                    col.rgb += tint * polish * (wet ? .42 : keratin ? .136 : .055) * cavity;
                    col.rgb += rim * tint * saturate(dot(n,lightDir)+.1) * .175;
                }
                #if defined(WF_FACE)
                if(layer==20 || layer==21)
                {
                    float3 keyLight = _Habitat.w>.5 ? _Habitat.xyz : _MainLightPosition.xyz;
                    half fringe = pow(saturate(dot(v,-keyLight)),2.4);
                    col.rgb += color*(rim*.39+fringe*.28)*saturate(i.uv.y*1.48);
                }
                #endif
                return col;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags
            {
                "LightMode" = "DepthOnly"
            }
            ColorMask 0
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_local _ WF_SKIN WF_FACE
            #pragma vertex vert
            #pragma fragment frag
            struct V
            {
                float4 p : SV_POSITION;
                float3 local : TEXCOORD0;
            };
            V vert(A a)
            {
                V o;
                o.local = a.p;
                pose(a);
                o.p = TransformObjectToHClip(a.p);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                dissolve(i.local);
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags
            {
                "LightMode" = "ShadowCaster"
            }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_local _ WF_SKIN WF_FACE
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct V
            {
                float4 p : SV_POSITION;
                float3 local : TEXCOORD0;
            };
            V vert(A a)
            {
                V o;
                o.local = a.p;
                pose(a);
                o.p = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(
                    TransformObjectToWorld(a.p), TransformObjectToWorldNormal(a.n), _LightDirection)));
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                dissolve(i.local);
                return 0;
            }
            ENDHLSL
        }
    }
}
