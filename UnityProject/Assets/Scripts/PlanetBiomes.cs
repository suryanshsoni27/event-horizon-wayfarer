using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Common colony sites are selected by SurfaceScenery. The planet's survey seed supplies
// the striation bearing, mineral, fracture spacing and the kind of exposed landform.
public sealed class PlanetBiomes
{
    readonly List<CombineInstance> scans = new List<CombineInstance>(10);
    readonly Mesh shore,
        granite;
    readonly Material fieldStone,
        scanStone;
    readonly Texture2D shoreAlbedo,
        shoreNormal,
        graniteAlbedo,
        graniteNormal;

    // One surface streamer builds a facet mesh at a time on the main thread.
    readonly Vector3[] ringPoints = new Vector3[17 * 12],
        ringNormals = new Vector3[17 * 12],
        archPoints = new Vector3[16 * 4];
    Mesh scanMesh;
    PlanetExpedition.Planet planet;
    SurfaceEcology.Biome climate;
    int geology,
        scanBudget;
    public int Formations { get; private set; }
    public int CoverPatches { get; private set; }
    public int ScanCount => scans.Count;
    public int ScanVertices => scanMesh == null ? 0 : scanMesh.vertexCount;
    public string Region => planet?.story?.Region ?? string.Empty;
    public Material Stone => fieldStone;

    public PlanetBiomes()
    {
        var coast = Resources.Load<GameObject>("FieldGeology/shore_lod1");
        var upland = Resources.Load<GameObject>("FieldGeology/granite_lod1");
        shore = coast.GetComponentInChildren<MeshFilter>().sharedMesh;
        granite = upland.GetComponentInChildren<MeshFilter>().sharedMesh;
        fieldStone = new Material(Resources.Load<Shader>("ProvinceStone"));
        fieldStone.SetTexture("_Grain", Resources.Load<Texture2D>("Surfaces/bedrock_diff"));
        fieldStone.SetTexture("_Relief", Resources.Load<Texture2D>("Surfaces/bedrock_normal"));
        fieldStone.SetTexture("_Snow", Resources.Load<Texture2D>("Surfaces/wind_snow_diff"));
        shoreAlbedo = Resources.Load<Texture2D>("FieldGeology/shore_diff");
        shoreNormal = Resources.Load<Texture2D>("FieldGeology/shore_nor_gl");
        graniteAlbedo = Resources.Load<Texture2D>("FieldGeology/granite_diff");
        graniteNormal = Resources.Load<Texture2D>("FieldGeology/granite_nor_gl");
        scanStone = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        scanStone.EnableKeyword("_NORMALMAP");
        scanStone.SetFloat("_Smoothness", .30f);
    }

    public void Begin(PlanetExpedition.Planet current, SurfaceEcology.Biome biome, int quality)
    {
        planet = current;
        climate = biome;
        geology = current.story?.Geology ?? (int)biome * 4;
        scanBudget =
            quality <= 0 ? 3
            : quality == 1 ? 5
            : 8;
        Color pigment = current.story?.Pigment ?? Color.white;
        fieldStone.SetColor("_SurveyPigment", pigment);
        fieldStone.SetFloat("_Facies", geology & 3);
        fieldStone.SetFloat("_Ice", biome == SurfaceEcology.Biome.Frozen ? 1 : 0);
        fieldStone.SetFloat("_BedOffset", (current.story?.Seed ?? 0) % 71);
        bool coastal = biome == SurfaceEcology.Biome.Temperate;
        scanStone.SetTexture("_BaseMap", coastal ? shoreAlbedo : graniteAlbedo);
        scanStone.SetTexture("_BumpMap", coastal ? shoreNormal : graniteNormal);
        scanStone.SetColor(
            "_BaseColor",
            biome == SurfaceEcology.Biome.Frozen ? new Color(.73f, .89f, .99f)
                : biome == SurfaceEcology.Biome.Arid
                    ? Color.Lerp(new Color(.82f, .59f, .37f), pigment, .28f)
                : new Color(.83f, .88f, .74f)
        );
    }

    public void Clear()
    {
        if (scanMesh != null)
            Object.Destroy(scanMesh);
        scanMesh = null;
        scans.Clear();
        Formations = CoverPatches = 0;
        planet = null;
    }

    public void Dispose()
    {
        Clear();
        Object.Destroy(fieldStone);
        Object.Destroy(scanStone);
    }

