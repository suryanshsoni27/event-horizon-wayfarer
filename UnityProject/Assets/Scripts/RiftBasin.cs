using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// A fracture field follows native elevations. Solid ridges begin outside the
// playable depression, preserving both the foot solver and the camera corridor.
internal sealed partial class RiftBasin : IDisposable
{
    readonly Mesh rock;
    readonly GameObject root;
    readonly Material material;
    readonly Light bounce;
    readonly System.Random rand;
    readonly List<Vector3> positions = new(62000);
    readonly List<Vector2> tags = new(62000);
    readonly List<int> indices = new(260000);
    readonly StoryLanding site;
    readonly Vector3 origin;
    readonly int region;

    float Range(float lo, float hi) => Mathf.Lerp(lo, hi, (float)rand.NextDouble());

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Vector3 Ray(float a) => V(Mathf.Cos(a), 0, Mathf.Sin(a));

    public RiftBasin(StoryLanding landing, Vector3 planet, int field, int realm, int quality)
    {
        site = landing;
        region = field;
        rand = new System.Random(1407 + region * 311 + realm * 173);
        origin = site.Point(new Vector2(0, -5));
        root = new GameObject(
            "Hunt / " + new[] { "Talon Vale", "Cinder fracture", "Mirror rime" }[region]
        );
        root.transform.SetPositionAndRotation(planet + origin, site.Rotation);
        material = new Material(Resources.Load<Shader>("RiftMineral"));
        material.SetTexture("_Rock", Resources.Load<Texture2D>("Surfaces/bedrock_diff"));
        material.SetTexture("_Breakup", Resources.Load<Texture2D>("Surfaces/rock_diff"));
        material.SetFloat("_Field", field);
        string fieldMap =
            region == 0 ? "grass_diff"
            : region == 1 ? "riverbed_diff"
            : "wind_snow_diff";
        material.SetTexture("_Ground", Resources.Load<Texture2D>("Surfaces/" + fieldMap));
        Color seam =
            field == 1 ? new Color(1.56f, .18f, .025f)
            : field == 2 ? new Color(.075f, .53f, 1.24f)
            : new Color(.23f, .41f, .19f);
        material.SetColor("_Vein", seam);
        material.SetColor(
            "_Stone",
            field == 1 ? new Color(.52f, .29f, .205f)
                : field == 2 ? new Color(.43f, .69f, .94f)
                : new Color(.263f, .323f, .289f)
        );
        material.SetColor(
            "_Zenith",
            field == 1 ? new Color(.13f, .142f, .236f)
                : field == 2 ? new Color(.083f, .177f, .34f)
                : new Color(.052f, .166f, .256f)
        );
        material.SetColor(
            "_Atmosphere",
            field == 1 ? new Color(1.11f, .627f, .352f)
                : field == 2 ? new Color(.644f, .81f, 1.02f)
                : new Color(.45f, .637f, .645f)
        );
        fidelity = quality;
        BeginGrove(realm);
        material.SetTexture("_RockNormal", Resources.Load<Texture2D>("Surfaces/bedrock_normal"));
        material.SetTexture("_Bark", Resources.Load<Texture2D>("Surfaces/alien_bark_v1"));
        string detail =
            region == 0 ? "grass_normal"
            : region == 1 ? "riverbed_surface"
            : "wind_snow_surface";
        material.SetTexture("_SoilNormal", Resources.Load<Texture2D>("Surfaces/" + detail));
        Floor();
        Escarpments();
        Sky();
        rock = new Mesh { name = root.name + " / geology", indexFormat = IndexFormat.UInt32 };
        rock.SetVertices(positions);
        rock.SetUVs(0, tags);
        rock.SetTriangles(indices, 0);
        rock.RecalculateNormals();
        rock.RecalculateBounds();
        rock.UploadMeshData(true);
        PrepareImpacts();
        positions.Clear();
        positions.TrimExcess();
        tags.Clear();
        tags.TrimExcess();
        indices.Clear();
        indices.TrimExcess();
        BuildFractures();
        Meadows();
        FinishGrove();
        PrepareSun();
        PrepareWake();
        PrepareCurrent();
        root.AddComponent<MeshFilter>().sharedMesh = rock;
        var renderer = root.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        bounce = new GameObject("Core reflection").AddComponent<Light>();
        bounce.transform.SetParent(root.transform, false);
        bounce.type = LightType.Point;
        bounce.intensity = 5;
        bounce.range = 24;
        bounce.color = Color.Lerp(seam, Color.white, .19f);
        bounce.shadows = LightShadows.None;
    }

