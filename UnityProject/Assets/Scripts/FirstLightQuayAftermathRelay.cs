using UnityEngine;

public sealed partial class FirstLightQuay
{
    // The movable dish, instrument vanes and cable windings belong to the port's
    // night watch. All fixed gear joins the existing foreground and power-state batches.
    void BuildReceiverStation(RoverMesh a, RoverMesh dark, RoverMesh live)
    {
        var station = V(5.63f, 0.036f, 20.27f);
        for (int bay = 0; bay < 2; bay++)
        {
            var p = station + X * ((bay - 0.5f) * 2.18f);
            Cushion(a, p + U * 0.84f, V(2.13f, 0.14f, 0.89f), 0.057f, IndigoIron);
            foreach (int s in new[] { -1, 1 })
            {
                var b = p + X * (s * 0.83f);
                a.Bar(b - Z * 0.32f, b + Z * 0.28f + U * 0.80f, 0.042f, PaintedIron, 8);
                a.Bar(b + Z * 0.32f, b - Z * 0.28f + U * 0.80f, 0.042f, PaintedIron, 8);
                a.Box(b + U * 0.056f, V(0.12f, 0.083f, 0.74f), Ink);
            }
            Block(p + U * 0.69f, V(2.15f, 1.42f, 0.91f));
            var instrument = p + V(0.24f, 1.24f, 0.057f);
            Cushion(a, instrument, V(1.31f, 0.62f, 0.517f), 0.063f, PaintedIron);
            a.Box(instrument - Z * 0.265f, V(1.25f, 0.57f, 0.021f), Ink);
            var screen = instrument + V(-0.16f, 0.006f, -0.297f);
            Notice(dark, screen, -Z, 0.772f, 0.402f, 10, 0.71f);
            Notice(live, screen, -Z, 0.772f, 0.402f, 12, 1.72f);
            for (int i = 0; i < 2; i++)
            {
                var dial = instrument + V(0.407f, 0.127f - i * 0.25f, -0.271f);
                a.Bar(dial, dial - Z * 0.065f, 0.083f, DarkCopper, 14);
                a.Lens(dial - Z * 0.067f, -Z, 0.078f, Chrome, 15);
                a.Box(dial - Z * 0.069f + U * 0.032f, V(0.016f, 0.057f, 0.009f), Ink);
                live.Lens(dial + X * 0.132f - Z * 0.011f, -Z, 0.031f, GreenBulb, 10);
            }
            var supply = p + V(-0.68f, 1.173f, 0.052f);
            a.Box(supply, V(0.43f, 0.52f, 0.48f), DarkCopper);
            for (int i = 0; i < 10; i++)
                a.Box(supply + V(0, 0.145f - 0.03f * i, -0.24f), V(0.31f, 0.015f, 0.022f), Ink);
            a.Bar(supply + U * 0.24f, supply + U * (0.65f + bay * 0.23f), 0.016f, Chrome, 7);
            for (int k = 0; k < 8; k++)
            {
                a.Box(
                    p + V(-0.427f + k * 0.13f, 0.924f, -0.316f),
                    V(0.093f, 0.024f, 0.112f),
                    MetalLoop
                );
                live.Box(
                    p + V(-0.427f + k * 0.13f, 0.939f, -0.323f),
                    V(0.074f, 0.009f, 0.069f),
                    k % 3 == 0 ? RescueBand : ColdIndicator
                );
            }
            if (bay == 0)
            {
                // The link banner folds out beneath the status monitors.
                Notice(live, p + V(0, 0.515f, -0.364f), -Z, 1.75f, 0.53f, 11, 0.88f);
                Notice(dark, p + V(0, 0.515f, -0.364f), -Z, 1.75f, 0.53f, 13, 0.39f);
            }
            else
                Crate(a, new Front(p + Z * 0.04f, -Z), 0, 0, 0.05f, 0.86f);
        }
        var stand = station + V(2.96f, 0, 1.04f);
        Block(stand + U * 1.04f, V(1.11f, 2.08f, 1.09f));
        a.Bar(stand, stand + U * 2.49f, 0.098f, PaintedIron, 10);
        for (int j = 0; j < 3; j++)
        {
            var foot = stand + Quaternion.Euler(0, j * 120, 0) * X * 0.75f;
            a.Bar(foot, stand + U * 1.18f, 0.065f, Patina, 9);
            a.Bar(foot, foot + U * 0.09f, 0.116f, Iron, 9);
        }
        var disc = new RoverMesh();
        var tilt = Quaternion.Euler(31, 180, 0);
        Vector3 Dish(float angle, float radius)
        {
            var unit = V(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            return tilt * (unit * radius + Z * (radius * radius * 0.29f));
        }
        for (int step = 0; step < 25; step++)
        {
            float lo = step * Mathf.PI * 2 / 25,
                hi = (step + 1) * Mathf.PI * 2 / 25;
            var finish = step % 5 == 0 ? Patina : OldLime;
            for (int ring = 0; ring < 4; ring++)
            {
                float inner = 0.04f + ring * 0.24f,
                    outer = inner + 0.24f;
                var p = Dish(lo, inner);
                var q = Dish(lo, outer);
                var r = Dish(hi, outer);
                var s = Dish(hi, inner);
                disc.Face(p, q, r, s, tilt * Z, finish);
                disc.Face(p, q, r, s, tilt * -Z, DarkCopper);
            }
            disc.Bar(Dish(lo, 1), Dish(hi, 1), 0.029f, Brass, 7);
            if (step % 5 != 0)
                continue;
            disc.Bar(Dish(lo, 0.89f), tilt * Z * 0.81f, 0.022f, IndigoIron, 7);
        }
        disc.Bar(tilt * Z * 0.69f, tilt * Z * 0.96f, 0.090f, IndigoIron, 10);
        disc.Lens(tilt * Z * 0.964f, tilt * Z, 0.088f, ColdIndicator, 12);
        rotor = Render(disc, aftermath, "Night watch / tracking receiver", notices);
        rotor.localPosition = stand + U * 2.47f;
        Practical(
            liveCircuit,
            station + V(0.44f, 1.46f, -0.78f),
            new Color(0.26f, 0.86f, 1),
            4.77f,
            3.6f
        );
        Practical(
            aftermath,
            station + V(-1.20f, 1.89f, 0.32f),
            new Color(1, 0.71f, 0.46f),
            5.25f,
            4.17f
        );
        var lamp = station + V(-1.86f, 0.89f, 0.30f);
        a.Bar(lamp, lamp + U * 1.22f, 0.032f, DarkCopper, 7);
        a.Bar(lamp + U * 1.23f, lamp + U * 1.23f + X * 0.49f, 0.036f, Brass, 7);
        a.Turned(
            lamp + V(0.49f, 1.09f, 0),
            new[]
            {
                new Vector2(0.162f, 0),
                new Vector2(0.098f, 0.13f),
                new Vector2(0.027f, 0.163f),
            },
            12,
            Patina
        );
        a.Lens(lamp + V(0.49f, 1.087f, 0), -U, 0.147f, Warm, 12);
    }
}
