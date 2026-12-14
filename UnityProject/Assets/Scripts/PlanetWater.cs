using UnityEngine;
using UnityEngine.Rendering;

// Shallow seas sit above the existing solid basin floor. No save positions or native ABI change.
public sealed class PlanetWater : MonoBehaviour
{
    public const float SeaLevel = .85f;
    public Mesh Surface { get; private set; }
    public Material Material { get; private set; }

    public static PlanetWater Attach(PlanetExpedition.Planet planet)
    {
        var o = new GameObject("COASTAL WATER / moving reflections and depth foam");
        o.transform.SetParent(planet.root.transform, false);
        var w = o.AddComponent<PlanetWater>();
        w.Build((float)planet.body.radius, planet.key == "HOME");
        return w;
    }

    const int n = 192,
        faceIndices = n * n * 6,
        patchCells = 6,
        division = 24;
    const int width = patchCells * division;
    bool portOnly;
    int oceanIndices,
        portStart;
    float seaRadius;

    // The +Y face begins 45 degrees from the pole. At 9% altitude the horizon is
    // 23.5 degrees away. Even 14 degrees off-axis no other face can be visible.
    // Switch the index range before culling, preserving one mesh and one water draw.
    void SelectOcean(ScriptableRenderContext context, Camera camera)
    {
        if (!Surface || !isActiveAndEnabled)
            return;
        Vector3 local = transform.InverseTransformPoint(camera.transform.position);
        bool pole =
            local.y > 0
            && local.sqrMagnitude < seaRadius * seaRadius * 1.1881f
            && local.y * local.y > local.sqrMagnitude * .941f;
        if (pole == portOnly)
            return;
        portOnly = pole;
        int start = pole ? portStart : 0;
        Surface.SetSubMesh(
            0,
            new SubMeshDescriptor(start, oceanIndices - start)
            {
                bounds = Surface.bounds,
                vertexCount = Surface.vertexCount,
            },
            MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices
        );
    }

    void Build(float radius, bool home)
    {
        // This resolution bounds sphere chord error below 0.2 m on a 6 km planet.
        seaRadius = radius + SeaLevel;
        var direction = DawnportLayout.Direction(
            radius,
            FirstLightQuay.Anchor + new Vector2(28, 106)
        );
        // On face 2 the chart axes are +X and -Z.
        int baseX = Mathf.RoundToInt((1 + direction.x / direction.y) * n * .5f) - patchCells / 2;
        int baseY = Mathf.RoundToInt((1 - direction.z / direction.y) * n * .5f) - patchCells / 2;
        home &=
            radius > 1000
            && baseX > 1
            && baseY > 1
            && baseX + patchCells < n - 1
            && baseY + patchCells < n - 1;
        int extra = home ? (width + 1) * (width + 1) : 0;
        var verts = new Vector3[6 * (n + 1) * (n + 1) + extra];
        var normals = new Vector3[verts.Length];
        var triangles = new int[
            6 * n * n * 6 + (home ? (width * width - patchCells * patchCells) * 6 : 0)
        ];
        int vi = 0,
            ti = 0;
        for (int part = 0; part < 6; part++)
        {
            int face =
                part == 2 ? 5
                : part == 5 ? 2
                : part;
            if (face == 2)
                portStart = ti;
            int first = vi;
            for (int y = 0; y <= n; y++)
            for (int x = 0; x <= n; x++)
            {
                Vector3 d = PlanetTerrainLOD.Direction(face, x * 2f / n - 1, y * 2f / n - 1);
                verts[vi] = d * (radius + SeaLevel);
                normals[vi++] = d;
                if (x < n && y < n)
                {
                    if (
                        home
                        && face == 2
                        && x >= baseX
                        && x < baseX + patchCells
                        && y >= baseY
                        && y < baseY + patchCells
                    )
                        continue;
                    int a = first + y * (n + 1) + x;
                    triangles[ti++] = a;
                    triangles[ti++] = a + 1;
                    triangles[ti++] = a + n + 1;
                    triangles[ti++] = a + 1;
                    triangles[ti++] = a + n + 2;
                    triangles[ti++] = a + n + 1;
                }
            }
        }
        if (home)
        {
            // Collapse boundary positions onto the *chords* of the coarser neighbours.
            // No skirts or duplicate surfaces, including when viewed from orbit.
            Vector3 point(float x, float y) =>
                PlanetTerrainLOD.Direction(
                    2,
                    (baseX + x / division) * 2f / n - 1,
                    (baseY + y / division) * 2f / n - 1
                ) * seaRadius;
            int first = vi;
            for (int y = 0; y <= width; y++)
            for (int x = 0; x <= width; x++)
            {
                int dx = x % division,
                    dy = y % division;
                Vector3 p = point(x, y);
                if ((y == 0 || y == width) && dx != 0)
                    p = Vector3.Lerp(
                        point(x - dx, y),
                        point(x - dx + division, y),
                        dx / (float)division
                    );
                if ((x == 0 || x == width) && dy != 0)
                    p = Vector3.Lerp(
                        point(x, y - dy),
                        point(x, y - dy + division),
                        dy / (float)division
                    );
                verts[vi] = p;
                normals[vi++] = p.normalized;
                if (x == width || y == width)
                    continue;
                int a = first + y * (width + 1) + x;
                triangles[ti++] = a;
                triangles[ti++] = a + 1;
                triangles[ti++] = a + width + 1;
                triangles[ti++] = a + 1;
                triangles[ti++] = a + width + 2;
                triangles[ti++] = a + width + 1;
            }
        }
        oceanIndices = ti;
        Surface = new Mesh
        {
            name = "Continuous coastal sphere / 0.2 m chord budget",
            indexFormat = IndexFormat.UInt32,
        };
        Surface.vertices = verts;
        Surface.normals = normals;
        Surface.triangles = triangles;
        Surface.RecalculateBounds();
        Material = new Material(Shader.Find("Orbit/CoastalWater"));
        Material.SetTexture("_SeaSlopes", Resources.Load<Texture2D>("WeatherSea"));
        gameObject.AddComponent<MeshFilter>().sharedMesh = Surface;
        var r = gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = Material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        if (home)
        {
            Material.SetVector("_SwellCentre", direction * seaRadius);
            RenderPipelineManager.beginCameraRendering += SelectOcean;
        }
    }

    void OnDestroy()
    {
        RenderPipelineManager.beginCameraRendering -= SelectOcean;
        if (Surface != null)
            Destroy(Surface);
        if (Material != null)
            Destroy(Material);
    }
}
