using UnityEngine;
using static GlassCoast;
using F = RoverMesh.Finish;
using M = MotorPanels;

// Kestrel Sound. The slipways were the first occupied land between the two older ports.
// Their inset wharves and shipyard ribs run through the newer apartment towers.
internal sealed partial class CoastViaduct
{
    static readonly F lime = M.Coat(0xbbad94, 0.04f, 0.4f),
        limestone = M.Coat(0xd2d0c3, 0.12f, 0.47f),
        soot = M.Coat(0x303742, 0.16f, 0.51f),
        terracotta = M.Coat(0x935141, 0.17f, 0.46f),
        gold = M.Coat(0xd6a35e, 0.63f, 0.65f),
        service = M.Coat(0x698793, 0.36f, 0.44f),
        boutique = M.Coat(0x406076, 0.39f, 0.82f, 10),
        offices = M.Coat(0x36586a, 0.54f, 0.76f, 9),
        penthouse = M.Coat(0x59444c, 0.52f, 0.78f, 11),
        satinLight = M.Coat(0xffbd72, 0.11f, 0.48f, 0, 1.25f);
    internal bool HasSound { get; private set; }
    internal int SoundTowers { get; private set; }
    internal int SoundWharves { get; private set; }

    void BuildSound()
    {
        HasSound = true;
        for (int side = -1; side <= 1; side += 2)
        for (int i = 0; i < 4; i++)
            Quayside(i, side);
        // Nested clusters behind the basin. Their low plinths leave a continuous
        // canal up the centre of each district, aligned with the pilots' approaches.
        InlandBasin(-360, 802, 4, 3, 712);
        InlandBasin(-354, 169, 4, 2, 943);
        InlandBasin(-960, 240, 2, 3, 1047);
        InlandBasin(222, 814, 2, 2, 38);
        BuildBellTower();
        BuildHarbourFleet();
        BuildSkyTransit();
        BuildBellLine();
        BakeHeights();
    }

    static Quaternion QuayFrame(Vector3 point, int side) =>
        Quaternion.LookRotation(
            PlanetExpedition.SurfaceTangent(point.normalized, DawnportLayout.Forward * side),
            point.normalized
        );

