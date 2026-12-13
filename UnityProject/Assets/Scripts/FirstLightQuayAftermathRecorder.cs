using UnityEngine;

public sealed partial class FirstLightQuay
{
    void DrawPierRecorder(RoverMesh m, Vector3 start)
    {
        // A sea cable passes over the windlass, through the davit and beneath the deck.
        // The removable wire spool sits on a second, smaller shaft, facing the operator.
        var feet = start;
        for (int flank = -1; flank <= 1; flank += 2)
        {
            var heel = feet + X * (flank * 1.27f);
            Cushion(m, heel + U * 0.074f, V(0.31f, 0.127f, 1.02f), 0.073f, IndigoIron);
            for (int end = -1; end <= 1; end += 2)
            {
                var baseFoot = heel + Z * (end * 0.388f);
                m.Bar(
                    baseFoot + U * 0.129f,
                    heel + U * 0.91f + Z * (end * 0.29f),
                    0.061f,
                    PaintedIron,
                    9
                );
                m.Lens(baseFoot + U * 0.142f, U, 0.049f, Brass, 8);
            }
            m.Bar(heel + Z * 0.364f, heel + V(0, 2.88f, 0.364f), 0.061f, DarkCopper, 11);
            m.Bar(heel + V(0, 2.84f, 0.36f), heel + V(0, 2.93f, -0.65f), 0.055f, DarkCopper, 9);
            m.Bar(heel + V(0, 2.63f, 0.36f), heel + V(0, 2.90f, -0.41f), 0.028f, DarkCopper, 9);
            m.Box(heel + V(0, 2.24f, 0.34f), V(0.15f, 0.17f, 0.15f), RescueBand);
        }
        var worktop = feet + U * 0.93f;
        Cushion(m, worktop, V(2.92f, 0.136f, 1.05f), 0.10f, Patina);
        m.Box(feet + V(0, 0.458f, 0.32f), V(2.37f, 0.73f, 0.12f), KelpCanvas);
        m.Box(feet + V(0, 0.571f, 0.144f), V(1.64f, 0.51f, 0.46f), DarkCopper);
        for (int k = 0; k < 22; k++)
            m.Box(
                feet + V(-0.721f + k * 0.068f, 0.54f, -0.093f),
                V(0.026f, 0.31f, 0.021f),
                IndigoIron
            );
        m.Box(feet + V(0, 2.91f, -0.12f), V(2.82f, 0.094f, 1.13f), IndigoIron);
        m.Box(feet + V(0, 2.855f, -0.41f), V(1.87f, 0.043f, 0.076f), ColdIndicator);
        HungMessage(m, feet + V(0, 2.91f, 0.26f), -Z, 8, 1.88f, 0.47f, 0.48f);
        var reel = feet + V(-0.59f, 1.55f, -0.261f);
        Cushion(m, feet + V(-0.59f, 1.49f, 0.052f), V(1.31f, 1.022f, 0.48f), 0.109f, IndigoIron);
        m.Lens(reel + Z * 0.055f, -Z, 0.468f, DarkCopper, 33);
        m.Lens(reel + Z * 0.049f, -Z, 0.426f, Ink, 33);
        m.Bar(reel + Z * 0.06f, reel - Z * 0.277f, 0.021f, Chrome, 14);
        m.Lens(reel - Z * 0.279f, -Z, 0.021f, Brass, 16);
        // After recovery the empty socket displays the actual state of the shaft.
        var mechanism = new RoverMesh();
        mechanism.Bar(Z * 0.045f, -Z * 0.069f, 0.345f, DarkCopper, 32);
        for (int i = 0; i < 10; i++)
        {
            float radius = 0.146f + 0.0215f * i;
            var ring = i % 2 == 0 ? Brass : DarkCopper;
            mechanism.Turned(
                -Z * 0.071f,
                new[]
                {
                    new Vector2(radius - 0.009f, 0),
                    new Vector2(radius, 0.007f),
                    new Vector2(radius + 0.011f, 0),
                },
                36,
                ring,
                Quaternion.Euler(-90, 0, 0)
            );
        }
        for (int i = 0; i < 7; i++)
        {
            var rot = Quaternion.AngleAxis(i * (360f / 7), Z);
            var bar = rot * U * 0.251f;
            mechanism.Box(bar - Z * 0.092f, V(0.069f, 0.29f, 0.032f), MetalLoop, rot);
            mechanism.Lens(rot * U * 0.314f - Z * 0.113f, -Z, 0.014f, Ink, 8);
        }
        mechanism.Turned(
            -Z * 0.079f,
            new[]
            {
                new Vector2(0.344f, 0),
                new Vector2(0.353f, 0.025f),
                new Vector2(0.396f, 0.025f),
                new Vector2(0.414f, 0),
                new Vector2(0.414f, -0.066f),
            },
            48,
            Chrome,
            Quaternion.Euler(-90, 0, 0)
        );
        mechanism.Lens(-Z * 0.128f, -Z, 0.148f, RescueOchre, 24);
        mechanism.Lens(-Z * 0.132f, -Z, 0.079f, Ink, 22);
        mechanism.Lens(-Z * 0.138f, -Z, 0.055f, Chrome, 16);
        mechanism.Box(V(0.23f, 0.288f, -0.109f), V(0.067f, 0.052f, 0.017f), RescueBand);
        var head = Render(
            mechanism,
            aftermath,
            "Pier drive / guide drum and tension pulley",
            notices
        );
        head.localPosition = reel;
        var wire = new RoverMesh();
        LanternCargo.WireSpool(wire);
        wireReel = Render(wire, aftermath, "07-A / removable copper memory wire", notices);
        wireReel.localPosition = reel - Z * 0.22f;

        var console = feet + V(0.61f, 1.47f, -0.089f);
        Cushion(m, console, V(0.95f, 0.97f, 0.52f), 0.072f, Patina);
        Notice(m, console + V(0, 0.219f, -0.271f), -Z, 0.77f, 0.32f, 12, 1.1f);
        var dial = console + V(-0.20f, -0.163f, -0.28f);
        m.Lens(dial, -Z, 0.197f, DarkCopper, 32);
        m.Lens(dial - Z * 0.012f, -Z, 0.174f, CreamCanvas, 28);
        for (int i = 0; i <= 14; i++)
        {
            var r = Quaternion.AngleAxis(i * 9.5f - 66.5f, Z);
            m.Box(
                dial + r * U * 0.142f - Z * 0.015f,
                V(0.008f, i % 2 == 0 ? 0.036f : 0.018f, 0.011f),
                i < 3 ? Coral : Ink,
                r
            );
        }
        var needle = new RoverMesh();
        needle.Box(U * 0.061f, V(0.009f, 0.139f, 0.012f), Coral);
        needle.Lens(-Z * 0.012f, -Z, 0.026f, Ink, 12);
        stationNeedle = Render(needle, aftermath, "Tension gauge / wire load", notices);
        stationNeedle.localPosition = dial - Z * 0.025f;
        for (int i = 0; i < 2; i++)
        {
            var knob = console + V(0.099f + i * 0.18f, -0.215f, -0.252f);
            m.Bar(knob, knob - Z * 0.086f, 0.07f, IndigoIron, 12);
            m.Lens(knob - Z * 0.087f, -Z, 0.07f, MetalLoop, 12);
            m.Box(knob + V(0.008f, 0.025f, -0.091f), V(0.013f, 0.064f, 0.009f), Ink);
            m.Lens(knob + V(0, 0.114f, -0.028f), -Z, 0.021f, i == 0 ? GreenBulb : WarningBulb, 12);
        }
        Notice(m, worktop - Z * 0.542f, -Z, 0.70f, 0.123f, 9, 0.36f);
        // The wet cable exits behind the frame to port. It never crosses the player path.
        var guide = feet + V(-1.22f, 1.38f, 0.41f);
        var arm = feet + V(-3.92f, 1.66f, 0.46f);
        m.Bar(guide, arm, 0.066f, DarkCopper, 8);
        m.Bar(guide - U * 0.59f, arm + X * 0.36f, 0.035f, Brass, 7);
        m.Bar(arm - Z * 0.080f, arm + Z * 0.07f, 0.173f, IndigoIron, 15);
        m.Lens(arm - Z * 0.082f, -Z, 0.164f, RescueBand, 18);
        m.Lens(arm - Z * 0.092f, -Z, 0.072f, Ink, 18);
        var endPoint = arm - X * 0.17f;
        m.Bar(endPoint, endPoint - U * 13, 0.018f, Ink, 7);
        m.Bar(arm + U * 0.17f, guide + U * 0.18f, 0.018f, Ink, 7);
    }
}
