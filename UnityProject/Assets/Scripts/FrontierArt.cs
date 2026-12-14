using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Batched, original hard-surface geometry: one mesh per material, shared between city instances.
public sealed class FrontierArt : IDisposable
{
    public readonly Material armor,
        porcelain,
        dark,
        glass,
        cyan,
        gold,
        violet,
        solar,
        star,
        beamCyan,
        beamViolet,
        beamOrange,
        canopy,
        alienMetal;
    readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
    readonly Dictionary<string, Mesh[]> cached = new Dictionary<string, Mesh[]>();
    Mesh surveyEngineSleeve,
        launchPad;
    Material launchPadFinish;
    static Mesh cube,
        cylinder,
        sphere,
        pressureHull;
    public static readonly Color[] Paints =
    {
        new Color(.34f, .43f, .48f),
        new Color(.075f, .18f, .24f),
        new Color(.50f, .15f, .055f),
        new Color(.25f, .10f, .34f),
    };

    public FrontierArt()
    {
        armor = Material(new Color(.19f, .26f, .32f), .8f);
        porcelain = Material(new Color(.65f, .73f, .76f), .08f);
        dark = Material(new Color(.025f, .045f, .064f), .06f);
        dark.SetFloat("_Smoothness", .18f);
        dark.SetFloat("_Wear", .12f);
        glass = Material(new Color(.025f, .07f, .105f), .9f, 1);
        cyan = Material(new Color(.08f, .35f, .42f), .65f, 0, 1.6f);
        gold = Material(new Color(.7f, .27f, .045f), .75f, 0, .45f);
        violet = Material(new Color(.19f, .07f, .29f), .65f, 0, 1.5f);
        solar = Material(new Color(.035f, .095f, .17f), .85f);
        star = Own(new Material(Shader.Find("Orbit/FrontierStar")));
        beamCyan = Beam(new Color(.1f, 1, 1) * 3);
        beamViolet = Beam(new Color(1, .08f, .45f) * 4);
        beamOrange = Beam(new Color(1, .35f, .03f) * 3);
        canopy = Own(ProductionMaterials.Create(new Color(.018f, .055f, .08f), .12f, .94f));
        canopy.SetFloat("_ClearCoat", 1);
        canopy.SetFloat("_Wear", 0);
        canopy.SetFloat("_NormalStrength", .015f);
        alienMetal = Material(new Color(.095f, .035f, .16f), .48f);
        InitMeshes();
    }

    T Own<T>(T obj)
        where T : UnityEngine.Object
    {
        owned.Add(obj);
        return obj;
    }

    Material Beam(Color c)
    {
        var m = Own(new Material(Shader.Find("Orbit/Glow")));
        m.SetColor("_Color", c);
        return m;
    }

    Material Material(Color c, float metal, float windows = 0, float emission = 0)
    {
        return Own(
            ProductionMaterials.Create(c, metal, windows > 0 ? .82f : .5f, windows, emission)
        );
    }

    static void InitMeshes()
    {
        if (cube != null)
            return;
        cube = ProductionGeometry.BeveledBox;
        pressureHull = ProductionGeometry.PressureHull;
        var sample = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder = sample.GetComponent<MeshFilter>().sharedMesh;
        UnityEngine.Object.Destroy(sample);
        sample = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere = sample.GetComponent<MeshFilter>().sharedMesh;
        UnityEngine.Object.Destroy(sample);
    }

    public sealed class Batch
    {
        public readonly List<CombineInstance>[] parts = new List<CombineInstance>[8];

        public Batch()
        {
            for (int i = 0; i < parts.Length; i++)
                parts[i] = new List<CombineInstance>();
        }

        public void Add(
            Mesh mesh,
            Vector3 p,
            Vector3 scale,
            int mat,
            Quaternion rotation = default(Quaternion)
        )
        {
            if (rotation == default(Quaternion))
                rotation = Quaternion.identity;
            parts[mat]
                .Add(
                    new CombineInstance
                    {
                        mesh = mesh,
                        transform = Matrix4x4.TRS(p, rotation, scale),
                    }
                );
        }

