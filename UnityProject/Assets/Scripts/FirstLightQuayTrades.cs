using System.Collections.Generic;
using UnityEngine;
using F = RoverMesh.Finish;

// The port's old commercial quarter was built on the contour between the homes and the landing berth.
public sealed partial class FirstLightQuay
{
    static readonly F PortBrick = Coat(164, 92, 65, 0, .31f, 2),
        OchreBrick = Coat(188, 141, 83, 0, .29f, 2),
        HarbourStone = Coat(164, 154, 130, .015f, .35f, 9),
        OldLime = Coat(202, 196, 169, .01f, .32f, 4),
        GlazedTile = Coat(76, 124, 116, .09f, .66f, 7),
        Patina = Coat(79, 133, 119, .43f, .45f, 6),
        DarkCopper = Coat(107, 91, 66, .56f, .48f, 6),
        PaintedIron = Coat(44, 68, 65, .48f, .46f, 6),
        Weatherboard = Coat(114, 126, 108, .03f, .35f, 1),
        HarborGlass = Coat(61, 83, 84, .16f, .77f, 8),
        LampGlass = Coat(220, 165, 99, .05f, .52f, 8, .54f),
        CreamCanvas = Coat(221, 201, 162, 0, .24f, 3),
        RustCanvas = Coat(151, 74, 51, 0, .24f, 3),
        KelpCanvas = Coat(65, 101, 91, 0, .25f, 3);
    Material tradeMaterial;

    struct WharfRamp
    {
        public Vector3 start,
            end,
            side;
        public float width;
    }

    readonly List<WharfRamp> tradeRamps = new List<WharfRamp>(5);
    readonly List<Bounds> marketFloors = new List<Bounds>(16);

    // Positive depth faces the street. Building depth is measured behind the front threshold.
    readonly struct Front
    {
        public readonly Vector3 foot,
            face,
            across;
        public readonly Quaternion turn;

        public Front(Vector3 origin, Vector3 facing)
        {
            foot = origin;
            face = facing.normalized;
            turn = Quaternion.LookRotation(face, Vector3.up);
            across = turn * Vector3.right;
        }

        public Vector3 At(float x, float y, float z) =>
            foot + across * x + Vector3.up * y + face * z;

        public void Box(
            RoverMesh m,
            float x,
            float y,
            float z,
            float w,
            float h,
            float d,
            F finish
        ) => m.Box(At(x, y, z), V(w, h, d), finish, turn);

        public void Beam(RoverMesh m, Vector3 a, Vector3 b, float w, float h, F finish)
        {
            var direction = (b - a).normalized;
            var guide = Mathf.Abs(Vector3.Dot(direction, U)) > .94f ? face : U;
            m.Box(
                (a + b) * .5f,
                V(w, h, (b - a).magnitude),
                finish,
                Quaternion.LookRotation(direction, guide)
            );
        }
    }

    static bool DistrictReservation(Vector2 c, float margin)
    {
        float p = margin + 2;
        bool Area(float x, float z, float w, float d) =>
            Mathf.Abs(c.x - x) < w * .5f + p && Mathf.Abs(c.y - z) < d * .5f + p;
        return Area(-37.5f, 138, 34, 17)
            || Area(-29.5f, 103.9f, 42, 15)
            || Area(-14, 135.6f, 11, 13)
            || Area(-45, 171, 27, 25)
            || Area(-74, 190, 19, 25)
            || Area(39, 142, 26, 25);
    }

    void SurfaceDeck(Vector3 center, Vector3 size)
    {
        marketFloors.Add(new Bounds(center, size));
    }