    Vector3 Ground(Vector3 near, float lift = 0)
    {
        Vector3 n = near.normalized;
        return n
            * (
                (float)planet.body.radius
                + PlanetExpedition.Height(n, planet.body.seed, planet.body.radius)
                + lift
            );
    }

    static void Quad(
        SurfaceArt.Geometry g,
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 d,
        Vector3 outward,
        Color tint,
        float low,
        float high,
        Vector3 na = default,
        Vector3 nb = default,
        Vector3 nc = default,
        Vector3 nd = default,
        float softness = 0
    )
    {
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
        if (Vector3.Dot(normal, outward) < 0)
        {
            (a, b) = (b, a);
            (c, d) = (d, c);
            (na, nb) = (nb, na);
            (nc, nd) = (nd, nc);
            normal = -normal;
        }
        int v = g.vertices.Count;
        g.vertices.Add(a);
        g.vertices.Add(b);
        g.vertices.Add(c);
        g.vertices.Add(d);
        g.normals.Add(Vector3.Lerp(normal, na, softness).normalized);
        g.normals.Add(Vector3.Lerp(normal, nb, softness).normalized);
        g.normals.Add(Vector3.Lerp(normal, nc, softness).normalized);
        g.normals.Add(Vector3.Lerp(normal, nd, softness).normalized);
        for (int j = 0; j < 4; j++)
            g.colors.Add(tint);
        g.uv.Add(new Vector2(0, low));
        g.uv.Add(new Vector2(1, low));
        g.uv.Add(new Vector2(1, high));
        g.uv.Add(new Vector2(0, high));
        g.triangles.Add(v);
        g.triangles.Add(v + 1);
        g.triangles.Add(v + 2);
        g.triangles.Add(v);
        g.triangles.Add(v + 2);
        g.triangles.Add(v + 3);
    }

    void Block(
        SurfaceArt.Geometry g,
        Vector3 foot,
        Vector3 up,
        Vector3 along,
        Vector3 side,
        float width,
        float depth,
        float height,
        int seed,
        bool ice
    )
    {
        bool ledge = !ice && (seed & 1) == 0;
        bool slab = height < 1.2f;
        int edges =
            slab ? 6
            : ice ? 11
            : 17;
        int levels =
            slab ? 4
            : ice ? 7
            : 11;
        float phase = (seed & 255) * .0245f;
        Vector3 Ring(int i, int row)
        {
            float t = row / (float)levels,
                a = (i % edges) * Mathf.PI * 2 / edges + phase;
            float irregular =
                1
                + .13f * Mathf.Sin(a * 3 + phase)
                + .090f * Mathf.Cos(a * 5 - phase)
                + .070f * Mathf.Sin(a * 7 + phase * .71f + t * 2.7f)
                + .048f * Mathf.Sin(a * 4 + t * 4.1f - phase);
            float ledgeWeathering =
                .093f * Mathf.Sin(phase + t * 12.1f)
                + .068f * Mathf.Cos(phase * .65f + t * 18.7f + a * 2)
                + .055f * Mathf.Cos(a * 3 - t * 8.4f);
            float narrowing = ice
                ? 1 - .37f * t + ledgeWeathering * .30f
                : 1 - .45f * t + ledgeWeathering + (ledge && row % 3 == 1 ? .085f : 0);
            float top = ice
                ? .77f + .26f * Mathf.Sin(a + phase) + .115f * Mathf.Cos(3 * a - phase)
                : .94f + .083f * Mathf.Sin(a * 2 + phase) + .052f * Mathf.Cos(a * 5 - phase);
            float rise = height * Mathf.Lerp(-.24f, top, t);
            rise += Mathf.Sin(t * Mathf.PI) * height * .028f * Mathf.Sin(a * 2 + t * 6 + phase);
            return foot
                + up * rise
                + along * (Mathf.Cos(a) * depth * irregular * narrowing + t * t * width * .20f)
                + side
                    * (
                        Mathf.Sin(a) * width * irregular * narrowing
                        + Mathf.Sin(phase + t * 3) * width * .17f * t
                    );
        }
        int rows = levels + 1;
        for (int i = 0; i < edges; i++)
        for (int j = 0; j <= levels; j++)
            ringPoints[i * rows + j] = Ring(i, j);
        for (int i = 0; i < edges; i++)
        for (int j = 0; j < rows; j++)
        {
            Vector3 around =
                ringPoints[((i + 1) % edges) * rows + j]
                - ringPoints[((i + edges - 1) % edges) * rows + j];
            Vector3 vertical =
                ringPoints[i * rows + Mathf.Min(levels, j + 1)]
                - ringPoints[i * rows + Mathf.Max(0, j - 1)];
            Vector3 norm = Vector3.Cross(around, vertical).normalized;
            Vector3 outward = Vector3.ProjectOnPlane(ringPoints[i * rows + j] - foot, up);
            ringNormals[i * rows + j] = Vector3.Dot(norm, outward) >= 0 ? norm : -norm;
        }
        for (int i = 0; i < edges; i++)
        {
            int rowA = i * rows,
                rowB = ((i + 1) % edges) * rows;
            for (int j = 0; j < levels; j++)
            {
                Vector3 a = ringPoints[rowA + j],
                    b = ringPoints[rowB + j],
                    c = ringPoints[rowB + j + 1],
                    d = ringPoints[rowA + j + 1];
                Vector3 outside = Vector3.ProjectOnPlane((a + b) * .5f - foot, up);
                float pale = .80f + .18f * Mathf.Sin(i * 3.08f + seed % 9 + j * .37f);
                Quad(
                    g,
                    a,
                    b,
                    c,
                    d,
                    outside,
                    new Color(pale, pale, pale, 1),
                    j / (float)levels,
                    (j + 1) / (float)levels,
                    ringNormals[rowA + j],
                    ringNormals[rowB + j],
                    ringNormals[rowB + j + 1],
                    ringNormals[rowA + j + 1],
                    ice ? .32f : .75f
                );
            }
            Vector3 edgeA = ringPoints[rowA + levels],
                edgeB = ringPoints[rowB + levels];
            Vector3 middle = foot + up * height * (ice ? .87f : .98f) + along * width * .20f;
            Vector3 topnormal = Vector3.Cross(edgeB - edgeA, middle - edgeA).normalized;
            if (Vector3.Dot(topnormal, up) < 0)
            {
                (edgeA, edgeB) = (edgeB, edgeA);
                topnormal = -topnormal;
            }
            int v = g.vertices.Count;
            g.vertices.Add(edgeA);
            g.vertices.Add(edgeB);
            g.vertices.Add(middle);
            for (int j = 0; j < 3; j++)
            {
                g.normals.Add(topnormal);
                g.colors.Add(Color.white);
                g.uv.Add(new Vector2(j * .5f, 1));
                g.triangles.Add(v + j);
            }
        }
    }

