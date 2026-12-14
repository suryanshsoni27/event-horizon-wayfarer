using UnityEngine;

// Parts share the existing shoulder, jaw and toe rig. Mirrored membranes sit on
// their own hinges so a player can read the attack before the beast commits.
public sealed partial class SurfaceArt
{
    static Vector3 R(float x, float y, float z) => new Vector3(x, y, z);

    static Color Venom(SurfaceEcology.Species s) =>
        s.biome switch
        {
            SurfaceEcology.Biome.Arid => new Color(1, 0.126f, 0.021f, 1),
            SurfaceEcology.Biome.Frozen => new Color(0.12f, 0.82f, 1, 1),
            _ => new Color(0.81f, 0.044f, 0.22f, 1),
        };

    static void CarveHunter(Geometry g, SurfaceEcology.Species s, int part)
    {
        bool spitter = s.role == 1,
            titan = s.role == 2;
        bool glacier = s.biome == SurfaceEcology.Biome.Frozen,
            dune = s.biome == SurfaceEcology.Biome.Arid;
        Color black = new Color(0.006f, 0.008f, 0.016f, 0),
            mouth = new Color(0.082f, 0.006f, 0.019f, 0),
            light = Venom(s),
            bone = glacier ? new Color(0.8f, 0.94f, 1, 0) : new Color(0.82f, 0.69f, 0.45f, 0);
        Color scale = Color.Lerp(black, s.plate, glacier ? 0.38f : 0.19f);
        float brow =
            (
                dune ? 0.36f
                : glacier ? 0.325f
                : 0.273f
            ) * (titan ? 1.14f : 1);
        if (part == 0)
        {
            // Skull, split brow and sensory pits. The recessed black lips keep the
            // teeth readable against snow and form a dark negative space in profile.
            g.Ellipsoid(R(0, -0.106f, 1.30f), R(brow, 0.124f, 0.337f), mouth);
            g.Ellipsoid(R(0, -0.039f, 1.40f), R(brow * 0.97f, 0.128f, 0.240f), scale);
            for (int side = -1; side <= 1; side += 2)
            {
                var socket = R(side * brow * 0.74f, 0.104f, 1.323f);
                var rot = Quaternion.Euler(-9, side * 28, side * 21);
                g.Ellipsoid(socket, R(0.21f, 0.088f, 0.124f), black, 20, 12, rot);
                for (int i = 0; i < 3; i++)
                {
                    var at = socket + rot * R(side * (i - 1) * 0.121f, 0, i == 1 ? 0.115f : 0.092f);
                    float w = i == 1 ? 0.066f : 0.035f;
                    g.Ellipsoid(at, R(w, w * 0.50f, w * 0.52f), light, 14, 8, rot);
                    if (i == 1)
                        g.Ellipsoid(
                            at + rot * R(0, 0, 0.032f),
                            R(0.009f, 0.036f, 0.012f),
                            black,
                            12,
                            7,
                            rot
                        );
                }
                g.Tube(
                    R(0.05f * side, 0.132f, 1.476f),
                    R(1.23f * side * brow, 0.24f, 1.03f),
                    0.067f,
                    0.143f,
                    R(0.04f * side, 0.072f, 0.034f),
                    scale
                );
                g.Horn(
                    socket + R(0, 0.102f, -0.17f),
                    R(side * (brow + 0.38f), 0.6f, 0.56f),
                    0.118f,
                    bone,
                    R(0.08f * side, 0.15f, 0.02f)
                );
                for (int j = 0; j < 7; j++)
                {
                    float t = j / 6f;
                    var tooth = R(
                        side * (0.028f + brow * 0.92f * t),
                        -0.095f,
                        1.61f - 0.25f * t * t
                    );
                    g.Horn(
                        tooth,
                        tooth
                            + R(
                                0.037f * side,
                                -(j == 4 ? 0.345f : 0.132f + 0.058f * (j % 2)),
                                0.056f
                            ),
                        j == 4 ? 0.049f : 0.034f,
                        bone,
                        R(0.018f * side, -0.021f, 0.033f),
                        10,
                        6
                    );
                }
                if (titan)
                {
                    // Long, ridged vanes grow from the scapula in overlapping
                    // rows. The silhouette changes from a low desert rake to
                    // upright glacier sails and a hooked forest crown.
                    for (int row = 0; row < 3; row++)
                    for (int feather = 0; feather < 6; feather++)
                    {
                        float fraction = feather * .2f;
                        float amount = .93f - row * .18f;
                        var anchor = R(
                            side * (.31f + .082f * row),
                            .34f - row * .09f,
                            .34f - .226f * feather
                        );
                        var stem = R(side * (.28f + .42f * fraction), .29f, -.68f);
                        float length = .68f + .34f * Mathf.Sin(fraction * 3.14f + .21f);
                        var reach = R(
                            side
                                * (
                                    dune ? 1.8f
                                    : glacier ? .71f
                                    : 1.36f
                                ),
                            glacier ? 1.66f
                                : dune ? .59f
                                : 1.18f,
                            -.72f - 1.15f * fraction
                        );
                        var end = anchor + reach * (length * amount);
                        var shade = Color.Lerp(scale, s.plate, .13f + .12f * ((feather + row) % 4));
                        var bend = stem * (.26f + fraction * .13f);
                        g.Horn(anchor, end, .184f * amount, shade, bend, glacier ? 5 : 10, 10);
                        var shoulder = Vector3.Lerp(anchor, end, .44f) + bend;
                        g.Horn(
                            shoulder,
                            Vector3.Lerp(anchor, end, .97f),
                            .092f * amount,
                            Color.Lerp(shade, bone, .38f),
                            R(0, .087f, .055f),
                            7,
                            7
                        );
                        for (int n = 0; n < 3; n++)
                        {
                            var flake = shoulder + reach * (.09f * n * amount);
                            g.Horn(
                                flake,
                                flake + R(side * .22f, .14f, -.26f) * amount,
                                .056f,
                                shade,
                                R(0, .036f, .044f),
                                6,
                                4
                            );
                        }
                    }
                    // A second crown breaks the outline of the larger adults.
                    var temple = R(side * brow, 0.17f, 0.84f);
                    var hook =
                        temple + R(side * (glacier ? 0.92f : 0.75f), dune ? 0.17f : 0.97f, 0.09f);
                    g.Tube(temple, hook, 0.185f, 0.102f, R(side * 0.21f, 0.02f, -0.25f), scale);
                    g.Horn(
                        hook,
                        hook + R(-side * 0.47f, glacier ? 0.63f : 0.38f, 0.57f),
                        0.115f,
                        bone,
                        R(side * 0.08f, 0.09f, 0.14f)
                    );
                    for (int q = 0; q < 3; q++)
                    {
                        var root = Vector3.Lerp(temple, hook, 0.29f + q * 0.21f);
                        g.Horn(
                            root,
                            root + R(side * (0.7f - q * 0.1f), 0.35f, -0.6f),
                            0.115f,
                            glacier ? bone : scale,
                            Vector3.up * 0.1f
                        );
                    }
                }
                else if (spitter)
                {
                    // Translucent cheek reservoirs edged with a cage of ribs.
                    var cheek = R(side * 0.43f, -0.09f, 0.71f);
                    var ink = Color.Lerp(mouth, light, 0.67f);
                    g.Ellipsoid(cheek, R(0.29f, 0.23f, 0.33f), ink);
                    for (int q = 0; q < 5; q++)
                    {
                        var line = R(0, 0, q * 0.107f - 0.21f);
                        g.Tube(
                            cheek + line + R(0, 0.19f, 0),
                            cheek + line - R(0, 0.19f, 0),
                            0.059f,
                            0.037f,
                            R(side * 0.30f, 0, 0),
                            scale,
                            9,
                            9
                        );
                    }
                    var stalk = R(side * 0.28f, 0.25f, 0.20f);
                    var bud = stalk + R(side * 0.18f, 0.62f, 0.62f);
                    g.Tube(stalk, bud, 0.083f, 0.031f, R(-side * 0.07f, 0.32f, -0.04f), scale);
                    g.Ellipsoid(bud, R(0.091f, 0.133f, 0.096f), light);
                }
                else if (!glacier)
                {
                    var wrist = R(side * 0.40f, 0.02f, 0.43f);
                    var elbow = R(side * 1.03f, 0.45f, 1.07f);
                    g.Tube(wrist, elbow, 0.178f, 0.103f, R(side * 0.22f, 0.11f, -0.19f), scale);
                    g.Horn(
                        elbow,
                        R(side * 0.57f, -0.42f, 1.87f),
                        0.143f,
                        glacier ? bone : scale,
                        R(side * 0.05f, 0.13f, 0.27f)
                    );
                    g.Horn(
                        elbow,
                        R(side * 0.88f, -0.07f, 1.65f),
                        0.09f,
                        bone,
                        R(-side * 0.18f, -0.19f, 0)
                    );
                }
                // Serrated shoulder spines, with climate-specific length and sweep.
                for (int j = 0; j < 6; j++)
                {
                    float wave = Mathf.Sin(j * 0.49f),
                        z = 0.61f - 0.32f * j;
                    var basePt = R(side * (0.21f + 0.18f * wave), dune ? 0.205f : 0.29f, z);
                    var dir = R(
                        side * (dune ? 0.64f : 0.29f),
                        glacier ? 0.83f : (titan ? 0.68f : 0.40f),
                        dune ? -0.37f : -0.6f
                    );
                    g.Horn(
                        basePt,
                        basePt + dir * (0.71f + wave * 0.49f),
                        0.127f,
                        scale,
                        R(side * 0.039f, 0.125f, 0),
                        glacier ? 5 : 11,
                        9
                    );
                    g.Tube(
                        basePt + dir * 0.13f,
                        basePt + dir * 0.48f,
                        0.035f,
                        0.014f,
                        R(0, 0.103f, 0.078f),
                        light
                    );
                }
            }
        }
        else if (part == 4)
        {
            g.Ellipsoid(R(0, -0.061f, 0.32f), R(brow * 0.94f, 0.097f, 0.327f), scale);
            g.Ellipsoid(R(0, 0, 0.29f), R(brow * 0.74f, 0.045f, 0.3f), mouth);
            for (int j = -4; j <= 4; j++)
            {
                var a = R(j * brow * 0.19f, -0.027f, 0.592f - j * j * 0.0075f);
                g.Horn(
                    a,
                    a + R(j * 0.008f, Mathf.Abs(j) == 3 ? 0.223f : 0.119f, 0.059f),
                    0.031f,
                    bone,
                    Vector3.forward * 0.026f
                );
            }
        }
        else if (part == 7)
        {
            int rays =
                dune ? 4
                : glacier ? 5
                : 7;
            for (int j = 0; j < rays; j++)
            {
                float t = j / (rays - 1f);
                var tip = R(
                    (titan ? 1.31f : 0.88f) * (0.43f + Mathf.Sin(t * 2.34f)),
                    Mathf.Lerp(0.9f, -0.59f, t),
                    -0.42f + 0.54f * t
                );
                if (dune)
                    tip += R(0.25f, 0, 0.77f);
                if (glacier)
                    tip += R(0, 0.37f, 0);
                var root = R(t * 0.055f, 0.19f - 0.34f * t, 0.02f);
                var elbow = R(0.12f, 0.08f - 0.15f * t, 0.09f);
                g.Horn(
                    root,
                    tip,
                    (glacier ? 0.172f : 0.126f) * (spitter ? 1.22f : 1),
                    glacier ? s.plate : scale,
                    elbow,
                    glacier ? 5 : 13,
                    11
                );
                g.Tube(
                    root + Vector3.forward * 0.104f,
                    Vector3.Lerp(root, tip, 0.68f) + Vector3.forward * 0.075f,
                    0.035f,
                    0.007f,
                    elbow,
                    light,
                    9,
                    8
                );
                if (!glacier && !dune)
                {
                    g.Tube(root, tip * 0.74f, 0.12f, 0.063f, R(0.13f, -0.06f, 0), mouth, 12, 9);
                    g.Ellipsoid(
                        tip * 0.74f + Vector3.forward * 0.05f,
                        Vector3.one * 0.041f,
                        light,
                        10,
                        7
                    );
                }
            }
        }
    }

    void AddHinges(CreatureView view)
    {
        for (int i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1 : 1;
            var t = JointMotion.Joint("Threat fan", view.torso, R(side * 0.286f, 0.068f, 0.73f));
            var plate = MeshObject("Sensory spines", t, FaunaMesh(view.species, 7), chitin);
            plate.transform.localScale = R(side, 1, 1);
            if (i == 0)
                view.leftCrest = t;
            else
                view.rightCrest = t;
        }
    }
}