    bool TradeFloor(Vector3 p, out float height)
    {
        bool found = false;
        height = -10000;
        foreach (var slab in marketFloors)
        {
            var edge = slab.extents;
            var center = slab.center;
            float top = slab.max.y;
            if (
                Mathf.Abs(p.x - center.x) > edge.x
                || Mathf.Abs(p.z - center.z) > edge.z
                || p.y < top - .80f
                || p.y > top + 3.8f
            )
                continue;
            height = Mathf.Max(height, top);
            found = true;
        }
        foreach (var ramp in tradeRamps)
        {
            var d = ramp.end - ramp.start;
            var horizontal = Vector3.ProjectOnPlane(d, U);
            float t = Vector3.Dot(p - ramp.start, horizontal) / horizontal.sqrMagnitude;
            if (
                t < 0
                || t > 1
                || Mathf.Abs(Vector3.Dot(p - ramp.start, ramp.side)) > ramp.width * .5f
            )
                continue;
            float level = Mathf.Lerp(ramp.start.y, ramp.end.y, t);
            if (Mathf.Abs(p.y - level) > 2.9f)
                continue;
            height = Mathf.Max(level, height);
            found = true;
        }
        return found;
    }

    void FrontBounds(
        Front f,
        float x,
        float y,
        float z,
        float w,
        float h,
        float d,
        bool floor = false
    )
    {
        var size = V(
            Mathf.Abs(f.across.x) * w + Mathf.Abs(f.face.x) * d,
            h,
            Mathf.Abs(f.across.z) * w + Mathf.Abs(f.face.z) * d
        );
        if (floor)
            SurfaceDeck(f.At(x, y, z), size);
        else
            Block(f.At(x, y, z), size);
    }

    Front RoadFront(float chartX, float chartZ, Vector3 facing, float width, float depth)
    {
        var here = Native(chartX - Anchor.x, chartZ - Anchor.y);
        var front = new Front(here, facing);
        float level = here.y;
        for (int side = -1; side <= 1; side += 2)
        for (int back = 0; back < 2; back++)
        {
            var p = front.At(side * width * .5f, 0, -back * depth);
            level = Mathf.Max(level, Native(p.x, p.z).y);
        }
        here.y = level + .13f;
        return new Front(here, facing);
    }

    void BuildTradeDistrict()
    {
        tradeMaterial = Own(new Material(Resources.Load<Shader>("FirstLight/TradeDistrict")));
        tradeMaterial.SetTexture(
            "_Pigment",
            Resources.Load<Texture2D>("FirstLight/SaltglassMaterials")
        );
        tradeMaterial.SetTexture(
            "_Grain",
            Resources.Load<Texture2D>("FirstLight/SaltglassSurface")
        );
        tradeMaterial.SetTexture(
            "_Prints",
            Resources.Load<Texture2D>("FirstLight/QuayTradePrints")
        );
        tradeMaterial.SetTexture("_Aggregate", Resources.Load<Texture2D>("Surfaces/rock_diff"));
        BuildQuayMarket();
        var sailors = RoadFront(-43.1f, 132.1f, -Z, 13.8f, 7.10f);
        var kilns = RoadFront(-27.6f, 131.1f, -Z, 15.4f, 8.0f);
        var yard = RoadFront(-36.1f, 110.8f, Z, 21.2f, 8.3f);
        var office = RoadFront(-18.55f, 109.1f, Z, 10.2f, 7.1f);
        workStart[2] = yard.At(-1.57f, .050f, -1.93f);
        workEnd[2] = yard.At(1.81f, .050f, -2.87f);
        workStart[3] = kilns.At(-5.71f, .050f, 1.04f);
        workEnd[3] = kilns.At(-1.75f, .050f, 1.04f);
        StaffMarket();
        Shop(sailors, 13.8f, 7.1f, 2, 4, OchreBrick, KelpCanvas);
        Shop(kilns, 15.4f, 8, 3, 3, PortBrick, RustCanvas);
        Shop(office, 10.2f, 7.1f, 2, 5, GlazedTile, RustCanvas);
        BuildSlipWorks(yard);
        BuildTideClock(RoadFront(-12.7f, 130.6f, -Z, 8.5f, 7.9f));
        BuildDockyard();
        RoadSidewalk(-1, -49, -11);
        RoadSidewalk(1, -51, -7);
        var street = new RoverMesh();
        foreach (var x in new[] { -46.2f, -30f, -14.8f })
        {
            float z = RoadCenter(x) - RoadWidth(x) - 2.3f;
            var at = Native(x - Anchor.x, z - Anchor.y);
            StreetLamp(street, new Front(at, Z));
        }
        Render(street, Root, "Harbour Road / spun lanterns and utility standpipes", tradeMaterial);
    }

