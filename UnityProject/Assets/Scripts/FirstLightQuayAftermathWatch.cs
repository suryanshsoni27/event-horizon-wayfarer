using UnityEngine;

public sealed partial class FirstLightQuay
{
    void BuildNightWatch()
    {
        var watch = new RoverMesh();
        var standby = new RoverMesh();
        var decoded = new RoverMesh();

        // The last two auction bays lock up at dusk. The covered west aisle remains open.
        for (int bay = 0; bay < 3; bay++)
        {
            float z = 13.1f + bay * 5.4f;
            var front = new Front(V(29.99f, 0.15f, z), -X);
            Shutter(watch, front, 4.86f, 3.98f, bay == 1 ? 2.39f : 0.11f);
            if (bay != 1)
                FrontBounds(front, 0, 1.72f, 0, 4.87f, 3.43f, 0.15f);
            else
                Notice(watch, front.At(0, 2.95f, 0.15f), -X, 2.35f, 0.71f, 13, 0.55f);
            for (int i = -1; i <= 1; i += 2)
            {
                var at = V(29.65f, 0.10f, 18.5f) + Z * ((bay - 1) * 5.4f + i * 0.87f) - X * 0.16f;
                // The pane sits behind the existing sash bars and in front of the dark glass.
                for (int h = 0; h < 2; h++)
                {
                    var glow = (bay + i + h) % 3 == 0 ? LampGlass : (i > 0 ? Warm : ColdIndicator);
                    var pane = at + U * (6.06f + h * 0.92f);
                    decoded.Box(pane, V(0.014f, 0.75f, 1.02f), glow);
                }
            }
        }
        var auction = new Front(V(8.1f, 0.045f, 32.20f), -Z);
        Shutter(watch, new Front(auction.At(-2.6f, 0, 0), -Z), 5.15f, 3.54f, 0.08f);
        FrontBounds(auction, -2.6f, 1.79f, 0, 5.15f, 3.5f, 0.15f);
        Notice(watch, auction.At(-2.6f, 1.78f, 0.092f), -Z, 2.61f, 0.81f, 7, 0.24f);
        HungMessage(watch, V(23.10f, 3.29f, 6.84f), -Z, 6, 2.45f, 0.70f, 0.43f);
        HungMessage(watch, V(15.60f, 3.29f, 6.84f), -Z, 13, 2.49f, 0.69f, 0.66f);

        var winch = RecorderWinch + V(0, 0.019f, 1.40f);
        DrawPierRecorder(watch, winch);
        Block(winch + U * 0.88f, V(2.99f, 1.81f, 1.11f));
        for (int site = 0; site < 3; site++)
        {
            var post = V(-13.88f, 0.03f, 28.7f + site * 5.38f);
            watch.Bar(post, post + U * 2.56f, 0.052f, IndigoIron, 8);
            watch.Bar(post + U * 2.53f, post + V(0.66f, 2.62f, 0), 0.043f, Brass, 7);
            watch.Turned(
                post + V(0.61f, 2.34f, 0),
                new[]
                {
                    new Vector2(0.17f, 0),
                    new Vector2(0.20f, 0.04f),
                    new Vector2(0.077f, 0.20f),
                    new Vector2(0.05f, 0.30f),
                },
                12,
                Patina
            );
            watch.Lens(post + V(0.61f, 2.34f, 0), -U, 0.155f, Warm, 14);
            watch.Bar(post + U * 1.29f, post + U * 1.36f, 0.066f, RescueBand, 9);
            if (site == 1)
                Notice(watch, post + V(0.38f, 1.49f, -0.07f), -Z, 0.84f, 0.38f, 8, 0.46f);
        }
        // Repeaters between the pier, the auction, and the cafe tell the same story
        // even on a later free-roam visit when the mission HUD has gone.
        void Repeater(Vector3 origin, Vector3 facing, float scale)
        {
            var f = new Front(origin, facing);
            f.Box(watch, 0, 1.13f, 0, 0.15f, 2.26f, 0.19f, PaintedIron);
            f.Box(watch, 0, 1.74f, 0, 1.19f * scale, 0.86f * scale, 0.26f, Patina);
            f.Box(watch, 0, 1.74f, 0.13f, 1.12f * scale, 0.8f * scale, 0.063f, IndigoIron);
            var glass = f.At(0, 1.79f, 0.18f);
            Notice(standby, glass, facing, 0.96f * scale, 0.49f * scale, 10, 0.87f);
            Notice(decoded, glass, facing, 0.96f * scale, 0.49f * scale, 12, 1.66f);
            for (int j = -1; j <= 1; j++)
            {
                var bulb = f.At(j * 0.244f * scale, 1.74f - 0.328f * scale, 0.164f);
                decoded.Lens(bulb, facing, 0.040f, GreenBulb, 12);
                standby.Lens(bulb, facing, 0.040f, j == 0 ? WarningBulb : DarkCopper, 12);
            }
            var feed = f.At(0, 2.05f, -0.085f);
            watch.Bar(feed, feed + U * 1.31f, 0.023f, Iron, 8);
            for (int j = 0; j < 3; j++)
            {
                var c = feed + U * (0.71f + j * 0.25f);
                var d = f.across * (0.59f - j * 0.119f) * scale;
                watch.Bar(c - d, c + d, 0.013f, Brass, 6);
            }
            watch.Oval(feed + U * 1.31f, V(0.092f, 0.092f, 0.092f), WarningBulb);
            Block(
                origin + U * 1.11f,
                V(
                    Mathf.Abs(f.across.x) * scale + 0.32f,
                    2.22f,
                    Mathf.Abs(f.across.z) * scale + 0.32f
                )
            );
        }
        Repeater(V(-7.69f, 0.03f, 27.4f), -Z, 0.89f);
        Repeater(V(25.81f, 0.03f, 22.94f), -X, 1.15f);
        Repeater(V(3.28f, 0.03f, 26.09f), -Z, 1.11f);
        var signal = V(19.09f, 4.47f, 6.90f);
        foreach (int flank in new[] { -1, 1 })
        {
            var bracket = signal + X * (flank * 1.14f) + Z * 0.124f;
            watch.Bar(bracket - U * 0.89f, bracket + U * 0.37f, 0.057f, DarkCopper, 8);
        }
        BuildReceiverStation(watch, standby, decoded);
        StaffMutual();
        Notice(standby, signal, -Z, 3.39f, 1.05f, 10, 0.34f);
        Notice(decoded, signal, -Z, 3.39f, 1.05f, 11, 1.55f);
        for (int row = 0; row < 3; row++)
        for (int i = 0; i < 6; i++)
        {
            var pane = V(-5.14f + i * 1.77f, (row + 1) * 3.45f + 1.7f, 4.49f);
            var lamp = (row + i) % 3 == 0 ? LampGlass : ((row + i) % 3 == 1 ? ColdIndicator : Warm);
            decoded.Box(pane, V(1.35f, 1.45f, 0.010f), lamp);
            decoded.Box(pane + Z * 0.022f, V(0.045f, 1.48f, 0.043f), PaintedIron);
            decoded.Box(pane + Z * 0.022f, V(1.35f, 0.046f, 0.04f), PaintedIron);
        }
        Garland(decoded, V(-12.19f, 4.4f, 20.12f), V(12.7f, 4.4f, 20.12f), 22, 0.75f, false);
        Garland(decoded, V(5.1f, 6.77f, 5.18f), V(29.36f, 7.90f, 21.2f), 24, 1.05f, false);
        Garland(
            decoded,
            V(-13.86f, 2.58f, 39.45f),
            winch + V(1.39f, 2.84f, 0.39f),
            6,
            0.24f,
            false
        );
        // A second place setting waits at the seaward table after Nell calls back.
        var setting = V(16.70f, 0.805f, 20.01f);
        decoded.Turned(
            setting,
            new[]
            {
                new Vector2(0.001f, 0),
                new Vector2(0.126f, 0.003f),
                new Vector2(0.141f, 0.02f),
                new Vector2(0.107f, 0.017f),
            },
            20,
            OldLime
        );
        Mug(decoded, setting + U * 0.016f, RescueTeal);
        decoded.Box(
            setting + V(0.13f, 0.004f, -0.151f),
            V(0.134f, 0.006f, 0.088f),
            CreamCanvas,
            Quaternion.Euler(0, 8, 0)
        );
        var candle = setting + V(0.29f, 0, 0.011f);
        decoded.Turned(
            candle,
            new[] { new Vector2(0.056f, 0), new Vector2(0.049f, 0.098f) },
            12,
            Brass
        );
        decoded.Oval(candle + U * 0.14f, V(0.031f, 0.091f, 0.032f), Warm);
        Practical(liveCircuit, candle + U * 0.16f, new Color(1, 0.54f, 0.17f), 1.76f, 1.15f);
        Render(
            watch,
            aftermath,
            "Late shift / shuttered stalls, field recorder and repeaters",
            notices
        );
        Render(standby, deadCircuit, "Last ferry / dark repeaters on the emergency bus", notices);
        Render(
            decoded,
            liveCircuit,
            "Signal relayed / lamps restored in shops and apartments",
            notices
        );
        Practical(
            aftermath,
            winch + V(-0.28f, 2.23f, -0.46f),
            new Color(0.47f, 0.86f, 1),
            5.6f,
            5.8f
        );
        Practical(aftermath, V(-13.1f, 2.3f, 34.16f), new Color(1, 0.58f, 0.23f), 6.2f, 4.2f);
        Practical(aftermath, V(11.58f, 2.86f, 8.29f), new Color(1, 0.61f, 0.31f), 6.7f, 3.8f);
        Practical(liveCircuit, V(24.53f, 2.5f, 22.83f), new Color(0.24f, 0.77f, 1), 6.8f, 4.2f);
    }

    static void Shutter(RoverMesh m, Front at, float width, float height, float floor)
    {
        float span = height - floor;
        int count = Mathf.CeilToInt(span / 0.14f);
        at.Box(m, 0, height, 0.04f, width, 0.23f, 0.18f, DarkCopper);
        for (int n = 0; n < count; n++)
        {
            float y = floor + (n + 0.5f) * span / count;
            at.Box(m, 0, y, 0, width, span / count, 0.095f, n % 3 == 0 ? IndigoIron : PaintedIron);
            at.Box(m, 0, y - 0.046f, 0.049f, width, 0.019f, 0.022f, DarkCopper);
        }
        at.Box(m, 0, floor, 0.036f, width, 0.081f, 0.115f, DarkCopper);
        at.Box(m, 0, floor + 0.092f, 0.091f, 0.51f, 0.054f, 0.089f, Chrome);
    }
}
