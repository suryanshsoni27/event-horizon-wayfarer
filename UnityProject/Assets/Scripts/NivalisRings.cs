using UnityEngine;
using UnityEngine.Rendering;

// Thin, optically translucent ice sheets tied to Nivalis's floating origin.
// The disk carries no solid-surface collision and does not change the flight path.
internal sealed class NivalisRings : MonoBehaviour
{
    static readonly Quaternion Tilt = Quaternion.Euler(19, 0, -23);
    internal static Vector3 Axis => Tilt * Vector3.up;
    Mesh annulus;
    Material frost;

    internal static void Attach(GameObject planet, float radius)
    {
        var body = new GameObject("Nivalis  /  The Lattice");
        body.transform.SetParent(planet.transform, false);
        body.transform.localRotation = Tilt;
        body.transform.localScale = Vector3.one * radius;
        body.AddComponent<NivalisRings>().Build();
    }

    void Build()
    {
        const int sides = 384;
        var v = new Vector3[(sides + 1) * 2];
        var indices = new int[sides * 6];
        for (int j = 0; j <= sides; j++)
        {
            float a = j * 2 * Mathf.PI / sides;
            Vector3 ray = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            int i = j * 2;
            v[i] = ray * 1.217f;
            v[i + 1] = ray * 2.384f;
            if (j == sides)
                continue;
            indices[j * 6] = i;
            indices[j * 6 + 1] = i + 2;
            indices[j * 6 + 2] = i + 1;
            indices[j * 6 + 3] = i + 1;
            indices[j * 6 + 4] = i + 2;
            indices[j * 6 + 5] = i + 3;
        }
        annulus = new Mesh
        {
            name = "Polar ice bands",
            vertices = v,
            triangles = indices,
        };
        annulus.RecalculateBounds();
        annulus.UploadMeshData(true);
        gameObject.AddComponent<MeshFilter>().sharedMesh = annulus;
        var r = gameObject.AddComponent<MeshRenderer>();
        frost = new Material(Resources.Load<Shader>("NivalisRings"));
        r.sharedMaterial = frost;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    void OnDestroy()
    {
        if (annulus)
            Destroy(annulus);
        if (frost)
            Destroy(frost);
    }
}
