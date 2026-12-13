using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Terrain, collision and navigation share the same street coordinates. Only solid buildings
// and substantial props have collision volumes. Paths remain part of the native surface.
public sealed class DawnportArchitecture : IDisposable
{
    const int Metal = 0,
        Ceramic = 1,
        Charcoal = 2,
        Glass = 3,
        Cyan = 4,
        Amber = 5,
        Violet = 6,
        Solar = 7;

    readonly FrontierArt art = new FrontierArt();
    readonly List<Bounds> obstacles = new List<Bounds>();
    readonly List<MeshRenderer> kioskLabels = new List<MeshRenderer>();
    readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
    readonly Font letteringFont;
    readonly Material lettering;
    readonly PlanetExpedition.Planet planet;
    readonly Vector3 origin;
    readonly Quaternion inverse = Quaternion.Inverse(DawnportLayout.Rotation);
    Transform streetDetail;
    Light[] pools;
    Volume grade;
    public Transform Root { get; }
    public bool LanternWelcomed { get; private set; }
    public int SolidCount => obstacles.Count;

    public DawnportArchitecture(PlanetExpedition.Planet planet)
    {
        this.planet = planet;
        origin = DawnportLayout.Ground(planet, Vector2.zero);
        Root = new GameObject("Dawnport · Pelagos transit settlement").transform;
        Root.SetParent(planet.root.transform, false);
        Root.localPosition = origin;
        Root.localRotation = DawnportLayout.Rotation;
        letteringFont =
            Resources.Load<Font>("WayfarerUI/BarlowCondensed-SemiBold")
            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        letteringFont.RequestCharactersInTexture(
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 /",
            64,
            FontStyle.Normal
        );
        lettering = new Material(Resources.Load<Shader>("DawnportLettering"));
        RefreshFont(letteringFont);
        Font.textureRebuilt += RefreshFont;
        owned.Add(lettering);
        art.gold.SetColor("_BaseColor", new Color(0.71f, 0.26f, 0.04f));
        art.porcelain.SetColor("_BaseColor", new Color(0.49f, 0.57f, 0.56f));
        art.porcelain.SetFloat("_Wear", 0.32f);
        art.glass.SetColor("_BaseColor", new Color(0.095f, 0.18f, 0.23f));
        art.glass.SetColor("_Accent", new Color(0.17f, 0.45f, 0.63f));
        art.glass.SetFloat("_Metallic", 0.31f);
        art.glass.SetFloat("_ClearCoat", 0.83f);
        art.glass.SetFloat("_Glow", 0.11f);
        art.glass.SetFloat("_NormalStrength", 0.018f);
        art.glass.SetFloat("_Wear", 0.06f);
        BuildArrivals();
        BuildMarket();
        BuildSkyline();
        BuildUtilityYard();
        BuildStreetDetail();
        grade = Root.gameObject.AddComponent<Volume>();
        grade.isGlobal = true;
        grade.priority = 8;
        grade.weight = 0;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.Add<ColorAdjustments>().postExposure.Override(0.51f);
        profile.Add<WhiteBalance>().temperature.Override(8);
        grade.sharedProfile = profile;
        owned.Add(profile);
    }

    public Vector3 Local(Vector2 p, float height = 0)
    {
        return inverse * (DawnportLayout.Ground(planet, p, height) - origin);
    }

    Vector3 Foundation(Vector2 at, Vector2 size)
    {
        Vector3 p = Local(at);
        // Let the foundation descend into the slope so doors and pavement stay grounded.
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            p.y = Mathf.Max(p.y, Local(at + new Vector2(x * size.x, z * size.y) * 0.48f).y);
        return p;
    }

    void Solid(FrontierArt.Batch batch, Vector3 p, Vector3 size, int material)
    {
        batch.Box(p, size, material);
        obstacles.Add(new Bounds(p, size));
    }