    void Quayside(int block, int side)
    {
        var chart = new Vector2(-213 - 79 * block, 445 + side * 62);
        float baseY = 4.1f;
        for (int x = -1; x <= 1; x++)
        for (int z = 0; z <= 3; z++)
            baseY = Mathf.Max(baseY, Terrain(chart + new Vector2(x * 36, z * side * 34)) + 0.55f);
        var origin = Local(chart, baseY);
        var q = QuayFrame(origin, side);
        var quay = Child(
            root,
            "Kestrel Sound / " + (side > 0 ? "Loom" : "Sail") + " " + (block + 1)
        );
        quay.localPosition = origin;
        quay.localRotation = q;
        var district = new RoverMesh();
        var close = new RoverMesh();
        var anchor = V(0, 0, 51);
        district.Box(anchor - Y * 7.3f, V(74, 14, 102), soot);
        district.Box(anchor - Y * 0.28f, V(74.45f, 0.56f, 102.1f), pavers);
        district.Box(V(0, -0.47f, -0.08f), V(74.64f, 0.2f, 0.38f), gold);
        RegisterAirBlock(origin + q * (anchor - Y * 14), q, 37.22f, 51, 14);
        for (int b = -6; b <= 6; b++)
        {
            float x = b * 5.89f;
            var p = V(x, 0, 0);
            district.Bar(p - Y * 13, p + Y * 0.27f, 0.35f, beam, 9);
            district.Bar(p - Y * 0.04f, p + Y * 0.29f, 0.37f, b % 3 == 0 ? satinLight : bronze, 9);
            close.Box(V(x, 0.009f, 5.9f), V(0.057f, 0.018f, 11.8f), service);
            for (int j = 0; j < 3; j++)
                close.Box(p + V(0, -1.09f - j * 1.09f, -0.04f), V(1.06f, 0.099f, 0.59f), M.Carbon);
            if (b == 6)
                continue;
            close.Bar(p + Y * 0.26f, p + Y * 0.26f + X * 5.89f, 0.047f, bronze);
            close.Bar(p - Y * 0.73f, p - Y * 0.73f + X * 5.89f, 0.067f, beam);
        }
        // A lower arcade on the water and a taller centre of gravity behind it.
        // Keep the passage between them flyable end to end.
        var rand = new System.Random(480 + block * 5 + side);
        var profile = side > 0 ? new[] { 79, 121, 64, 84 } : new[] { 56, 44, 116, 92 };
        for (int row = 0; row < 2; row++)
        {
            for (int half = 0; half < 2; half++)
            {
                int style = (block * 3 + row * 2 + half + (side > 0 ? 1 : 4)) % 6;
                float x = half == 0 ? -17.4f : 17.4f;
                float z = row == 0 ? 26 : 80;
                float h =
                    row == 0
                        ? (half == 0 ? profile[block] * 0.42f : 18 + rand.Next(4) * 3.4f)
                        : profile[block] * (half == 0 ? 1.13f : 0.73f) + rand.Next(6) * 5;
                var position = V(x, 0, z);
                var size = new Vector2(13.2f, row == 0 ? 12.4f : 13.95f);
                var cap = origin + q * position;
                district.Box(
                    position + Y * 3.45f,
                    V(29.2f, 6.9f, 27.4f),
                    row == 0 ? boutique : offices
                );
                district.Box(
                    position + Y * 7.05f,
                    V(30, 0.58f, 28.4f),
                    style % 2 == 0 ? limestone : terracotta
                );
                RegisterAirBlock(cap, q, 14.85f, 13.94f, 7.34f);
                for (int i = -4; i <= 4; i++)
                {
                    var col = position + V(i * 3.28f, 0, -13.67f);
                    close.Box(col + Y * 3.36f, V(0.39f, 6.68f, 0.62f), bronze);
                    close.Box(col + Y * 5.9f, V(0.93f, 0.44f, 1.31f), lime);
                    close.Box(col + Y * 0.35f, V(0.64f, 0.71f, 0.94f), beam);
                }
                close.Box(position + V(0, 4.21f, -14.1f), V(28.8f, 0.19f, 0.83f), beam);
                close.Box(position + V(0, 4.11f, -14.3f), V(28.7f, 0.082f, 0.13f), satinLight);
                BuildHighRise(
                    district,
                    close,
                    position + Y * 7.34f,
                    origin,
                    q,
                    size.x,
                    size.y,
                    h,
                    style
                );
            }
        }
        // Elevated utility gallery spans the arcade at the industrial end.
        if (block == 0 || block == 3)
        {
            var p = V(17.4f, 15.7f, 52);
            district.Box(p, V(5.1f, 4, 32), offices);
            for (int i = -1; i <= 1; i += 2)
                district.Box(p + Y * i * 2.1f, V(5.57f, 0.38f, 32), gold);
            for (int j = -4; j <= 4; j++)
                close.Box(p + Z * j * 3.1f, V(5.29f, 4.31f, 0.25f), beam);
            RegisterAirBlock(origin + q * (p - Y * 2.26f), q, 2.8f, 16, 4.52f);
        }
        Fit(quay, "Dry dock foundations and residences", district, Vector3.zero);
        var fittings = Child(quay, "Arcades and mechanical services");
        visibility.Include(fittings);
        Fit(fittings, "Maintenance walkways", close, Vector3.zero);
        BuildQuayLife(quay, block, side);
        SoundWharves++;
    }

    void InlandBasin(int east, int north, int width, int depth, int seed)
    {
        var rand = new System.Random(seed);
        var location = Local(new Vector2(east, north), 0);
        for (int i = 0; i < width; i++)
        for (int j = 0; j < depth; j++)
        {
            float x = (i - (width - 1) * 0.5f) * 91;
            float z = (j - (depth - 1) * 0.5f) * 89;
            var site = new Vector2(east + x, north + z);
            if (Find(site, out var h) && h.Gap < 65)
                continue;
            var bottom = Local(site, Mathf.Max(3.25f, Terrain(site) + 0.8f));
            var frame = QuayFrame(bottom, 1);
            var pivot = bottom - location;
            // Spherical placement is per lot. This keeps the horizon curved even
            // from high altitude and avoids flattening the shore onto one plane.
            var lot = new RoverMesh();
            lot.Box(-Y * 6, V(74, 12, 74), beam);
            lot.Box(-Y * 0.43f, V(75, 0.86f, 75), limestone);
            RegisterAirBlock(bottom - frame * Y * 12.01f, frame, 37.5f, 37.5f, 12.01f);
            for (int k = 0; k < 4; k++)
            {
                int style = rand.Next(6);
                float levels = rand.Next(5, 24) + (k == 1 && i == 1 ? 23 : 0);
                var p = V((k % 2 == 0 ? -1 : 1) * 17.4f, 0, (k < 2 ? -1 : 1) * 17.4f);
                float a = 9.7f + (float)rand.NextDouble() * 4.9f;
                BuildHighRise(lot, null, p, bottom, frame, a, 12.44f, levels * 3.75f, style);
            }
            Fit(root, "Kestrel Sound / ridge", lot, location + pivot, frame);
        }
    }

