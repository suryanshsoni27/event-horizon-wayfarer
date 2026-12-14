using UnityEngine;
using UnityEngine.Rendering;

// Foliage, cinders and drifting powder share one immutable particle budget. A smaller
// group follows the active boss' inhale. Never feed their positions back to the fight.
internal sealed partial class RiftBasin
{
    const int AirVolume = 1152,
        Intake = 156;
    Mesh specks;
    Material current;
    static readonly int Muzzle = Shader.PropertyToID("_Muzzle");
    static readonly int Draft = Shader.PropertyToID("_Draft");
    static readonly int Crown = Shader.PropertyToID("_Crown");

    void PrepareCurrent()
    {
        const int count = AirVolume + Intake;
        var points = new Vector3[count * 4];
        var uv = new Vector2[count * 4];
        var drift = new Vector4[count * 4];
        var indices = new int[count * 6];
        // Independent of the seeds consumed by scenery, attack timing and rubble.
        var random = new System.Random(73 + region * 17);
        float Sample() => (float)random.NextDouble();
        for (int i = 0; i < count; i++)
        {
            var seed = new Vector4(Sample(), Sample(), Sample(), Sample());
            int k = i * 4,
                t = i * 6;
            for (int j = 0; j < 4; j++)
            {
                points[k + j] = new Vector3(i >= AirVolume ? 1 : 0, 0, 0);
                uv[k + j] = new Vector2(j < 2 ? -1 : 1, j == 0 || j == 3 ? -1 : 1);
                drift[k + j] = seed;
            }
            indices[t] = indices[t + 3] = k;
            indices[t + 1] = k + 1;
            indices[t + 2] = indices[t + 4] = k + 2;
            indices[t + 5] = k + 3;
        }
        specks = new Mesh { name = "Hunt / drifting climate and intake" };
        specks.SetVertices(points);
        specks.SetUVs(0, uv);
        specks.SetUVs(1, drift);
        specks.SetTriangles(indices, 0);
        specks.bounds = new Bounds(Vector3.zero, Vector3.one * 142);
        specks.UploadMeshData(true);
        current = new Material(Resources.Load<Shader>("RiftCurrent"));
        current.SetFloat("_Biome", region);
        var node = new GameObject("Thermals");
        node.transform.SetParent(root.transform, false);
        node.AddComponent<MeshFilter>().sharedMesh = specks;
        var visual = node.AddComponent<MeshRenderer>();
        visual.sharedMaterial = current;
        visual.shadowCastingMode = ShadowCastingMode.Off;
        visual.receiveShadows = false;
    }

    void Inhale(float age, System.Collections.Generic.List<SurfaceOperations.Foe> foes)
    {
        current.SetFloat(Clock, age);
        foreach (var foe in foes)
        {
            if (foe.dead || foe.view == null || foe.cast == null)
                continue;
            var cast = foe.cast;
            if (!cast.armed && cast.releaseAge >= .46f)
                continue;
            var head = foe.view.skull;
            var down = Vector3.Lerp(
                foe.view.Mouth,
                foe.view.jaw.TransformPoint(0, -.04f, .48f),
                .38f
            );
            var mouth = root.transform.InverseTransformPoint(down);
            Vector3 fore = root.transform.InverseTransformDirection(head.forward);
            Vector3 up = root.transform.InverseTransformDirection(head.up);
            current.SetVector(
                Muzzle,
                new Vector4(mouth.x, mouth.y, mouth.z, foe.view.root.localScale.y)
            );
            current.SetVector(
                Crown,
                new Vector4(up.x, up.y, up.z, cast.armed ? 0 : cast.releaseAge / .46f)
            );
            current.SetVector(
                Draft,
                new Vector4(fore.x, fore.y, fore.z, cast.armed ? cast.Windup : 1)
            );
            return;
        }
        current.SetVector(Draft, Vector4.zero);
    }
}
