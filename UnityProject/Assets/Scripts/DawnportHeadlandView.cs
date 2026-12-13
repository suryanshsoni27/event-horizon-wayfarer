using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The eastern ridge is visible through the landing approach and from the coast road, well
// beyond the local vegetation streamer. Its exposed teeth and lee-side trees share two draws.
public sealed class DawnportHeadlandView : MonoBehaviour
{
    // Chart metres. Gaps between the four headlands preserve the natural saddles and gullies.
    static readonly Vector4[] Crags =
    {
        new Vector4(351, -91, 27, 17),
        new Vector4(363, -78, 36, 24),
        new Vector4(365, -62, 19, 11),
        new Vector4(346, -71, 15, 9),
        new Vector4(421, -8, 32, 21),
        new Vector4(437, 11, 45, 31),
        new Vector4(450, 29, 25, 19),
        new Vector4(422, 23, 24, 12),
        new Vector4(397, 11, 30, 14),
        new Vector4(381, 17, 16, 10),
        new Vector4(505, 94, 36, 20),
        new Vector4(523, 108, 27, 22),
        new Vector4(530, 128, 18, 12),
        new Vector4(493, 101, 20, 10),
        new Vector4(572, 190, 36, 22),
        new Vector4(580, 206, 26, 17),
        new Vector4(547, 199, 24, 11),
        new Vector4(540, 185, 16, 8),
    };

    // Position, mature height and stand size. The windward granite remains bare.
    static readonly Vector4[] Groves =
    {
        new Vector4(334, -115, 13, 5),
        new Vector4(389, -46, 16, 7),
        new Vector4(465, 44, 19, 6),
        new Vector4(494, 77, 14, 4),
        new Vector4(354, 35, 16, 5),
        new Vector4(549, 150, 18, 8),
        new Vector4(480, 143, 15, 5),
        new Vector4(597, 231, 16, 5),
    };

    readonly List<Vector4> contacts = new List<Vector4>();
    readonly List<Object> assets = new List<Object>();
    Bounds contactBounds;

    public static DawnportHeadlandView Attach(PlanetExpedition.Planet planet)
    {
        var root = new GameObject("EAST HEADLAND / outcrops and wind-pruned stands");
        root.transform.SetParent(planet.root.transform, false);
        var view = root.AddComponent<DawnportHeadlandView>();
        view.Build(planet);
        return view;
    }