        public void Box(Vector3 p, Vector3 size, int mat, Quaternion rotation = default(Quaternion))
        {
            Add(cube, p, size, mat, rotation);
        }

        public void Cylinder(
            Vector3 p,
            float radius,
            float height,
            int mat,
            Quaternion rotation = default(Quaternion)
        )
        {
            Add(cylinder, p, new Vector3(radius * 2, height * .5f, radius * 2), mat, rotation);
        }

        public void Orb(Vector3 p, Vector3 size, int mat)
        {
            Add(sphere, p, size, mat);
        }

        public void Beam(Vector3 from, Vector3 to, float width, int mat)
        {
            Box(
                (from + to) * .5f,
                new Vector3(width, (to - from).magnitude, width),
                mat,
                Quaternion.FromToRotation(Vector3.up, to - from)
            );
        }

        public void Ring(Vector3 center, float radius, float width, int mat, int segments = 40)
        {
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments,
                    b = (i + 1) * Mathf.PI * 2 / segments;
                Beam(
                    center + new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius),
                    center + new Vector3(Mathf.Cos(b) * radius, 0, Mathf.Sin(b) * radius),
                    width,
                    mat
                );
            }
        }
    }

    Material[] Materials
    {
        get { return new[] { armor, porcelain, dark, glass, cyan, gold, violet, solar }; }
    }

    Mesh[] Compile(Batch b, string key)
    {
        if (cached.TryGetValue(key, out var meshes))
            return meshes;
        meshes = new Mesh[8];
        for (int i = 0; i < 8; i++)
            if (b.parts[i].Count > 0)
            {
                var m = Own(
                    new Mesh
                    {
                        name = "Batched frontier / " + key + " / " + i,
                        indexFormat = IndexFormat.UInt32,
                    }
                );
                m.CombineMeshes(b.parts[i].ToArray(), true, true);
                m.RecalculateBounds();
                meshes[i] = m;
            }
        cached.Add(key, meshes);
        return meshes;
    }

    public Transform Render(
        Transform parent,
        Mesh[] meshes,
        string name,
        int layer = 0,
        Material paint = null
    )
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.gameObject.layer = layer;
        var materials = Materials;
        for (int i = 0; i < meshes.Length; i++)
            if (meshes[i] != null)
            {
                var g = new GameObject("Combined surface " + i);
                g.layer = layer;
                g.transform.SetParent(root, false);
                g.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial =
                    i == 1 && paint != null ? paint
                    : i == 3 && System.Array.IndexOf(CivilizationModel.HullNames, name) >= 0
                        ? canopy
                    : materials[i];
                r.shadowCastingMode = ShadowCastingMode.On;
            }
        return root;
    }

    public Transform Render(Transform parent, Batch batch, string name)
    {
        return Render(parent, Compile(batch, name), name);
    }

    public Material Coating(int palette)
    {
        return Material(Paints[Mathf.Clamp(palette, 0, 3)], .18f);
    }

    public float Radius(int kind)
    {
        return kind == 0 ? 14
            : kind == 1 ? 24
            : kind == 2 ? 19
            : kind == 3 ? 24
            : kind == 4 ? 18
            : kind == 5 ? 25
            : kind == 6 ? 29
            : 16;
    }

    public Transform District(Transform parent, int kind, int layer = 0)
    {
        if (kind == 5)
        {
            if (launchPad == null)
            {
                launchPad = Own(AuroraGroundSupport.Build());
                launchPadFinish = Own(new Material(Resources.Load<Shader>("RoverCoachwork")));
                launchPadFinish.SetTexture(
                    "_Marks",
                    Resources.Load<Texture2D>("WayfarerUI/AuroraHullMarks")
                );
                launchPadFinish.SetTexture(
                    "_Deck",
                    Resources.Load<Texture2D>("Surfaces/dawnport_pavement_v1")
                );
            }
            var pad = new GameObject(CivilizationModel.DistrictNames[kind]);
            pad.transform.SetParent(parent, false);
            pad.layer = layer;
            pad.AddComponent<MeshFilter>().sharedMesh = launchPad;
            pad.AddComponent<MeshRenderer>().sharedMaterial = launchPadFinish;
            return pad.transform;
        }
        string key = "district" + kind;
        if (cached.TryGetValue(key, out var old))
            return Render(parent, old, CivilizationModel.DistrictNames[kind], layer);
        var b = new Batch();
        float radius = Radius(kind);
        b.Cylinder(new Vector3(0, -12, 0), radius, 24, 0, default(Quaternion));
        b.Ring(new Vector3(0, .06f, 0), radius - .5f, .15f, 4);
        for (int k = 0; k < 4; k++)
        {
            float a = k * Mathf.PI * .5f;
            b.Box(
                new Vector3(Mathf.Cos(a) * (radius - 1), .1f, Mathf.Sin(a) * (radius - 1)),
                new Vector3(2, .15f, 2),
                5
            );
        }
        if (kind == 0)
        {
            for (int j = 0; j < 5; j++)
            {
                float h = 6 - j * .65f,
                    w = 11 - j * 1.5f;
                float y = 1 + j * 6;
                b.Box(
                    new Vector3(0, y + h * .5f, 0),
                    new Vector3(w, h, w * .72f),
                    j % 2 == 0 ? 3 : 1
                );
                b.Box(new Vector3(0, y + h, 0), new Vector3(w + 1, .45f, w * .72f + 1), 0);
            }
            b.Cylinder(new Vector3(0, 33, 0), .5f, 9, 0);
            b.Ring(new Vector3(0, 31, 0), 4, .35f, 4);
            for (int side = -1; side <= 1; side += 2)
                b.Box(new Vector3(side * 7, 10, 0), new Vector3(1.3f, 20, 7), 1);
        }
        else if (kind == 1)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3,
                    h = 13 + (i * 7 % 20);
                Vector3 p = new Vector3(Mathf.Cos(a) * 13, h * .5f, Mathf.Sin(a) * 13);
                b.Box(p, new Vector3(7, h, 7), 3);
                b.Box(new Vector3(p.x, h + .4f, p.z), new Vector3(8, .8f, 8), 1);
                for (int j = 4; j < h; j += 6)
                    b.Box(new Vector3(p.x, j, p.z), new Vector3(7.5f, .35f, 7.5f), 0);
            }
            b.Cylinder(new Vector3(0, .2f, 0), 4, .5f, 1);
            b.Orb(new Vector3(0, 3, 0), new Vector3(3, 4, 3), 4);
        }
        else if (kind == 2)
        {
            for (int i = 0; i < 3; i++)
            {
                b.Cylinder(new Vector3(-10 + i * 10, 6, 0), 3.5f, 12, 0);
                b.Ring(new Vector3(-10 + i * 10, 4, 0), 3.6f, .25f, 5);
                b.Cylinder(new Vector3(-10 + i * 10, 13, 0), 1, 2, 5);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(new Vector3(0, 2, side * 11), new Vector3(27, 3, 3), 2);
                b.Box(new Vector3(0, 3.6f, side * 11), new Vector3(25, .25f, 1), 5);
            }
            b.Beam(new Vector3(-13, 0, -11), new Vector3(-13, 22, -11), 1, 0);
            b.Beam(new Vector3(-13, 22, -11), new Vector3(11, 22, -11), 1, 5);
            b.Beam(new Vector3(10, 22, -11), new Vector3(10, 9, -11), .2f, 0);
        }
        else if (kind == 3)
        {
            for (int row = -1; row <= 1; row += 2)
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = new Vector3(-16 + i * 8, 3, row * 10);
                b.Cylinder(p - Vector3.up, .35f, 4, 0);
                b.Box(p, new Vector3(6.8f, .28f, 12), 7, Quaternion.Euler(row * 18, 0, 0));
                for (int j = 0; j < 6; j++)
                    b.Box(
                        p + new Vector3(-2.8f + j * 1.1f, .2f, 0),
                        new Vector3(.045f, .08f, 11),
                        4,
                        Quaternion.Euler(row * 18, 0, 0)
                    );
            }
            b.Box(new Vector3(0, 1, 0), new Vector3(8, 2, 5), 0);
        }
        else if (kind == 4)
        {
            b.Cylinder(new Vector3(0, 1, 0), 13, 2, 1);
            b.Orb(new Vector3(0, 1.5f, 0), new Vector3(22, 16, 22), 3);
            for (int i = 0; i < 4; i++)
                b.Ring(new Vector3(0, 2 + i * 2, 0), 12 - i * .7f, .22f, 0);
            b.Cylinder(new Vector3(12, 10, 6), 1, 20, 0);
            b.Orb(new Vector3(12, 20, 6), new Vector3(5, 1.4f, 5), 4);
            b.Beam(new Vector3(-12, 1, 0), new Vector3(-12, 12, 0), .45f, 5);
        }
        else if (kind == 6)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new Vector3(s * 20, 16, 0), new Vector3(5, 32, 10), 0);
                b.Box(new Vector3(s * 20, 30, 0), new Vector3(7, 5, 12), 3);
                b.Beam(new Vector3(s * 20, 32, -8), new Vector3(-s * 20, 32, 8), 1.2f, 5);
                for (int j = 0; j < 5; j++)
                    b.Box(new Vector3(s * 20, 3 + j * 5, 5.5f), new Vector3(5, .3f, .3f), 4);
            }
            b.Box(new Vector3(0, 33, 0), new Vector3(45, 2.5f, 11), 1);
            b.Box(new Vector3(0, 2, 0), new Vector3(15, 2, 29), 2);
            b.Ring(new Vector3(0, 5, 0), 10, .5f, 4);
        }
        else
        {
            b.Cylinder(new Vector3(0, 2, 0), 10, 4, 0);
            b.Orb(new Vector3(0, 8, 0), new Vector3(9, 9, 9), 4);
            b.Ring(new Vector3(0, 8, 0), 8, .5f, 1);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2 / 3;
                Vector3 p = new Vector3(Mathf.Cos(a) * 11, 4, Mathf.Sin(a) * 11);
                b.Cylinder(p, 2.5f, 8, 0);
                b.Beam(
                    p + Vector3.up * 4,
                    p + new Vector3(Mathf.Cos(a) * 5, 9, Mathf.Sin(a) * 5),
                    1,
                    1
                );
            }
        }
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3;
            Vector3 p = new Vector3(Mathf.Cos(a) * (radius - 2), 2, Mathf.Sin(a) * (radius - 2));
            b.Cylinder(p, .14f, 4, 0);
            b.Orb(p + Vector3.up * 2, Vector3.one * .6f, 4);
        }
        return Render(parent, Compile(b, key), CivilizationModel.DistrictNames[kind], layer);
    }

    public Transform Hull(Transform parent, int type, Material coating = null, int layer = 0)
    {
        string key = "hull" + type;
        if (cached.TryGetValue(key, out var old))
            return Render(parent, old, CivilizationModel.HullNames[type], layer, coating);
        var b = new Batch();
        float length = type == 3 ? 5.8f
            : type == 1 ? 4.8f
            : 4.1f,
            width = type == 3 ? 1.15f : .75f;
        b.Box(new Vector3(0, 0, -.3f), new Vector3(width * 1.5f, .55f, length * .7f), 0);
        b.Add(
            pressureHull,
            new Vector3(0, .12f, length * .12f),
            new Vector3(width * 1.9f, 1.0f, length * .92f),
            1
        );
        b.Add(pressureHull, new Vector3(0, .42f, length * .13f), new Vector3(.86f, .55f, 1.60f), 3);
        b.Box(new Vector3(0, .36f, -.8f), new Vector3(.75f, .18f, 1.2f), 1);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 p = new Vector3(side * (type == 3 ? 1.65f : 1.05f), -.06f, -.75f);
            float sweep = type == 2 ? 38 : 22;
            b.Box(
                p,
                new Vector3(type == 3 ? 2.2f : 1.6f, .12f, type == 1 ? 1.65f : 1.0f),
                0,
                Quaternion.Euler(0, side * sweep, -side * 6)
            );
            b.Box(
                p + new Vector3(0, .08f, .1f),
                new Vector3(type == 3 ? 1.6f : 1.2f, .05f, .38f),
                1,
                Quaternion.Euler(0, side * sweep, 0)
            );
            b.Cylinder(
                new Vector3(side * width, -.1f, -length * .34f),
                .27f,
                1.4f,
                2,
                Quaternion.Euler(90, 0, 0)
            );
            b.Cylinder(
                new Vector3(side * width, -.1f, -length * .5f),
                .30f,
                .18f,
                5,
                Quaternion.Euler(90, 0, 0)
            );
            b.Cylinder(
                new Vector3(side * width, -.1f, -length * .53f),
                .21f,
                .06f,
                4,
                Quaternion.Euler(90, 0, 0)
            );
            b.Box(new Vector3(side * .48f, .24f, .25f), new Vector3(.045f, .045f, .8f), 4);
            for (int j = 0; j < 5; j++)
                b.Box(
                    new Vector3(side * .42f, .33f, -1.3f + j * .17f),
                    new Vector3(.2f, .04f, .06f),
                    2
                );
            if (type == 1)
            {
                b.Box(new Vector3(side * 1.1f, -.25f, .4f), new Vector3(.7f, .55f, 1.6f), 1);
                for (int j = 0; j < 3; j++)
                    b.Box(
                        new Vector3(side * 1.12f, .05f, -.1f + j * .45f),
                        new Vector3(.72f, .045f, .1f),
                        5
                    );
            }
            if (type >= 2)
            {
                for (int j = 0; j < (type == 3 ? 3 : 2); j++)
                {
                    b.Cylinder(
                        new Vector3(side * (1.15f + j * .23f), .1f, .5f - j * .15f),
                        .075f,
                        .95f,
                        2,
                        Quaternion.Euler(90, 0, 0)
                    );
                    b.Orb(
                        new Vector3(side * (1.15f + j * .23f), .1f, 1 - j * .15f),
                        Vector3.one * .13f,
                        4
                    );
                }
                b.Box(
                    new Vector3(side * 1.4f, .3f, -1.0f),
                    new Vector3(.12f, .75f, .65f),
                    1,
                    Quaternion.Euler(-22, 0, side * 10)
                );
            }
        }
        if (type == 0)
        {
            b.Beam(new Vector3(0, .45f, -1), new Vector3(0, 1.15f, -1), .055f, 0);
            b.Orb(new Vector3(0, 1.15f, -1), new Vector3(.4f, .08f, .4f), 4);
        }
        if (type == 3)
        {
            b.Add(pressureHull, new Vector3(0, .56f, -1.05f), new Vector3(1.1f, .45f, 1.6f), 0);
            b.Add(pressureHull, new Vector3(0, .69f, -.85f), new Vector3(.9f, .22f, .82f), 3);
            b.Box(new Vector3(0, -.5f, -.45f), new Vector3(1.0f, .35f, 2.7f), 1);
        }
        HullDetail(b, type, length, width);
        if (surveyEngineSleeve == null)
            surveyEngineSleeve = Own(AuroraFlightMesh.ShipNozzle());
        AuroraFlightMesh.DetailShip(b, surveyEngineSleeve, width, length, type);
        return Render(parent, Compile(b, key), CivilizationModel.HullNames[type], layer, coating);
    }

    public void HullDetail(Batch b, int type, float length, float width)
    {
        // Shared, batched plates, intake shrouds, cooling vanes and structural spars.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 8; i++)
            {
                float z = -length * .33f + i * length * .067f;
                float span = width * (.48f + .10f * Mathf.Sin(i * .6f));
                b.Add(
                    pressureHull,
                    new Vector3(side * span, .23f, z),
                    new Vector3(width * .7f, .18f, length * .14f),
                    1,
                    Quaternion.Euler(0, side * 7, 0)
                );
                b.Box(
                    new Vector3(side * span, .35f, z),
                    new Vector3(width * .46f, .025f, .025f),
                    2
                );
            }
            for (int i = 0; i < 9; i++)
            {
                float z = -length * .43f + i * .065f;
                b.Box(
                    new Vector3(side * width, -.09f, z),
                    new Vector3(.47f, .038f, .025f),
                    5,
                    Quaternion.Euler(0, 0, side * 23)
                );
            }
            b.Add(
                pressureHull,
                new Vector3(side * (width + .27f), -.08f, -length * .18f),
                new Vector3(.5f, .54f, 1.8f),
                0
            );
            b.Beam(
                new Vector3(side * .36f, .2f, length * .37f),
                new Vector3(side * (width + .5f), .12f, -length * .25f),
                .045f,
                5
            );
            b.Box(
                new Vector3(side * (width + .8f), .04f, -.86f),
                new Vector3(.075f, .07f, .45f),
                4
            );
            for (int j = 0; j < 4; j++)
                b.Box(
                    new Vector3(side * (width + .45f), .08f, -1.25f + j * .18f),
                    new Vector3(.35f, .05f, .04f),
                    2
                );
            if (type >= 2)
            {
                b.Add(
                    pressureHull,
                    new Vector3(side * (width + .4f), .32f, -.2f),
                    new Vector3(.5f, .4f, 1.2f),
                    1
                );
                b.Cylinder(
                    new Vector3(side * (width + .4f), .34f, .45f),
                    .09f,
                    .45f,
                    5,
                    Quaternion.Euler(90, 0, 0)
                );
            }
        }
        b.Box(new Vector3(0, .495f, length * .10f), new Vector3(.025f, .018f, .95f), 0);
        b.Box(new Vector3(0, .50f, length * .10f), new Vector3(.65f, .025f, .025f), 0);
        for (int i = 0; i < 5; i++)
            b.Box(
                new Vector3(0, -.31f, -length * .28f + i * .24f),
                new Vector3(width * .72f, .035f, .055f),
                2
            );
    }

    public Transform Rocket(Transform parent, int layer = 0) =>
        AuroraLaunchArt.Create(parent, layer);

    // One mesh set per scale, instanced at twelve longitudes. Each visible
    // field aggregates 32 independently angled rafts. No per-tile transforms.
    public Transform Collector(Transform parent, int sector, int count, float radius, int layer = 0)
    {
        string key =
            "swarm/"
            + count
            + "/"
            + radius.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        if (!cached.TryGetValue(key, out var meshes))
        {
            meshes = new Mesh[8];
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            for (int pass = 0; pass < 3; pass++)
            {
                verts.Clear();
                norms.Clear();
                uv.Clear();
                tris.Clear();
                void Face(Vector3 p, Vector3 h, Vector3 v)
                {
                    var n = Vector3.Cross(h, v).normalized;
                    for (int side = 0; side < 2; side++)
                    {
                        int first = verts.Count;
                        Vector3 r = side == 0 ? h : -h;
                        verts.Add(p - r - v);
                        verts.Add(p + r - v);
                        verts.Add(p + r + v);
                        verts.Add(p - r + v);
                        for (int i = 0; i < 4; i++)
                            norms.Add(side == 0 ? n : -n);
                        uv.Add(Vector2.zero);
                        uv.Add(Vector2.right);
                        uv.Add(Vector2.one);
                        uv.Add(Vector2.up);
                        tris.Add(first);
                        tris.Add(first + 1);
                        tris.Add(first + 2);
                        tris.Add(first);
                        tris.Add(first + 2);
                        tris.Add(first + 3);
                    }
                }
                for (int row = 0; row < 7; row++)
                for (int col = 0; col < 8; col++)
                {
                    float lat = (row - 3) * .248f;
                    float lng = (col + .25f + (row % 2) * .5f) * 2 * Mathf.PI / (8 * count);
                    Vector3 axis = new Vector3(
                        Mathf.Cos(lat) * Mathf.Cos(lng),
                        Mathf.Sin(lat),
                        Mathf.Cos(lat) * Mathf.Sin(lng)
                    );
                    Vector3 r = Vector3.Cross(Vector3.up, axis).normalized;
                    Vector3 up = Vector3.Cross(axis, r);
                    float d = radius * (1 + (row - 3) * .009f + (col % 2) * .002f);
                    Vector3 p = axis * d;
                    float width = .026f * Mathf.Cos(lat) * radius;
                    float height = (.076f + .024f * Mathf.Sin(row * 3 + col * 5)) * radius;
                    if (pass == 0)
                    {
                        for (int y = 0; y < 8; y++)
                        for (int x = 0; x < 4; x++)
                        {
                            float u = (x - 1.5f) / 2,
                                v = (y - 3.5f) / 4;
                            var at = p + r * (u * width) + up * (v * height);
                            var tangent = (up - axis * v * height / d).normalized;
                            Face(
                                at.normalized * d,
                                r * (width * .218f),
                                tangent * (height * .112f)
                            );
                        }
                    }
                    else if (pass == 1)
                    {
                        Face(
                            p + axis * radius * .0006f,
                            r * (width * .055f),
                            up * (height * 1.07f)
                        );
                        Face(
                            p - axis * radius * .0006f,
                            r * (width * 1.05f),
                            up * (radius * .0012f)
                        );
                        for (int k = -1; k <= 1; k += 2)
                            Face(p + r * (width * k), r * (width * .02f), up * height);
                    }
                    else
                    {
                        Face(
                            p + axis * radius * .0013f,
                            r * (radius * .0017f),
                            up * (radius * .002f)
                        );
                        Face(
                            p + up * height * 1.07f,
                            r * (radius * .0013f),
                            up * (radius * .0013f)
                        );
                    }
                }
                var mesh = Own(new Mesh { name = "Heliostat / " + pass });
                mesh.SetVertices(verts);
                mesh.SetNormals(norms);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateTangents();
                mesh.UploadMeshData(true);
                meshes[
                    pass == 0 ? 7
                    : pass == 1 ? 5
                    : 4
                ] = mesh;
            }
            cached.Add(key, meshes);
        }
        var root = Render(parent, meshes, "Collector longitude " + (sector + 1), layer);
        root.localRotation = Quaternion.Euler(0, -360f * sector / count, 0);
        return root;
    }

    public Transform AlienCity(Transform parent, int race)
    {
        string key = "alien-city" + race;
        if (cached.TryGetValue(key, out var old))
            return Render(parent, old, "Alien arcology", 0);
        var b = new Batch();
        b.Cylinder(new Vector3(0, -1, 0), 54, 2, 2);
        b.Ring(new Vector3(0, .05f, 0), 51, .5f, race == 2 ? 6 : 4);
        for (int i = 0; i < 9; i++)
        {
            float a = i * Mathf.PI * 2 / 9,
                r = i == 0 ? 0 : 26;
            Vector3 p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            float h = 25 + (i * 17 % 30);
            b.Add(
                pressureHull,
                p + Vector3.up * h * .5f,
                new Vector3(9, 12, h),
                race == 2 ? 6 : 3,
                Quaternion.Euler(-90, i * 37, 0)
            );
            b.Ring(p + Vector3.up * 4, 6, .3f, 5);
            if (i % 2 == 0)
                b.Orb(p + Vector3.up * (h + 1), Vector3.one * 3, race == 2 ? 5 : 4);
        }
        return Render(parent, Compile(b, key), "Alien arcology / " + race, 0);
    }

    public Transform AlienWarship(Transform parent, bool flagship, int layer = 0)
    {
        string key = flagship ? "original-alien-ark" : "original-alien-frigate";
        if (cached.TryGetValue(key, out var old))
            return Render(
                parent,
                old,
                flagship ? "THE ALIEN ARK / crescent carrier" : "MYCELIAL / crescent frigate",
                layer,
                alienMetal
            );
        var b = new Batch();
        b.Add(
            pressureHull,
            new Vector3(0, 0, 0),
            new Vector3(flagship ? 1.8f : 1.1f, .8f, 4.8f),
            1
        );
        b.Orb(new Vector3(0, .05f, .65f), new Vector3(.8f, .5f, 1.3f), 2);
        b.Orb(new Vector3(0, .30f, .35f), new Vector3(.45f, .25f, .7f), 6);
        for (int side = -1; side <= 1; side += 2)
        for (int k = 0; k < 7; k++)
        {
            float t = k / 6f,
                angle = Mathf.Lerp(-55, 70, t) * Mathf.Deg2Rad;
            Vector3 at = new Vector3(
                side * (.65f + Mathf.Cos(angle) * 1.7f),
                Mathf.Sin(t * Mathf.PI) * .22f,
                -.55f + Mathf.Sin(angle) * 1.7f
            );
            b.Add(
                pressureHull,
                at,
                new Vector3(.55f, .38f, .9f),
                1,
                Quaternion.Euler(0, side * (90 - angle * Mathf.Rad2Deg), side * 12)
            );
            b.Add(
                pressureHull,
                at + new Vector3(0, -.08f, -.05f),
                new Vector3(.64f, .14f, .65f),
                0,
                Quaternion.Euler(0, side * (90 - angle * Mathf.Rad2Deg), 0)
            );
            if (k % 2 == 0)
                b.Orb(at + Vector3.up * .22f, Vector3.one * .095f, 6);
            // Tension spars carry reactor light out to the crescent leaves.
            var spine = new Vector3(side * .31f, .07f, at.z * .72f);
            b.Beam(spine, at, .106f, 2);
            b.Beam(spine + Vector3.up * .065f, at + Vector3.up * .065f, .033f, 6);
            if (k > 0)
            {
                float a = Mathf.Lerp(-55, 70, (k - 1) / 6f) * Mathf.Deg2Rad;
                var last = new Vector3(
                    side * (.65f + Mathf.Cos(a) * 1.7f),
                    Mathf.Sin((k - 1) * Mathf.PI / 6) * .22f,
                    -.55f + Mathf.Sin(a) * 1.7f
                );
                b.Beam(at, last, .16f, 0);
                b.Beam(at + Vector3.up * .12f, last + Vector3.up * .12f, .047f, 6);
            }
            if (flagship)
            {
                var peak = at + new Vector3(side * .58f, .42f + .13f * (k % 3), -.76f);
                b.Add(
                    pressureHull,
                    (peak + at) * .5f,
                    new Vector3(.24f, .19f, 1.21f),
                    2,
                    Quaternion.LookRotation(peak - at)
                );
                b.Beam(at + Vector3.up * .18f, peak, .045f, 5);
                b.Orb(peak, Vector3.one * .089f, 6);
            }
        }
        for (int side = -1; side <= 1; side += 2)
        {
            b.Cylinder(
                new Vector3(side * .55f, -.05f, -1.55f),
                .19f,
                .7f,
                2,
                Quaternion.Euler(90, 0, 0)
            );
            b.Ring(new Vector3(side * .55f, -.06f, -1.85f), .18f, .035f, 6);
            b.Add(
                pressureHull,
                new Vector3(side * .42f, .04f, 1.65f),
                new Vector3(.18f, .22f, 1.15f),
                0
            );
        }
        if (flagship)
        {
            for (int k = 0; k < 3; k++)
            {
                float z = -.8f + k * .65f;
                b.Orb(new Vector3(0, .48f, z), new Vector3(.65f, .45f, .65f), 6);
                b.Ring(new Vector3(0, .48f, z), .46f, .055f, 0);
            }
            b.Add(pressureHull, new Vector3(0, -.25f, 0), new Vector3(1.5f, .45f, 4), 0);
        }
        return Render(
            parent,
            Compile(b, key),
            flagship ? "THE ALIEN ARK / crescent carrier" : "MYCELIAL / crescent frigate",
            layer,
            alienMetal
        );
    }

    public void Dispose()
    {
        foreach (var o in owned)
            if (o != null)
                UnityEngine.Object.Destroy(o);
        owned.Clear();
        cached.Clear();
    }
}
