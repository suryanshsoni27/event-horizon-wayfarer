using System;
using System.Collections.Generic;
using UnityEngine;

// Stable local scenery anchored to the live planet, sharing visual populations and native contacts.
[DefaultExecutionOrder(-70)]
public sealed class SurfaceScenery : MonoBehaviour
{
    public static SurfaceScenery Current { get; private set; }
    PlanetExpedition ground;
    SurfaceArt art;

    sealed class Patch
    {
        internal PlanetExpedition.Planet planet;
        internal Vector3 focus;
        internal Transform root;
        internal Mesh structure,
            leaves,
            cover;
        internal PlanetBiomes province;
        internal readonly List<Vector3> contacts = new List<Vector3>(57);
        internal readonly List<float> radii = new List<float>(57);
        internal int landmarks;

        internal void Clear()
        {
            if (root != null)
            {
                root.gameObject.SetActive(false);
                Destroy(root.gameObject);
            }
            if (structure != null)
                Destroy(structure);
            if (leaves != null)
                Destroy(leaves);
            if (cover != null)
                Destroy(cover);
            province?.Clear();
            root = null;
            structure = leaves = cover = null;
            planet = null;
            contacts.Clear();
            radii.Clear();
            landmarks = 0;
        }
    }

    Patch current = new Patch(),
        replacement = new Patch();
    IEnumerator<int> stream;
    DefenseGame game;
    bool refreshRequested;
    readonly SurfaceArt.Geometry wood = new SurfaceArt.Geometry(),
        foliage = new SurfaceArt.Geometry(),
        cover = new SurfaceArt.Geometry();
    readonly List<Candidate> candidates = new List<Candidate>(440);
    static readonly Vector3[] Axes =
    {
        Vector3.right,
        Vector3.left,
        Vector3.up,
        Vector3.down,
        Vector3.forward,
        Vector3.back,
    };
    public string ProvinceRegion => current.province?.Region ?? string.Empty;
    public int ProvinceFormations => current.province?.Formations ?? 0;
    public int ScannedOutcrops => current.province?.ScanCount ?? 0;
    public int GroundCoverPatches => current.province?.CoverPatches ?? 0;
    Material bark,
        canopy;
    float timer;
    public int Quality = 1;

    public void SetQuality(int value)
    {
        if (Quality != value)
        {
            Quality = value;
            Refresh();
        }
    }

    public List<Vector3> Contacts => current.contacts;
    public List<float> Radii => current.radii;
    public int Landmarks => current.landmarks;
    public int Vertices =>
        (current.structure == null ? 0 : current.structure.vertexCount)
        + (current.leaves == null ? 0 : current.leaves.vertexCount)
        + (current.cover == null ? 0 : current.cover.vertexCount)
        + (current.province?.ScanVertices ?? 0);
    public PlanetExpedition.Planet BoundPlanet =>
        current.root != null
        && current.planet?.root != null
        && current.root.parent == current.planet.root.transform
            ? current.planet
            : null;

    public void Initialize(PlanetExpedition expedition, SurfaceArt materials)
    {
        Current = this;
        current.province = new PlanetBiomes();
        replacement.province = new PlanetBiomes();
        game = expedition.GetComponent<DefenseGame>();
        ground = expedition;
        art = materials;
        canopy = new Material(materials.vegetation);
        canopy.SetTexture("_LeafMap", Resources.Load<Texture2D>("CanopySprigs"));
        canopy.EnableKeyword("_CANOPY_SPRIG");
        bark = new Material(Shader.Find("Orbit/XenoChitin"));
        bark.SetTexture("_AlbedoMap", Resources.Load<Texture2D>("Surfaces/alien_bark_v1"));
    }

    public void Refresh()
    {
        refreshRequested = true;
        timer = 0;
    }

    void CancelStream()
    {
        stream?.Dispose();
        stream = null;
        replacement.Clear();
    }