    readonly DawnportCrowd.Rig[] tradeCrew = new DawnportCrowd.Rig[4];
    readonly Vector3[] workStart =
    {
        new Vector3(32.22f, .16f, 14.62f),
        new Vector3(5.08f, .05f, 34.82f),
        Vector3.zero,
        Vector3.zero,
    };
    readonly Vector3[] workEnd =
    {
        new Vector3(34.13f, .16f, 20.52f),
        new Vector3(10.61f, .05f, 35.69f),
        Vector3.zero,
        Vector3.zero,
    };
    Camera tradeCamera;

    void StaffMarket()
    {
        var library = PerformanceLibrary.Current;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var eyes = Own(new Material(lit));
        eyes.SetTexture("_BaseMap", library.eyes);
        var hair = Own(new Material(lit));
        hair.SetTexture("_BaseMap", library.hairColor);
        hair.SetColor("_BaseColor", new Color(.17f, .12f, .08f));
        var trousers = Own(
            ProductionMaterials.Create(new Color(.13f, .17f, .16f), .035f, .32f, fabric: true)
        );
        int[] identities = { 20, 16, 27, 28 };
        string[] jobs =
        {
            "Net loft / rigging porter",
            "Fish Exchange / landings surveyor",
            "Slip Four / duty fitter",
            "Keel and Kiln / potter",
        };
        Color[] uniforms =
        {
            new Color(.47f, .24f, .14f),
            new Color(.12f, .36f, .32f),
            new Color(.25f, .30f, .34f),
            new Color(.53f, .39f, .20f),
        };
        for (int i = 0; i < tradeCrew.Length; i++)
        {
            int id = identities[i];
            bool female = DawnportWorkwear.Female(id);
            var face = Own(new Material(lit));
            face.SetTexture("_BaseMap", female ? library.skinFemaleDeep : library.skinMale);
            face.SetTexture("_BumpMap", female ? library.normalFemale : library.normalMale);
            face.EnableKeyword("_NORMALMAP");
            var uniform = Own(ProductionMaterials.Create(uniforms[i], .04f, .31f, fabric: true));
            var person = tradeCrew[i] = new DawnportCrowd.Rig(
                Root,
                id,
                uniform,
                face,
                trousers,
                eyes,
                hair,
                trousers: trousers
            );
            person.Root.name = jobs[i];
            person.Root.localPosition = workStart[i];
            person.Root.localRotation = Quaternion.LookRotation(workEnd[i] - workStart[i]);
        }
        tradeCamera = Camera.main;
    }

