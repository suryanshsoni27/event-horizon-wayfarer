using UnityEngine;

public sealed partial class SurfaceArt
{
    Mesh medgelFrame,
        medgelFluid;

    // Reuse one machined cage and a luminous helical reservoir for every drop.
    public Transform FieldMedgel(Transform parent, Vector3 up)
    {
        if (!medgelFrame)
        {
            var cage = new Geometry();
            var gel = new Geometry();
            Color white = Color.white;
            for (int i = 0; i < 2; i++)
            {
                float sign = i == 0 ? -1 : 1;
                float z = .175f * sign;
                cage.Profile(
                    new[]
                    {
                        new Vector4(z - .045f, .012f, .012f, 0),
                        new Vector4(z - .042f, .116f, .116f, 0),
                        new Vector4(z - .028f, .133f, .133f, 0),
                        new Vector4(z + .005f, .134f, .134f, 0),
                        new Vector4(z + .016f, .124f, .124f, 0),
                        new Vector4(z + .027f, .104f, .104f, 0),
                        new Vector4(z + .028f, .003f, .003f, 0),
                    },
                    white,
                    white,
                    24,
                    14,
                    .018f
                );
            }
            gel.Profile(
                new[]
                {
                    new Vector4(-.168f, .004f, .004f, 0),
                    new Vector4(-.156f, .092f, .092f, 0),
                    new Vector4(-.13f, .098f, .098f, 0),
                    new Vector4(0, .085f, .085f, 0),
                    new Vector4(.13f, .098f, .098f, 0),
                    new Vector4(.156f, .092f, .092f, 0),
                    new Vector4(.168f, .004f, .004f, 0),
                },
                white,
                white,
                16,
                12,
                .014f
            );
            for (int i = 0; i < 4; i++)
            {
                var d = Quaternion.AngleAxis(i * 90, Vector3.forward) * Vector3.right;
                cage.Tube(
                    d * .107f - Vector3.forward * .19f,
                    d * .107f + Vector3.forward * .17f,
                    .019f,
                    .019f,
                    d * .019f,
                    white,
                    8,
                    6
                );
                for (int j = -1; j <= 1; j += 2)
                {
                    var center = d * .104f + Vector3.forward * (.044f * j);
                    gel.Tube(
                        center - d * .006f,
                        center + d * .042f,
                        .012f,
                        .009f,
                        Vector3.zero,
                        white,
                        8,
                        2
                    );
                }
            }
            for (int i = 0; i < 32; i++)
            {
                Vector3 Helix(int j) =>
                    Quaternion.AngleAxis(16.875f * j, Vector3.forward) * Vector3.right * .103f
                    + Vector3.forward * ((j - 16) * .0083f);
                gel.Tube(Helix(i), Helix(i + 1), .008f, .008f, Vector3.zero, white, 6, 1);
            }
            medgelFrame = Own(cage.Mesh("Field medgel / protective yoke"));
            medgelFluid = Own(gel.Mesh("Field medgel / spiral reservoir"));
        }
        var item = MeshObject(
            "Field medgel / restore 18 health",
            parent,
            medgelFrame,
            metal
        ).transform;
        item.rotation = Quaternion.FromToRotation(Vector3.forward, up);
        MeshObject("Pulse reservoir", item, medgelFluid, cyan);
        return item;
    }
}
