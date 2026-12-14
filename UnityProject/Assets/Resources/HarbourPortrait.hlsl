#ifndef WAYFARER_HARBOUR_PORTRAIT
#define WAYFARER_HARBOUR_PORTRAIT

// All masks are evaluated in rest space, so blink and speech deformation never
// leaves the markings behind. The pattern's fourth component is an existing role id.
float BellFall(float2 v)
{
    return exp2(-1.442695 * dot(v, v));
}

float GrainHash(float2 cell)
{
    float3 h = frac(cell.xyx * float3(.1031, .1030, .0973));
    h += dot(h, h.yzx + 33.33);
    return frac((h.x + h.y) * h.z);
}

float FaceNoise(float2 p)
{
    float2 t = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    float a = lerp(GrainHash(t), GrainHash(t + float2(1, 0)), f.x);
    float b = lerp(GrainHash(t + float2(0, 1)), GrainHash(t + 1), f.x);
    return lerp(a, b, f.y);
}

half3 Iris(float2 uv, half3 normal, half3 view, half3 dye)
{
    // Vertex UV is relative to the corneal pole in units of one iris radius.
    float2 p = uv;
    float r = length(p);
    float edgeWidth = min(.14, max(fwidth(r), .014));
    float a = atan2(p.y, p.x);
    float fibre = .5 + .27 * sin(a * 51 + 3 * sin(a * 17 + r)) +
                  .22 * sin(a * 86 - r * 3 + .63 * sin(a * 27));
    float edge = smoothstep(.78, 1, r);
    half3 iris =
        lerp(dye * (.65 + .73 * fibre) + half3(.035, .017, .003) * (1 - edge), dye * .23, edge);
    iris = lerp(half3(.003, .005, .008), iris, smoothstep(.35 - edgeWidth, .40 + edgeWidth, r));
    half3 whites = lerp(half3(.393, .358, .298), half3(.202, .166, .146), smoothstep(1.3, 2.7, r));
    half3 base = lerp(iris, whites, smoothstep(.99 - edgeWidth, 1 + edgeWidth, r));
    float3 side = cross(float3(0, 1, 0), view);
    if (dot(side, side) < .08)
        side = cross(float3(0, 0, 1), view);
    side = normalize(side);
    float3 rise = normalize(cross(view, side));
    float3 h = normalize(view + .21 * side + .27 * rise);
    float k = saturate(dot(normal, h));
    float catchlight = BellFall((p - float2(.36, .28)) / float2(.133, .095));
    float pin = max(pow(k, 400), catchlight * .69);
    float soft = pow(k, 40);
    return base * (.90 + .20 * _LanternPortrait) +
           (half3(.99, .93, .77) * pin * .72 + half3(.115, .158, .198) * soft * .5);
}

float BrowFibre(float3 q, float female, float maturity)
{
    float u = (abs(q.x) - .012) * 20.85;
    float lean = q.x < 0 ? -.0014 : .0007;
    float apex = .0155 + (.0048 + female * .0020) * sin(3.1 * u - .18) + lean - .0044 * u * u * u;
    float v = q.y - apex;
    float plane = 1 - smoothstep(.002, .015, q.z);
    float width = lerp(.0031, .0027, female) * (1 - smoothstep(.53, 1.075, u));
    float px = clamp(fwidth(v), .00032, .0028);
    float strokes = .5 + .32 * sin((u - v * (7 + 4 * u)) * 253 + sin(u * 66)) +
                    .18 * sin((u - v * 6) * 420 + sin(u * 53));
    strokes = lerp(.49, strokes, 1 - smoothstep(.003, .014, fwidth(u)));
    width += (strokes - .5) * .00094;
    float ends = smoothstep(-.03, .10, u) * (1 - smoothstep(.91, 1.05, u));
    return (1 - smoothstep(width - px, width + px, abs(v))) * ends * (.78 + .22 * strokes) * plane;
}

