using UnityEngine;
using M = MotorPanels;

internal sealed partial class CoastViaduct
{
    static readonly string[] arcadesByName =
    {
        "VITREOUS",
        "LOOM MARKET",
        "CROSSWIND",
        "TIDE OFFICE",
        "LATE FERRY",
        "THE SILT CLUB",
        "ORBIT HOUSE",
        "CALDER PRINT",
    };
    static readonly RoverMesh.Finish pavers = M.Coat(0x9c978f, 0.012f, 0.36f, 5),
        verdigris = M.Coat(0x39676b, 0.46f, 0.69f),
        deckGlass = M.Coat(0x1f343e, 0.42f, 0.84f, 10);

    void ArcadeFrontage(Transform detail, RoverMesh m, int id)
    {
        // Door tracks align to the retail step. The sight line through the centre
        // remains open to the second row of towers.
        bool right = id % 2 == 0;
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var paint = (sign > 0) == right ? verdigris : terracotta;
            Vector3 edge = V(sign * 17.4f, 0, 12.24f);
            m.Box(edge + Y * 0.11f, V(29.2f, 0.22f, 0.47f), beam);
            m.Box(edge + Y * 3.61f, V(29.1f, 0.69f, 0.43f), paint);
            m.Box(edge + Y * 3.23f, V(29.2f, 0.074f, 0.52f), gold);
            for (int j = -4; j <= 4; j++)
            {
                float x = j * 3.28f;
                var bar = edge + X * x;
                m.Box(bar + Y * 1.7f, V(0.083f, 3.4f, 0.5f), beam);
                m.Box(bar + Y * 3.03f, V(3.11f, 0.077f, 0.46f), satinLight);
                m.Box(bar + Y * 2.91f, V(3.08f, 0.082f, 0.41f), soot);
                if (j == 0 || Mathf.Abs(j) == 3)
                {
                    m.Box(bar + V(0, 1.27f, -0.23f), V(2.53f, 2.55f, 0.22f), beam);
                    m.Box(bar + V(0, 0.07f, -0.38f), V(2.82f, 0.147f, 0.29f), bronze);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Vector3 door = bar + V(0.59f * k, 1.29f, -0.38f);
                        m.Box(door, V(1.127f, 2.22f, 0.15f), deckGlass);
                        m.Box(door - X * k * 0.474f - Z * 0.16f, V(0.049f, 0.95f, 0.071f), gold);
                        m.Box(door + Y * 0.46f - Z * 0.078f, V(1.02f, 0.045f, 0.012f), satinLight);
                    }
                    m.Box(bar + V(1.38f, 1.38f, -0.29f), V(0.169f, 0.355f, 0.11f), beam);
                    m.Box(bar + V(1.38f, 1.45f, -0.35f), V(0.121f, 0.031f, 0.02f), blue);
                }
                else
                {
                    for (int k = 0; k < 5; k++)
                        m.Box(
                            bar + V(k * 0.47f - 0.94f, 2.7f, -0.263f),
                            V(0.056f, 0.49f, 0.097f),
                            bronze
                        );
                }
            }
            Caption(
                detail,
                edge + V(0, 3.588f, -0.235f),
                sign > 0 ? arcadesByName[id] : "MERIDIAN   /   0" + (id + 1),
                5.94f
            );
            // Return the aluminium ribs around the corners and frame the service alley.
            for (int j = 0; j < 7; j++)
            {
                var p = V(2.74f * sign, 0, 12.49f + 4.39f * j);
                m.Box(p + Y * 3.46f, V(0.3f, 6.92f, 0.31f), paint);
                m.Box(p + Y * 0.66f, V(0.45f, 1.32f, 0.37f), beam);
                if (j % 2 == 1)
                    m.Box(p + V(-0.166f * sign, 2.74f, 0), V(0.12f, 1.29f, 0.067f), satinLight);
            }
            m.Box(V(2.68f * sign, 0.292f, 25.95f), V(0.36f, 0.58f, 27.37f), soot);
            m.Box(V(2.65f * sign, 3.36f, 25.95f), V(0.47f, 0.165f, 27.3f), bronze);
            for (int j = 0; j < 3; j++)
            {
                var rail = V(2.51f * sign, 4.14f + j * 0.24f, 25.95f);
                m.Bar(rail - Z * 13.53f, rail + Z * 13.53f, 0.093f, j == 1 ? bronze : service, 7);
            }
        }
        for (int k = 0; k < 4; k++)
        {
            float z = 12.3f + k * 7.1f;
            Vector3 Drop(float x) => V(x, 6.49f - 0.86f * (1 - x * x / 7.84f), z);
            for (int j = -4; j < 4; j++)
            {
                float x = j * 0.7f;
                m.Bar(Drop(x), Drop(x + 0.7f), 0.032f, beam, 4);
                m.Bar(Drop(x) - Y * 0.25f, Drop(x), 0.064f, satinLight, 6);
            }
        }
        for (int k = -5; k <= 5; k++)
        {
            var p = V(k * 6.1f, 0.007f, 4.53f);
            m.Box(p, V(1.31f, 0.021f, 0.27f), soot);
            for (int l = -7; l <= 7; l++)
                m.Box(p + V(l * 0.08f, 0.014f, 0), V(0.032f, 0.022f, 0.263f), service);
        }
    }
}
