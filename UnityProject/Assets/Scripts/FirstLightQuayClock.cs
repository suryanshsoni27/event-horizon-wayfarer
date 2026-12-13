using UnityEngine;

public sealed partial class FirstLightQuay
{
    readonly Transform[] tideHands = new Transform[2];
    Transform cupRotor;
    static readonly Vector3[] dialDirections = { Vector3.left, Vector3.forward };

    void BuildTideClock(Front f)
    {
        var works = new RoverMesh();
        Foundation(works, f, 8.5f, 7.9f);
        var center = f.At(-.15f, .055f, -4.0f);
        // An octagonal brick pump tower carries a copper observation gallery, two tide dials,
        // a hipped signal lamp and a working cup anemometer.
        works.Turned(
            center,
            new[]
            {
                new Vector2(3.86f, 0),
                new Vector2(3.86f, .69f),
                new Vector2(3.47f, .96f),
                new Vector2(3.41f, 4.12f),
            },
            8,
            HarbourStone
        );
        works.Turned(
            center,
            new[]
            {
                new Vector2(3.41f, 4.03f),
                new Vector2(3.36f, 4.39f),
                new Vector2(2.61f, 4.92f),
                new Vector2(2.59f, 10.24f),
                new Vector2(2.81f, 10.45f),
                new Vector2(2.89f, 10.69f),
            },
            8,
            PortBrick
        );
        works.Turned(
            center,
            new[]
            {
                new Vector2(2.88f, 10.6f),
                new Vector2(2.97f, 10.85f),
                new Vector2(2.95f, 11.03f),
                new Vector2(2.39f, 11.24f),
                new Vector2(2.39f, 14.85f),
                new Vector2(2.76f, 15.00f),
                new Vector2(2.82f, 15.17f),
            },
            8,
            Patina
        );
        works.Turned(
            center,
            new[]
            {
                new Vector2(2.87f, 15.13f),
                new Vector2(2.53f, 15.45f),
                new Vector2(1.55f, 16.05f),
                new Vector2(.93f, 17.19f),
                new Vector2(.77f, 17.36f),
            },
            8,
            DarkCopper
        );
        works.Turned(
            center,
            new[]
            {
                new Vector2(.78f, 17.30f),
                new Vector2(.63f, 17.49f),
                new Vector2(.61f, 18.32f),
                new Vector2(.79f, 18.39f),
            },
            8,
            LampGlass
        );
        works.Turned(
            center,
            new[]
            {
                new Vector2(.86f, 18.34f),
                new Vector2(.72f, 18.52f),
                new Vector2(.029f, 19.35f),
            },
            8,
            Patina
        );
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4;
            var outwards = V(Mathf.Sin(a), 0, Mathf.Cos(a));
            var across = Vector3.Cross(U, outwards);
            works.Bar(
                center + outwards * 3.12f + U * .50f,
                center + outwards * 3.07f + U * 4.14f,
                .18f,
                OldLime,
                7
            );
            works.Bar(
                center + outwards * 2.54f + U * 5.10f,
                center + outwards * 2.49f + U * 10.08f,
                .105f,
                OldLime,
                7
            );
            var lamp = center + outwards * .61f;
            works.Bar(lamp + U * 17.43f, lamp + U * 18.35f, .041f, PaintedIron, 7);
            var glass = center + outwards * 2.54f + U * 8.0f;
            works.Face(
                glass - across * .20f - U,
                glass + across * .20f - U,
                glass + across * .20f + U,
                glass - across * .20f + U,
                outwards,
                HarborGlass
            );
        }
        for (int d = 0; d < dialDirections.Length; d++)
        {
            var facing = dialDirections[d];
            var dial = center + facing * 2.32f + U * 12.93f;
            var front = new Front(dial, facing);
            works.Lens(dial + facing * .07f, facing, 1.53f, DarkCopper, 60);
            works.Lens(dial + facing * .115f, facing, 1.41f, OldLime, 60);
            works.Lens(dial + facing * .13f, facing, 1.29f, CreamCanvas, 60);
            for (int j = 0; j < 60; j++)
            {
                float a = j * 2 * Mathf.PI / 60;
                Vector3 rad = front.across * Mathf.Sin(a) + U * Mathf.Cos(a);
                var face = dial + facing * .17f;
                works.Bar(
                    face + rad * (j % 5 == 0 ? 1.013f : 1.18f),
                    face + rad * 1.25f,
                    j % 5 == 0 ? .032f : .014f,
                    j % 5 == 0 ? PaintedIron : DarkCopper,
                    6
                );
            }
            works.Lens(dial + facing * .19f, facing, .13f, Coral, 16);
            var hand = new RoverMesh();
            hand.Face(
                V(-.095f, -.24f, .010f),
                V(.095f, -.24f, .010f),
                V(.057f, .76f, .010f),
                V(.006f, 1.05f, .010f),
                Z,
                PaintedIron
            );
            hand.Face(
                V(-.095f, -.24f, .010f),
                V(-.019f, .87f, .010f),
                V(.006f, 1.05f, .010f),
                V(.067f, -.16f, .010f),
                Z,
                PaintedIron
            );
            hand.Bar(V(0, -.39f, .046f), V(0, .25f, .046f), .031f, Coral, 7);
            tideHands[d] = Render(hand, Root, "Tideworks / moving harbour dial", tradeMaterial);
            tideHands[d].localPosition = dial + facing * .23f;
        }
        var rotor = new RoverMesh();
        for (int j = 0; j < 3; j++)
        {
            float a = j * Mathf.PI * 2 / 3;
            var radial = V(Mathf.Cos(a), 0, Mathf.Sin(a));
            rotor.Bar(Vector3.zero, radial * .82f, .030f, Brass, 8);
            rotor.Oval(radial * .85f, V(.29f, .22f, .29f), DarkCopper);
        }
        works.Bar(center + U * 18.70f, center + U * 20.23f, .039f, Brass, 8);
        cupRotor = Render(rotor, Root, "Tideworks / cup anemometer", tradeMaterial);
        cupRotor.localPosition = center + U * 20.10f;
        var door = new Front(center + f.face * 3.69f, f.face);
        door.Box(works, 0, 1.31f, 0, 2.21f, 2.61f, .22f, DarkCopper);
        door.Box(works, 0, 1.32f, .13f, 1.93f, 2.34f, .09f, Weatherboard);
        Arch(works, door, 0, 2.23f, 1.05f, 3.48f, .009f, HarbourStone);
        PortSign(works, door, 0, 3.76f, .09f, 3.20f, .58f, 6);
        Block(center + U * 6.7f, V(5.95f, 13.4f, 5.95f));
        Render(
            works,
            Root,
            "East Tideworks / working tidal clock and octagonal pumping station",
            tradeMaterial
        );
    }

    void AnimateTradeQuarter(float time, float weather)
    {
        if (dockTackle)
        {
            dockTackle.localRotation = Quaternion.AngleAxis(
                .48f * Mathf.Sin(time * .52f),
                derrickAxis
            );
            dockTackle.localPosition = tackleHinge + U * (.075f * (Mathf.Sin(time * .21f) - 1));
        }
        for (int j = 0; j < tideHands.Length; j++)
            if (tideHands[j])
                tideHands[j].localRotation =
                    Quaternion.LookRotation(dialDirections[j])
                    * Quaternion.AngleAxis(-53 - time * .030f, Z);
        if (cupRotor)
            cupRotor.localRotation = Quaternion.AngleAxis(time * (16 + weather * 13), U);
    }

    void BuildSlipWorks(Front f)
    {
        const float w = 21.2f,
            depth = 8.3f,
            h = 4.73f;
        var hall = new RoverMesh();
        Foundation(hall, f, w, depth);
        f.Box(hall, 0, h * .5f, -depth + .15f, w, h, .30f, OchreBrick);
        FrontBounds(f, 0, h * .5f, -depth + .15f, w, h, .30f);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(hall, side * (w * .5f - .14f), h * .5f, -depth * .5f, .28f, h, depth, OchreBrick);
            FrontBounds(f, side * (w * .5f - .14f), h * .5f, -depth * .5f, .30f, h, depth);
        }
        float spacing = w / 3;
        for (int j = 0; j < 3; j++)
        {
            float x = -w * .5f + j * spacing;
            var p = f.At(x, h, .27f);
            var q = f.At(x + spacing - .60f, h + 2.22f, .27f);
            hall.Face(p, q, q - f.face * (depth + .52f), p - f.face * (depth + .52f), U, Patina);
            hall.Face(
                p,
                q,
                f.At(x + spacing - .60f, h, .27f),
                f.At(x + spacing * .4f, h, .27f),
                f.face,
                PortBrick
            );
            var high = q;
            var low = f.At(x + spacing - .60f, h - .005f, .27f);
            hall.Face(
                high,
                low,
                low - f.face * (depth + .52f),
                high - f.face * (depth + .52f),
                f.across,
                HarborGlass
            );
            f.Box(
                hall,
                x + spacing - .30f,
                h - .04f,
                -depth * .5f,
                .6f,
                .20f,
                depth + .5f,
                PaintedIron
            );
            for (int s = 0; s < 8; s++)
            {
                float z = -depth + .27f + s * (depth / 7f);
                f.Box(hall, x + spacing - .60f, h + 1.1f, z, .05f, 2.24f, .075f, Weatherboard);
                f.Beam(
                    hall,
                    f.At(x, h + .024f, z),
                    f.At(x + spacing - .6f, h + 2.25f, z),
                    .047f,
                    .056f,
                    DarkCopper
                );
            }
            f.Box(hall, x + .10f, 2.3f, 0, .50f, 4.6f, .65f, HarbourStone);
            FrontBounds(f, x + .10f, 2.3f, 0, .50f, 4.6f, .65f);
            var at = x + spacing * .53f;
            f.Box(hall, at, 3.86f, -.03f, spacing - .41f, 1.35f, .33f, PortBrick);
            f.Box(hall, at, 3.32f, .11f, spacing - .35f, .20f, .40f, DarkCopper);
            if (j != 1)
            {
                f.Box(
                    hall,
                    at,
                    1.52f,
                    -.41f,
                    spacing - .58f,
                    3.07f,
                    .13f,
                    j == 0 ? Weatherboard : PaintedIron
                );
                for (int k = 0; k < 10; k++)
                    f.Box(
                        hall,
                        at + (k - 4.5f) * (spacing - .63f) / 10,
                        1.4f,
                        -.32f,
                        .029f,
                        2.78f,
                        .052f,
                        DarkCopper
                    );
                FrontBounds(f, at, 1.52f, -.41f, spacing - .58f, 3.07f, .13f);
            }
            else
            {
                // The middle door is rolled up and its floor, workpit and far wall are visible.
                f.Box(hall, at, 1.01f, -depth + 1.17f, spacing - 1.0f, .19f, 1.45f, Walnut);
                f.Box(hall, at, 1.87f, -depth + .35f, spacing - 1.08f, 1.39f, .14f, PaintedIron);
                for (int k = 0; k < 6; k++)
                {
                    float tx = at - 2.1f + k * .82f;
                    hall.Bar(
                        f.At(tx, 1.44f, -depth + .47f),
                        f.At(tx + .06f, 2.08f, -depth + .47f),
                        .045f,
                        Chrome,
                        7
                    );
                    hall.Lens(f.At(tx, 2.05f, -depth + .53f), f.face, .097f, Brass, 11);
                }
                for (int k = 0; k < 3; k++)
                {
                    var hub = f.At(at + (k - 1) * 1.6f, 1.29f, -4.2f);
                    hall.Oval(hub, V(1.19f, .61f, .79f), Patina);
                    hall.Bar(hub - U * .63f, hub - U * .14f, .11f, PaintedIron, 7);
                    hall.Bar(hub + f.across * .41f, hub + f.across * .72f, .103f, Chrome, 7);
                }
                FrontBounds(f, at, 1.19f, -4.20f, spacing - 1.45f, 2.38f, 1.06f);
            }
        }
        SlipTools(hall, f, w, depth);
        PortSign(hall, f, 0, 4.25f, .39f, 4.81f, 1.05f, 7);
        Render(
            hall,
            Root,
            "Slip Four / north-light repair shed and open machine bench",
            tradeMaterial
        );
    }
}
