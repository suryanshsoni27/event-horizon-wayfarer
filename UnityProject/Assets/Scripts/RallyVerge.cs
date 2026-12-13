using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class RallyDistrict
{
    static float RandomBetween(System.Random rng, float low, float high) =>
        Mathf.Lerp(low, high, (float)rng.NextDouble());

    void BuildVerge()
    {
        detail = new GameObject("Coastal verge / salt-stressed trees and beach stones").transform;
        detail.SetParent(Root, false);
        var rng = new System.Random(123814);
        var leaves = new SurfaceArt.Geometry();
        var bark = new SurfaceArt.Geometry();
        var nearRock = new List<CombineInstance>();
        var graniteRock = new List<CombineInstance>();
        Mesh shore = Resources
            .Load<GameObject>("FieldGeology/shore_lod1")
            .GetComponentInChildren<MeshFilter>()
            .sharedMesh;
        Mesh granite = Resources
            .Load<GameObject>("FieldGeology/granite_lod1")
            .GetComponentInChildren<MeshFilter>()
            .sharedMesh;
        // Rock armour follows the outer beach below the tidal machine and curls around
        // the lighthouse bank. Large pieces also take part in rover and foot clearance.
        Vector2[] headlands =
        {
            new Vector2(-150, -169),
            new Vector2(-158, -170),
            new Vector2(-167, -167),
            new Vector2(-189, -153),
            new Vector2(-180, -169),
            new Vector2(-187, -130),
            new Vector2(160, -206),
            new Vector2(165, -217),
            new Vector2(183, -187),
            new Vector2(148, -175),
            new Vector2(157, -177),
        };
        for (int cluster = 0; cluster < headlands.Length; cluster++)
        for (int i = 0; i < 7; i++)
        {
            float angle = i * 2.39996f + cluster * .63f;
            float offset = Mathf.Sqrt(i) * 1.20f;
            Vector2 where =
                headlands[cluster] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * offset;
            float width = (i == 0 ? 3.12f : RandomBetween(rng, .51f, 1.61f));
            if (DawnportRallyCourse.Reserved(where, width * .48f))
                continue;
            float ratio = RandomBetween(rng, .48f, .79f);
            AddStone(graniteRock, granite, where, width, ratio, rng);
            if (width > 1.15f)
            {
                Vector3 foot = Ground(where);
                Obstacle(foot, foot, width * .37f, width * ratio * .74f);
            }
        }
        for (int i = 0; i < 24; i++)
        {
            float z = -80 - i * 7.5f;
            float x = -199 + 24 * Mathf.Sin(i * .40f) - i * .35f;
            Vector2 p = new Vector2(x, z);
            float size = RandomBetween(rng, 5.6f, 15.8f);
            AddStone(nearRock, shore, p, size, .77f + RandomBetween(rng, 0, .56f), rng);
        }
        for (int i = 0; i < 78; i++)
        {
            float s = (i + .63f) * DawnportRallyCourse.Length / 78;
            var point = DawnportRallyCourse.Point(s);
            var dir = DawnportRallyCourse.Tangent(s);
            int side = i % 3 == 0 ? 1 : -1;
            Vector2 p = point + new Vector2(dir.y, -dir.x) * side * RandomBetween(rng, 17, 41);
            if (
                (p - new Vector2(-175, -151)).sqrMagnitude < 18 * 18
                || (p - new Vector2(172, -198)).sqrMagnitude < 14 * 14
                || p.y > -53
            )
                continue;
            if (i % 3 == 0)
            {
                float size = RandomBetween(rng, 1.8f, 5.6f);
                AddStone(graniteRock, granite, p, size, RandomBetween(rng, .64f, 1.38f), rng);
                Vector3 core = Ground(p);
                Obstacle(core, core, size * .30f, size * .42f);
            }
            for (int j = 0; j < RandomBetween(rng, 1.5f, 3.7f); j++)
            {
                Vector2 at =
                    p
                    + new Vector2(RandomBetween(rng, -3.4f, 3.4f), RandomBetween(rng, -3.4f, 3.4f));
                if (DawnportRallyCourse.Reserved(at, 1.9f))
                    continue;
                Vector3 ground = Ground(at);
                bool tree = i % 6 == 1 && j == 0;
                float h = tree ? RandomBetween(rng, 3.2f, 6.8f) : RandomBetween(rng, .36f, 1.34f);
                Vector3 crown = ground;
                if (tree)
                {
                    Vector3 lean = new Vector3(-.28f, .97f, .12f).normalized;
                    crown = ground + lean * h;
                    bark.Horn(
                        ground - Vector3.up * .28f,
                        crown,
                        h * .105f,
                        Color.white,
                        new Vector3(-h * .11f, 0, 0),
                        8,
                        5
                    );
                    Obstacle(ground, ground, h * .09f, h);
                }
                int sprays = tree ? 11 : 7;
                for (int branch = 0; branch < sprays; branch++)
                {
                    float angle = branch * 2.39996f + RandomBetween(rng, -.36f, .36f);
                    Vector3 outward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    Vector3 basePos = crown + Vector3.up * (tree ? -h * (branch % 3) * .12f : 0);
                    if (tree)
                    {
                        Vector3 twig = basePos + outward * h * .275f - Vector3.up * h * .095f;
                        bark.Horn(basePos, twig, h * .03f, Color.white, Vector3.down * .09f, 5, 3);
                        basePos = twig;
                    }
                    Spray(
                        leaves,
                        basePos,
                        outward,
                        tree ? h * .38f : h * 1.04f,
                        tree ? h * .50f : h * 1.85f,
                        tree,
                        angle
                    );
                }
            }
        }
        var stone = Own(new Material(Shader.Find("Universal Render Pipeline/Lit")));
        stone.SetTexture("_BaseMap", Resources.Load<Texture2D>("FieldGeology/shore_diff"));
        stone.SetTexture("_BumpMap", Resources.Load<Texture2D>("FieldGeology/shore_nor_gl"));
        stone.EnableKeyword("_NORMALMAP");
        stone.SetFloat("_Smoothness", .33f);
        RockBatch(nearRock, stone, "Weathered tidal shelves", Root);
        var boulder = Own(new Material(stone));
        boulder.SetTexture("_BaseMap", Resources.Load<Texture2D>("FieldGeology/granite_diff"));
        boulder.SetTexture("_BumpMap", Resources.Load<Texture2D>("FieldGeology/granite_nor_gl"));
        RockBatch(graniteRock, boulder, "Glacial boulders above the tide", detail);
        var foliage = Own(new Material(Shader.Find("Orbit/AlienFlora")));
        foliage.SetTexture("_LeafMap", Resources.Load<Texture2D>("CanopySprigs"));
        foliage.EnableKeyword("_CANOPY_SPRIG");
        Surface(
            detail,
            Own(leaves.Mesh("Coastal shrubs, ferns and saltbreak canopies")),
            foliage,
            "Windswept vegetation"
        );
        var wood = Own(new Material(Shader.Find("Orbit/XenoChitin")));
        wood.SetTexture("_AlbedoMap", Resources.Load<Texture2D>("Surfaces/alien_bark_v1"));
        Surface(
            detail,
            Own(bark.Mesh("Saltbreak trunks and lateral limbs")),
            wood,
            "Pale salt-weathered bark"
        );
    }

    void AddStone(
        List<CombineInstance> to,
        Mesh source,
        Vector2 at,
        float width,
        float heightRatio,
        System.Random rng
    )
    {
        var bounds = source.bounds;
        float scale = width / Mathf.Max(bounds.size.x, bounds.size.z);
        Vector3 size = new Vector3(scale, scale * heightRatio, scale);
        Quaternion yaw = Quaternion.Euler(0, RandomBetween(rng, 0, 360), 0);
        Vector3 floor = Ground(at) - Vector3.up * (width * .034f);
        Vector3 center = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        to.Add(
            new CombineInstance
            {
                mesh = source,
                transform = Matrix4x4.TRS(floor - yaw * Vector3.Scale(center, size), yaw, size),
            }
        );
    }

    void RockBatch(List<CombineInstance> stones, Material material, string name, Transform parent)
    {
        var mesh = Own(new Mesh { name = name, indexFormat = IndexFormat.UInt32 });
        mesh.CombineMeshes(stones.ToArray());
        mesh.RecalculateBounds();
        Surface(parent, mesh, material, name);
    }

    static void Spray(
        SurfaceArt.Geometry g,
        Vector3 at,
        Vector3 direction,
        float width,
        float len,
        bool tree,
        float phase
    )
    {
        Vector3 across = Vector3.Cross(Vector3.up, direction).normalized;
        int first = g.vertices.Count;
        const int rows = 5;
        for (int j = 0; j <= rows; j++)
        {
            float t = j / (float)rows;
            Vector3 middle =
                at
                + direction * (t * len)
                + Vector3.up * (Mathf.Sin(t * Mathf.PI) * .30f + t * (tree ? .12f : .52f)) * len;
            for (int side = 0; side < 3; side++)
            {
                float sign = side - 1;
                g.vertices.Add(
                    middle
                        + across * (width * .52f * sign)
                        - Vector3.up * (Mathf.Abs(sign) * width * .075f)
                );
                g.normals.Add(
                    (Vector3.up + direction * (.24f - t * .27f) + across * sign * .21f).normalized
                );
                g.colors.Add(new Color(.79f + .11f * Mathf.Sin(phase), .89f, .69f + .13f * t, t));
                g.uv.Add(new Vector2((tree ? .50f : 0) + .002f + side * .248f, .003f + t * .994f));
                if (j == rows || side == 2)
                    continue;
                int k = first + j * 3 + side;
                g.triangles.Add(k);
                g.triangles.Add(k + 3);
                g.triangles.Add(k + 1);
                g.triangles.Add(k + 1);
                g.triangles.Add(k + 3);
                g.triangles.Add(k + 4);
            }
        }
    }
}
