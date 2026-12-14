using UnityEngine;

// One reusable regional mesh. An eruption follows a resolved warning, including
// its ground normal, and never introduces additional colliders or damage.
internal sealed partial class RiftBasin
{
    struct Burst
    {
        internal Transform node;
        internal float start;
        internal float size;
    }

    readonly Burst[] bursts = new Burst[16];
    Mesh debris;
    int nextBurst;
    public int Impacts { get; private set; }

    void PrepareImpacts()
    {
        positions.Clear();
        tags.Clear();
        indices.Clear();
        int count = region == 0 ? 6 : 9;
        for (int j = 0; j < count; j++)
        {
            float angle = 2 * Mathf.PI * j / count;
            Vector3 axis = Ray(angle);
            float height = Range(.68f, 1.21f);
            Vector3 basePoint = axis * Range(.36f, .58f) - Vector3.up * .24f;
            if (region == 0)
            {
                // Hooked, climbing roots with an outer line of thorns.
                var prev = basePoint;
                for (int k = 1; k <= 10; k++)
                {
                    float t = k * .1f;
                    var d = Ray(angle + t * 1.24f);
                    var point =
                        d * (.52f + .27f * Mathf.Sin(t * 3.96f))
                        + Vector3.up * (height * t * 1.56f - .24f);
                    float width = .112f * (1.14f - t);
                    Limb(prev, point, width + .023f, width, 8);
                    if (k % 2 == 1)
                        Limb(point, point + d * .113f + Vector3.up * .226f, width * .71f, .002f, 9);
                    prev = point;
                }
            }
            else if (region == 1)
            {
                // Scoria breaking away from incandescent fracture faces.
                Pillar(
                    basePoint,
                    (Vector3.up * .98f + axis * .27f) * height,
                    .227f,
                    .18f,
                    8,
                    7,
                    .44f
                );
                Pillar(
                    basePoint * .73f,
                    (Vector3.up * .77f + axis * .29f) * height,
                    .083f,
                    .072f,
                    9,
                    5,
                    .18f
                );
            }
            else
            {
                Pillar(
                    basePoint,
                    (Vector3.up * 1.73f + axis * .34f) * height,
                    .132f,
                    .19f,
                    8,
                    6,
                    .13f
                );
                Pillar(
                    basePoint,
                    (Vector3.up * .92f + axis * .49f) * height,
                    .057f,
                    .046f,
                    9,
                    5,
                    .08f
                );
            }
        }
        debris = new Mesh { name = "Hunt / fracture response" };
        debris.SetVertices(positions);
        debris.SetUVs(0, tags);
        debris.SetTriangles(indices, 0);
        debris.RecalculateNormals();
        debris.RecalculateBounds();
        debris.UploadMeshData(true);
        for (int i = 0; i < bursts.Length; i++)
        {
            var part = new GameObject("Geological impact");
            part.SetActive(false);
            part.transform.SetParent(root.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = debris;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            bursts[i].node = part.transform;
        }
    }

    internal void Impact(Vector3 at, Vector3 up, float radius, float age)
    {
        ref var b = ref bursts[nextBurst];
        nextBurst = (nextBurst + 1) % bursts.Length;
        b.start = age;
        b.size = radius;
        b.node.SetPositionAndRotation(
            at,
            Quaternion.AngleAxis(137.5f * nextBurst, up) * Quaternion.FromToRotation(Vector3.up, up)
        );
        b.node.localScale = new Vector3(radius, .014f, radius);
        b.node.gameObject.SetActive(true);
        Fracture(at, radius);
        Eject(at, radius, age);
        Impacts++;
    }

    void MoveImpacts(float age, Vector3 player, Vector3 cameraPosition)
    {
        foreach (var b in bursts)
        {
            if (!b.node.gameObject.activeSelf)
                continue;
            float t = (age - b.start) / .86f;
            if (t >= 1)
            {
                b.node.gameObject.SetActive(false);
                continue;
            }
            float eruption = 1 - Mathf.Pow(Mathf.Clamp01(1 - t * 3.8f), 3);
            float fall = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.37f, 1, t));
            float width = b.size * (.69f + .31f * eruption);
            // A tall foreground tooth must not hide the entire astronaut. Keep
            // the footprint and hit time fixed and fold only the visual crest.
            Vector3 toEye = Vector3.ProjectOnPlane(cameraPosition - player, site.Up);
            Vector3 delta = Vector3.ProjectOnPlane(b.node.position - player, site.Up);
            float along = Mathf.Clamp01(
                Vector3.Dot(delta, toEye) / Mathf.Max(.01f, toEye.sqrMagnitude)
            );
            float gap = (delta - along * toEye).magnitude;
            float visibility = Mathf.SmoothStep(
                .27f,
                1f,
                Mathf.InverseLerp(.34f, 1.14f, gap / b.size)
            );
            float amplitude = region == 2 ? .87f : 1;
            b.node.localScale = new Vector3(
                width,
                b.size * (.012f + amplitude * visibility * eruption * fall),
                width
            );
        }
    }
}

public sealed partial class DefenseGame
{
    internal void StrikeTerrain(Vector3 location, Vector3 up, float radius)
    {
        if (ArenaBattle)
            basin?.Impact(location, up, radius, rift.age);
    }
}