    void BuildArrivals()
    {
        var batch = new FrontierArt.Batch();
        Vector3 gate = Local(new Vector2(0, 98));
        for (int side = -1; side <= 1; side += 2)
        {
            var p = Local(new Vector2(side * 8.4f, 98));
            Solid(batch, p + Vector3.up * 2.85f, new Vector3(1.45f, 6.5f, 1.55f), Metal);
            batch.Box(p + new Vector3(0, 3.1f, 0.84f), new Vector3(0.30f, 4.9f, 0.07f), Cyan);
            batch.Box(p + Vector3.up * 6.02f, new Vector3(2.3f, 0.6f, 2.4f), Ceramic);
        }
        Solid(batch, gate + Vector3.up * 6.1f, new Vector3(18.2f, 1.65f, 1.3f), Charcoal);
        batch.Box(gate + new Vector3(0, 5.45f, 0.68f), new Vector3(15.8f, 0.085f, 0.14f), Amber);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4;
            Vector2 p = DawnportLayout.LandingPad + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 10.6f;
            batch.Cylinder(Local(p, 0.14f), 0.24f, 0.30f, Metal);
            batch.Cylinder(Local(p, 0.32f), 0.18f, 0.10f, i % 2 == 0 ? Cyan : Amber);
        }
        Kiosk(batch, DawnportLayout.NoticeBoard, "DISPATCH", Cyan);
        art.Render(Root, batch, "Arrivals gate and docking lights");
        Sign(gate + new Vector3(0, 7.14f, 0.76f), 5.55f, 3.7f);
        Label("ARRIVALS", gate + new Vector3(-6.3f, 6.18f, 0.73f), 0.19f);
        Label("PELAGOS", gate + new Vector3(6.3f, 6.18f, 0.73f), 0.19f);
    }

    void BuildMarket()
    {
        var batch = new FrontierArt.Batch();
        Canopy(batch, new Vector2(-22, 59), 14, 14, 4, Amber);
        Canopy(batch, new Vector2(24, 71), 14, 16, 5, Cyan);
        Canopy(batch, new Vector2(-22, 80), 12, 9, 3.6f, Violet);

        for (int i = 0; i < 4; i++)
        {
            Vector3 p = Local(new Vector2(-24, 54 + i * 3.1f));
            Solid(batch, p + Vector3.up * 0.46f, new Vector3(3.1f, 0.92f, 1.65f), Ceramic);
            batch.Box(p + new Vector3(0, 0.91f, 0), new Vector3(3.25f, 0.16f, 1.78f), Charcoal);
            for (int j = 0; j < 3; j++)
                batch.Box(
                    p + new Vector3(j * 0.67f - 0.67f, 1.12f, -0.16f),
                    new Vector3(0.53f, 0.29f, 0.62f),
                    (j + i) % 2 == 0 ? Amber : Solar
                );
        }
        for (int i = 0; i < 4; i++)
            Cargo(batch, new Vector2(25 + i % 2 * 2.1f, 63 + i / 2 * 2.2f), i);
        OutfitGarage(batch);
        Kiosk(batch, DawnportLayout.Exchange, "EXCHANGE", Amber);
        Kiosk(batch, DawnportLayout.Garage, "GARAGE", Cyan);
        Kiosk(batch, new Vector2(11, 15), "FREIGHT", Amber);
        Kiosk(batch, new Vector2(-10, 3), "RECEIVER", Cyan);
        art.Render(Root, batch, "Open market, garage and freight desks");
    }

    public void WelcomeLantern()
    {
        if (LanternWelcomed)
            return;
        LanternWelcomed = true;
        var p = Local(new Vector2(20.7f, 78.55f), 2.9f);
        var batch = new FrontierArt.Batch();
        // Hung inside the garage canopy, clear of the pedestrian approach.
        batch.Box(p + Vector3.up * 0.46f, new Vector3(3.48f, 0.10f, 0.16f), Metal);
        for (int side = -1; side <= 1; side += 2)
            batch.Box(
                p + new Vector3(side * 1.46f, 0.85f, 0),
                new Vector3(0.045f, 0.84f, 0.045f),
                Metal
            );
        batch.Box(p, new Vector3(3.36f, 0.88f, 0.11f), Charcoal);
        var mark = p + new Vector3(-1.27f, 0, 0.065f);
        batch.Box(mark, new Vector3(0.12f, 0.47f, 0.025f), Amber);
        batch.Box(mark, new Vector3(0.47f, 0.12f, 0.025f), Amber);
        art.Render(Root, batch, "Lantern rescue crew welcome board");
        Label("LANTERN 07", p + new Vector3(0.25f, 0.17f, 0.08f), 0.086f);
        Label("SIX HOME  /  RELIEF RATES", p + new Vector3(0.22f, -0.18f, 0.08f), 0.042f);
    }

    void OutfitGarage(FrontierArt.Batch batch)
    {
        Vector3 workbench = Local(new Vector2(30, 72));
        Solid(batch, workbench + Vector3.up * 0.54f, new Vector3(1.24f, 1.14f, 7), Metal);
        batch.Box(workbench + Vector3.up * 1.13f, new Vector3(1.42f, 0.16f, 7.1f), Charcoal);
        for (int bay = -1; bay <= 1; bay++)
        {
            var toolBay = workbench + new Vector3(0.28f, 1.94f, bay * 2.24f);
            batch.Box(toolBay, new Vector3(0.18f, 1.55f, 2.07f), Charcoal);
            batch.Box(
                toolBay + new Vector3(-0.12f, 0.65f, 0),
                new Vector3(0.08f, 0.06f, 1.82f),
                Cyan
            );
            for (int item = -2; item <= 2; item++)
                batch.Box(
                    toolBay + new Vector3(-0.16f, -0.16f, item * 0.31f),
                    new Vector3(0.14f, 0.55f + (item + 2) * 0.075f, 0.14f),
                    (item + bay) % 2 == 0 ? Metal : Amber
                );
        }
        Vector3 inspection = Local(new Vector2(24.7f, 73));
        // The low inspection rails leave the street-facing kiosk and workshop aisle open.
        for (int side = -1; side <= 1; side += 2)
        {
            var rail = inspection + new Vector3(side * 0.98f, 0.24f, 0);
            Solid(batch, rail, new Vector3(0.42f, 0.50f, 5.64f), Metal);
            batch.Box(rail + Vector3.up * 0.27f, new Vector3(0.27f, 0.065f, 4.46f), Amber);
        }
        Vector3 fascia =
            Foundation(new Vector2(24, 71), new Vector2(14, 16)) + new Vector3(0, 4.73f, 8.04f);
        batch.Box(fascia, new Vector3(7.65f, 0.75f, 0.30f), Charcoal);
        batch.Box(
            fascia + new Vector3(0, -0.32f, 0.155f),
            new Vector3(7.12f, 0.065f, 0.025f),
            Cyan
        );
        Label("ROVER SERVICE", fascia + Vector3.forward * 0.16f, 0.155f);
    }

    void BuildSkyline()
    {
        var batch = new FrontierArt.Batch();
        Tower(batch, new Vector2(-32, 33), new Vector2(17, 18), 22, Amber);
        Tower(batch, new Vector2(31, 35), new Vector2(17, 17), 27, Cyan, true);
        Tower(batch, new Vector2(31, -1), new Vector2(15, 17), 16, Violet);
        Tower(batch, new Vector2(-29, -6), new Vector2(18, 17), 19, Cyan);
        Tower(batch, new Vector2(-12, -36), new Vector2(11, 12), 11, Amber);
        Tower(batch, new Vector2(21, -33), new Vector2(16, 13), 13, Solar);

        Vector3 link = Local(new Vector2(0, 32), 13.6f);
        Solid(batch, link, new Vector3(51, 2.45f, 3.8f), Metal);
        batch.Box(link + Vector3.up * 1.35f, new Vector3(51.6f, 0.45f, 4.4f), Ceramic);
        for (int i = -8; i <= 8; i++)
        {
            batch.Box(
                link + new Vector3(i * 2.9f, 0.17f, 1.94f),
                new Vector3(2.55f, 1.47f, 0.12f),
                Glass
            );
            batch.Box(
                link + new Vector3(i * 2.9f, 0.17f, -1.94f),
                new Vector3(2.55f, 1.47f, 0.12f),
                Glass
            );
        }
        batch.Box(link + new Vector3(0, -1.03f, 1.99f), new Vector3(49, 0.09f, 0.11f), Cyan);
        art.Render(Root, batch, "Terraced habitats and elevated skybridge");
    }

    void Tower(
        FrontierArt.Batch batch,
        Vector2 at,
        Vector2 size,
        float height,
        int accent,
        bool controlTower = false
    )
    {
        Vector3 p = Foundation(at, size);
        Solid(
            batch,
            p + Vector3.up * (height * 0.5f - 2),
            new Vector3(size.x, height + 4, size.y),
            Ceramic
        );
        batch.Box(
            p + Vector3.up * 0.36f,
            new Vector3(size.x + 0.45f, 1.55f, size.y + 0.45f),
            Metal
        );
        batch.Box(
            p + Vector3.up * (height + 0.3f),
            new Vector3(size.x + 0.55f, 0.95f, size.y + 0.55f),
            Metal
        );
        if (controlTower)
            TrafficControl(batch, p + Vector3.up * height);
        else
        {
            batch.Box(
                p + Vector3.up * (height + 2.3f),
                new Vector3(size.x * 0.58f, 4.1f, size.y * 0.63f),
                Ceramic
            );
            batch.Box(
                p + Vector3.up * (height + 4.42f),
                new Vector3(size.x * 0.63f, 0.32f, size.y * 0.72f),
                Solar
            );
        }
        batch.Box(
            p + new Vector3(0, height + 0.46f, size.y * 0.52f),
            new Vector3(size.x * 0.8f, 0.12f, 0.12f),
            accent
        );
        int floors = Mathf.FloorToInt(height / 3);
        for (int floor = 0; floor < floors; floor++)
        {
            float y = 2.1f + floor * 2.95f;
            for (int side = -1; side <= 1; side += 2)
            {
                var offset = p + new Vector3(0, y, side * (size.y * 0.5f + 0.055f));
                batch.Box(offset, new Vector3(size.x * 0.84f, 1.7f, 0.35f), Charcoal);
                for (int window = -2; window <= 2; window++)
                {
                    var pane = offset + new Vector3(window * size.x * 0.157f, 0.08f, side * 0.198f);
                    batch.Box(pane, new Vector3(size.x * 0.141f, 1.26f, 0.075f), Glass);
                    if ((window * 3 + floor + side + 8) % 5 == 0)
                        batch.Box(
                            pane + new Vector3(0, 0.37f, side * 0.043f),
                            new Vector3(size.x * 0.113f, 0.07f, 0.022f),
                            Amber
                        );
                }
                offset = p + new Vector3(side * (size.x * 0.5f + 0.055f), y, 0);
                batch.Box(offset, new Vector3(0.36f, 1.68f, size.y * 0.82f), Charcoal);
                for (int window = -1; window <= 1; window++)
                    batch.Box(
                        offset + new Vector3(side * 0.19f, 0.08f, window * size.y * 0.24f),
                        new Vector3(0.09f, 1.25f, size.y * 0.215f),
                        Glass
                    );
            }
            batch.Box(
                p + Vector3.up * (y - 1.05f),
                new Vector3(size.x + 0.18f, 0.15f, size.y + 0.18f),
                Metal
            );
        }
        for (int i = -1; i <= 1; i += 2)
        {
            batch.Box(
                p + new Vector3(i * size.x * 0.44f, height * 0.52f, size.y * 0.49f),
                new Vector3(0.52f, height, 0.70f),
                Metal
            );
            batch.Box(
                p + new Vector3(i * size.x * 0.44f, height * 0.52f, size.y * 0.55f),
                new Vector3(0.12f, height * 0.73f, 0.08f),
                accent
            );
        }
        batch.Box(p + new Vector3(0, 1.4f, size.y * 0.51f), new Vector3(2.85f, 3, 0.46f), Charcoal);
        batch.Box(p + new Vector3(0, 3.06f, size.y * 0.54f), new Vector3(3.2f, 0.15f, 0.52f), Cyan);
        // Cantilevered entrance shading and rooftop plant distinguish the port buildings.
        batch.Box(
            p + new Vector3(0, 3.45f, size.y * 0.54f),
            new Vector3(size.x * 0.71f, 0.26f, 2.85f),
            Metal
        );
        batch.Box(
            p + new Vector3(0, 3.32f, size.y * 0.55f + 0.75f),
            new Vector3(size.x * 0.6f, 0.05f, 0.18f),
            accent
        );
        for (int j = -1; j <= 1; j++)
        {
            var plant = p + new Vector3(j * size.x * 0.17f, height + 1.3f, -size.y * 0.35f);
            batch.Box(plant, new Vector3(size.x * 0.11f, 1.65f, size.y * 0.22f), Metal);
            batch.Box(
                plant + Vector3.up * 0.86f,
                new Vector3(size.x * 0.127f, 0.14f, size.y * 0.244f),
                Solar
            );
        }
        if (!controlTower)
        {
            batch.Cylinder(p + new Vector3(size.x * 0.18f, height + 5.8f, 0), 0.076f, 3.2f, Metal);
            batch.Orb(
                p + new Vector3(size.x * 0.18f, height + 7.36f, 0),
                Vector3.one * 0.19f,
                Amber
            );
        }
    }

    void TrafficControl(FrontierArt.Batch batch, Vector3 roof)
    {
        batch.Cylinder(roof + Vector3.up * 1.25f, 3.02f, 2.5f, Metal);
        batch.Cylinder(roof + Vector3.up * 2.38f, 5.18f, 0.72f, Ceramic);
        batch.Cylinder(roof + Vector3.up * 3.78f, 4.84f, 2.68f, Glass);
        batch.Cylinder(roof + Vector3.up * 5.04f, 5.34f, 0.54f, Ceramic);
        batch.Cylinder(roof + Vector3.up * 5.38f, 4.67f, 0.26f, Solar);
        batch.Ring(roof + Vector3.up * 2.73f, 5.09f, 0.08f, Cyan, 32);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI / 6;
            Vector3 pillar = roof + new Vector3(Mathf.Cos(a) * 4.81f, 3.8f, Mathf.Sin(a) * 4.81f);
            batch.Box(pillar, new Vector3(0.20f, 2.65f, 0.20f), Charcoal);
        }
        batch.Cylinder(roof + Vector3.up * 6.28f, 0.63f, 1.66f, Metal);
        batch.Orb(roof + Vector3.up * 7.34f, new Vector3(2.46f, 1.49f, 2.46f), Ceramic);
        batch.Cylinder(roof + Vector3.up * 8.61f, 0.068f, 1.42f, Metal);
        batch.Orb(roof + Vector3.up * 9.36f, Vector3.one * 0.23f, Amber);
        obstacles.Add(new Bounds(roof + Vector3.up * 3.4f, new Vector3(10.68f, 5.55f, 10.68f)));
    }

    void Canopy(
        FrontierArt.Batch batch,
        Vector2 at,
        float width,
        float depth,
        float height,
        int accent
    )
    {
        Vector3 p = Foundation(at, new Vector2(width, depth));
        Solid(batch, p + Vector3.up * height, new Vector3(width, 0.32f, depth), Ceramic);
        batch.Box(
            p + new Vector3(0, height - 0.19f, depth * 0.49f),
            new Vector3(width, 0.36f, 0.38f),
            accent
        );
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            Vector3 basePoint = Local(at + new Vector2(x * width * 0.45f, z * depth * 0.43f));
            float h = p.y + height - basePoint.y;
            Solid(batch, basePoint + Vector3.up * (h * 0.5f), new Vector3(0.43f, h, 0.43f), Metal);
            batch.Box(basePoint + Vector3.up * 0.45f, new Vector3(0.6f, 0.85f, 0.6f), accent);
        }
        for (int i = -1; i <= 1; i++)
            batch.Box(
                p + new Vector3(i * width * 0.23f, height - 0.2f, 0),
                new Vector3(0.08f, 0.07f, depth * 0.77f),
                Cyan
            );
    }

    void BuildUtilityYard()
    {
        var batch = new FrontierArt.Batch();
        foreach (var point in new[] { new Vector2(-38, 22), new Vector2(42, 29) })
        {
            Kiosk(batch, point, "POWER", Cyan);
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = Local(point + new Vector2((point.x < 0 ? -1 : 1) * 5, i * 4.7f - 3.1f));
                Solid(batch, p + Vector3.up * 0.75f, new Vector3(1.4f, 1.5f, 1.4f), Metal);
                batch.Box(
                    p + Vector3.up * 2.35f,
                    new Vector3(3.9f, 0.16f, 3.7f),
                    Solar,
                    Quaternion.Euler(19, 0, 12)
                );
                for (int k = -2; k <= 2; k++)
                    batch.Box(
                        p + new Vector3(k * 0.61f, 2.47f, 0),
                        new Vector3(0.025f, 0.07f, 3.56f),
                        Cyan,
                        Quaternion.Euler(19, 0, 12)
                    );
            }
        }
        Vector3 antenna = Local(new Vector2(-39, -35));
        Solid(batch, antenna + Vector3.up * 3.45f, new Vector3(1.9f, 7.7f, 1.9f), Metal);
        batch.Cylinder(
            antenna + Vector3.up * 8.6f,
            2.65f,
            0.38f,
            Ceramic,
            Quaternion.Euler(32, 0, 0)
        );
        batch.Cylinder(antenna + Vector3.up * 9.3f, 0.18f, 1.35f, Cyan, Quaternion.Euler(32, 0, 0));
        Kiosk(batch, new Vector2(-35, -35), "RIDGE ARRAY", Amber);
        for (int i = 0; i < 6; i++)
            Cargo(batch, new Vector2(15 + (i % 3) * 3, 8 + (i / 3) * 3), i);
        art.Render(Root, batch, "Solar substations and logistics yard");
    }

    void BuildStreetDetail()
    {
        var batch = new FrontierArt.Batch();
        var lights = new List<Light>();
        var plants = new SurfaceArt.Geometry();
        for (int i = 0; i < 11; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            Vector3 p = Local(new Vector2(side * 6.15f, -33 + i * 12));
            batch.Cylinder(p + Vector3.up * 0.36f, 0.19f, 0.72f, Metal);
            batch.Cylinder(p + Vector3.up * 2.52f, 0.078f, 4.9f, Charcoal);
            batch.Beam(
                p + Vector3.up * 4.8f,
                p + new Vector3(-side * 0.95f, 5.1f, 0),
                0.12f,
                Metal
            );
            Vector3 head = p + new Vector3(-side, 5.05f, 0);
            batch.Box(head, new Vector3(0.85f, 0.17f, 0.42f), Metal);
            batch.Box(head - Vector3.up * 0.09f, new Vector3(0.66f, 0.055f, 0.28f), Amber);
            if (i % 3 == 1)
            {
                lights.Add(Lamp(head - Vector3.up * 0.18f, new Color(1, 0.77f, 0.56f), 6, 11));
            }
        }
        // Rest pockets and planters on the outside of the pedestrian routes.
        for (int i = 0; i < 10; i++)
        {
            float side = i % 2 == 0 ? -1 : 1;
            Vector3 p = Local(new Vector2(side * 10.8f, 35 + i / 2 * 8.8f));
            Solid(batch, p + Vector3.up * 0.26f, new Vector3(1.35f, 0.52f, 2.55f), Ceramic);
            batch.Box(p + Vector3.up * 0.54f, new Vector3(1.17f, 0.08f, 2.34f), Charcoal);
            for (int k = 0; k < 4; k++)
            {
                float z = k * 0.52f - 0.77f;
                Vector3 stem = p + new Vector3(Mathf.Sin(k * 3.3f) * 0.20f, 0.58f, z);
                for (int n = 0; n < 9; n++)
                {
                    float angle = n * 2.39996f + k;
                    Vector3 direction = new Vector3(
                        Mathf.Cos(angle),
                        0.65f + (n % 3) * 0.28f,
                        Mathf.Sin(angle)
                    );
                    SurfaceFlora.Leaf(
                        plants,
                        stem + Vector3.up * 0.025f * n,
                        direction,
                        Vector3.up,
                        0.075f + (n % 3) * 0.018f,
                        0.48f + (n % 4) * 0.115f,
                        Color.Lerp(
                            new Color(0.14f, 0.32f, 0.11f),
                            new Color(0.41f, 0.52f, 0.13f),
                            (n % 4) / 3f
                        )
                    );
                }
            }
        }
        lights.Add(Lamp(Local(new Vector2(-21, 58), 3.75f), new Color(1, 0.77f, 0.47f), 11, 13));
        lights.Add(Lamp(Local(new Vector2(21, 72), 4.8f), new Color(0.52f, 0.78f, 1), 8, 13));
        pools = lights.ToArray();
        streetDetail = art.Render(Root, batch, "Lamp standards and street furniture");
        var leafMesh = plants.Mesh("Dawnport / planted fern beds");
        var leafMaterial = new Material(Shader.Find("Orbit/AlienFlora"));
        leafMaterial.SetTexture("_LeafMap", Resources.Load<Texture2D>("Surfaces/alien_leaf_v1"));
        owned.Add(leafMesh);
        owned.Add(leafMaterial);
        var planters = new GameObject("Planted fern beds");
        planters.transform.SetParent(streetDetail, false);
        planters.AddComponent<MeshFilter>().sharedMesh = leafMesh;
        planters.AddComponent<MeshRenderer>().sharedMaterial = leafMaterial;
    }

    Light Lamp(Vector3 position, Color color, float intensity, float range)
    {
        var light = new GameObject("Dawnport light pool").AddComponent<Light>();
        light.transform.SetParent(Root, false);
        light.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(90, 0, 0));
        light.type = LightType.Spot;
        light.spotAngle = 116;
        light.innerSpotAngle = 72;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        return light;
    }

    void Cargo(FrontierArt.Batch batch, Vector2 at, int variant)
    {
        Vector3 p = Local(at);
        Solid(
            batch,
            p + Vector3.up * 0.76f,
            new Vector3(1.84f, 1.63f, 1.54f),
            variant % 2 == 0 ? Metal : Amber
        );
        for (int i = -1; i <= 1; i++)
            batch.Box(
                p + new Vector3(i * 0.61f, 0.77f, 0.74f),
                new Vector3(0.082f, 1.55f, 0.15f),
                Charcoal
            );
        batch.Box(p + new Vector3(0, 0.97f, 0.805f), new Vector3(0.61f, 0.24f, 0.04f), Ceramic);
    }

    void Kiosk(FrontierArt.Batch batch, Vector2 at, string name, int glow)
    {
        Vector3 p = Local(at);
        Solid(batch, p + Vector3.up * 0.56f, new Vector3(0.68f, 1.21f, 0.46f), Metal);
        batch.Box(
            p + new Vector3(0, 1.23f, 0.08f),
            new Vector3(0.84f, 0.47f, 0.20f),
            Charcoal,
            Quaternion.Euler(-11, 0, 0)
        );
        batch.Box(
            p + new Vector3(0, 1.23f, 0.197f),
            new Vector3(0.69f, 0.30f, 0.02f),
            glow,
            Quaternion.Euler(-11, 0, 0)
        );
        float width = Mathf.Clamp(name.Length * 0.145f + 0.17f, 0.82f, 1.84f);
        Solid(batch, p + new Vector3(0, 1.64f, 0.10f), new Vector3(width, 0.29f, 0.22f), Charcoal);
        batch.Box(p + new Vector3(0, 1.5f, 0.214f), new Vector3(width, 0.032f, 0.023f), glow);
        kioskLabels.Add(Label(name, p + new Vector3(0, 1.65f, 0.224f), 0.057f, width - .14f));
    }

    void RefreshFont(Font updated)
    {
        if (updated == letteringFont)
            lettering.mainTexture = updated.material.mainTexture;
    }

    MeshRenderer Label(string text, Vector3 p, float size, float width = float.PositiveInfinity)
    {
        var label = new GameObject(text).AddComponent<TextMesh>();
        label.transform.SetParent(Root, false);
        label.transform.SetLocalPositionAndRotation(p, Quaternion.Euler(0, 180, 0));
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.font = letteringFont;
        label.fontSize = 64;
        label.characterSize = 1;
        label.color = new Color(0.84f, 0.94f, 0.95f);
        label.text = text;
        var renderer = label.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = lettering;
        Vector3 glyphs = renderer.localBounds.size;
        float height = size * 2.5f;
        float scale = height / (glyphs.y > .001f ? glyphs.y : 4.8f);
        if (glyphs.x > .001f)
            scale = Mathf.Min(scale, width / glyphs.x);
        label.transform.localScale = Vector3.one * scale;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    void Sign(Vector3 p, float width, float height)
    {
        var image = Resources.Load<Texture2D>("Surfaces/dawnport_transit_v1");
        if (image == null)
        {
            Label("DAWNPORT", p, 0.53f);
            return;
        }
        var mesh = new Mesh { name = "Dawnport transit panel" };
        mesh.vertices = new[]
        {
            new Vector3(-width / 2, -height / 2, 0),
            new Vector3(width / 2, -height / 2, 0),
            new Vector3(width / 2, height / 2, 0),
            new Vector3(-width / 2, height / 2, 0),
        };
        mesh.uv = new[] { Vector2.right, Vector2.zero, Vector2.up, Vector2.one };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetTexture("_BaseMap", image);
        material.SetTexture("_EmissionMap", image);
        material.SetColor("_EmissionColor", Color.white * 0.45f);
        material.EnableKeyword("_EMISSION");
        material.SetFloat("_Cull", (float)CullMode.Back);
        material.SetFloat("_Smoothness", 0.32f);
        owned.Add(mesh);
        owned.Add(material);
        var panel = new GameObject("Transit authority illustrated sign");
        panel.transform.SetParent(Root, false);
        panel.transform.localPosition = p;
        panel.AddComponent<MeshFilter>().sharedMesh = mesh;
        panel.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    public Transform Vehicle(bool aerial)
    {
        var batch = new FrontierArt.Batch();
        if (aerial)
        {
            batch.Add(
                ProductionGeometry.PressureHull,
                Vector3.zero,
                new Vector3(1.65f, 1.8f, 3.05f),
                Ceramic
            );
            batch.Box(new Vector3(0, 0.14f, -0.25f), new Vector3(3.8f, 0.16f, 1.5f), Metal);
            for (int side = -1; side <= 1; side += 2)
            {
                batch.Add(
                    ProductionGeometry.PressureHull,
                    new Vector3(side * 1.56f, 0.02f, -0.14f),
                    new Vector3(0.76f, 0.8f, 1.75f),
                    Metal
                );
                batch.Box(
                    new Vector3(side * 1.62f, -0.24f, -0.23f),
                    new Vector3(0.37f, 0.095f, 0.54f),
                    Cyan
                );
            }
            batch.Box(new Vector3(0, 0.4f, 0.35f), new Vector3(0.78f, 0.32f, 1.32f), Glass);
        }
        else
        {
            batch.Box(new Vector3(0, 0.57f, 0), new Vector3(1.68f, 0.65f, 3.55f), Metal);
            batch.Box(new Vector3(0, 1.2f, 0.95f), new Vector3(1.52f, 0.76f, 1.4f), Ceramic);
            batch.Box(
                new Vector3(0, 1.35f, 1.59f),
                new Vector3(1.33f, 0.47f, 0.12f),
                Glass,
                Quaternion.Euler(-15, 0, 0)
            );
            batch.Box(new Vector3(0, 1.18f, -0.65f), new Vector3(1.44f, 1.05f, 1.59f), Amber);
            batch.Box(new Vector3(0, 0.66f, 1.805f), new Vector3(1.47f, 0.10f, 0.095f), Cyan);
            batch.Box(new Vector3(0, 0.67f, -1.805f), new Vector3(1.43f, 0.09f, 0.095f), Violet);
            for (int side = -1; side <= 1; side += 2)
            {
                batch.Box(
                    new Vector3(side * 0.67f, 0.23f, 0),
                    new Vector3(0.27f, 0.23f, 2.3f),
                    Charcoal
                );
                batch.Box(
                    new Vector3(side * 0.67f, 0.08f, 0),
                    new Vector3(0.16f, 0.08f, 1.8f),
                    Cyan
                );
            }
        }
        return art.Render(Root, batch, aerial ? "Courier drone" : "Hover freight hauler");
    }

    public void SetDetail(float distance, int quality)
    {
        streetDetail.gameObject.SetActive(distance < 235);
        grade.weight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(107, 220, distance));
        foreach (var lamp in pools)
            lamp.enabled = quality > 0 && distance < 153;
    }

    public void UpdateKioskLabels(Vector3 viewer)
    {
        foreach (var label in kioskLabels)
        {
            Vector3 offset = viewer - label.transform.position;
            label.enabled =
                offset.sqrMagnitude < 105 * 105
                && offset.sqrMagnitude > .24f * .24f
                && Vector3.Dot(offset, -label.transform.forward) > 0;
        }
    }

    public Vector3 Resolve(Vector3 world, float radius) =>
        StructureContacts.Resolve(Root, obstacles, world, radius);

    public Vector3 ClearCamera(Vector3 focus, Vector3 camera) =>
        StructureContacts.ClearCamera(Root, obstacles, focus, camera);

    public void Dispose()
    {
        Font.textureRebuilt -= RefreshFont;
        if (Root != null)
            UnityEngine.Object.Destroy(Root.gameObject);
        art.Dispose();
        foreach (var asset in owned)
            UnityEngine.Object.Destroy(asset);
        owned.Clear();
    }
}
