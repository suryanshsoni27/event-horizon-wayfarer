using UnityEngine;

public sealed partial class FirstLightQuay
{
    Transform dockTackle;
    Vector3 tackleHinge;
    Vector3 derrickAxis;

    void BuildDockyard()
    {
        var pier = new RoverMesh();
        var machinery = new RoverMesh();
        var f = RoadFront(38.8f, 137.0f, -Z, 21.1f, 12.2f);
        const float depth = 12.2f;
        Foundation(pier, f, 21.1f, depth);
        // A travelling portal crane on a pair of rails services the cold-store quay.
        // Its lattice and counter-jib form a legible depth cue beyond the cutter, clear of the berth.
        Vector3 center = f.At(0, .18f, -6.0f);
        var facing = (Z * .96f - X * .28f).normalized;
        var side = Vector3.Cross(U, facing);
        for (int edge = -1; edge <= 1; edge += 2)
        {
            var line = center + side * edge * 3.83f;
            pier.Bar(line - facing * 6.66f, line + facing * 6.78f, .099f, Iron, 9);
            for (int k = -3; k <= 3; k++)
                pier.Box(
                    line + facing * (k * 1.83f),
                    V(.76f, .095f, .28f),
                    Walnut,
                    Quaternion.LookRotation(facing)
                );
            for (int end = -1; end <= 1; end += 2)
            {
                var wheel = line + facing * (end * 3.8f) + U * .63f;
                machinery.Box(
                    wheel + U * .10f,
                    V(.61f, .64f, 1.67f),
                    PaintedIron,
                    Quaternion.LookRotation(facing)
                );
                for (int j = -1; j <= 1; j += 2)
                    machinery.Lens(
                        wheel + side * (edge * .34f) + facing * (j * .47f),
                        side * edge,
                        .33f,
                        DarkCopper,
                        14
                    );
                var foot = wheel + U * .35f;
                var top = center + side * edge * 2.01f + facing * (end * 1.68f) + U * 8.53f;
                f.Beam(machinery, foot, top, .38f, .46f, Patina);
                f.Beam(
                    machinery,
                    foot + side * (edge * .56f),
                    top + side * (edge * .35f),
                    .26f,
                    .29f,
                    Patina
                );
                f.Beam(
                    machinery,
                    foot + U * 1.39f,
                    center + side * edge * 2.05f - facing * (end * 1.10f) + U * 6.62f,
                    .16f,
                    .18f,
                    DarkCopper
                );
                Block(wheel + U * 2.10f, V(1.15f, 5.1f, 1.70f));
            }
        }
        machinery.Turned(
            center + U * 8.34f,
            new[]
            {
                new Vector2(2.85f, 0),
                new Vector2(3.39f, .29f),
                new Vector2(3.39f, .57f),
                new Vector2(2.50f, .78f),
            },
            20,
            Patina
        );
        var pivot = center + U * 9.41f;
        machinery.Box(
            pivot - facing * 1.39f + U * 1.12f,
            V(4.18f, 2.32f, 4.77f),
            Weatherboard,
            Quaternion.LookRotation(facing)
        );
        machinery.Box(
            pivot - facing * 1.39f + U * 2.37f,
            V(4.49f, .22f, 5.03f),
            DarkCopper,
            Quaternion.LookRotation(facing)
        );
        var cab = new Front(pivot + side * 2.20f + facing * .79f, side);
        cab.Box(machinery, 0, .83f, 0, 2.07f, 1.72f, 1.32f, OchreBrick);
        cab.Box(machinery, 0, 1.54f, .69f, 1.90f, .84f, .075f, HarborGlass);
        cab.Box(machinery, 0, 2.06f, .05f, 2.31f, .18f, 1.57f, Patina);
        cab.Box(machinery, 0, 1.57f, .75f, .08f, .86f, .07f, Brass);
        for (int j = 0; j < 6; j++)
        {
            var at = pivot - facing * (3.09f - j * .37f) - side * 2.12f;
            machinery.Box(
                at + U * 1.05f,
                V(.09f, 1.41f, .18f),
                DarkCopper,
                Quaternion.LookRotation(facing)
            );
        }
        var tail = pivot - facing * 5.1f + U * 2.10f;
        var mast = pivot - facing * .82f + U * 10.5f;
        var tip = pivot + facing * 15.31f + U * 11.05f;
        for (int flank = -1; flank <= 1; flank += 2)
        {
            var pinch = side * flank * .80f;
            f.Beam(machinery, pivot + pinch, mast + pinch * .58f, .20f, .21f, Patina);
            f.Beam(machinery, tail + pinch, mast + pinch * .58f, .14f, .16f, Patina);
            machinery.Bar(mast + pinch * .58f, tip + pinch * .37f, .042f, Iron, 8);
            for (int k = 0; k < 8; k++)
            {
                float a = k / 8f,
                    b = (k + 1) / 8f;
                Vector3 Low(float t) => Vector3.Lerp(pivot, tip, t) + pinch * (1 - t * .64f);
                Vector3 High(float t) => Low(t) + U * (1.67f * (1 - t * .88f));
                f.Beam(machinery, Low(a), Low(b), .16f, .15f, Patina);
                f.Beam(machinery, High(a), High(b), .14f, .14f, Patina);
                f.Beam(
                    machinery,
                    k % 2 == 0 ? Low(a) : High(a),
                    k % 2 == 0 ? High(b) : Low(b),
                    .098f,
                    .100f,
                    DarkCopper
                );
                if (flank == 1)
                    f.Beam(
                        machinery,
                        High(a),
                        High(a) - pinch * (2 - 1.28f * a),
                        .095f,
                        .095f,
                        Patina
                    );
            }
        }
        machinery.Box(
            tail - U * .17f,
            V(3.05f, 1.54f, 2.42f),
            HarbourStone,
            Quaternion.LookRotation(facing)
        );
        for (int j = 0; j < 18; j++)
        {
            var bar = center + side * 2.49f + facing * 2.65f + U * (.53f + j * .43f);
            machinery.Bar(bar - side * .25f, bar + side * .25f, .036f, DarkCopper, 7);
        }
        tackleHinge = tip;
        derrickAxis = side;
        for (int j = -1; j <= 1; j += 2)
            machinery.Lens(tip + side * (j * .28f), side * j, .48f, PaintedIron, 18);
        var hook = new RoverMesh();
        for (int j = -1; j <= 1; j += 2)
            hook.Bar(side * j * .19f - U * 7.5f, side * j * .19f, .022f, DarkCopper, 6);
        hook.Oval(-U * 7.58f, V(.73f, .66f, .39f), Coral);
        for (int j = 0; j < 12; j++)
        {
            float a = j * .375f - .20f,
                b = a + .375f;
            Vector3 H(float v) => -U * 8.03f + side * .27f * Mathf.Sin(v) + U * .27f * Mathf.Cos(v);
            hook.Bar(H(a), H(b), .069f, DarkCopper, 8);
        }
        dockTackle = Render(
            hook,
            Root,
            "Tideworks / reeved crane hook and floating block",
            tradeMaterial
        );
        dockTackle.localPosition = tackleHinge;
        var endHouse = new Front(f.At(6.72f, .12f, -10.59f), -Z);
        endHouse.Box(pier, 0, 1.82f, 0, 5.41f, 3.64f, 3.74f, PortBrick);
        endHouse.Box(pier, 0, 3.67f, 0, 5.72f, .21f, 4.10f, DarkCopper);
        Window(pier, endHouse, 0, 1.16f, 1.91f, 3.20f, 1.72f, 2);
        PortSign(pier, endHouse, 0, 3.31f, 2.02f, 3.71f, .53f, 14);
        Render(pier, Root, "Dry-berth / crane rails, quay and tally office", tradeMaterial);
        Render(
            machinery,
            Root,
            "East Tideworks / balanced lattice derrick and machinery house",
            tradeMaterial
        );
    }
}