    // Alternating resistant caps and eroded beds give each butte a local silhouette.
    static readonly float[] BedHeight =
    {
        -0.33f,
        -0.04f,
        0.08f,
        0.19f,
        0.32f,
        0.37f,
        0.40f,
        0.50f,
        0.61f,
        0.65f,
        0.70f,
        0.80f,
        0.85f,
        0.91f,
        0.97f,
        1f,
    };
    static readonly float[] BedRadius =
    {
        2.15f,
        2.02f,
        1.83f,
        1.62f,
        1.47f,
        1.58f,
        1.29f,
        1.20f,
        1.07f,
        1.29f,
        1.13f,
        0.94f,
        1.29f,
        1.34f,
        1.16f,
        0.025f,
    };

    static void SandstonePillar(
        SurfaceArt.Geometry geo,
        Vector3 at,
        Vector3 up,
        Vector3 forward,
        Vector3 right,
        float size,
        float height,
        int seed,
        Color color,
        bool near
    )
    {
        int sides = near ? 18 : 11,
            first = geo.vertices.Count;
        float phase = (seed & 255) / 256f * Mathf.PI * 2;
        float rise = height * (0.63f + (seed >> 9 & 31) * 0.021f),
            stretch = 0.78f + (seed >> 17 & 31) * 0.014f;
        for (int row = 0; row < BedHeight.Length; row++)
        {
            float y = BedHeight[row];
            float upper = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.26f, 0.91f, y));
            float cap = 0.72f + ((seed >> 5) & 15) * 0.065f;
            bool fin = (seed & 3) == 0;
            float breadth = Mathf.Lerp(1, fin ? 1.63f : cap, upper);
            float depth = Mathf.Lerp(1, fin ? 0.52f : 1.0f, upper);
            Vector3 drift = right * Mathf.Sin(phase + y * 2) * y * size + forward * y * size * 0.4f;
            for (int j = 0; j <= sides; j++)
            {
                float a = (j % sides) * (2 * Mathf.PI / sides);
                float r =
                    BedRadius[row]
                    * size
                    * (
                        1
                        + 0.22f * Mathf.Sin(3 * a + phase + y * 0.7f)
                        + 0.13f * Mathf.Cos(5 * a - phase + y * 2)
                    );
                float ledge =
                    y > 0
                        ? size
                            * (
                                0.21f * Mathf.Sin(a * 2 + phase + y)
                                + upper * 0.34f * Mathf.Sin(a + phase)
                            )
                        : 0;
                geo.vertices.Add(
                    at
                        + drift
                        + up * (y * rise + ledge)
                        + (
                            right * Mathf.Sin(a) * stretch * breadth
                            + forward * Mathf.Cos(a) * depth
                        ) * r
                );
                geo.colors.Add(color);
                geo.uv.Add(new Vector2((float)j / sides, y));
                if (j == sides || row == BedHeight.Length - 1)
                    continue;
                int i = first + row * (sides + 1) + j,
                    above = i + sides + 1;
                geo.triangles.Add(i);
                geo.triangles.Add(i + 1);
                geo.triangles.Add(above);
                geo.triangles.Add(i + 1);
                geo.triangles.Add(above + 1);
                geo.triangles.Add(above);
            }
        }
        for (int row = 0; row < BedHeight.Length; row++)
        for (int j = 0; j <= sides; j++)
        {
            int seam = j % sides;
            int a = first + row * (sides + 1);
            Vector3 tangent =
                geo.vertices[a + (seam + 1) % sides] - geo.vertices[a + (seam + sides - 1) % sides];
            Vector3 vertical =
                geo.vertices[first + Mathf.Min(BedHeight.Length - 1, row + 1) * (sides + 1) + seam]
                - geo.vertices[first + Mathf.Max(0, row - 1) * (sides + 1) + seam];
            geo.normals.Add(
                row == BedHeight.Length - 1 ? up : Vector3.Cross(tangent, vertical).normalized
            );
        }
    }

    // A single curved spray carries dozens of photographic leaflets. Its midrib and
    // outer leaflets bend at different rates; the alpha silhouette is shared by every pass.
    internal static void CanopySpray(
        SurfaceArt.Geometry g,
        Vector3 at,
        Vector3 along,
        Vector3 up,
        float width,
        float length,
        Color foliageTint,
        bool fern
    )
    {
        along.Normalize();
        Vector3 side = Vector3.Cross(along, up).normalized;
        int first = g.vertices.Count;
        const int rows = 5;
        for (int row = 0; row <= rows; row++)
        {
            float t = row / (float)rows;
            float curl = (Mathf.Sin(t * Mathf.PI) * 0.21f - 0.21f * t * t) * length;
            Vector3 middle = at + along * (t * length) + up * curl;
            Vector3 tangent = along + up * (0.21f * Mathf.PI * Mathf.Cos(t * Mathf.PI) - 0.42f * t);
            for (int column = 0; column < 3; column++)
            {
                int sign = column - 1;
                float fold = -Mathf.Abs(sign) * width * (0.18f + t * 0.12f);
                g.vertices.Add(middle + side * (width * sign) + up * fold);
                g.normals.Add(Vector3.Cross(side - up * sign * 0.23f, tangent).normalized);
                g.uv.Add(
                    new Vector2((fern ? 0 : 0.5f) + 0.002f + column * 0.248f, 0.003f + t * 0.994f)
                );
                Color tint = Color.Lerp(
                    new Color(0.64f, 0.78f, 0.66f),
                    Color.white,
                    Mathf.Clamp01(foliageTint.g * 2.6f + t * 0.2f)
                );
                tint.a = t * (0.62f + 0.38f * Mathf.Abs(sign));
                g.colors.Add(tint);
                if (column == 2 || row == rows)
                    continue;
                int k = first + row * 3 + column;
                g.triangles.Add(k);
                g.triangles.Add(k + 1);
                g.triangles.Add(k + 3);
                g.triangles.Add(k + 1);
                g.triangles.Add(k + 4);
                g.triangles.Add(k + 3);
            }
        }
    }

    void Update()
    {
        if (ground == null)
            return;
        timer -= Time.deltaTime;
        if (timer > 0 && stream == null && !refreshRequested)
            return;
        Vector3 focus = ground.OnFoot ? ground.Focus : Camera.main.transform.position;
        var p = ground.Nearest(focus);
        if (p == null || p.root == null || ground.Alt(focus) > 150)
        {
            if (stream != null)
                CancelStream();
            if (current.planet != null)
                current.Clear();
            refreshRequested = false;
            timer = .8f;
            return;
        }
        Vector3 localFocus = focus - p.body.P;
        bool mustReplace = refreshRequested || p != BoundPlanet;
        // A teleport cannot use the previous region's contact set while a replacement streams.
        bool discontinuity = (localFocus - current.focus).sqrMagnitude > 90 * 90;
        bool driving = game != null && game.RoverReady && !ground.OnFoot;
        if (stream != null && (mustReplace || discontinuity))
            CancelStream();
        if (stream == null)
        {
            timer = .8f;
            if (!mustReplace && (localFocus - current.focus).sqrMagnitude <= 22 * 22)
                return;
            stream = Generate(replacement, p, localFocus);
        }
        refreshRequested = false;
        bool slice = driving && !mustReplace && !discontinuity;
        long deadline =
            System.Diagnostics.Stopwatch.GetTimestamp()
            + System.Diagnostics.Stopwatch.Frequency / 450;
        while (stream.MoveNext())
            if (slice && System.Diagnostics.Stopwatch.GetTimestamp() >= deadline)
                return;
        stream.Dispose();
        stream = null;
        var retired = current;
        current = replacement;
        replacement = retired;
        current.root.gameObject.SetActive(true);
        replacement.Clear();
    }

    public float Altitude(PlanetExpedition.Planet p, Vector3 world, float alt)
    {
        if (p != BoundPlanet || alt > 16)
            return alt;
        Vector3 local = world - p.body.P;
        for (int i = 0; i < Contacts.Count; i++)
            alt = Mathf.Min(alt, Vector3.Distance(local, Contacts[i]) - Radii[i]);
        return alt;
    }

    public Vector3 Clearance(PlanetExpedition.Planet p, Vector3 world, float radius)
    {
        if (p != BoundPlanet)
            return world;
        for (int i = 0; i < Contacts.Count; i++)
        {
            Vector3 d = world - p.body.P - Contacts[i];
            float r = Radii[i] + radius;
            if (d.sqrMagnitude < r * r)
                world =
                    p.body.P
                    + Contacts[i]
                    + (d.sqrMagnitude < .00001f ? Vector3.up : d.normalized) * r;
        }
        return world;
    }

    struct Candidate
    {
        public Vector3 normal,
            pos;
        public int seed;
        public float distance;
    }

    static void ResetGeometry(SurfaceArt.Geometry g)
    {
        g.vertices.Clear();
        g.normals.Clear();
        g.triangles.Clear();
        g.colors.Clear();
        g.uv.Clear();
    }

    IEnumerator<int> Generate(Patch target, PlanetExpedition.Planet p, Vector3 localFocus)
    {
        target.planet = p;
        target.focus = localFocus;
        var province = target.province;
        var contacts = target.contacts;
        var radii = target.radii;
        var biome = SurfaceEcology.Climate(p.key);
        province.Begin(p, biome, Quality);
        Vector3 dir = localFocus.normalized;
        candidates.Clear();
        var operations = ground.GetComponent<SurfaceOperations>();
        for (int face = 0; face < 6; face++)
        {
            Vector3 axis = Axes[face];
            float facing = Vector3.Dot(dir, axis);
            if (facing < .55f)
                continue;
            Vector3 a = new Vector3(axis.y, axis.z, axis.x),
                cube = dir / facing;
            float tile =
                (biome == SurfaceEcology.Biome.Temperate ? 16f : 22f) / (float)p.body.radius;
            int cx = Mathf.FloorToInt((Vector3.Dot(cube, a) + 1) / tile),
                cy = Mathf.FloorToInt((Vector3.Dot(cube, Vector3.Cross(axis, a)) + 1) / tile);
            for (int x = cx - 10; x <= cx + 10; x++)
            {
                yield return 0;
                for (int y = cy - 10; y <= cy + 10; y++)
                {
                    int seed = unchecked(
                        x * 73856093
                        ^ y * 19349663
                        ^ face * 83492791
                        ^ (int)(p.body.seed % 1000) * 5371
                    );
                    var rng = new System.Random(seed);
                    if (rng.NextDouble() > .78)
                        continue;
                    float u = (x + (float)rng.NextDouble()) * tile - 1,
                        v = (y + (float)rng.NextDouble()) * tile - 1;
                    if (Mathf.Abs(u) > 1 || Mathf.Abs(v) > 1)
                        continue;
                    Vector3 n = PlanetTerrainLOD.Direction(face, u, v);
                    float h = PlanetExpedition.Height(n, p.body.seed, p.body.radius);
                    if (h < 2.5f)
                        continue;
                    Vector3 pos = n * ((float)p.body.radius + h - .18f);
                    // Locally generated mesas and tree trunks must not intersect
                    // the authored hunt floor or its moving camera corridor.
                    if (
                        game.ArenaBattle
                        && p.storySite != null
                        && (pos - p.storySite.Center).sqrMagnitude < 41 * 41
                    )
                        continue;
                    if (
                        operations != null
                        && operations.ReservedApproach(
                            p,
                            pos,
                            biome == SurfaceEcology.Biome.Temperate ? 1.1f : 9.8f
                        )
                    )
                        continue;
                    float dist = (pos - localFocus).sqrMagnitude;
                    if (dist > 190 * 190)
                        continue;
                    // Trees choose stable sites before boulders stream; boulders yield to near trunks.
                    if (
                        SurfaceSettlement.Current != null
                        && SurfaceSettlement.Current.Altitude(p, p.body.P + pos, 0) < -.4f
                    )
                        continue;
                    if (game.CityAltitude(p.body.P + pos, 0) < -.4f)
                        continue;
                    candidates.Add(
                        new Candidate
                        {
                            normal = n,
                            pos = pos,
                            seed = seed,
                            distance = dist,
                        }
                    );
                }
            }
        }
        candidates.Sort((a, b) => a.distance.CompareTo(b.distance));
        // Mesh.SetVertices copies its input into Unity. Refill these same buffers when the
        // player drives into a neighbouring cell, avoiding per-cell multi-megabyte GC spikes.
        ResetGeometry(wood);
        ResetGeometry(foliage);
        ResetGeometry(cover);
        foreach (var c in candidates)
        {
            yield return 0;
            int budget =
                Quality == 0 ? 48
                : Quality == 1 ? 80
                : 96;
            if (biome != SurfaceEcology.Biome.Temperate)
                budget =
                    Quality == 0 ? 36
                    : Quality == 1 ? 51
                    : 65;
            if (target.landmarks >= budget)
                break;
            var rng = new System.Random(c.seed);
            bool near = c.distance < 75 * 75,
                conifer = (c.seed & 3) == 0;
            Vector3 n = c.normal,
                t = PlanetExpedition.SurfaceTangent(n, Vector3.forward),
                side = Vector3.Cross(n, t),
                at = c.pos;
            float rotation = (c.seed & 1023) * (Mathf.PI / 512);
            float size = .75f + (float)rng.NextDouble() * .65f,
                height = (biome == SurfaceEcology.Biome.Temperate ? 10 : 7) * size;
            Color color =
                biome == SurfaceEcology.Biome.Temperate ? new Color(.16f, .18f, .14f, 0)
                : biome == SurfaceEcology.Biome.Arid ? new Color(.42f, .26f, .15f, 0)
                : new Color(.40f, .56f, .61f, 0);
            float thick =
                biome == SurfaceEcology.Biome.Temperate ? .55f
                : biome == SurfaceEcology.Biome.Arid ? 1.9f
                : 1.1f;
            province.Dress(cover, at, n, t, side, c.seed, size, near);
            if (biome != SurfaceEcology.Biome.Temperate && (c.seed & 7) != 0)
            {
                province.Formation(
                    wood,
                    at,
                    n,
                    t,
                    side,
                    c.seed,
                    size,
                    contacts,
                    radii,
                    target.landmarks < 19,
                    !game.ArenaBattle
                );
                target.landmarks++;
                continue;
            }
            if (biome == SurfaceEcology.Biome.Temperate)
            {
                bool wetland = at.magnitude - p.body.radius < 22;
                int variant = p.story?.Geology ?? 0;
                if ((c.seed & 7) == 1 || (wetland && (c.seed & 7) == 3))
                    province.TemperateGrove(
                        wood,
                        foliage,
                        at,
                        n,
                        t,
                        side,
                        c.seed,
                        size,
                        wetland,
                        near
                    );
                height *= wetland
                    ? .70f + (c.seed >> 6 & 7) * .064f
                    : .89f + variant * .06f + (c.seed >> 6 & 7) * .057f;
            }
            if (biome == SurfaceEcology.Biome.Arid)
                SandstonePillar(wood, at, n, t, side, size, height, c.seed, color, near);
            else
                wood.Tube(
                    at - n * 1.4f,
                    at + n * height,
                    thick * size,
                    (biome == SurfaceEcology.Biome.Arid ? .85f : .1f) * size,
                    t * size * .7f,
                    color,
                    biome == SurfaceEcology.Biome.Frozen ? 7
                        : near ? 16
                        : 10,
                    near ? 16 : 9
                );
            if (biome == SurfaceEcology.Biome.Frozen)
            {
                for (int shard = 0; shard < (near ? 5 : 3); shard++)
                {
                    float a = rotation + shard * 2.39996f;
                    Vector3 lee = t * Mathf.Cos(a) + side * Mathf.Sin(a);
                    float fraction = 0.37f + 0.08f * shard;
                    Vector3 socket = at + n * (height * fraction);
                    Vector3 peak =
                        socket
                        + n * (height * (0.35f + (c.seed >> shard & 3) * 0.06f))
                        + lee * size * (1.05f + 0.23f * shard);
                    wood.Tube(
                        socket,
                        peak,
                        size * (0.40f + 0.07f * shard),
                        size * 0.027f,
                        lee * size * 0.27f,
                        new Color(0.52f, 0.68f, 0.74f),
                        5,
                        3
                    );
                }
            }
            // Rounded native contact envelopes occupy only the solid lower trunk or pillar.
            if (target.landmarks < 19)
                for (int j = 0; j < 3; j++)
                {
                    contacts.Add(
                        at
                            + n * (.45f + j * .72f) * size
                            + t * Mathf.Sin((.45f + j * .72f) / height * Mathf.PI) * size * .7f
                    );
                    radii.Add(thick * size * (1 - j * .06f));
                }
            for (
                int branch = 0;
                branch
                    < (
                        biome == SurfaceEcology.Biome.Temperate ? 7
                        : biome == SurfaceEcology.Biome.Arid ? 0
                        : 4
                    );
                branch++
            )
            {
                float angle = rotation + branch * 2.39996f + (float)rng.NextDouble() * .3f;
                Vector3 outwards = t * Mathf.Cos(angle) + side * Mathf.Sin(angle);
                float y = height * (.45f + branch * .065f);
                Vector3 start = at + n * y + t * size * .55f,
                    end =
                        start
                        + outwards * size * (biome == SurfaceEcology.Biome.Temperate ? 4.1f : 1.9f)
                        + n * size * 2.0f;
                wood.Tube(
                    start,
                    end,
                    .22f * size,
                    .025f * size,
                    n * size * .6f,
                    color,
                    biome == SurfaceEcology.Biome.Frozen ? 6
                        : near ? 12
                        : 8,
                    near ? 10 : 5
                );
                if (biome == SurfaceEcology.Biome.Temperate && !conifer)
                    for (int twig = 0; twig < (near ? 5 : 3); twig++)
                    {
                        Vector3 tip = Vector3.Lerp(start, end, .44f + twig * .18f),
                            across = Vector3.Cross(n, outwards);
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            Vector3 leafDir = (
                                outwards * .65f + across * sign * .65f + n * .12f
                            ).normalized;
                            CanopySpray(
                                foliage,
                                tip,
                                leafDir,
                                n,
                                .45f * size,
                                2.0f * size,
                                new Color(.10f + twig * .018f, .24f, .20f),
                                conifer
                            );
                            CanopySpray(
                                foliage,
                                tip + leafDir * size * .55f,
                                leafDir * .8f + outwards * .2f,
                                n,
                                .30f * size,
                                1.35f * size,
                                new Color(.24f, .27f, .12f),
                                conifer
                            );
                        }
                    }
                else if (biome == SurfaceEcology.Biome.Frozen)
                    wood.Horn(
                        end - n * size,
                        end + n * size * .6f,
                        .32f * size,
                        new Color(.50f, .65f, .7f),
                        t * .25f,
                        6,
                        5
                    );
            }
            if (biome == SurfaceEcology.Biome.Temperate)
            {
                if (conifer)
                    for (int tier = 0; tier < 7; tier++)
                    for (int leaf = 0; leaf < 10; leaf++)
                    {
                        float a = rotation + leaf * Mathf.PI * .2f + tier * .43f;
                        Vector3 outwards = t * Mathf.Cos(a) + side * Mathf.Sin(a),
                            tip = at + n * height * (.30f + tier * .094f);
                        float reach =
                            size
                            * (3.9f - tier * .40f)
                            * (0.90f + 0.16f * Mathf.Cos(a - rotation * 2));
                        CanopySpray(
                            foliage,
                            tip,
                            outwards - n * .12f,
                            n,
                            reach * .40f,
                            reach,
                            new Color(.10f, .21f, .15f),
                            conifer
                        );
                    }
                else
                    for (int crown = 0; crown < (near ? 14 : 9); crown++)
                    {
                        float a = rotation + crown * 2.39996f;
                        Vector3 outwards = t * Mathf.Cos(a) + side * Mathf.Sin(a),
                            tip =
                                at
                                + n * (height * (.72f + (crown % 3) * .075f))
                                + outwards * size * 1.3f;
                        CanopySpray(
                            foliage,
                            tip,
                            outwards + n * .15f,
                            n,
                            1.3f * size,
                            3.2f * size,
                            new Color(.15f, .29f, .15f),
                            conifer
                        );
                        CanopySpray(
                            foliage,
                            tip,
                            -outwards + n * .2f,
                            n,
                            1.0f * size,
                            2.6f * size,
                            new Color(.22f, .30f, .12f),
                            conifer
                        );
                    }
            }
            for (int j = 0; j < (biome == SurfaceEcology.Biome.Arid ? 0 : 5); j++)
            {
                Vector3 outwards = Quaternion.AngleAxis(j * 72, n) * t,
                    end =
                        at
                        + outwards * size * (biome == SurfaceEcology.Biome.Temperate ? 2.3f : 1.7f);
                Vector3 radial = end.normalized;
                end =
                    radial
                    * (
                        (float)p.body.radius
                        + PlanetExpedition.Height(radial, p.body.seed, p.body.radius)
                    );
                wood.Tube(
                    at + n * size * .8f,
                    end,
                    .27f * size,
                    .035f * size,
                    n * size * .2f,
                    color,
                    near ? 12 : 8,
                    near ? 8 : 4
                );
            }
            target.landmarks++;
        }
        if (p.headland != null)
            p.headland.AppendNearContacts(localFocus, contacts, radii);
        target.root = new GameObject("STREAMED LANDSCAPES / " + biome).transform;
        target.root.gameObject.SetActive(false);
        target.root.SetParent(p.root.transform, false);
        target.structure = SceneryMesh(wood, "Continuous branching " + biome + " landmarks");
        foreach (int step in Upload(wood, target.structure))
            yield return step;
        art.MeshObject(
            "Rooted canopy / weathered pillars",
            target.root,
            target.structure,
            biome == SurfaceEcology.Biome.Temperate ? bark : province.Stone
        );
        province.RenderScans(target.root);
        yield return 0;
        if (cover.vertices.Count > 0)
        {
            target.cover = SceneryMesh(cover, "Province understory and loose rock formations");
            foreach (int step in Upload(cover, target.cover))
                yield return step;
            art.MeshObject(
                "Ferns, succulent beds and broken ice",
                target.root,
                target.cover,
                province.Stone
            );
        }
        if (foliage.vertices.Count > 0)
        {
            target.leaves = SceneryMesh(foliage, "Veined alien canopy / rooted wind");
            foreach (int step in Upload(foliage, target.leaves))
                yield return step;
            art.MeshObject("Scanned canopy sprays", target.root, target.leaves, canopy);
        }
    }

    static Mesh SceneryMesh(SurfaceArt.Geometry geometry, string name) =>
        new Mesh
        {
            name = name,
            indexFormat =
                geometry.vertices.Count > 65000
                    ? UnityEngine.Rendering.IndexFormat.UInt32
                    : UnityEngine.Rendering.IndexFormat.UInt16,
        };

    // Large native copies are separate work units as well. Bounds are evaluated once after indexing.
    static IEnumerable<int> Upload(SurfaceArt.Geometry geometry, Mesh mesh)
    {
        mesh.SetVertices(geometry.vertices);
        yield return 0;
        mesh.SetColors(geometry.colors);
        yield return 0;
        if (geometry.uv.Count == geometry.vertices.Count)
            mesh.SetUVs(0, geometry.uv);
        yield return 0;
        mesh.SetTriangles(geometry.triangles, 0, false);
        yield return 0;
        if (geometry.normals.Count == geometry.vertices.Count)
            mesh.SetNormals(geometry.normals);
        else
            mesh.RecalculateNormals();
        yield return 0;
        mesh.RecalculateBounds();
    }

    void OnDestroy()
    {
        CancelStream();
        current.Clear();
        current.province?.Dispose();
        replacement.province?.Dispose();
        if (bark != null)
            Destroy(bark);
        if (canopy != null)
            Destroy(canopy);
        if (Current == this)
            Current = null;
    }
}
