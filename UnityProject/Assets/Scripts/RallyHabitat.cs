using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class RallyDistrict
{
    // Saltmarsh and shingle are persistent at the two sightlines where ambient scatter
    // would otherwise stream around the player and leave an empty stretch behind scenery.
    void BuildHabitat()
    {
        var sediment = new SurfaceArt.Geometry();
        var rushes = new SurfaceArt.Geometry();
        var rocks = new List<CombineInstance>();
        var rng = new System.Random(65537);
        var stone = Resources
            .Load<GameObject>("FieldGeology/shore_lod1")
            .GetComponentInChildren<MeshFilter>()
            .sharedMesh;
        ShorePatch(sediment, new Vector2(-153, -152), new Vector2(57, 42), 0, .25f);
        ShorePatch(sediment, new Vector2(-150, -111), new Vector2(36, 29), .7f, .50f);
        ShorePatch(sediment, new Vector2(-111, -220), new Vector2(38, 50), 2.6f, .43f);
        ShorePatch(sediment, new Vector2(168, -196), new Vector2(48, 37), 4.5f, .90f);
        ShorePatch(sediment, new Vector2(125, -172), new Vector2(37, 43), 1.9f, .65f);
        ShorePatch(sediment, new Vector2(-32, -88), new Vector2(49, 25), 2.0f, .55f);
        for (int group = 0; group < 2; group++)
        {
            Vector2 home = group == 0 ? new Vector2(-151, -151) : new Vector2(157, -190);
            for (int i = 0; i < 116; i++)
            {
                float angle = i * 2.39996f + RandomBetween(rng, -.31f, .31f);
                float reach = Mathf.Sqrt((i + 1) / 116f);
                Vector2 at =
                    home
                    + new Vector2(Mathf.Sin(angle) * 45 * reach, Mathf.Cos(angle) * 37 * reach);
                if (DawnportRallyCourse.Reserved(at, 1))
                    continue;
                float h = PlanetExpedition.Height(
                    DawnportLayout.Direction((float)planet.body.radius, at),
                    planet.body.seed,
                    planet.body.radius
                );
                if (h < .38f)
                    continue;
                if (i % 6 == 0)
                {
                    float size = RandomBetween(rng, 3.2f, 8.5f);
                    if (!DawnportRallyCourse.Reserved(at, size * .46f))
                        AddStone(rocks, stone, at, size, RandomBetween(rng, .70f, 1.6f), rng);
                }
                int clumps = group == 0 ? 5 : 4;
                for (int j = 0; j < clumps; j++)
                {
                    Vector2 foot =
                        at
                        + new Vector2(
                            RandomBetween(rng, -2.4f, 2.4f),
                            RandomBetween(rng, -2.2f, 2.2f)
                        );
                    if (DawnportRallyCourse.Reserved(foot, .65f))
                        continue;
                    float height = RandomBetween(rng, .50f, 1.65f) * (group == 0 ? 1.15f : .83f);
                    ReedClump(rushes, Ground(foot, -.055f), height, rng, group == 0);
                }
            }
        }
        var soil = Own(new Material(Resources.Load<Shader>("RallyHabitat")));
        soil.SetTexture("_Stone", Resources.Load<Texture2D>("Surfaces/bedrock_diff"));
        soil.SetTexture("_Loam", Resources.Load<Texture2D>("Surfaces/grass_diff"));
        Surface(
            Root,
            Own(sediment.Mesh("Imprinted shingle, coastal sand and saltmarsh beds")),
            soil,
            "Coastal substrate / two habitat basins",
            false
        );
        var reed = Own(new Material(Shader.Find("Orbit/AlienFlora")));
        reed.SetTexture("_LeafMap", Resources.Load<Texture2D>("Surfaces/alien_leaf_v1"));
        Surface(
            detail,
            Own(rushes.Mesh("Wind-bent rushes and seeded coastal grasses")),
            reed,
            "Marsh reed colonies"
        );
        var rock = Own(new Material(Shader.Find("Universal Render Pipeline/Lit")));
        rock.SetTexture("_BaseMap", Resources.Load<Texture2D>("FieldGeology/shore_diff"));
        rock.SetTexture("_BumpMap", Resources.Load<Texture2D>("FieldGeology/shore_nor_gl"));
        rock.EnableKeyword("_NORMALMAP");
        rock.SetFloat("_Smoothness", .35f);
        RockBatch(rocks, rock, "Raised coastal reef and fractured sandstone", detail);
    }

    void ShorePatch(SurfaceArt.Geometry g, Vector2 center, Vector2 scale, float seed, float heath)
    {
        const int sectors = 40,
            rings = 12;
        int start = g.vertices.Count;
        for (int row = 0; row <= rings; row++)
        for (int i = 0; i <= sectors; i++)
        {
            float a = 2 * Mathf.PI * i / sectors,
                t = row / (float)rings;
            float coast =
                1
                + .13f * Mathf.Sin(a * 3 + seed)
                + .065f * Mathf.Cos(a * 7 - seed * .7f)
                + .041f * Mathf.Sin(a * 10 + seed);
            Vector2 p =
                center + new Vector2(Mathf.Cos(a) * scale.x, Mathf.Sin(a) * scale.y) * (t * coast);
            Vector3 v = Ground(p, .115f + seed * .011f);
            float s = DawnportRallyCourse.Nearest(p, out _);
            float edge =
                Vector2.Distance(p, DawnportRallyCourse.Point(s))
                - DawnportRallyCourse.HalfWidth(s)
                - DawnportRallyCourse.Shoulder;
            float visible =
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.1f, 2.6f, edge))
                * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.70f, 1, t)));
            float wet = PlanetExpedition.Height(
                DawnportLayout.Direction((float)planet.body.radius, p),
                planet.body.seed,
                planet.body.radius
            );
            visible *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, 1.05f, wet));
            g.vertices.Add(v);
            g.normals.Add(Vector3.up);
            g.uv.Add(p);
            g.colors.Add(
                new Color(
                    heath,
                    .5f + .5f * Mathf.Sin(p.x * .09f + p.y * .037f + seed),
                    seed * .17f,
                    visible
                )
            );
            if (i == sectors || row == rings)
                continue;
            int k = start + row * (sectors + 1) + i;
            g.triangles.Add(k);
            g.triangles.Add(k + 1);
            g.triangles.Add(k + sectors + 1);
            g.triangles.Add(k + 1);
            g.triangles.Add(k + sectors + 2);
            g.triangles.Add(k + sectors + 1);
        }
    }

    static void ReedClump(SurfaceArt.Geometry g, Vector3 p, float h, System.Random rng, bool marsh)
    {
        int blades = marsh ? 8 : 7;
        Color baseColor = marsh ? new Color(.16f, .33f, .28f) : new Color(.29f, .34f, .17f);
        Color top = marsh ? new Color(.49f, .62f, .42f) : new Color(.62f, .56f, .31f);
        for (int k = 0; k < blades; k++)
        {
            float a = k * 2.39996f + RandomBetween(rng, -.36f, .36f),
                len = h * RandomBetween(rng, .68f, 1.18f);
            float span = len * RandomBetween(rng, .30f, .96f);
            Vector3 outwards = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Vector3 side = Vector3.Cross(Vector3.up, outwards);
            int id = g.vertices.Count;
            for (int row = 0; row < 4; row++)
            {
                float t = row / 3f;
                Vector3 middle =
                    p
                    + outwards * (.04f + span * t * t)
                    + Vector3.up * ((t * 1.58f - .68f * t * t) * len);
                float width =
                    len * (.072f * (1 - t) + .004f) * Mathf.Sin(Mathf.Clamp01(t + .16f) * 2 + .32f);
                for (int edge = 0; edge < 2; edge++)
                {
                    g.vertices.Add(middle + side * width * (edge * 2 - 1));
                    g.normals.Add((Vector3.up * .65f + outwards).normalized);
                    g.uv.Add(new Vector2(.3f + .23f * edge, .06f + t * .85f));
                    Color c = Color.Lerp(baseColor, top, t);
                    c.a = t * .71f;
                    g.colors.Add(c);
                }
                if (row == 3)
                    continue;
                int n = id + row * 2;
                g.triangles.Add(n);
                g.triangles.Add(n + 2);
                g.triangles.Add(n + 1);
                g.triangles.Add(n + 1);
                g.triangles.Add(n + 2);
                g.triangles.Add(n + 3);
            }
        }
    }
}
