using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// A fracture field follows native elevations. Solid ridges begin outside the
// playable depression, preserving both the foot solver and the camera corridor.
internal sealed class RiftBasin : IDisposable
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

    public RiftBasin(StoryLanding landing, Vector3 planet, int field, int realm = 0)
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
        Color seam =
            field == 1 ? new Color(1.56f, .18f, .025f)
            : field == 2 ? new Color(.075f, .53f, 1.24f)
            : new Color(.62f, .026f, .16f);
        material.SetColor("_Vein", seam);
        material.SetColor(
            "_Stone",
            field == 1 ? new Color(.52f, .29f, .205f)
                : field == 2 ? new Color(.43f, .69f, .94f)
                : new Color(.22f, .29f, .28f)
        );
        material.SetColor(
            "_Zenith",
            field == 1 ? new Color(.12f, .019f, .044f)
                : field == 2 ? new Color(.025f, .053f, .20f)
                : new Color(.056f, .022f, .115f)
        );
        material.SetColor(
            "_Atmosphere",
            field == 1 ? new Color(1.08f, .275f, .11f)
                : field == 2 ? new Color(.47f, .77f, 1.23f)
                : new Color(.59f, .22f, .33f)
        );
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
        positions.Clear();
        positions.TrimExcess();
        tags.Clear();
        tags.TrimExcess();
        indices.Clear();
        indices.TrimExcess();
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

    void Floor()
    {
        const int span = 142;
        for (int z = 0; z <= span; z++)
        for (int x = 0; x <= span; x++)
        {
            var point = V((x - span / 2) * .56f, 0, (z - span / 2) * .56f);
            point.y = Height(point) + .068f;
            int i = Add(point, 0, Range(.78f, 1.27f));
            if (x * z != 0)
                Quad(i - span - 2, i - 1, i, i - span - 1);
        }
        // Long faults fork as they descend from each impact ridge.
        for (int j = 0; j < 17; j++)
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

    void Escarpments()
    {
        // A distant ring of collapsed slabs and a closer crown of tilted
        // columns. The desert leans with the fault, ice forms split needles.
        for (int ring = 0; ring < 2; ring++)
        {
            int count = ring == 0 ? 72 : 46;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Range(-.22f, .22f)) * 6.283185f / count;
                Vector3 radial = Ray(angle),
                    tangent = Ray(angle + 1.5708f);
                var p = radial * (ring == 0 ? Range(72, 116) : Range(33, 53));
                p.y = Height(p) - (ring == 0 ? 22 : 6);
                float crest = Mathf.Sin(angle * 5 + region) * .5f + .5f;
                float h = ring == 0 ? Range(29, 50) + crest * 25 : Range(8, 20) + crest * 14;
                float w = ring == 0 ? Range(7, 19) : Range(3.4f, 7.3f);
                var rake =
                    region == 1 ? (radial * .08f + tangent * .71f)
                    : region == 2 ? radial * .12f
                    : -tangent * .25f;
                var rise = h * (rake + Vector3.up + tangent * Range(-.38f, .42f));
                Pillar(p, rise, w, w * .83f, 1, 8, region == 1 ? .11f : .28f);
                if (ring == 0)
                    continue;
                for (int k = 0; k < 6; k++)
                {
                    float distance = Range(.38f, 1.41f);
                    var chip = p + tangent * Range(-6, 6) - radial * Range(0, 4);
                    Pillar(
                        chip,
                        rise * distance + tangent * Range(-7, 8),
                        w * Range(.18f, .39f),
                        w * .28f,
                        k == 0 && i % 3 == 0 ? 2 : 1,
                        region == 2 ? 5 : 7,
                        .05f
                    );
                }
            }
        }
        for (int i = 0; i < 230; i++)
        {
            var dir = Ray(Range(0, 6.283f));
            var p = dir * Range(22, 37);
            p.y = Height(p) - .75f;
            float h = Range(1.2f, region == 2 ? 7 : 4);
            Pillar(
                p,
                (Vector3.up + dir * Range(.11f, .86f)) * h,
                Range(.34f, 1.67f),
                Range(.4f, 1.73f),
                i % 10 == 0 ? 2 : 1,
                6,
                .13f
            );
        }
        for (int i = 0; i < 352; i++)
        {
            var p = Ray(Range(0, 6.283f)) * Range(2, 23);
            p.y = Height(p) + .041f;
            float w = Range(.03f, .31f);
            Pillar(p, Vector3.up * (.052f + .42f * w), w, .7f * w, 1, 5, .6f);
        }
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

    public void Tick(Vector3 player, float age, float burst)
    {
        bounce.transform.position = player + site.Up * 4 - site.Forward * 3;
        bounce.intensity = 6 + Mathf.Sin(age * 2) * .62f + burst * 18;
    }

    public void Dispose()
    {
        if (root)
            Object.Destroy(root);
        if (rock)
            Object.Destroy(rock);
        if (material)
            Object.Destroy(material);
    }
}
