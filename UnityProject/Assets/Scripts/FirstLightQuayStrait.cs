using UnityEngine;
using UnityEngine.Rendering;
using F = RoverMesh.Finish;

// The strait carries condensers, the surge barrier and the airport link around the old arch.
// Only the two service islands cross the near ferry approach. Positions are surveyed metres.
public sealed partial class FirstLightQuay
{
    Material strait;
    Transform[] shuttles;
    Transform[] causewayPods;
    Transform crown;
    static readonly F Pearl = Coat(213, 209, 184, .46f, .6f),
        DryCopper = Coat(183, 96, 58, .66f, .48f),
        DeepHull = Coat(35, 62, 74, .37f, .34f),
        Cement = Coat(153, 160, 150, .12f, .32f),
        WalkLight = Coat(238, 170, 100, .15f, .56f, 0, 1.64f),
        Aviation = Coat(255, 73, 30, 0, .63f, 0, 3.4f),
        Ion = Coat(91, 212, 230, .25f, .44f, 0, 2.45f);

    static F CurtainWall(int bays, int decks, int tone)
    {
        Color32 color =
            tone == 0 ? new Color32(60, 106, 117, 255)
            : tone == 1 ? new Color32(104, 122, 129, 255)
            : new Color32(87, 126, 128, 255);
        return new F(color, bays, decks, 0, 1);
    }

    Transform StraitMesh(RoverMesh m, string title)
    {
        var node = Render(m, Root, title, strait);
        // The skyline has self-shading in the facade pass. It must not evict near shadows.
        var view = node.GetComponent<MeshRenderer>();
        view.shadowCastingMode = ShadowCastingMode.Off;
        view.lightProbeUsage = LightProbeUsage.Off;
        view.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return node;
    }

