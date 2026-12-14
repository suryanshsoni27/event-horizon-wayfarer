using UnityEngine;
using UnityEngine.Rendering;

// A single fixed pool for overlapping sheets of peat, cinder or powder.
// The shader integrates the wake from the simulation clock so pause is exact.
internal sealed partial class RiftBasin
{
    const int Clouds = 96;
    readonly Vector3[] origins = new Vector3[Clouds * 4];
    readonly Vector4[] packets = new Vector4[Clouds * 4];
    Mesh clouds;
    Material silt;
    int plume;
    bool disturbed;
    float dissipate;
    static readonly int Clock = Shader.PropertyToID("_Clock");

    void PrepareWake()
    {
        var uv = new Vector2[Clouds * 4];
        var faces = new int[Clouds * 6];
        for (int j = 0; j < Clouds; j++)
        {
            int v = j * 4,
                f = j * 6;
            uv[v] = new Vector2(-1, -1);
            uv[v + 1] = new Vector2(-1, 1);
            uv[v + 2] = new Vector2(1, 1);
            uv[v + 3] = new Vector2(1, -1);
            faces[f] = faces[f + 3] = v;
            faces[f + 1] = v + 1;
            faces[f + 2] = faces[f + 4] = v + 2;
            faces[f + 5] = v + 3;
        }
        clouds = new Mesh { name = "Hunt / airborne sediment" };
        clouds.MarkDynamic();
        clouds.SetVertices(origins);
        clouds.SetUVs(0, uv);
        clouds.SetUVs(1, packets);
        clouds.SetTriangles(faces, 0);
        clouds.bounds = new Bounds(Vector3.zero, Vector3.one * 132);
        silt = new Material(Resources.Load<Shader>("CrushWake"));
        silt.SetColor(
            "_Dust",
            region switch
            {
                0 => new Color(.32f, .243f, .124f, .63f),
                1 => new Color(.68f, .31f, .125f, .71f),
                _ => new Color(.74f, .872f, 1, .79f),
            }
        );
        var node = new GameObject("Suspended sediment");
        node.transform.SetParent(root.transform, false);
        node.AddComponent<MeshFilter>().sharedMesh = clouds;
        var renderer = node.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = silt;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    void Eject(Vector3 at, float radius, float age)
    {
        var p = root.transform.InverseTransformPoint(at);
        for (int j = 0; j < 9; j++)
        {
            float seed = Mathf.Repeat(plume * .6180339f, .999f);
            var args = new Vector4(
                age,
                Mathf.Min(3.86f, radius) * (.84f + .48f * seed),
                j * 2.39996f + seed,
                seed
            );
            for (int k = plume * 4; k < plume * 4 + 4; k++)
            {
                packets[k] = args;
                origins[k] = p;
            }
            plume = (plume + 1) % Clouds;
        }
        disturbed = true;
        dissipate = age + 1.76f;
    }

    void Drift(float age)
    {
        if (disturbed)
        {
            clouds.SetVertices(origins);
            clouds.SetUVs(1, packets);
            disturbed = false;
        }
        if (dissipate <= 0)
            return;
        silt.SetFloat(Clock, age);
        if (age >= dissipate)
            dissipate = 0;
    }
}