    float Height(Vector3 local) =>
        Vector3.Dot(site.Point(new Vector2(local.x, local.z - 5)) - origin, site.Up);

    int Add(Vector3 at, int group, float shade = 1)
    {
        int next = positions.Count;
        positions.Add(at);
        tags.Add(new Vector2(group, shade));
        return next;
    }

    void Quad(int a, int b, int c, int d)
    {
        indices.Add(a);
        indices.Add(b);
        indices.Add(c);
        indices.Add(a);
        indices.Add(c);
        indices.Add(d);
    }

    const int Cells = 142;
    const float Spacing = .56f;
    readonly float[] floorHeights = new float[(Cells + 1) * (Cells + 1)];

    // Same diagonal split as Floor. Fragments hit the actual visible triangles
    // without repeating the planet noise evaluation on every physics substep.
    float SupportHeight(Vector3 local)
    {
        float x = local.x / Spacing + Cells / 2,
            z = local.z / Spacing + Cells / 2;
        if (x < 0 || z < 0 || x >= Cells || z >= Cells)
            return Height(local);
        int ix = (int)x,
            iz = (int)z;
        x -= ix;
        z -= iz;
        int k = iz * (Cells + 1) + ix;
        float a = floorHeights[k],
            b = floorHeights[k + 1],
            c = floorHeights[k + Cells + 1],
            d = floorHeights[k + Cells + 2];
        return x <= z ? a + (d - c) * x + (c - a) * z : a + (b - a) * x + (d - b) * z;
    }

    void Floor()
    {
        const int span = Cells;
        for (int z = 0; z <= span; z++)
        for (int x = 0; x <= span; x++)
        {
            var point = V((x - span / 2) * Spacing, 0, (z - span / 2) * Spacing);
            point.y = Height(point) + .068f;
            floorHeights[z * (span + 1) + x] = point.y;
            int i = Add(point, 0, Range(.78f, 1.27f));
            if (x * z != 0)
                Quad(i - span - 2, i - 1, i, i - span - 1);
        }
        CloseRim();
        // Long faults fork as they descend from each impact ridge.
        for (int j = 0; j < (region == 1 ? 13 : 0); j++)
        {
            float a = Range(0, 6.283f);
            var dir = Ray(a);
            var side = Ray(a + 1.57f);
            var p = dir * Range(5, 20);
            for (int k = 0; k < 18; k++)
            {
                p += dir * Range(.42f, 1.7f) + side * Range(-.72f, .72f);
                p.y = Height(p) + .088f;
                var w = Range(.008f, .069f);
                var index = Add(p + side * w, 3, Range(.13f, .98f));
                Add(p - side * w, 3, Range(.09f, .64f));
                if (k > 0)
                    Quad(index - 2, index - 1, index + 1, index);
            }
        }
    }

    // Continue each edge into the inner wall of the distant mountain ring.
    // Reuse the exact floor vertices so the reveal survives a high dive camera.
    void CloseRim()
    {
        const int stride = Cells + 1;
        for (int side = 0; side < 4; side++)
        {
            for (int j = 0; j <= Cells; j++)
            {
                int source = side switch
                {
                    0 => j,
                    1 => j * stride + Cells,
                    2 => stride * stride - 1 - j,
                    _ => (Cells - j) * stride,
                };
                Vector3 edge = positions[source];
                var ray = new Vector3(edge.x, 0, edge.z).normalized;
                for (int row = 0; row <= 6; row++)
                {
                    float t = row / 6f;
                    var p = edge + ray * t * 14;
                    p.y =
                        Mathf.Lerp(edge.y, -29, t * t)
                        + Mathf.Sin(t * Mathf.PI)
                            * Mathf.PerlinNoise(p.z * .34f, p.x * .34f)
                            * 3.1f;
                    int index = Add(p, 1, .76f);
                    if (j > 0 && row > 0)
                        Quad(index - 8, index - 1, index, index - 7);
                }
            }
        }
    }

