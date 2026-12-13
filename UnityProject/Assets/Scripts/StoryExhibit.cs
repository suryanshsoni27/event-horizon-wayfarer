using UnityEngine;

// Each item is built at hand scale, behind the witness desk and within reach of the field archivist.
public static class StoryExhibit
{
    const int Metal = 0,
        Ceramic = 1,
        Dark = 2,
        Glass = 3,
        Jade = 4,
        Brass = 5;
    static readonly Vector3 Up = Vector3.up;
    static readonly Quaternion Flat = Quaternion.Euler(0, 0, 90);

    public static void Build(FrontierArt.Batch mesh, Vector3 floor, PlanetStory story)
    {
        mesh.Box(floor + Up * 0.36f, new Vector3(1.88f, 0.72f, 0.80f), Dark);
        mesh.Box(floor + Up * 0.76f, new Vector3(2.1f, 0.12f, 1.05f), Metal);
        for (int i = -1; i <= 1; i += 2)
        {
            mesh.Beam(
                floor + new Vector3(i * 0.82f, 0.3f, -0.4f),
                floor + new Vector3(i * 0.56f, 0.72f, -0.4f),
                0.07f,
                Brass
            );
            mesh.Box(
                floor + new Vector3(i * 0.79f, 0.70f, -0.42f),
                new Vector3(0.16f, 0.035f, 0.03f),
                Jade
            );
        }
        var p = floor + Up * 0.84f;
        switch (story.Text.exhibit)
        {
            case "bell":
                mesh.Beam(
                    p + new Vector3(-0.42f, 0, -0.14f),
                    p + new Vector3(-0.42f, 1.26f, 0),
                    0.09f,
                    Metal
                );
                mesh.Beam(
                    p + new Vector3(0.42f, 0, -0.14f),
                    p + new Vector3(0.42f, 1.26f, 0),
                    0.09f,
                    Metal
                );
                mesh.Beam(
                    p + new Vector3(-0.44f, 1.24f, 0),
                    p + new Vector3(0.44f, 1.24f, 0),
                    0.11f,
                    Metal
                );
                mesh.Beam(p + Up * 1.23f, p + Up * 0.36f, 0.045f, Brass);
                mesh.Orb(p + Up * 0.37f, new Vector3(0.15f, 0.17f, 0.15f), Dark);
                for (int i = 0; i < 8; i++)
                {
                    float u = i / 7f,
                        r = 0.13f + 0.23f * u * u;
                    mesh.Cylinder(p + Up * (1.04f - u * 0.49f), r, 0.085f, Brass);
                }
                mesh.Ring(p + Up * 0.54f, 0.37f, 0.045f, Metal, 24);
                break;
            case "paper":
                for (int i = 0; i < 4; i++)
                    mesh.Box(
                        p + Up * (0.018f + i * 0.017f),
                        new Vector3(0.95f, 0.02f, 0.59f),
                        i == 0 ? Brass : Ceramic,
                        Quaternion.Euler(0, (i - 2) * 3, 0)
                    );
                for (int i = 0; i < 9; i++)
                    mesh.Box(
                        p + new Vector3(-0.04f + i % 3 * 0.028f, 0.082f, (i - 4) * 0.049f),
                        new Vector3(0.56f - i % 3 * 0.08f, 0.008f, 0.009f),
                        Dark
                    );
                mesh.Cylinder(p + new Vector3(0.34f, 0.092f, -0.18f), 0.065f, 0.026f, Brass);
                break;
            case "seed":
                mesh.Box(p + Up * 0.09f, new Vector3(1.04f, 0.18f, 0.60f), Ceramic);
                mesh.Box(p + Up * 0.185f, new Vector3(0.95f, 0.04f, 0.52f), Dark);
                for (int i = 0; i < 6; i++)
                {
                    var soil = p + new Vector3((i % 3 - 1) * 0.31f, 0.2f, (i / 3 - 0.5f) * 0.28f);
                    var tip =
                        soil + new Vector3(0.02f, 0.28f + (story.Seed % 3 + i % 3) * 0.045f, 0);
                    mesh.Beam(soil, tip, 0.026f, Brass);
                    mesh.Orb(
                        tip + new Vector3(-0.055f, -0.04f, 0),
                        new Vector3(0.15f, 0.05f, 0.07f),
                        Jade
                    );
                    mesh.Orb(
                        tip + new Vector3(0.053f, 0, 0),
                        new Vector3(0.13f, 0.055f, 0.075f),
                        Jade
                    );
                }
                break;
            case "lamp":
                mesh.Cylinder(p + Up * 0.09f, 0.30f, 0.17f, Metal);
                mesh.Cylinder(p + Up * 0.47f, 0.18f, 0.62f, Brass);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3;
                    Vector3 side = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.24f;
                    mesh.Beam(p + side + Up * 0.15f, p + side + Up * 0.80f, 0.035f, Dark);
                }
                mesh.Cylinder(p + Up * 0.82f, 0.30f, 0.09f, Ceramic);
                mesh.Beam(p + new Vector3(-0.18f, 0.83f, 0), p + Up * 1.08f, 0.045f, Metal);
                mesh.Beam(p + Up * 1.08f, p + new Vector3(0.18f, 0.83f, 0), 0.045f, Metal);
                break;
            case "spool":
                var axle = p + Up * 0.31f;
                mesh.Cylinder(axle, 0.21f, 0.70f, Brass, Flat);
                for (int i = -1; i <= 1; i += 2)
                    mesh.Cylinder(axle + Vector3.right * i * 0.38f, 0.31f, 0.065f, Ceramic, Flat);
                for (int i = 0; i < 11; i++)
                    mesh.Cylinder(
                        axle + Vector3.right * (i - 5) * 0.061f,
                        0.22f,
                        0.019f,
                        Dark,
                        Flat
                    );
                mesh.Beam(
                    axle + Vector3.back * 0.20f,
                    p + new Vector3(0.51f, 0.035f, -0.35f),
                    0.027f,
                    Brass
                );
                break;
            case "lens":
                mesh.Cylinder(p + Up * 0.075f, 0.30f, 0.14f, Metal);
                mesh.Beam(p + Up * 0.12f, p + Up * 0.72f, 0.08f, Brass);
                var rotation = Quaternion.Euler(65, 0, 0);
                mesh.Cylinder(p + Up * 0.73f, 0.41f, 0.075f, Brass, rotation);
                mesh.Cylinder(
                    p + Up * 0.73f + rotation * Up * 0.045f,
                    0.36f,
                    0.025f,
                    Glass,
                    rotation
                );
                break;
            case "token":
                for (int i = 0; i < 5; i++)
                {
                    Vector3 at =
                        p
                        + new Vector3(
                            (i % 3 - 1) * 0.30f + i / 3 * 0.08f,
                            0.04f,
                            (i / 3 - 0.5f) * 0.31f
                        );
                    mesh.Cylinder(at, 0.14f, 0.055f, Brass);
                    mesh.Ring(at + Up * 0.029f, 0.11f, 0.014f, Dark, 16);
                    mesh.Box(at + Up * 0.032f, new Vector3(0.03f, 0.016f, 0.11f), Metal);
                }
                break;
            case "cup":
                for (int i = 0; i < 8; i++)
                    mesh.Cylinder(
                        p + Up * (0.045f + i * 0.057f),
                        0.17f + 0.016f * i,
                        0.065f,
                        Ceramic
                    );
                mesh.Cylinder(p + Up * 0.477f, 0.251f, 0.006f, Dark);
                mesh.Ring(p + Up * 0.483f, 0.277f, 0.027f, Brass, 24);
                mesh.Beam(
                    p + new Vector3(0.23f, 0.39f, 0),
                    p + new Vector3(0.39f, 0.30f, 0),
                    0.055f,
                    Ceramic
                );
                mesh.Beam(
                    p + new Vector3(0.39f, 0.30f, 0),
                    p + new Vector3(0.22f, 0.14f, 0),
                    0.055f,
                    Ceramic
                );
                break;
            default:
                var center = p + Up * 0.43f;
                var face = Quaternion.Euler(-82, 0, 0);
                mesh.Cylinder(center, 0.41f, 0.15f, Metal, face);
                var disk = center + face * Up * 0.087f;
                mesh.Cylinder(disk, 0.36f, 0.025f, Ceramic, face);
                for (int j = 0; j < 11; j++)
                {
                    float a = (j - 5) * 0.37f;
                    Vector3 dir = face * new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    mesh.Beam(
                        disk + face * Up * 0.025f + dir * 0.24f,
                        disk + face * Up * 0.025f + dir * 0.30f,
                        0.018f,
                        Dark
                    );
                }
                float angle = (story.Seed % 130 - 65) * Mathf.Deg2Rad;
                mesh.Beam(
                    disk + face * Up * 0.047f,
                    disk
                        + face * Up * 0.047f
                        + face * new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * 0.245f,
                    0.022f,
                    Brass
                );
                break;
        }
    }
}