    void Arch(
        SurfaceArt.Geometry g,
        Vector3 foot,
        Vector3 up,
        Vector3 along,
        Vector3 side,
        float scale,
        int seed
    )
    {
        float span = 5.6f * scale,
            rise = 7.25f * scale;
        Vector3 Vertex(int i, int corner)
        {
            float a = i * Mathf.PI / 15,
                outer = corner < 2 ? 1 : -1,
                z = (corner == 0 || corner == 3) ? -1 : 1;
            float wobble = 1 + .14f * Mathf.Cos(a * 5 + seed % 15) + .12f * Mathf.Sin(a * 9);
            Vector3 normal = along * (-Mathf.Cos(a)) + up * (Mathf.Sin(a) * .83f);
            return foot
                + along * (span * (1 - Mathf.Cos(a)))
                + up * (rise * Mathf.Sin(a) - .87f * scale)
                + normal * (outer * 1.17f * scale * wobble)
                + side
                    * (
                        z * scale * (1.45f + .19f * Mathf.Sin(4 * a))
                        + .4f * Mathf.Sin(a * 2) * scale
                    );
        }
        for (int i = 0; i < 16; i++)
        for (int k = 0; k < 4; k++)
            archPoints[i * 4 + k] = Vertex(i, k);
        for (int i = 0; i < 15; i++)
        for (int k = 0; k < 4; k++)
        {
            int row = i * 4,
                next = (k + 1) % 4;
            Vector3 a = archPoints[row + k],
                b = archPoints[row + next],
                c = archPoints[row + 4 + next],
                d = archPoints[row + 4 + k];
            Vector3 center =
                (archPoints[row] + archPoints[row + 2] + archPoints[row + 4] + archPoints[row + 6])
                * .25f;
            Quad(
                g,
                a,
                b,
                c,
                d,
                (a + b + c + d) * .25f - center,
                Color.white,
                i / 15f,
                (i + 1) / 15f
            );
        }
    }