    // Disjoint facet normals avoid smooth inflated pillars. Each crown follows
    // an inclined fracture plane. Side slivers and companion flakes lean together.
    readonly Vector3[] corners = new Vector3[8 * 6];

    void Pillar(
        Vector3 anchor,
        Vector3 rise,
        float width,
        float depth,
        int tag,
        int sides,
        float keel
    )
    {
        float theta = Range(0, 6.28f);
        Vector3 u = Ray(theta) * width,
            v = Ray(theta + 1.571f) * depth;
        float shear = Range(-.27f, .21f),
            hue = Range(.39f, 1.1f);
        float chop = Range(.55f, 1.3f),
            shortFace = Range(.3f, .76f);
        for (int j = 0; j < sides; j++)
        {
            float a = j * 6.283185f / sides;
            float r = Range(0.79f, 1.26f),
                head = Mathf.Pow(Mathf.Abs(Mathf.Sin(a * .5f)), 1.64f);
            var d = (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r;
            for (int layer = 0; layer < 6; layer++)
            {
                float h = layer switch
                {
                    0 => 0,
                    1 => .28f,
                    2 => .56f,
                    3 => .70f,
                    4 => .85f,
                    _ => 1,
                };
                float scale = layer switch
                {
                    0 => 1.09f,
                    1 => .88f,
                    2 => .85f,
                    3 => .61f,
                    4 => .52f,
                    _ => keel,
                };
                float t = h * (1 - head * (1 - shortFace) * chop * h);
                corners[layer * 8 + j] =
                    anchor + rise * t + d * (scale * Range(.9f, 1.12f)) + u * (shear * t * t);
            }
        }
        for (int j = 0; j < sides; j++)
        {
            float tint = hue * Range(.56f, 1.26f);
            for (int layer = 0; layer < 5; layer++)
            {
                int a = j + layer * 8,
                    b = (j + 1) % sides + layer * 8;
                float shade = tint * (.43f + .11f * layer);
                int k = Add(corners[a], tag, shade);
                Add(corners[a + 8], tag, shade * 1.1f);
                Add(corners[b + 8], tag, shade * 1.1f);
                Add(corners[b], tag, shade);
                Quad(k, k + 1, k + 2, k + 3);
            }
        }
    }

    // Ring samples are shared around each turn. The low saddles leave patches
    // of open sky between mountain groups and break the old circular skyline.
    void Divide()
    {
        const int slices = 288,
            bands = 38;
        float seed = Range(21, 61);
        for (int layer = 0; layer <= bands; layer++)
        for (int j = 0; j < slices; j++)
        {
            float a = j * 6.283185f / slices;
            float t = layer / (float)bands;
            Vector3 axis = Ray(a);
            float r = 40 + t * 89;
            Vector3 p = axis * r;
            float crest = .59f + .14f * Mathf.Sin(5 * a + seed) + .086f * Mathf.Sin(13 * a);
            float height = Mathf.Clamp01(1 - Mathf.Abs(t - crest) * 2.24f);
            float noise = 0;
            for (int k = 0; k < 4; k++)
            {
                float scale = .028f * (1 << k);
                float value = Mathf.PerlinNoise(seed + p.x * scale, seed + p.z * scale);
                noise += (1 - Mathf.Abs(value * 2 - 1)) / (1 << k);
            }
            float peak =
                region == 2 ? 43
                : region == 1 ? 36
                : 43;
            p.y =
                -13
                + height * (peak * (.34f + noise * .56f) - 6)
                + 6.3f * Mathf.Sin(a * 7 + t * 3)
                + 1.53f * Mathf.Sin(a * 31 + noise * 8);
            int i = Add(p, 1, .76f + noise * .24f);
            if (layer == 0)
                continue;
            int prev = j == 0 ? i + slices - 1 : i - 1;
            // Close the seam after the last point of this ring has been added.
            Quad(prev - slices, i - slices, i, prev);
        }
    }

    // Stacked strata. Each eroded lip alternates with a recessed seam.
    void Terrace(Vector3 p, float width, float depth, float height, float yaw)
    {
        const int segments = 15;
        float phase = Range(0, 6.28f);
        float cap = Range(.57f, .91f);
        float shear = Range(-.34f, .34f);
        Vector3 u = Ray(yaw),
            v = Ray(yaw + 1.571f);
        int rows = region == 1 ? 15 : 9;
        int start = positions.Count;
        for (int layer = 0; layer <= rows; layer++)
        {
            float h = layer / (float)rows;
            bool lip = layer % 2 == 0;
            float cut = lip ? 1 : .882f;
            float size = layer == rows ? cap * .78f : Mathf.Lerp(1, cap, h) * cut;
            for (int j = 0; j < segments; j++)
            {
                float a = 6.283185f * j / segments;
                float edge =
                    1 + .109f * Mathf.Cos(5 * a + phase) + .071f * Mathf.Sin(7 * a + h * 3);
                float y =
                    h * (1 + .041f * Mathf.Sin(3 * a + phase) + .03f * Mathf.Sin(a * 7))
                    + (lip ? 0 : -.032f);
                var d = u * (width * Mathf.Cos(a)) + v * (depth * Mathf.Sin(a));
                int k = Add(
                    p + d * (size * edge) + Vector3.up * (height * y) + u * (width * shear * h),
                    1,
                    (lip ? .86f : .58f) + h * .28f
                );
                if (layer > 0)
                {
                    int last = j == 0 ? k + segments - 1 : k - 1;
                    Quad(last - segments, last, k, k - segments);
                }
            }
        }
        int top = Add(p + Vector3.up * height + u * (width * shear), 1, 1.14f);
        int rim = start + rows * segments;
        for (int j = 0; j < segments; j++)
        {
            indices.Add(top);
            indices.Add(rim + (j + 1) % segments);
            indices.Add(rim + j);
        }
    }

    void Escarpments()
    {
        Divide();
        int count = region == 2 ? 25 : 21;
        for (int j = 0; j < count; j++)
        {
            float a = 6.283185f * (j + Range(-.32f, .32f)) / count;
            Vector3 radial = Ray(a),
                side = Ray(a + 1.571f);
            Vector3 p = radial * Range(47, 61);
            p.y = -10;
            float ramp = .5f + .5f * Mathf.Cos(a * 5 + region * 2);
            float w = Range(7.1f, 13);
            float h = 12 + ramp * Range(11, region == 1 ? 33 : 21);
            Terrace(p, w, w * .81f, h, a + 1.57f);
            for (int k = 0; k < 3; k++)
            {
                var bluff = p - radial * Range(5, 10) + side * Range(-9, 9);
                Terrace(bluff, w * Range(.3f, .72f), w * .48f, h * Range(.55f, 1.03f), a + 1.57f);
            }
            if (region == 2)
            {
                for (int k = 0; k < 6; k++)
                {
                    var ice = p - radial * Range(6, 12) + side * Range(-9, 9);
                    var lean = Vector3.up + side * Range(.02f, .42f);
                    Pillar(
                        ice,
                        lean * Range(12, h + 8),
                        Range(1.14f, 3.34f),
                        2.4f,
                        k % 3 == 0 ? 2 : 1,
                        6,
                        .34f
                    );
                }
            }
            else if (region == 0)
            {
                for (int k = 0; k < 2; k++)
                {
                    var trunk = radial * Range(32, 38) + side * Range(-7, 7);
                    trunk.y = Height(trunk) - 1.17f;
                    MarshTree(trunk, Range(9, 24));
                }
            }
        }
        for (int j = 0; j < 165; j++)
        {
            float angle = Range(0, 6.283185f);
            var axis = Ray(angle);
            var p = axis * Range(25, 40);
            p.y = Height(p) - .7f;
            var w = Range(.42f, 2.7f);
            if (region == 2 && j % 6 == 0)
                Pillar(p, (Vector3.up + axis * .23f) * Range(3, 7), w * .47f, w * .54f, 2, 5, .12f);
            else
                Terrace(p, w, w * .63f, w * Range(.53f, 1.49f), angle + Range(0, 2));
        }
        for (int i = 0; i < 286; i++)
        {
            var axis = Ray(Range(0, 6.283f));
            var p = axis * Range(3, 25);
            float w = Range(.04f, .34f);
            for (int j = 0; j < 4; j++)
            {
                var chip = p + Ray(Range(0, 6.283f)) * Range(0, .93f);
                chip.y = Height(chip) + .008f;
                Pillar(chip, Vector3.up * (.083f + w * .44f), w, w * .72f, 1, 4, 0.48f);
                w *= .61f;
            }
        }
        if (region == 0)
            Understory();
    }

    void Sky()
    {
        for (int i = 0; i <= 36; i++)
        for (int j = 0; j <= 72; j++)
        {
            float y = (i / 36f - .5f) * Mathf.PI;
            int k = Add(
                (Ray(j * 6.283185f / 72) * Mathf.Cos(y) + Vector3.up * Mathf.Sin(y)) * 154,
                4
            );
            if (i * j != 0)
                Quad(k - 74, k - 1, k, k - 73);
        }
    }

    // Outer stone clusters start at 25 m. Ease off only the outward part
    // of a stride. Keep strafing at full speed and let a dash settle back.
    internal const float Radius = 22f;
    static readonly int Rim = Shader.PropertyToID("_Rim");

    internal static Vector3 FollowRim(Vector3 inward, Vector3 move)
    {
        float gap = inward.magnitude - Radius;
        if (gap < -1.4f)
            return move;
        var normal = inward.normalized;
        float along = Vector3.Dot(normal, move);
        float desired = Mathf.Max(along, Mathf.Clamp(gap * .72f, -1, .95f));
        return Vector3.ClampMagnitude(move + normal * (desired - along), 1);
    }

    readonly Vector4[] pads = new Vector4[6];

    public void Tick(
        Vector3 player,
        Vector3 eye,
        float age,
        float burst,
        List<SurfaceOperations.Foe> foes
    )
    {
        MoveImpacts(age, player, eye);
        UpdateFractures(age);
        Drift(age);
        Inhale(age, foes);
        MoveGrove(player, foes);
        var pilot = root.transform.InverseTransformPoint(player);
        material.SetVector(
            Rim,
            new Vector4(
                pilot.x,
                pilot.z,
                Radius,
                Mathf.InverseLerp(Radius - 4, Radius - 1, new Vector2(pilot.x, pilot.z).magnitude)
            )
        );
        FocusShadows();
        int used = 0;
        foreach (var foe in foes)
        {
            if (foe.dead || foe.kind != 2 || foe.view == null || foe.view.flight > .15f)
                continue;
            foreach (var pad in foe.view.feet)
            {
                if (used == pads.Length)
                    break;
                var at = root.transform.InverseTransformPoint(pad.position);
                pads[used++] = new Vector4(at.x, at.y, at.z, 1 / foe.view.root.localScale.y);
            }
            break;
        }
        material.SetInt("_PadCount", used);
        if (used != 0)
            material.SetVectorArray("_Pads", pads);
        bounce.transform.position = player + site.Up * 4 - site.Forward * 3;
        bounce.intensity = 6 + Mathf.Sin(age * 2) * .62f + burst * 18;
    }

    public void Dispose()
    {
        RestoreSun();
        DisposeGrove();
        if (root)
            Object.Destroy(root);
        if (current)
            Object.Destroy(current);
        if (specks)
            Object.Destroy(specks);
        if (silt)
            Object.Destroy(silt);
        if (clouds)
            Object.Destroy(clouds);
        if (scar)
            Object.Destroy(scar);
        if (fragments)
            Object.Destroy(fragments);
        if (fracture)
            Object.Destroy(fracture);
        if (debris)
            Object.Destroy(debris);
        if (rock)
            Object.Destroy(rock);
        if (material)
            Object.Destroy(material);
    }
}