    void BuildStrait()
    {
        strait = Own(new Material(Resources.Load<Shader>("FirstLight/TidalArchitecture")));
        var east = new RoverMesh();
        var west = new RoverMesh();
        var outer = new RoverMesh();
        // Keep the bearing through Needle Gate clear. The two forecourts have different
        // plan shapes; one curves into the current, the other terraces around a dry dock.
        void Site(
            RoverMesh m,
            float x,
            float z,
            float r,
            float height,
            int style,
            int seed,
            bool detailed = false
        )
        {
            var lot = Anchor + new Vector2(x, z);
            if (GlassCoast.Find(lot, out var link) && link.Gap < r * 1.42f + 15)
                return;
            Vector3 floor = Waterline(lot);
            float pierHeight = Mathf.Max(floor.y + 2.2f, Native(x, z).y + .45f);
            Vector3 foot = V(x, pierHeight, z);
            Observatory(m, foot, r, height, style, seed, detailed);
        }
        Site(west, -51, 128, 14, 35, 1, 31, true);
        Site(west, -21, 160, 12, 79, 0, 20, true);
        Site(west, 3, 155, 11, 32, 2, 29, true);
        Site(west, -82, 198, 15, 55, 2, 16);
        Site(west, -53, 202, 14, 102, 2, 7);
        Site(west, 5, 201, 12, 63, 1, 9);
        Site(east, 86, 139, 13, 57, 0, 3, true);
        Site(east, 109, 137, 9, 36, 2, 4, true);
        Site(east, 124, 196, 15, 91, 1, 13, true);
        Site(east, 159, 139, 11, 21, 2, 44);
        Site(east, 182, 196, 10, 34, 1, 2);
        Site(east, 190, 152, 16, 64, 2, 6);
        Site(east, 195, 118, 11, 40, 1, 11);
        // Two background arcs of workplaces around the breakwater.
        var rng = new System.Random(45093);
        for (int i = 0; i < 35; i++)
        {
            bool far = i >= 24;
            float a = (-66 + (i % 24) * 5.55f + (far ? 14 : 0)) * Mathf.Deg2Rad;
            float radius = (far ? 374 : 288) + rng.Next(-15, 15);
            float h = rng.Next(27, 102);
            if (a > .12f && a < .51f)
                h *= .32f;
            Site(
                outer,
                Mathf.Sin(a) * radius,
                Mathf.Cos(a) * radius,
                rng.Next(70, 112) * .1f,
                h,
                i % 3,
                i + 46
            );
        }
        for (int i = 0; i < 10; i++)
            Site(
                outer,
                -215 + i * 42,
                -135 - Mathf.Sin(i) * 14,
                10,
                37 + rng.Next(49),
                i % 3,
                i + 89
            );
        // The cantilevered control room links the two wings of the tidal observatory.
        var gantry = new RoverMesh();
        Span(gantry, V(-23, 26, 160), V(3, 26, 155), 5.3f, 3.6f);
        Span(gantry, V(86, 29, 139), V(110, 29, 137), 4.8f, 3.4f);
        // Lower shore buildings carry a public ferry gallery and intake works into
        // the water. The two stepped quays are deliberately different in silhouette.
        Breakwater(west, V(-21, .4f, 114), .09f, 6, 9);
        Breakwater(east, V(206, .4f, 112), -.18f, 5, 16);
        Aqueduct(gantry);
        StraitMesh(west, "West Bank / salt condensers and storm offices");
        StraitMesh(east, "East Bank / air terminal, lantern gallery and skyline");
        StraitMesh(outer, "Outer rim / foundry roofs and marine stacks");
        StraitMesh(gantry, "Tidal Line / cable viaduct and transfer galleries");
        BuildStraitTraffic();
        var station = new RoverMesh();
        // A physical mooring wheel in the cloud layer, visible through gaps in the squall.
        for (int i = 0; i < 64; i++)
        {
            float a = i * Mathf.PI / 32,
                b = (i + 1) * Mathf.PI / 32;
            Vector3 v = V(Mathf.Cos(a), 0, Mathf.Sin(a)),
                w = V(Mathf.Cos(b), 0, Mathf.Sin(b));
            station.Face(v * 72, v * 83, w * 83, w * 72, -U, i % 4 == 0 ? Pearl : DeepHull);
            station.Face(
                v * 83,
                w * 83,
                w * 83 + U * 4,
                v * 83 + U * 4,
                v + w,
                i % 4 == 0 ? DryCopper : Cement
            );
            station.Bar(
                v * 77 - U * .35f,
                w * 77 - U * .35f,
                .56f,
                i % 6 == 0 ? WalkLight : Iron,
                5
            );
            station.Face(
                v * 83 + U * 4,
                w * 83 + U * 4,
                w * 72 + U * 4,
                v * 72 + U * 4,
                U,
                DeepHull
            );
            station.Bar(v * 91 + U * 8, w * 91 + U * 8, .77f, DeepHull, 6);
            station.Bar(v * 59 - U * 5, w * 59 - U * 5, .56f, WalkLight, 5);
            if (i % 8 == 0)
            {
                station.Bar(v * 7, v * 79, 1.15f, Cement, 6);
                station.Bar(U * 18, v * 78, .55f, Iron, 5);
                station.Bar(-U * 19, v * 78, .42f, Iron, 5);
                station.Bar(v * 68 + U * 6, v * 82 + U * 6, 3.09f, DryCopper, 8);
                station.Bar(v * 81 + U * 6, v * 93 + U * 6, 2.21f, DeepHull, 6);
            }
            if (i % 2 == 0)
                station.Bar(v * 71, w * 91 + U * 8, .67f, Cement, 5);
            if (i % 4 == 0)
                station.Bar(v * 72 - U * 3, v * 85 - U * 3, 1.4f, Pearl, 6);
        }
        station.Bar(-U * 12, U * 19, 7, DeepHull, 12);
        station.Bar(-U * 8, -U * 6, 9, Ion, 12);
        station.Bar(-U * 24, U * 42, 1.3f, Brass, 10);
        crown = StraitMesh(station, "Pelagos / high anchorage wheel");
        crown.localPosition = V(140, 163, 513);
    }