    void BuildHighRise(
        RoverMesh b,
        RoverMesh detail,
        Vector3 p,
        Vector3 origin,
        Quaternion frame,
        float halfX,
        float halfZ,
        float h,
        int style
    )
    {
        SoundTowers++;
        F glass =
            style == 1 || style == 5 ? penthouse
            : style == 4 ? glazing
            : offices;
        F rib =
            style == 0 ? limestone
            : style == 1 ? terracotta
            : style == 2 ? bronze
            : style == 3 ? beam
            : style == 4 ? gold
            : lime;
        int stages =
            h > 85 ? 3
            : h > 39 ? 2
            : 1;
        float floor = 0;
        for (int tier = 0; tier < stages; tier++)
        {
            float top =
                tier == stages - 1 ? h
                : tier == 0 ? h * 0.53f
                : h * 0.84f;
            float w = halfX * (1 - tier * 0.111f),
                d = halfZ * (1 - tier * 0.092f);
            var center = p + X * (style % 2 == 0 ? 1 : -1) * tier * 0.75f;
            Vector3 A(int k, float y, float extra = 0)
            {
                var c = corners[k % 8];
                return center + V(c.x * (w + extra), y, c.y * (d + extra));
            }
            RegisterAirBlock(
                origin + frame * (center + Y * floor),
                frame,
                w + 0.3f,
                d + 0.3f,
                top - floor + 0.32f
            );
            for (int f = 0; f < 8; f++)
            {
                var a = A(f, floor);
                var c = A(f + 1, floor);
                var n = (a + c) * 0.5f - center - Y * floor;
                b.Face(a, c, A(f + 1, top), A(f, top), n, glass);
                b.Face(A(f, top), A(f + 1, top), center + Y * top, center + Y * top, Y, soot);
                b.Face(
                    A(f, top, 0.25f),
                    A(f + 1, top, 0.25f),
                    A(f + 1, top + 0.43f, 0.25f),
                    A(f, top + 0.43f, 0.25f),
                    n,
                    rib
                );
                if (f % 2 == 0 && style % 3 != 1)
                {
                    int posts = detail != null ? 5 : 2;
                    for (int l = 0; l < posts; l++)
                    {
                        float u = (float)l / (posts - 1);
                        var pos = Vector3.Lerp(a, c, u) + n.normalized * 0.24f;
                        b.Bar(
                            pos,
                            pos + Y * (top - floor + 0.4f),
                            style == 2 ? 0.41f : 0.22f,
                            rib,
                            4
                        );
                    }
                }
                if (detail == null || f % 2 != 0)
                    continue;
                for (float y = floor + 3.49f; y < top - 1.43f; y += style % 3 == 1 ? 3.49f : 6.98f)
                {
                    float lip = style % 3 == 1 ? 1.23f : 0.39f;
                    var pair = A(f, y, lip);
                    var end = A(f + 1, y, lip);
                    detail.Face(pair, end, end + Y * 0.213f, pair + Y * 0.213f, n, rib);
                    detail.Face(pair, A(f, y), A(f + 1, y), end, Y, rib);
                    if (style % 3 == 1)
                        detail.Bar(pair + Y * 0.794f, end + Y * 0.794f, 0.044f, service, 4);
                }
                if (style == 3 || style == 2)
                    detail.Bar(A(f, floor, 0.66f), A(f + 1, top, 0.66f), 0.22f, rib, 5);
            }
            floor = top;
        }
        var roof = p + Y * h;
        b.Box(roof + Y * 1.04f, V(halfX * 0.94f, 2.08f, halfZ * 0.81f), soot);
        RegisterAirBlock(origin + frame * roof, frame, halfX * 0.49f, halfZ * 0.42f, 2.1f);
        if (detail != null)
        {
            for (int j = -1; j <= 1; j++)
            {
                var vent = roof + V(3.07f * j, 2.31f, 0);
                detail.Box(vent, V(2.77f, 0.69f, 4.62f), beam);
                for (int v = -1; v <= 1; v += 2)
                {
                    detail.Bar(
                        vent + Z * v * 1.05f,
                        vent + Z * v * 1.05f + Y * 0.51f,
                        0.91f,
                        service,
                        10
                    );
                    detail.Lens(vent + Z * v * 1.05f + Y * 0.52f, Y, 0.73f, M.Carbon, 10);
                }
            }
        }
        if (h < 46)
            return;
        float spire = style == 5 ? h * 0.177f : 5.21f;
        var mast = roof + X * 4.2f;
        b.Bar(mast, mast + Y * spire, 0.16f, beam, 6);
        b.Bar(mast + Y * spire, mast + Y * (spire + 0.58f), 0.294f, M.Run, 6);
    }
}