    public void Dress(
        SurfaceArt.Geometry cover,
        Vector3 p,
        Vector3 up,
        Vector3 tangent,
        Vector3 side,
        int seed,
        float size,
        bool close
    )
    {
        int sign = (seed & 3) < 2 ? -1 : 1;
        if ((seed & 7) == 2 && scans.Count < scanBudget)
        {
            Mesh source = climate == SurfaceEcology.Biome.Temperate ? shore : granite;
            float width = (climate == SurfaceEcology.Biome.Temperate ? 5.8f : 4.9f) * size;
            Vector3 at = Ground(p + tangent * (2.7f * size), -.31f * size);
            float scale = width / Mathf.Max(source.bounds.size.x, source.bounds.size.z);
            Vector3 stretch = new Vector3(
                scale,
                scale * (.65f + (seed >> 8 & 7) * .1f),
                scale * .86f
            );
            Quaternion rot = Quaternion.LookRotation(
                (tangent * .81f + side * sign * .58f).normalized,
                up
            );
            var bounds = source.bounds;
            Vector3 offset = Vector3.Scale(
                new Vector3(bounds.center.x, bounds.min.y, bounds.center.z),
                stretch
            );
            scans.Add(
                new CombineInstance
                {
                    mesh = source,
                    transform = Matrix4x4.TRS(at - rot * offset, rot, stretch),
                }
            );
        }
        if (!close || (seed & 3) != 0)
            return;
        CoverPatches++;
        for (int f = 0; f < 5; f++)
        {
            float a = f * 2.39996f + seed % 8;
            Vector3 bearing = (side * Mathf.Cos(a) + tangent * Mathf.Sin(a)).normalized;
            Vector3 at = Ground(p + bearing * ((1.5f + f * .66f) * size), -.06f);
            for (int blade = 0; blade < 7; blade++)
            {
                float b = blade * 2.39996f + a;
                Vector3 outwards = (tangent * Mathf.Sin(b) + side * Mathf.Cos(b)).normalized;
                float h = size * (.48f + .19f * ((seed >> blade) & 3));
                if (climate == SurfaceEcology.Biome.Frozen)
                {
                    // Fallen blue ice plates: broad at the base, cleaved off on the lee side.
                    if (blade < 3)
                        Block(
                            cover,
                            at + outwards * .30f,
                            up,
                            outwards,
                            Vector3.Cross(up, outwards),
                            h * .29f,
                            h * .75f,
                            h * .59f,
                            seed + f + blade,
                            true
                        );
                }
                else
                {
                    Vector3 tip =
                        at
                        + outwards * (h * .92f)
                        + up * (h * (climate == SurfaceEcology.Biome.Arid ? .80f : 1.25f));
                    // Each folded leaf needs its own crosswise axis as it turns around the rosette.
                    Vector3 leafSide = Vector3.Cross(up, outwards).normalized;
                    float breadth = climate == SurfaceEcology.Biome.Arid ? .21f : .28f;
                    Color leaf =
                        climate == SurfaceEcology.Biome.Arid
                            ? new Color(.31f, .39f, .20f, .65f)
                            : new Color(.21f, .44f, .25f, .75f);
                    Vector3 mid = Vector3.Lerp(at, tip, .48f) + up * h * .14f;
                    Quad(
                        cover,
                        at,
                        mid - leafSide * h * breadth,
                        tip,
                        mid + leafSide * h * breadth,
                        up,
                        leaf,
                        0,
                        1
                    );
                }
            }
        }
    }