    void Breakwater(RoverMesh m, Vector3 centre, float angle, int count, int seed)
    {
        var random = new System.Random(seed);
        Vector3 from = Vector3.zero;
        for (int i = 0; i < count; i++)
        {
            float a = (i - count * .5f) * .186f + angle;
            var radial = V(Mathf.Sin(a), 0, -Mathf.Cos(a));
            var side = V(Mathf.Cos(a), 0, Mathf.Sin(a));
            var face = centre + radial * 54 + Z * 45;
            var q = Quaternion.LookRotation(radial, U);
            float tide = Waterline(Anchor + new Vector2(face.x, face.z)).y;
            face.y = tide + 3.75f;
            m.Box(face - radial * 18 - U * 3, V(10.99f, 7.91f, 36), DeepHull, q);
            for (int bay = -2; bay <= 2; bay++)
            {
                var column = face + side * bay * 2.12f + radial * 2;
                m.Bar(column - U * 6, column + U * .93f, .32f, Cement, 7);
                m.Bar(column - U * 2.7f, column - U * 2.07f, .41f, DryCopper, 7);
                m.Bar(column - U * .67f, column + U * .33f, .38f, Iron, 7);
                m.Bar(column + U * .39f, column + U * .58f, .36f, WalkLight, 7);
                m.Bar(column - U * 2, column - radial * 2 + U * .81f, .17f, Cement, 5);
                if (bay < 2)
                    m.Bar(column - U * 2, column + side * 2.12f + U * .9f, .114f, DryCopper, 5);
            }
            m.Box(face + radial * 1.5f - U * .23f, V(10.9f, .17f, 1.52f), Iron, q);
            m.Box(face - radial * 17 + U * 1.26f, V(11, .55f, 39), Cement, q);
            m.Bar(face - side * 5 + U, face + side * 5 + U, .106f, DryCopper, 5);
            float h = random.Next(4, 9);
            Vector3 floor = face - radial * (4 + random.Next(4)) + U * 1.55f;
            m.Box(
                floor + U * .72f * h - radial * 6,
                V(9.78f, h * 1.44f, 12),
                i % 2 == 0 ? Pearl : Cement,
                q
            );
            for (int k = 0; k < 2; k++)
            {
                Vector3 lintel = floor + U * (h * (.435f + k * .56f));
                m.Box(lintel + radial * .42f, V(10, .46f, 1.84f), k == 0 ? DryCopper : DeepHull, q);
                var left = lintel - side * 4.84f + radial * .12f;
                m.Face(
                    left - U * 2,
                    left + side * 9.68f - U * 2,
                    left + side * 9.68f,
                    left,
                    radial,
                    CurtainWall(8, 1, i % 3)
                );
                for (int j = -1; j <= 1; j++)
                    m.Bar(
                        lintel + side * 4.65f * j + radial * .69f,
                        floor + side * 4.65f * j + radial * 1.46f,
                        .23f,
                        Cement,
                        5
                    );
            }
            m.Box(floor + U * 1.44f * h - radial * 6, V(10.6f, .35f, 13), DeepHull, q);
            for (int j = 0; j < 3; j++)
            {
                var pump = floor + U * 1.44f * h + side * 2.1f * (j - 1) - radial * 2;
                m.Bar(pump, pump + U * (j == 2 ? 2.39f : 1), .89f, DryCopper, 8);
                m.Bar(pump + U * .68f, pump + U * .9f, .97f, Pearl, 8);
                m.Bar(pump + U * .97f, pump + U * 1.24f, .56f, Iron, 8);
            }
            if (i > 0)
            {
                m.Bar(from + U * 2, face + U * 2, .084f, Iron, 5);
                m.Bar(from + U * 2.76f, face + U * 2.76f, .068f, WalkLight, 5);
            }
            m.Bar(face - U * 4, face + U * 4, .26f, Iron, 7);
            m.Bar(face + U * 4, face + U * 4.6f, .27f, WalkLight, 7);
            from = face;
        }
    }

    static void Span(RoverMesh m, Vector3 a, Vector3 b, float width, float height)
    {
        var d = b - a;
        var q = Quaternion.LookRotation(d, U);
        m.Box((a + b) * .5f, V(width, height, d.magnitude), DeepHull, q);
        for (int i = -1; i <= 1; i += 2)
        {
            m.Box(
                (a + b) * .5f + U * i * height * .5f,
                V(width + .4f, .32f, d.magnitude),
                Pearl,
                q
            );
            var offset = q * X * i * (width * .5f + .09f);
            m.Bar(a + offset, b + offset, .062f, WalkLight, 4);
            for (int j = 0; j < 8; j++)
            {
                var at = a + d * (j / 8f) + offset;
                var u = U * ((j % 2 == 0 ? 1 : -1) * height * .5f);
                m.Bar(at + u, at + d / 8 - u, .116f, Cement, 5);
            }
        }
    }

