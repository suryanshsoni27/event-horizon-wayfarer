using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Keep the reduced scan for contacts as well as distant rendering.
public sealed class StoryOutcrops
{
    readonly List<MeshCollider> rocks = new List<MeshCollider>(5);
    readonly List<Mesh> fittedScans = new List<Mesh>(4);
    readonly Material coast,
        granite;
    readonly StoryStation station;
    Vector3 physicsOrigin;
    public int Count => rocks.Count;

    public StoryOutcrops(StoryStation station)
    {
        this.station = station;
        var story = station.Planet.story;
        var tint = Color.Lerp(Color.white, story.Pigment, story.Form >= 4 ? 0.14f : 0.22f);
        coast = StoneMaterial("shore", tint);
        granite = StoneMaterial("granite", tint);
        var random = new System.Random(story.Seed);
        float skew = (float)random.NextDouble() * 4 - 2;
        Add("shore", new Vector2(-12 + skew, 25), 16.0f, 1.65f, random);
        Add("shore", new Vector2(17, 11 + skew), 14.5f, 1.2f, random);
        Add("granite", new Vector2(8 + skew, 30), 5.1f, 0.86f, random);
        Add("granite", new Vector2(15, 24 - skew), 3.0f, 0.91f, random);
        Add("granite", new Vector2(-14, 24 + skew), 2.35f, 0.82f, random);
        Physics.SyncTransforms();
        physicsOrigin = station.Root.position;
    }