    public void Formation(
        SurfaceArt.Geometry g,
        Vector3 at,
        Vector3 up,
        Vector3 tangent,
        Vector3 side,
        int seed,
        float size,
        List<Vector3> contacts,
        List<float> radii,
        bool solid,
        bool allowArches
    )
    {
        int facies = geology & 3;
        int kind = (seed >> 5 ^ geology) & 3;
        float heading = (seed & 255) * .02454f + geology * .52f;
        Vector3 along = (tangent * Mathf.Cos(heading) + side * Mathf.Sin(heading)).normalized;
        Vector3 east = Vector3.Cross(up, along);
        bool ice = climate == SurfaceEcology.Biome.Frozen;
        float scale = size * (.84f + (seed >> 12 & 7) * .105f);
        float breadth =
            (ice ? 2.15f : 2.4f)
            * scale
            * (
                facies == 1 ? 1.22f
                : facies == 2 ? .91f
                : 1
            );
        float aspect =
            facies == 1 ? .79f
            : facies == 2 ? 1.13f
            : 1;
        bool arch = allowArches && !ice && kind == 0;
        if (arch)
            Arch(g, at, up, along, east, scale, seed);
        else
        {
            float length = scale * (ice ? 3.10f : 3.6f) * (kind == 2 ? 1.57f : 1.0f);
            float rise = scale * (ice ? (kind == 1 ? 8.6f : 5.5f) : (kind == 3 ? 11.7f : 6.5f));
            rise *= aspect;
            Block(g, at, up, along, east, breadth, length, rise, seed, ice);
            int companions = kind == 1 ? 3 : 2;
            for (int j = 0; j < companions; j++)
            {
                Vector3 next = Ground(
                    at
                        + along * (scale * (j + 1) * 2.2f)
                        + east * (scale * Mathf.Sin(seed % 13 + j) * 2.3f),
                    0
                );
                float f = .65f - j * .13f;
                Block(
                    g,
                    next,
                    up,
                    along,
                    east,
                    breadth * f,
                    length * f,
                    rise * f * (.86f + .18f * j),
                    seed + j + 15,
                    ice
                );
            }
        }
        if (solid)
        {
            if (arch)
            {
                contacts.Add(at + up * scale * .87f);
                radii.Add(scale * 1.42f);
                contacts.Add(Ground(at + along * 11.2f * scale) + up * scale * .87f);
                radii.Add(scale * 1.42f);
                contacts.Add(at + along * 5.6f * scale + up * 6.45f * scale);
                radii.Add(scale * 1.37f);
            }
            else
                for (int i = 0; i < 3; i++)
                {
                    contacts.Add(at + along * (i - 1) * breadth * .77f + up * breadth * .33f);
                    radii.Add(breadth * .90f);
                }
        }
        Formations++;
    }

    public void TemperateGrove(
        SurfaceArt.Geometry wood,
        SurfaceArt.Geometry crown,
        Vector3 at,
        Vector3 up,
        Vector3 tangent,
        Vector3 side,
        int seed,
        float size,
        bool wet,
        bool near
    )
    {
        Color timber = new Color(.30f, .29f, .19f);
        float height = (wet ? 4.4f : 7.0f) * size;
        for (int tree = 0; tree < 3; tree++)
        {
            float a = seed % 7 + tree * 2.39996f;
            Vector3 outward = tangent * Mathf.Cos(a) + side * Mathf.Sin(a);
            Vector3 basePos = Ground(at + outward * (size * (wet ? 1.87f : 1.09f)), -.23f);
            Vector3 fork = at + outward * (size * (wet ? 1.46f : 2.23f)) + up * height;
            wood.Tube(
                basePos,
                fork,
                size * .28f,
                size * .12f,
                outward * (-size * .42f),
                timber,
                near ? 9 : 6,
                5
            );
            if (wet)
            {
                Vector3 other = Ground(basePos + outward * (size * 2.2f), -.15f);
                wood.Tube(
                    Vector3.Lerp(basePos, fork, .54f),
                    other,
                    size * .20f,
                    .06f,
                    outward * (size * .61f),
                    timber,
                    6,
                    4
                );
            }
            for (int leaf = 0; leaf < (near ? 7 : 5); leaf++)
            {
                float phi = a + leaf * 2.39996f;
                Vector3 spread = tangent * Mathf.Cos(phi) + side * Mathf.Sin(phi);
                float length = size * (wet ? 3.5f : 2.75f);
                Vector3 tip = fork + spread * size * .83f;
                wood.Tube(fork, tip, size * .12f, .035f, up * .15f, timber, 5, 3);
                SurfaceScenery.CanopySpray(
                    crown,
                    tip,
                    spread,
                    up,
                    size * .92f,
                    length,
                    wet ? new Color(.14f, .36f, .27f) : new Color(.54f, .31f, .13f),
                    !wet
                );
            }
        }
        Formations++;
    }

    public void RenderScans(Transform root)
    {
        if (scans.Count == 0)
            return;
        scanMesh = new Mesh
        {
            name = "Native grade / clustered scanned province outcrops",
            indexFormat = IndexFormat.UInt32,
        };
        scanMesh.CombineMeshes(scans.ToArray());
        scanMesh.RecalculateBounds();
        var o = new GameObject("Exposed regional geology");
        o.transform.SetParent(root, false);
        o.AddComponent<MeshFilter>().sharedMesh = scanMesh;
        o.AddComponent<MeshRenderer>().sharedMaterial = scanStone;
    }
}