    // Superelliptical, twisted and stepped envelopes. Each continuous ribbon has an integer
    // number of real window bays. Setbacks are capped in metal and have their own balustrades.
    static void Observatory(
        RoverMesh m,
        Vector3 foot,
        float r,
        float h,
        int style,
        int seed,
        bool detailed
    )
    {
        int sides = detailed ? 16 : 8;
        int tiers = detailed ? Mathf.Clamp(Mathf.RoundToInt(h / 12), 3, 7) : 3;
        float sign = seed % 2 == 0 ? 1 : -1;
        var shell = style == 2 ? Cement : Pearl;
        var accent = style == 1 ? DryCopper : DeepHull;
        Vector3 Axis(float t)
        {
            float k =
                style == 0 ? t * t * .41f
                : style == 1 ? -.19f * t
                : Mathf.Floor(t * 3) * .072f;
            return foot + U * h * t + X * r * k * sign;
        }
        Vector3 Radial(int j, float t)
        {
            float a = j * Mathf.PI * 2 / sides + seed * .543f + (style == 1 ? t * .65f : 0);
            float x = Mathf.Cos(a),
                z = Mathf.Sin(a);
            float e =
                style == 2 ? .46f
                : style == 0 ? .73f
                : 1;
            return V(
                Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), e),
                0,
                Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), e) * (style == 0 ? .71f : .85f)
            );
        }
        float Width(float t) =>
            style == 0 ? 1 - .48f * t + .11f * Mathf.Sin(t * 5)
            : style == 2 ? 1 - .116f * Mathf.Floor(3 * t)
            : .87f - .16f * t + .13f * Mathf.Sin(t * 8);
        Vector3 Pt(int j, float t, float scale = 1) =>
            Axis(t) + Radial(j, t) * (r * scale * Width(t));
        for (int j = 0; j < sides; j++)
        {
            var v = Radial(j, 0);
            var w = Radial(j + 1, 0);
            var x = foot + r * 1.20f * v;
            var y = foot + r * 1.20f * w;
            m.Face(x - U * 21, y - U * 21, y, x, v + w, DeepHull);
            m.Face(x, y, Pt(j + 1, 0), Pt(j, 0), U, Cement);
            if (detailed)
            {
                m.Bar(x - U * .28f, y - U * .28f, .23f, Cement, 5);
                m.Bar(x - U * .9f, y - U * .9f, .094f, j % 3 == 0 ? WalkLight : DryCopper, 4);
                if (j % 2 == 0)
                    m.Bar(x - U * 8, x + U * .83f, .66f, Iron, 6);
            }
        }
        for (int k = 0; k < tiers; k++)
        {
            float a = k / (float)tiers,
                b = (k + 1) / (float)tiers;
            float cap = detailed ? .77f : 1.40f;
            float hi = b - cap / h;
            for (int j = 0; j < sides; j++)
            {
                var front = Radial(j, a) + Radial(j + 1, a);
                var p = Pt(j, a);
                var q = Pt(j + 1, a);
                var x = Pt(j, hi);
                var y = Pt(j + 1, hi);
                var finish = CurtainWall(
                    Mathf.Clamp(Mathf.RoundToInt((p - q).magnitude / 2.43f), 1, 9),
                    Mathf.Clamp(Mathf.RoundToInt(h / tiers / 3.29f), 1, 11),
                    (seed + style) % 3
                );
                m.Face(p, q, y, x, front, j % 8 == 6 ? accent : finish);
                float lip = 1 + (style == 1 ? .13f : .06f);
                var x0 = Pt(j, hi, lip);
                var x1 = Pt(j + 1, hi, lip);
                var z0 = Pt(j, b, lip);
                var z1 = Pt(j + 1, b, lip);
                m.Face(x, y, x1, x0, -U, DeepHull);
                m.Face(x0, x1, z1, z0, front, k == 0 ? accent : shell);
                m.Face(z0, z1, Pt(j + 1, b, .989f), Pt(j, b, .989f), U, Cement);
                if (detailed)
                {
                    if ((k == 0 || k == tiers - 1 || style == 1) && j % 4 != 3)
                        m.Bar(x0 - U * .11f, x1 - U * .11f, .056f, WalkLight, 4);
                    if (j % 2 == 0 || style == 0)
                    {
                        var start = Pt(j, a, lip);
                        m.Bar(start, z0, style == 0 ? .28f : .16f, j % 4 == 0 ? shell : accent, 5);
                        if (style == 2 && j % 4 == 0)
                            m.Bar(start, Pt(j + 1, b, lip), .135f, Pearl, 4);
                    }
                }
                if (k == tiers - 1)
                {
                    var center = Axis(1);
                    m.Face(
                        z0,
                        z1,
                        Vector3.Lerp(z1, center, .999f),
                        Vector3.Lerp(z0, center, .999f),
                        U,
                        DeepHull
                    );
                    if (detailed && j % 4 == 0)
                        m.Bar(z0, z0 + U * (style == 0 ? 5.7f : 1.4f), .15f, shell, 6);
                }
            }
        }
        var roof = Axis(1);
        m.Bar(roof, roof + U * 1.7f, r * .36f, DeepHull, 8);
        m.Bar(roof + U * 1.65f, roof + U * 2, r * .39f, Pearl, 8);
        float mast = 4 + seed % 11;
        m.Bar(roof + U * 1.8f, roof + U * mast, .24f, Iron, 5);
        m.Bar(roof + U * mast, roof + U * (mast + .68f), .30f, Aviation, 6);
        if (detailed)
        {
            for (int i = 0; i < 3; i++)
            {
                var pad = roof + Z * (i - 1) * r * .23f + X * (r * .26f);
                m.Bar(pad, pad + U * 3, r * .1f, Iron, 10);
                m.Bar(pad + U * 3, pad + U * 3.4f, r * .11f, Cement, 10);
            }
        }
    }
}