// Realistic contrast under both the clinic skylight and cool evening lamps.
void Dermis(Fragment i, half3 view, inout half3 n, inout half3 color, inout half gloss)
{
    half3 tint = color;
    color *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
    half3 t = normalize(i.tangent.xyz), b = cross(n, t) * i.tangent.w;
    half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), .39h);
    float3 q = i.pattern.xyz * float3(1, 1, -1) * _EyePlane.w - _EyePlane.xyz;
    float female = step(_EyePlane.w, 1.80);
    float x = abs(q.x);
    float face = smoothstep(-.205, -.154, q.y) * (1 - smoothstep(.037, .108, q.z));
    float age = _Features.y;
    float pores = .5;
    float dist = distance(_WorldSpaceCameraPos, i.world);
    float detail = saturate((7 - dist) * .24);
    [branch] if (face > .01 && detail > .01)
    {
        float2 porePoint = i.uv * 2150 + _Features.z * 81;
        float d = 1 - smoothstep(.49, 1.6, max(fwidth(porePoint.x), fwidth(porePoint.y)));
        pores = FaceNoise(porePoint);
        float salt = FaceNoise(porePoint * .35);
        float freckles = smoothstep(.73, .86, salt) *
                         BellFall((float2(x, q.y) - float2(.037, -.028)) / float2(.036, .014));
        color *= 1 + detail * (d * (pores - .5) * .25 - freckles * _Features.w * .54);
        normalTS.xy += (float2(pores, salt) - .5) * (d * .118 * detail);
        float vein = sin(2010 * q.y + sin(71 * x) + sin(q.x * 105));
        float wrinkles = BellFall(float2((x - .049) / .015, (q.y + .008) / .008)) * vein;
        wrinkles += .69 * BellFall(float2((x - .014) / .035, (q.y - .041) / .014)) * vein;
        color *= 1 + wrinkles * (.018 + .079 * age) * d;
    }
    n = normalize(t * normalTS.x + b * normalTS.y + n * normalTS.z);
    gloss = .31h;
    [branch] if (face <= .01) return;
    float cheek = BellFall((float2(x, q.y) - float2(.044, -.030)) / float2(.021, .019));
    float nose = BellFall(float2(q.x / .016, (q.y + .037) / .013));
    float bag = BellFall(float2((x - .035) / .019, (q.y + .010) / .006));
    float lids = BellFall(float2((x - .034) / .018, (q.y - .005) / .005));
    float underBrow = BellFall(float2((x - .035) / .027, (q.y - .008) / .011));
    float philtrum = lerp(-.0766, -.0716, female);
    float lip = BellFall(float2(x / .025, (q.y - philtrum) / .009));
    float rim = BellFall(float2(q.x / .016, (q.y - philtrum + .005) / .003));
    // The inherited palette has studio AO painted into the eye sockets and the
    // neck. Reconstruct a low-frequency base from the albedo, preserving local
    // lip and nostril contrast. Lighting and actual folds then supply occlusion.
    float socket = BellFall((float2(x, q.y) - float2(.028, .001)) / float2(.035, .021));
    socket = max(socket, .82 * BellFall(float2(x / .017, (q.y + .010) / .021)));
    float throat = (1 - smoothstep(-.112, -.086, q.y)) * (1 - smoothstep(.041, .091, q.z));
    half3 complexion = _Features.x > .5
                           ? (_Features.y > .73 ? half3(.32, .133, .081) : half3(.46, .215, .119))
                           : half3(.362, .163, .086);
    float relief = saturate(socket * 1.18 + .79 * throat);
    float chroma = saturate((.23 - color.r) * 4.3);
    half3 skin = lerp(color, complexion * tint, saturate(relief * (.23 + .54 * chroma)));
    float underEye = BellFall(float2((x - .035) / .016, (q.y + .005) / .0037));
    skin *= 1 - .091 * underEye;
    skin += .025 * socket * half3(1, .75, .68);
    skin *= half3(1.01, .995, .96);
    skin *= 1 + cheek * half3(.06, -.09, -.11) + nose * half3(-.032, .012, .024);
    skin += tint * nose * half3(.027, .015, .012);
    skin *= 1 - bag * age * .135;
    skin *= 1 - lip * half3(.06, .22, .175);
    // Ease the deep, painted socket occlusion already present in the inherited albedo.
    skin += tint * underBrow * half3(.027, .014, .008);
    // The tear meniscus and lashes are registered to the real upper/lower
    // eyelid loops. They close and travel with each blink in material space.
    float across = saturate((x - .018) / .034);
    float lashArc = -.0027 + .0048 * across + .0031 * sin(3.14159 * across);
    float waterArc = -.0039 + .0012 * across - .0045 * sin(3.14159 * across);
    float margin = smoothstep(.018, .023, x) * (1 - smoothstep(.048, .055, x));
    float aa = clamp(fwidth(q.y), .00021, .0024);
    float fringe = (1 - smoothstep(.00062, .0012 + aa, abs(q.y - lashArc))) * margin;
    float stroke = .70 + .28 * sin(64 * x * 135 - q.y * 2345) * (1 - smoothstep(.0004, .0014, aa));
    skin = lerp(skin, half3(.043, .021, .015), fringe * stroke * .72);
    float water = (1 - smoothstep(.0002, .00065 + aa, abs(q.y - waterArc))) * margin;
    skin += water * half3(.060, .034, .021);
    gloss += water * .31;
    float brow = BrowFibre(q, female, age);
    skin = lerp(skin, half3(.033, .020, .016) * (1 + age * .39), brow);
    gloss += nose * .089 + rim * .16 + lids * .035 - .102 * brow;
    if (_Mode < -.5)
    {
        float down = -q.y;
        float moustache = smoothstep(.045, .057, down - .21 * x) *
                          (1 - smoothstep(.061, .070, down - .24 * x)) *
                          (1 - smoothstep(.024, .038, x));
        float cheeks = smoothstep(.070, .088, down + .54 * x) * smoothstep(.019, .036, x);
        float chin = smoothstep(.081, .096, down);
        float whisker = max(max(moustache, cheeks), chin) * (1 - smoothstep(.002, .044, q.z)) *
                        (1 - smoothstep(.110, .141, down));
        float2 strands = float2(q.x + .28 * q.y + q.z * .38, q.y) * float2(1100, 358);
        float sheen = FaceNoise(strands);
        float cut = lerp(.12, 2 * sheen - 1, 1 - smoothstep(.45, 2.1, fwidth(strands.x)));
        float stubble = .51 + .27 * cut + .22 * pores;
        float grey = smoothstep(.030, .069, x) * (.14 + .24 * age);
        half3 curls = lerp(half3(.016, .010, .008), half3(.162, .135, .112), grey * stubble);
        skin = lerp(skin, curls, saturate(whisker * (.48 + .45 * stubble)));
        gloss -= .084 * whisker;
    }
    if (i.uv.y < .42 && i.uv.x < .19 && abs(q.y - philtrum) < .021 && x < .034)
        skin *= half3(.42, .29, .29);
    // A rolled lining continues inside the open neck. Keep the same canvas
    // colour on both sides of the underlying garment's jagged material split.
    color = lerp(color, skin, face);
    if (_Mode < -.5 && x < .135 && q.y < -.137)
    {
        float interior = 1 - smoothstep(-.167, -.139, q.y);
        color = lerp(color, half3(.009, .034, .036), interior);
    }
}
#endif