    static Material StoneMaterial(string name, Color tint)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap", Resources.Load<Texture2D>("FieldGeology/" + name + "_diff"));
        m.SetTexture("_BumpMap", Resources.Load<Texture2D>("FieldGeology/" + name + "_nor_gl"));
        m.EnableKeyword("_NORMALMAP");
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_BumpScale", 0.92f);
        m.SetFloat("_Smoothness", 0.25f);
        return m;
    }

    void Add(string model, Vector2 at, float width, float height, System.Random rng)
    {
        var site = station.Planet.storySite;
        var formation = new GameObject(model + " outcrop").transform;
        formation.SetParent(station.Root, false);
        // Match the local grade, including on steep glacial banks.
        Vector3 across =
            site.Point(at + Vector2.right * 1.4f) - site.Point(at - Vector2.right * 1.4f);
        Vector3 along = site.Point(at + Vector2.up * 1.4f) - site.Point(at - Vector2.up * 1.4f);
        Vector3 normal = Vector3.Cross(along, across).normalized;
        Quaternion frame = Quaternion.LookRotation(Vector3.ProjectOnPlane(along, normal), normal);
        formation.localPosition = site.InFrame(at, model == "shore" ? -0.18f : -0.33f);
        formation.localRotation =
            Quaternion.Inverse(site.Rotation) * frame * Quaternion.Euler(0, rng.Next(360), 0);
        var levels = new LOD[2];
        for (int level = 0; level < 2; level++)
        {
            var imported = Resources.Load<GameObject>("FieldGeology/" + model + "_lod" + level);
            var mesh = imported.GetComponentInChildren<MeshFilter>().sharedMesh;
            var skin = new GameObject("Rock detail " + level);
            skin.transform.SetParent(formation, false);
            Vector3 size = mesh.bounds.size,
                min = mesh.bounds.min,
                mid = mesh.bounds.center;
            float scale = width / Mathf.Max(size.x, size.z);
            skin.transform.localScale = new Vector3(scale, scale * height, scale);
            skin.transform.localPosition = -Vector3.Scale(
                new Vector3(mid.x, min.y, mid.z),
                skin.transform.localScale
            );
            if (model == "shore")
                mesh = FitCoastMesh(mesh, skin.transform);
            skin.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = skin.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = model == "shore" ? coast : granite;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            levels[level] = new LOD(level == 0 ? 0.115f : 0.011f, new Renderer[] { renderer });
            if (level == 1)
            {
                var solid = skin.AddComponent<MeshCollider>();
                solid.sharedMesh = mesh;
                rocks.Add(solid);
            }
        }
        var lod = formation.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(levels);
        lod.RecalculateBounds();
    }

    // Fit the open edges of each coastal scan into the native terrain, so differently shaped
    // hills can share the source asset. The visual mesh and its collider use the same deformation.
    Mesh FitCoastMesh(Mesh source, Transform skin)
    {
        const int grid = 12;
        var samples = new float[grid + 1, grid + 1];
        var b = source.bounds;
        var planet = station.Planet;
        var centre = planet.body.P;
        float verticalScale = skin.lossyScale.y;
        for (int z = 0; z <= grid; z++)
        for (int x = 0; x <= grid; x++)
        {
            var onPlane = new Vector3(
                Mathf.Lerp(b.min.x, b.max.x, (float)x / grid),
                b.min.y,
                Mathf.Lerp(b.min.z, b.max.z, (float)z / grid)
            );
            var radial = skin.TransformPoint(onPlane) - centre;
            var normal = radial.normalized;
            float nativeRadius =
                (float)planet.body.radius
                + PlanetExpedition.Height(normal, planet.body.seed, planet.body.radius);
            samples[x, z] =
                (nativeRadius - radial.magnitude) / Mathf.Max(0.4f, Vector3.Dot(skin.up, normal));
        }
        var mesh = Object.Instantiate(source);
        mesh.name = "Coastal rock fitted to " + planet.name;
        var verts = mesh.vertices;
        for (int i = 0; i < verts.Length; i++)
        {
            var v = verts[i];
            float u = Mathf.InverseLerp(b.min.x, b.max.x, v.x),
                w = Mathf.InverseLerp(b.min.z, b.max.z, v.z);
            int x = Mathf.Min(grid - 1, (int)(u * grid)),
                z = Mathf.Min(grid - 1, (int)(w * grid));
            float dx = u * grid - x,
                dz = w * grid - z;
            float delta = Mathf.Lerp(
                Mathf.Lerp(samples[x, z], samples[x + 1, z], dx),
                Mathf.Lerp(samples[x, z + 1], samples[x + 1, z + 1], dx),
                dz
            );
            float edge = Mathf.Max(Mathf.Abs(2 * u - 1), Mathf.Abs(2 * w - 1));
            float visible = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.46f, 0.94f, edge));
            v.y =
                b.min.y
                + (delta - 0.14f) / verticalScale
                + (v.y - b.min.y - b.size.y * 0.26f) * visible;
            verts[i] = v;
        }
        mesh.vertices = verts;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        fittedScans.Add(mesh);
        return mesh;
    }

    void SyncOrigin()
    {
        if ((physicsOrigin - station.Root.position).sqrMagnitude < 0.01f)
            return;
        Physics.SyncTransforms();
        physicsOrigin = station.Root.position;
    }

    public Vector3 Ground(Vector3 focus, float clearance)
    {
        SyncOrigin();
        Vector3 up = station.Planet.storySite.Up;
        foreach (var rock in rocks)
        {
            Vector3 difference = focus - rock.bounds.center;
            float extent = rock.bounds.extents.magnitude;
            if (difference.sqrMagnitude > (extent + clearance + 1) * (extent + clearance + 1))
                continue;
            float lift = extent * 2 + clearance + 1;
            var ray = new Ray(focus + up * lift, -up);
            if (
                rock.Raycast(ray, out var hit, lift + clearance)
                && Vector3.Dot(hit.normal, up) > 0.04f
            )
            {
                float rise = Vector3.Dot(hit.point - focus, up) + clearance;
                if (rise > 0)
                    focus += up * rise;
            }
        }
        return focus;
    }

    public Vector3 ClearCamera(Vector3 from, Vector3 to)
    {
        SyncOrigin();
        Vector3 path = to - from;
        float distance = path.magnitude;
        if (distance < 0.15f)
            return to;
        var ray = new Ray(from, path / distance);
        float nearest = distance;
        foreach (var rock in rocks)
            if (rock.Raycast(ray, out var hit, nearest))
                nearest = Mathf.Max(0.15f, hit.distance - 0.15f);
        return ray.GetPoint(nearest);
    }

    public void Dispose()
    {
        foreach (var scan in fittedScans)
            Object.Destroy(scan);
        Object.Destroy(coast);
        Object.Destroy(granite);
    }
}