    void Build(PlanetExpedition.Planet planet)
    {
        Vector3 origin = DawnportLayout.Ground(planet, new Vector2(463, 65));
        transform.localPosition = origin;
        var random = new System.Random(25177);
        var imported = Resources.Load<GameObject>("FieldGeology/granite_lod1");
        Mesh scan = imported.GetComponentInChildren<MeshFilter>().sharedMesh;
        var outcrops = new List<CombineInstance>(Crags.Length);
        foreach (Vector4 site in Crags)
        {
            var chart = new Vector2(site.x, site.y);
            Vector3 basePoint = DawnportLayout.Ground(planet, chart);
            if (DawnportLayout.Reserves(planet, basePoint, site.z * .55f))
                continue;
            Vector3 across =
                DawnportLayout.Ground(planet, chart + Vector2.right * 3)
                - DawnportLayout.Ground(planet, chart - Vector2.right * 3);
            Vector3 along =
                DawnportLayout.Ground(planet, chart + Vector2.up * 3)
                - DawnportLayout.Ground(planet, chart - Vector2.up * 3);
            Vector3 radial = basePoint.normalized;
            Vector3 normal = Vector3.Cross(along, across).normalized;
            Vector3 axis = Vector3.Slerp(radial, normal, .46f);
            Quaternion pose =
                Quaternion.LookRotation(Vector3.ProjectOnPlane(along, axis), axis)
                * Quaternion.Euler(
                    Toss(random, -11, 8),
                    Toss(random, -44, 10),
                    Toss(random, -16, 10)
                );
            Bounds b = scan.bounds;
            var scale = new Vector3(
                site.z / b.size.x,
                site.w / b.size.y,
                site.z * Toss(random, .48f, .76f) / b.size.z
            );
            Vector3 foot = new Vector3(b.center.x, b.min.y, b.center.z);
            Vector3 embed = basePoint - radial * (site.w * .30f);
            Matrix4x4 matrix = Matrix4x4.TRS(
                embed - origin - pose * Vector3.Scale(foot, scale),
                pose,
                scale
            );
            outcrops.Add(new CombineInstance { mesh = scan, transform = matrix });
            Vector3 core = origin + matrix.MultiplyPoint3x4(b.center);
            AddContact(core, site.w * .24f);
        }

        var geology = new Mesh { name = "Reduced photogrammetry / coastal granite ribs" };
        int vertexCount = outcrops.Count * scan.vertexCount;
        if (vertexCount > 65000)
            geology.indexFormat = IndexFormat.UInt32;
        geology.CombineMeshes(outcrops.ToArray(), true, true);
        var stone = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        stone.SetTexture("_BaseMap", Resources.Load<Texture2D>("FieldGeology/granite_diff"));
        stone.SetTexture("_BumpMap", Resources.Load<Texture2D>("FieldGeology/granite_nor_gl"));
        stone.EnableKeyword("_NORMALMAP");
        stone.SetColor("_BaseColor", new Color(.72f, .78f, .75f));
        stone.SetFloat("_Smoothness", .19f);
        var rocks = Batch("Salt-worn granite", geology, stone);
        rocks.gameObject.AddComponent<MeshCollider>().sharedMesh = geology;

        var trees = new SurfaceArt.Geometry();
        foreach (Vector4 stand in Groves)
            for (int n = 0; n < (int)stand.w; ++n)
            {
                float t = n * 2.39996f + Toss(random, -.38f, .38f);
                float scatter = Mathf.Sqrt(n) * 7.7f;
                var site = new Vector2(
                    stand.x + Mathf.Cos(t) * scatter,
                    stand.y + Mathf.Sin(t) * scatter * 1.13f
                );
                Vector3 foot = DawnportLayout.Ground(planet, site, -.3f);
                if (DawnportLayout.Reserves(planet, foot, 4) || OnOutcrop(site))
                    continue;
                float height = stand.z * Toss(random, .68f, 1.21f);
                Grow(trees, foot - origin, foot.normalized, height, random);
                AddContact(foot + foot.normalized * 1.05f, height * .047f);
            }

        var leaves = new Material(Shader.Find("Orbit/AlienFlora"));
        leaves.SetTexture("_LeafMap", Resources.Load<Texture2D>("Surfaces/alien_leaf_v1"));
        var needles = Batch(
            "Salt-pruned ridge pines",
            trees.Mesh("Bent trunks and layered conifer boughs"),
            leaves
        );
        var group = gameObject.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(.063f, new Renderer[] { rocks, needles }) });
        group.RecalculateBounds();
    }

    static bool OnOutcrop(Vector2 p)
    {
        foreach (Vector4 crag in Crags)
            if ((new Vector2(crag.x, crag.y) - p).sqrMagnitude < crag.z * crag.z * .094f)
                return true;
        return false;
    }

    static void Grow(
        SurfaceArt.Geometry mesh,
        Vector3 p,
        Vector3 up,
        float height,
        System.Random random
    )
    {
        Vector3 lee = Vector3
            .ProjectOnPlane(DawnportLayout.Forward + DawnportLayout.Right * .54f, up)
            .normalized;
        Vector3 side = Vector3.Cross(up, lee);
        Vector3 lean = lee * (height * Toss(random, .14f, .26f));
        mesh.Tube(
            p,
            p + up * height + lean,
            height * .048f,
            height * .009f,
            -lean * .25f,
            new Color(.151f, .099f, .063f, 0),
            6,
            4
        );
        float broad = height * Toss(random, .22f, .32f);
        float phase = Toss(random, 0, 6.28f);
        Color shade = Color.Lerp(
            new Color(.076f, .145f, .101f),
            new Color(.178f, .274f, .136f),
            Toss(random, 0, 1)
        );
        const int spokes = 9;
        for (int layer = 0; layer < 5; ++layer)
        {
            float t = layer / 4f;
            float y = Mathf.Lerp(.36f, .90f, t);
            Vector3 center = p + up * (height * y) + lean * y * y;
            float spread = broad * Mathf.Lerp(1, .31f, t);
            int first = mesh.vertices.Count;
            for (int row = 0; row < 3; ++row)
            for (int k = 0; k <= spokes; ++k)
            {
                int branch = k % spokes;
                float angle = phase + layer * 1.51f + 6.28318f * branch / spokes;
                float stagger = Mathf.Sin(branch * 4.27f + layer * 13.3f + phase * 1.4f);
                float reach =
                    spread
                    * (1 + .29f * Mathf.Cos(angle) + .17f * Mathf.Sin(branch * 2.5f + phase));
                Vector3 outwards = lee * Mathf.Cos(angle) + side * Mathf.Sin(angle);
                float width =
                    row == 0 ? .10f
                    : row == 1 ? 1
                    : .075f;
                float rise =
                    row == 0 ? -.04f
                    : row == 1 ? -.038f + stagger * .048f
                    : .16f;
                Vector3 tip = center + outwards * (width * reach) + up * (height * rise);
                mesh.vertices.Add(tip);
                mesh.normals.Add(
                    (
                        outwards
                        + up
                            * (
                                row == 0 ? -.68f
                                : row == 1 ? .26f
                                : 1.1f
                            )
                    ).normalized
                );
                Color c = shade * (row == 0 ? .51f : .86f + .20f * Mathf.Cos(angle));
                c.a = row == 1 ? .75f : .10f;
                mesh.colors.Add(c);
                mesh.uv.Add(new Vector2(k / (float)spokes * 3, row * .49f));
                if (row < 2 && k < spokes)
                {
                    int a = first + row * (spokes + 1) + k;
                    int b = a + spokes + 1;
                    mesh.triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            }
        }
    }

    static float Toss(System.Random random, float min, float max) =>
        Mathf.Lerp(min, max, (float)random.NextDouble());

    MeshRenderer Batch(string name, Mesh mesh, Material material)
    {
        var batch = new GameObject(name);
        batch.transform.SetParent(transform, false);
        batch.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = batch.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = true;
        assets.Add(mesh);
        assets.Add(material);
        return renderer;
    }

    void AddContact(Vector3 center, float radius)
    {
        contacts.Add(new Vector4(center.x, center.y, center.z, radius));
        var bounds = new Bounds(center, Vector3.one * (radius * 2 + 144));
        if (contacts.Count == 1)
            contactBounds = bounds;
        else
            contactBounds.Encapsulate(bounds);
    }

    public void AppendNearContacts(Vector3 focus, List<Vector3> points, List<float> radii)
    {
        if (!contactBounds.Contains(focus))
            return;
        foreach (Vector4 guard in contacts)
        {
            var center = new Vector3(guard.x, guard.y, guard.z);
            if ((center - focus).sqrMagnitude > (guard.w + 72) * (guard.w + 72))
                continue;
            points.Add(center);
            radii.Add(guard.w);
        }
    }

    void OnDestroy()
    {
        foreach (var item in assets)
            if (item != null)
                Destroy(item);
    }
}