    void WorkMarket(float dt)
    {
        if (tradeCamera == null)
            tradeCamera = Camera.main;
        if (tradeCamera == null)
            return;
        var eye = tradeCamera.transform;
        for (int i = 0; i < tradeCrew.Length; i++)
        {
            var person = tradeCrew[i];
            if (person == null)
                continue;
            float t = Mathf.Repeat(clock + i * 7.6f, 26f);
            var start = workStart[i];
            var end = workEnd[i];
            float ramp =
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2, 9, t))
                - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(15, 22, t));
            var at = Vector3.Lerp(start, end, ramp);
            bool moving = t > 2 && t < 9 || t > 15 && t < 22;
            var direction =
                moving ? (end - start).normalized * (t < 9 ? 1 : -1)
                : i == 0 ? X
                : i == 2 ? -Z
                : Z;
            var sight = World(at) - eye.position;
            float range = Vector3.Dot(sight, eye.forward) < -2 ? 160 : sight.magnitude;
            float cycle = moving ? Mathf.InverseLerp(t < 9 ? 2 : 15, t < 9 ? 9 : 22, t) : 0;
            float pace = moving ? 6 * cycle * (1 - cycle) * (end - start).magnitude / 7 : 0;
            person.Render(
                at,
                new Vector2(direction.x, direction.z),
                pace,
                clock * .80f + i * .39f,
                false,
                dt,
                range
            );
        }
    }

    Vector3 KerbPoint(float x, int side, float t, float lift = 0)
    {
        float edge = RoadWidth(x) + RoadShoulder * .89f;
        float z = RoadCenter(x) + side * (edge + t * 2.68f);
        var inner = Local(planet.body.P + SurveyPoint(planet, x, RoadCenter(x) + side * edge));
        var ground = Native(x - Anchor.x, z - Anchor.y);
        return V(ground.x, Mathf.Lerp(inner.y, ground.y, t) + .095f + lift, ground.z);
    }

    bool TradeStreetSurface(Vector3 world, out Vector3 road, out Vector3 normal)
    {
        road = world;
        normal = Root.up;
        var p = Local(world);
        if (p.x < 28 || p.x > 77 || p.z > -15 || p.z < -58)
            return false;
        var chart = DawnportLayout.Coordinates(planet, world - planet.body.P);
        float lateral = chart.y - RoadCenter(chart.x);
        int side = lateral < 0 ? -1 : 1;
        if (chart.x < (side < 0 ? -49 : -51) || chart.x > (side < 0 ? -11 : -7))
            return false;
        float edge = RoadWidth(chart.x) + RoadShoulder * .89f;
        float t = (Mathf.Abs(lateral) - edge) / 2.68f;
        if (t < 0 || t > 2.73f)
            return false;
        if (t > 1)
        {
            var floor = Native(chart.x - Anchor.x, chart.y - Anchor.y);
            p.y = floor.y + .095f * Mathf.Clamp01(2 - t);
        }
        else
        {
            float x = Mathf.Floor(chart.x),
                u = chart.x - x;
            p.y = Mathf.Lerp(KerbPoint(x, side, t).y, KerbPoint(x + 1, side, t).y, u);
        }
        road = World(p);
        return true;
    }

    void RoadSidewalk(int side, int start, int end)
    {
        var pavement = new RoverMesh();
        Vector3 Walk(float x, float t, float lift = 0) => KerbPoint(x, side, t, lift);
        for (float x = start; x < end; x++)
        {
            var a = Walk(x, 0);
            var b = Walk(x + 1, 0);
            var c = Walk(x + 1, 1);
            var d = Walk(x, 1);
            pavement.Face(a, b, c, d, U, HarbourStone);
            pavement.Face(a - U * .16f, b - U * .16f, b, a, -Z * side, HarbourStone);
            if (((int)x & 1) != 0)
                continue;
            var lo = Walk(x, .96f, .012f);
            var hi = Walk(x + 1.95f, .96f, .012f);
            pavement.Bar(lo, hi, .029f, OldLime, 5);
        }
        Render(pavement, Root, "Quay Road / dressed sett pavement and kerb", tradeMaterial);
    }

    static void PortSign(
        RoverMesh m,
        Front f,
        float x,
        float y,
        float z,
        float w,
        float h,
        int tile
    )
    {
        f.Box(m, x, y, z - .045f, w + .10f, h + .10f, .11f, PaintedIron);
        f.Box(m, x, y, z + .011f, w + .025f, h + .025f, .022f, Brass);
        m.Mark(f.At(x, y, z + .026f), f.across * w * .5f, U * h * .5f, tile % 4, tile / 4, Print);
    }

    static void StreetLamp(RoverMesh m, Front f)
    {
        var p = f.foot;
        m.Turned(
            p,
            new[]
            {
                new Vector2(.23f, -.04f),
                new Vector2(.25f, .11f),
                new Vector2(.15f, .32f),
                new Vector2(.105f, .54f),
                new Vector2(.067f, 3.75f),
            },
            12,
            PaintedIron
        );
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 14,
                b = (i + 1) * Mathf.PI / 14;
            m.Bar(
                f.At(0, 3.72f + .48f * Mathf.Sin(a), .52f * (1 - Mathf.Cos(a))),
                f.At(0, 3.72f + .48f * Mathf.Sin(b), .52f * (1 - Mathf.Cos(b))),
                .048f,
                PaintedIron,
                8
            );
        }
        var bulb = f.At(0, 3.77f, .65f);
        m.Turned(
            bulb,
            new[] { new Vector2(.17f, -.16f), new Vector2(.21f, .09f), new Vector2(.15f, .14f) },
            12,
            LampGlass
        );
        m.Turned(
            bulb + U * .10f,
            new[]
            {
                new Vector2(.30f, 0),
                new Vector2(.28f, .07f),
                new Vector2(.10f, .17f),
                new Vector2(.018f, .18f),
            },
            14,
            DarkCopper
        );
    }

    void Foundation(RoverMesh m, Front f, float w, float d)
    {
        f.Box(m, 0, -.96f, -d * .43f, w + .60f, 1.90f, d + 2f, HarbourStone);
        f.Box(m, 0, -.025f, -d * .43f, w + .65f, .13f, d + 2.03f, OldLime);
        FrontBounds(f, 0, -.025f, -d * .43f, w + .65f, .13f, d + 2.03f, true);
        for (int j = 0; j < 3; j++)
        {
            float y = -.09f - j * .14f,
                z = 1.36f + j * .27f;
            f.Box(m, 0, y, z, w + .20f, .20f, .33f, HarbourStone);
            FrontBounds(f, 0, y, z, w + .20f, .20f, .33f, true);
        }
        // Each level building has a parallel access ramp to the sloping public sidewalk.
        var low = f.At(-w * .46f, 0, 2.52f);
        low.y = Native(low.x, low.z).y + .115f;
        var high = f.At(w * .015f, .05f, 2.52f);
        float width = 1.53f;
        var side = f.face * width * .5f;
        m.Face(low - side, high - side, high + side, low + side, U, HarbourStone);
        m.Face(
            low + side - U * .18f,
            high + side - U * .18f,
            high + side,
            low + side,
            f.face,
            OldLime
        );
        f.Box(m, w * .045f, .005f, 1.93f, w * .115f, .09f, 2.75f, OldLime);
        FrontBounds(f, w * .045f, .005f, 1.93f, w * .115f, .09f, 2.75f, true);
        tradeRamps.Add(
            new WharfRamp
            {
                start = low,
                end = high,
                side = f.face,
                width = width,
            }
        );
    }

    static void Window(
        RoverMesh m,
        Front f,
        float x,
        float sill,
        float z,
        float w,
        float h,
        int seed,
        bool balcony = false
    )
    {
        // Recessed sashes have a real reveal, a second plane of curtains and a projecting stone sill.
        float y = sill + h * .5f;
        f.Box(m, x, y, z - .075f, w + .19f, h + .23f, .14f, HarbourStone);
        f.Box(m, x, y, z + .024f, w + .032f, h + .032f, .11f, PaintedIron);
        f.Box(
            m,
            x,
            y,
            z + .092f,
            w - .15f,
            h - .16f,
            .024f,
            seed % 4 == 0 ? LampGlass : HarborGlass
        );
        if (seed % 3 != 1)
        {
            float flank = seed % 2 == 0 ? -1 : 1;
            for (int j = 0; j < 4; j++)
                f.Box(
                    m,
                    x + flank * (w * (.25f + j * .042f)),
                    y,
                    z + .111f,
                    w * .046f,
                    h - .19f,
                    .027f,
                    j % 2 == 0 ? CreamCanvas : Canvas
                );
        }
        f.Box(m, x, y, z + .144f, .048f, h, .065f, Weatherboard);
        f.Box(m, x, sill + h * .51f, z + .146f, w, .056f, .066f, Weatherboard);
        f.Box(m, x, sill + h * .74f, z + .145f, w, .032f, .057f, Weatherboard);
        f.Box(m, x, sill - .061f, z + .124f, w + .30f, .145f, .35f, OldLime);
        f.Box(m, x, sill + h + .12f, z + .072f, w + .25f, .16f, .22f, OldLime);
        if (!balcony)
            return;
        f.Box(m, x, sill - .19f, z + .43f, w + .55f, .16f, .94f, HarbourStone);
        for (int j = 0; j < 9; j++)
        {
            float off = Mathf.Lerp(-w * .58f, w * .58f, j / 8f);
            m.Bar(
                f.At(x + off, sill - .10f, z + .83f),
                f.At(x + off, sill + .65f, z + .83f),
                .025f,
                PaintedIron,
                6
            );
        }
        m.Bar(
            f.At(x - w * .59f, sill + .68f, z + .83f),
            f.At(x + w * .59f, sill + .68f, z + .83f),
            .045f,
            DarkCopper,
            8
        );
    }

    static void Canopy(
        RoverMesh m,
        Front f,
        float x,
        float y,
        float z,
        float w,
        float length,
        F hue
    )
    {
        int stripes = Mathf.Max(7, Mathf.RoundToInt(w / .37f));
        Vector3 Point(float u, float v) =>
            f.At(
                x - w * .5f + w * u,
                y - .56f * v - .14f * Mathf.Sin(v * Mathf.PI),
                z + length * v
            );
        for (int j = 0; j < stripes; j++)
        {
            float a = j / (float)stripes,
                b = (j + 1) / (float)stripes;
            var finish = (j % 4 < 2) ? hue : CreamCanvas;
            for (int k = 0; k < 5; k++)
            {
                float t = k / 5f,
                    h = (k + 1) / 5f;
                var q = Point(a, t);
                var r = Point(b, t);
                var s = Point(b, h);
                var v = Point(a, h);
                m.Face(q, r, s, v, U, finish);
                m.Face(v, s, r, q, -U, finish);
            }
            Vector3 l = Point(a, 1),
                r2 = Point(b, 1),
                mid = (l + r2) * .5f;
            m.Face(l, r2, r2 - U * .15f, mid - U * .21f, f.face, finish);
            m.Face(l, mid - U * .21f, (l + mid) * .5f - U * .20f, l - U * .15f, f.face, finish);
        }
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float off = sign * w * .46f;
            m.Bar(
                f.At(x + off, y - .96f, z + .03f),
                f.At(x + off, y - .58f, z + length),
                .032f,
                Iron,
                6
            );
            m.Bar(
                f.At(x + off, y - .03f, z + .02f),
                f.At(x + off, y - .58f, z + length),
                .027f,
                Iron,
                6
            );
        }
    }

    void Shop(Front f, float w, float depth, int bays, int sign, F masonry, F awning)
    {
        var m = new RoverMesh();
        Foundation(m, f, w, depth);
        float roof =
            sign == 4 ? 7.05f
            : sign == 3 ? 8.26f
            : 6.94f;
        f.Box(m, 0, roof * .5f, -depth + .12f, w, roof, .30f, masonry);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(
                m,
                side * (w * .5f - .13f),
                roof * .5f,
                -depth * .50f,
                .27f,
                roof,
                depth,
                masonry
            );
            FrontBounds(f, side * (w * .5f - .13f), roof * .5f, -depth * .50f, .27f, roof, depth);
        }
        FrontBounds(f, 0, 1.9f, -depth + .12f, w, 3.8f, .30f);
        f.Box(m, 0, 3.36f, -depth * .5f, w, .27f, depth, Walnut);
        f.Box(m, 0, 3.47f, -.12f, w + .20f, .36f, .38f, HarbourStone);
        f.Box(m, 0, (roof + 3.56f) * .5f, -.30f, w, roof - 3.56f, .42f, masonry);
        f.Box(m, 0, roof + .03f, -depth * .5f, w + .33f, .22f, depth + .59f, DarkCopper);
        float bay = w / bays;
        for (int j = 0; j <= bays; j++)
        {
            float at = -w * .5f + j * bay;
            f.Box(m, at, 1.64f, -.09f, .39f, 3.28f, .57f, HarbourStone);
            f.Box(m, at, .36f, .01f, .53f, .72f, .65f, GlazedTile);
            f.Box(m, at, 3.14f, .02f, .69f, .25f, .63f, OldLime);
            FrontBounds(f, at, 1.60f, -.09f, .42f, 3.2f, .50f);
        }
        for (int j = 0; j < bays; j++)
        {
            float x = (j + .5f) * bay - w * .5f;
            f.Box(m, x, 1.46f, -1.13f, bay - .47f, 2.82f, .13f, PaintedIron);
            f.Box(m, x, .39f, -.91f, bay - .52f, .74f, .20f, GlazedTile);
            f.Box(m, x, 1.79f, -1.042f, bay - .81f, 1.86f, .035f, HarborGlass);
            f.Box(m, x, .76f, -.35f, bay - .62f, .15f, 1.27f, Oak);
            for (int k = 0; k < 3; k++)
            {
                f.Box(m, x + bay * (k - 1) * .28f, 1.78f, -.95f, .063f, 1.91f, .09f, Brass);
                for (int t = 0; t < 2; t++)
                {
                    float wx = x + bay * (k - 1) * .27f + (t - .5f) * .34f;
                    if (sign == 3)
                        Vessel(
                            m,
                            f.At(wx, .85f, -.27f),
                            .135f + .035f * k,
                            .29f + .05f * t,
                            k % 2 == 0 ? GlazedTile : Clay,
                            .67f
                        );
                    else if (sign == 4)
                    {
                        m.Turned(
                            f.At(wx, .84f, -.26f),
                            new[]
                            {
                                new Vector2(.15f, .01f),
                                new Vector2(.16f, .06f),
                                new Vector2(.10f, .075f),
                                new Vector2(.10f, .27f),
                                new Vector2(.15f, .28f),
                                new Vector2(.15f, .32f),
                            },
                            12,
                            t == 0 ? Canvas : DarkCopper
                        );
                    }
                    else
                        m.Oval(
                            f.At(wx, .94f, -.20f),
                            V(.39f, .19f, .24f),
                            k % 2 == 0 ? Canvas : Walnut
                        );
                }
            }
            FrontBounds(f, x, .72f, -.40f, bay - .48f, 1.42f, 1.24f);
            Window(
                m,
                f,
                x,
                4.1f,
                .018f,
                bay * .46f,
                1.94f,
                j + sign,
                j == 0 || sign == 3 && j == 2
            );
            Canopy(m, f, x, 3.05f, .12f, bay - .18f, 1.44f, awning);
        }
        PortSign(m, f, 0, 3.67f, .25f, Mathf.Min(4.8f, w * .6f), .80f, sign);
        for (int j = 0; j < 3; j++)
            f.Box(
                m,
                0,
                roof - .11f + j * .105f,
                .085f,
                w + .22f + j * .16f,
                .093f,
                .32f + j * .14f,
                OldLime
            );
        var outlet = f.At(w * .5f - .19f, .34f, .25f);
        m.Bar(outlet, f.At(w * .5f - .19f, roof + .20f, .25f), .074f, DarkCopper, 9);
        for (int j = 0; j < 4; j++)
            f.Box(m, w * .5f - .19f, .65f + j * 1.72f, .19f, .23f, .056f, .31f, PaintedIron);
        int pots = sign == 4 ? 2 : 1;
        for (int j = 0; j < pots; j++)
        {
            var at = f.At(-w * .21f + j * 1.0f, roof + .11f, -depth * .65f);
            m.Box(at + U * .63f, V(.63f, 1.32f, .66f), PortBrick);
            m.Turned(
                at + U * 1.26f,
                new[]
                {
                    new Vector2(.22f, 0),
                    new Vector2(.19f, .56f),
                    new Vector2(.23f, .60f),
                    new Vector2(.23f, .70f),
                },
                12,
                Clay
            );
        }
        TradeRoof(m, f, w, depth, roof, sign);
        Render(
            m,
            Root,
            sign == 3 ? "Keel and Kiln / pottery and lodgings"
                : sign == 4 ? "West Slip / ship chandler and sailmakers"
                : "Daybreak / working bakery",
            tradeMaterial
        );
    }
}
