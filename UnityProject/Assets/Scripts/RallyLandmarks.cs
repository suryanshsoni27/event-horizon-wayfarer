using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class RallyDistrict
{
    void Plate(Vector3 center, Vector3 right, float width, float height, int tile)
    {
        right = right.normalized;
        Vector3 r = right * width * .5f,
            u = Vector3.up * height * .5f;
        int j = signP.Count;
        signP.Add(center - r - u);
        signP.Add(center + r - u);
        signP.Add(center + r + u);
        signP.Add(center - r + u);
        float left = (tile % 2) * .5f + .002f,
            top = 1 - (tile / 2) / 6f - .0016f,
            bottom = top - 1f / 6f + .0032f;
        signUv.Add(new Vector2(left, bottom));
        signUv.Add(new Vector2(left + .496f, bottom));
        signUv.Add(new Vector2(left + .496f, top));
        signUv.Add(new Vector2(left, top));
        signIndices.Add(j);
        signIndices.Add(j + 2);
        signIndices.Add(j + 1);
        signIndices.Add(j);
        signIndices.Add(j + 3);
        signIndices.Add(j + 2);
    }

    void BuildSignMesh()
    {
        var map = Resources.Load<Texture2D>("WayfarerUI/CoastalRallySigns");
        var mat = Own(new Material(Shader.Find("Universal Render Pipeline/Lit")));
        mat.SetTexture("_BaseMap", map);
        mat.SetTexture("_EmissionMap", map);
        mat.SetColor("_EmissionColor", Color.white * .45f);
        mat.EnableKeyword("_EMISSION");
        mat.SetFloat("_Smoothness", .29f);
        mat.SetFloat("_Cull", (float)CullMode.Off);
        var mesh = Own(
            new Mesh { name = "Route plates / eight survey sectors and plant identifiers" }
        );
        mesh.SetVertices(signP);
        mesh.SetUVs(0, signUv);
        mesh.SetTriangles(signIndices, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        Surface(Root, mesh, mat, "Reflective enamel / harbour racing authority", false);
    }

    void BuildRaceFurniture(FrontierArt.Batch b)
    {
        for (int g = 0; g < DawnportRallyCourse.GateCount; g++)
        {
            float s = DawnportRallyCourse.GateDistance(g);
            Vector3 forward = Forward(s),
                right = Vector3.Cross(Vector3.up, forward);
            Quaternion yaw = Quaternion.LookRotation(forward);
            if (g == 0 || g == 4)
                Gantry(b, s, g == 0 ? 8 : 9);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 post = Road(s, side * (DawnportRallyCourse.HalfWidth(s) + .9f));
                b.Box(post + Vector3.up * .61f, new Vector3(.33f, 1.32f, .41f), Charcoal, yaw);
                b.Box(post + Vector3.up * 1.27f, new Vector3(.45f, .15f, .49f), Orange, yaw);
                b.Box(
                    post + Vector3.up * 1.03f - forward * .21f,
                    new Vector3(.22f, .12f, .03f),
                    Ivory,
                    yaw
                );
                Obstacle(post, post, .19f, 1.35f);
            }
            if (g == 0)
                continue;
            float signMetres = s - 15;
            forward = Forward(signMetres);
            right = Vector3.Cross(Vector3.up, forward);
            yaw = Quaternion.LookRotation(forward);
            Vector3 basePos = Road(signMetres, DawnportRallyCourse.HalfWidth(signMetres) + 4.8f);
            for (int leg = -1; leg <= 1; leg += 2)
            {
                Vector3 foot = basePos + right * (leg * 1.19f);
                b.Box(foot + Vector3.up * .90f, new Vector3(.13f, 2.20f, .19f), Steel, yaw);
                b.Box(foot + Vector3.up * .10f, new Vector3(.47f, .21f, .47f), Ivory, yaw);
            }
            Vector3 placard = basePos + Vector3.up * 2.22f;
            b.Box(placard, new Vector3(3.57f, .99f, .16f), Charcoal, yaw);
            Plate(placard - forward * .092f, right, 3.48f, .90f, g);
            Obstacle(basePos - right * 1.22f, basePos + right * 1.22f, .13f, 2.68f);
        }
        // Short coastal crash-rail runs leave real openings onto the verge.
        GuardRail(b, 90, 212, -1);
        GuardRail(b, 234, 319, -1);
        GuardRail(b, 378, 438, -1);
        GuardRail(b, 522, 585, 1);
        GuardRail(b, 600, 668, -1);
        for (int i = 0; i < 44; i++)
        {
            float s = (i + .33f) * DawnportRallyCourse.Length / 44;
            int side = (i % 3 == 0) ? -1 : 1;
            Vector3 at = Road(s, side * (DawnportRallyCourse.HalfWidth(s) + 2.35f));
            Quaternion r = Quaternion.LookRotation(Forward(s));
            b.Box(at + Vector3.up * .51f, new Vector3(.095f, 1.04f, .15f), Ivory, r);
            b.Box(at + Vector3.up * .81f, new Vector3(.12f, .15f, .16f), Orange, r);
        }
    }

    void Gantry(FrontierArt.Batch b, float s, int tile)
    {
        Vector3 f = Forward(s),
            r = Vector3.Cross(Vector3.up, f),
            mid = Road(s);
        float span = DawnportRallyCourse.HalfWidth(s) + 1.85f;
        float top = Mathf.Max(Road(s, -span).y, Road(s, span).y) + 6.0f;
        Quaternion q = Quaternion.LookRotation(f);
        mid.y = top;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 p = Road(s, side * span);
            b.Box(p + Vector3.up * .40f, new Vector3(1.40f, .85f, 2.2f), Ivory, q);
            for (int face = -1; face <= 1; face += 2)
            {
                Vector3 foot = p + f * face * .67f,
                    high = mid + r * side * span + f * face * .67f;
                b.Beam(foot, high, .23f, Orange);
                for (int z = 0; z < 4; z++)
                {
                    Vector3 a = Vector3.Lerp(p, mid + r * side * span, z / 4f),
                        c = Vector3.Lerp(p, mid + r * side * span, (z + 1) / 4f);
                    b.Beam(a + f * .67f * face, c - f * .67f * face, .105f, Steel);
                }
            }
            Obstacle(p - f * .67f, p + f * .67f, .55f, top - p.y);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 a = mid - r * span + f * side * .67f,
                c = mid + r * span + f * side * .67f;
            b.Beam(a, c, .21f, Orange);
            b.Beam(a + Vector3.up * 1.12f, c + Vector3.up * 1.12f, .21f, Orange);
            for (int j = 0; j < 12; j++)
            {
                Vector3 p = Vector3.Lerp(a, c, j / 12f),
                    n = Vector3.Lerp(a, c, (j + 1) / 12f);
                b.Beam(
                    p + Vector3.up * (j % 2) * 1.12f,
                    n + Vector3.up * ((j + 1) % 2) * 1.12f,
                    .12f,
                    Steel
                );
            }
        }
        float wide = tile == 8 ? 11.7f : 8.7f;
        b.Box(mid + Vector3.up * .53f - f * .72f, new Vector3(wide, 1.61f, .19f), Charcoal, q);
        Plate(mid + Vector3.up * .53f - f * .84f, r, wide - .13f, 1.48f, tile);
        if (tile == 8)
        {
            for (int light = -2; light <= 2; light++)
            {
                Vector3 p = mid + r * (light * .46f) - Vector3.up * .55f - f * .45f;
                b.Box(p, new Vector3(.40f, .46f, .34f), Charcoal, q);
                b.Orb(p - f * .20f, new Vector3(.23f, .23f, .10f), Teal);
            }
        }
    }

    void GuardRail(FrontierArt.Batch b, float start, float end, int side)
    {
        int spans = Mathf.CeilToInt((end - start) / 4.5f);
        Vector3 prev = Vector3.zero;
        for (int i = 0; i <= spans; i++)
        {
            float s = Mathf.Lerp(start, end, i / (float)spans);
            Vector3 p = Road(s, side * (DawnportRallyCourse.HalfWidth(s) + 2.05f));
            b.Box(p + Vector3.up * .49f, new Vector3(.14f, 1.1f, .18f), Steel);
            if (i > 0)
            {
                b.Beam(prev + Vector3.up * .47f, p + Vector3.up * .47f, .13f, Charcoal);
                b.Beam(prev + Vector3.up * .81f, p + Vector3.up * .81f, .22f, Steel);
                Obstacle(prev, p, .16f, 1.03f);
            }
            if (i % 3 == 0)
                b.Box(p + Vector3.up * .92f, new Vector3(.19f, .10f, .20f), Orange);
            prev = p;
        }
    }

    // The packet-wheel draws tidal flow through a flume. Both rims, the blades and
    // the internal drive train rotate as a single axle between the stationary bearings.
    void BuildTideworks(FrontierArt.Batch b)
    {
        Vector2 site = new Vector2(-175, -151);
        Vector3 basePos = Ground(site);
        Vector3 hub = basePos + new Vector3(0, 10.31f, 0);
        var wheelBatch = new FrontierArt.Batch();
        const float radius = 10.5f;
        for (int side = -1; side <= 1; side += 2)
        for (int i = 0; i < 40; i++)
        {
            float a = i * 2 * Mathf.PI / 40,
                c = (i + 1) * 2 * Mathf.PI / 40;
            Vector3 rim = new Vector3(side * 2.28f, Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
            Vector3 next = new Vector3(side * 2.28f, Mathf.Cos(c) * radius, Mathf.Sin(c) * radius);
            wheelBatch.Beam(rim, next, .37f, Orange);
            wheelBatch.Beam(rim * .83f, next * .83f, .19f, Steel);
            if (i % 4 == 0)
            {
                wheelBatch.Beam(new Vector3(side * 1.75f, 0, 0), rim, .27f, Steel);
                wheelBatch.Beam(rim, next * .83f, .16f, Charcoal);
            }
            if (side < 0 && i % 2 == 0)
            {
                Vector3 paddle = new Vector3(
                    0,
                    Mathf.Cos(a) * (radius - .57f),
                    Mathf.Sin(a) * (radius - .57f)
                );
                wheelBatch.Box(
                    paddle,
                    new Vector3(4.7f, 1.36f, .22f),
                    i % 4 == 0 ? Ivory : Steel,
                    Quaternion.AngleAxis(a * Mathf.Rad2Deg, Vector3.right)
                );
                wheelBatch.Beam(rim, rim + Vector3.right * 4.56f, .20f, Orange);
            }
        }
        wheelBatch.Cylinder(Vector3.zero, 1.0f, 7.4f, Steel, Quaternion.Euler(0, 0, 90));
        wheel = art.Render(Root, wheelBatch, "Tideworks / revolving bucket wheel");
        wheel.localPosition = hub;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 bearing = hub + Vector3.right * side * 3.8f;
            Vector3 a = basePos + new Vector3(side * 4.3f, 0, -5.7f),
                c = basePos + new Vector3(side * 4.3f, 0, 5.7f);
            b.Beam(a, bearing, .83f, Ivory);
            b.Beam(c, bearing, .83f, Ivory);
            b.Beam(a + Vector3.up * .9f, c + Vector3.up * .9f, .69f, Steel);
            b.Cylinder(bearing, .98f, 1.4f, Orange, Quaternion.Euler(0, 0, 90));
            Obstacle(a, c, .78f, 10.9f);
        }
        Vector3 pump = Ground(site + new Vector2(-3, 20));
        b.Box(pump + Vector3.up * 3.1f, new Vector3(12, 7.1f, 8.9f), Ivory);
        b.Box(pump + Vector3.up * 5.7f, new Vector3(12.3f, 2.5f, 8.95f), Glass);
        b.Box(pump + Vector3.up * 7.12f, new Vector3(13.1f, .68f, 10.0f), Steel);
        for (int i = 0; i < 7; i++)
            b.Box(
                pump + new Vector3(-5.7f + i * 1.9f, 5.7f, -4.58f),
                new Vector3(.16f, 2.5f, .13f),
                Orange
            );
        b.Box(pump + new Vector3(0, 3.12f, -4.64f), new Vector3(8.3f, 1.53f, .14f), Charcoal);
        Plate(pump + new Vector3(0, 3.12f, -4.73f), Vector3.right, 8.14f, 1.44f, 10);
        Obstacle(pump + Vector3.left * 2.25f, pump + Vector3.right * 2.25f, 4.3f, 7.5f);
        for (int k = 0; k < 3; k++)
        {
            Vector3 a = pump + new Vector3(6.0f, 1.55f + k * .73f, 2.9f - k * .70f),
                c = a + Vector3.right * (7.1f + k);
            b.Beam(a, c, .52f, Blue);
            b.Beam(c, c + Vector3.down * 2.35f, .51f, Steel);
            for (int j = 0; j < 4; j++)
                b.Cylinder(
                    Vector3.Lerp(a, c, j * .26f),
                    .37f,
                    .14f,
                    Orange,
                    Quaternion.Euler(0, 0, 90)
                );
        }
        // A main-access gangway and independently founded piles follow the coast.
        Vector3 quay = Ground(new Vector2(-141, -127), 2.0f);
        b.Beam(pump + new Vector3(4, 2.1f, -3), quay, 1.45f, Charcoal);
    }

    void BuildBeacon(FrontierArt.Batch b)
    {
        Vector2 site = new Vector2(172, -198);
        Vector3 p = Ground(site);
        b.Cylinder(p + Vector3.up * .18f, 5.1f, 1.2f, Ivory);
        for (int j = 0; j < 7; j++)
        {
            float r = 3.35f - j * .22f;
            b.Cylinder(
                p + Vector3.up * (1.6f + j * 2.85f),
                r,
                3.0f,
                j == 2 || j == 5 ? Orange : Ivory
            );
            b.Cylinder(p + Vector3.up * (2.95f + j * 2.85f), r + .11f, .15f, Steel);
            for (int side = -1; side <= 1; side += 2)
                b.Box(
                    p + new Vector3(side * (r + .04f), 1.85f + j * 2.85f, .06f),
                    new Vector3(.13f, .85f, .42f),
                    Glass
                );
        }
        b.Cylinder(p + Vector3.up * 20.93f, 3.16f, .46f, Charcoal);
        b.Cylinder(p + Vector3.up * 23.94f, 2.81f, .53f, Orange);
        b.Cylinder(p + Vector3.up * 24.51f, 1.86f, .68f, Steel);
        b.Cylinder(p + Vector3.up * 25.6f, .12f, 2.7f, Steel);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI / 6,
                c = (i + 1) * Mathf.PI / 6;
            Vector3 r = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)),
                n = new Vector3(Mathf.Cos(c), 0, Mathf.Sin(c));
            b.Beam(p + r * 2.2f + Vector3.up * 21, p + r * 2.2f + Vector3.up * 23.8f, .12f, Steel);
            b.Beam(
                p + r * 3.0f + Vector3.up * 21.95f,
                p + n * 3.0f + Vector3.up * 21.95f,
                .07f,
                Ivory
            );
            b.Beam(
                p + r * 3.0f + Vector3.up * 20.96f,
                p + r * 3.0f + Vector3.up * 22,
                .065f,
                Ivory
            );
        }
        var optical = new FrontierArt.Batch();
        optical.Cylinder(Vector3.zero, .72f, 2.16f, Glass);
        for (int i = 0; i < 10; i++)
        {
            float y = (i - 4.5f) * .18f;
            optical.Cylinder(new Vector3(0, y, 0), .94f - Mathf.Abs(y) * .23f, .07f, Teal);
        }
        optical.Box(new Vector3(0, 0, -.83f), new Vector3(1.45f, 1.81f, .20f), Charcoal);
        optical.Orb(new Vector3(0, 0, .55f), new Vector3(1.12f, 1.41f, .85f), Teal);
        lens = art.Render(Root, optical, "Signal Point / rotating harbour lens");
        lens.localPosition = p + Vector3.up * 22.5f;
        Obstacle(p, p, 3.85f, 24);
        Vector3 shed = Ground(site + new Vector2(-2.4f, 9));
        b.Box(shed + Vector3.up * 1.71f, new Vector3(6.2f, 3.73f, 4.5f), Ivory);
        b.Box(shed + Vector3.up * 3.60f, new Vector3(6.8f, .51f, 5.22f), Charcoal);
        b.Box(shed + new Vector3(-1.6f, 1.27f, -2.29f), new Vector3(1.21f, 2.68f, .12f), Blue);
        Obstacle(shed + Vector3.left * .96f, shed + Vector3.right * .96f, 2.26f, 4);
    }
}
