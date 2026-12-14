using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    static readonly F SmokedAsh = Coat(89, 53, 39, .04f, .44f, 1),
        OldTeak = Coat(157, 95, 56, .04f, .39f, 1),
        BlueStone = Coat(38, 77, 79, .025f, .32f, 4),
        Frosted = Coat(247, 207, 142, .06f, .4f, 0, 1.45f),
        AgedGold = Coat(185, 120, 57, .77f, .56f),
        Salt = Coat(234, 218, 181, .05f, .48f, 4);
    Transform orbitLight;
    Transform liftIndicator;

    // Paired arcs run through the coves, pendant and inlay. One moulding has a milled
    // inner wall, two chamfers and a polished underside, with smooth radial normals.
    static void Moulding(
        RoverMesh m,
        Vector3 center,
        float rx,
        float rz,
        float width,
        float height,
        F finish,
        Quaternion turn = default
    )
    {
        if (turn == default)
            turn = Quaternion.identity;
        int segments = rx > 1.6f ? 80 : 48;
        Vector3 Radial(float angle) =>
            turn * V(Mathf.Cos(angle) / rx, 0, Mathf.Sin(angle) / rz).normalized;
        Vector3 At(float angle, float t, float h) =>
            center
            + turn * V(rx * Mathf.Cos(angle), height * h, rz * Mathf.Sin(angle))
            + Radial(angle) * (t * width);
        for (int i = 0; i < segments; i++)
        {
            float a = Mathf.PI * 2 * i / segments,
                b = Mathf.PI * 2 * (i + 1) / segments;
            void Segment(float t0, float y0, float t1, float y1)
            {
                var va = (
                    (y1 - y0) * height * Radial(a) - (t1 - t0) * width * (turn * U)
                ).normalized;
                var vb = (
                    (y1 - y0) * height * Radial(b) - (t1 - t0) * width * (turn * U)
                ).normalized;
                m.SmoothFace(
                    At(a, t0, y0),
                    At(b, t0, y0),
                    At(b, t1, y1),
                    At(a, t1, y1),
                    va,
                    vb,
                    vb,
                    va,
                    finish
                );
            }
            Segment(0, 1, 0, .12f);
            Segment(0, .12f, .10f, 0);
            Segment(.10f, 0, .90f, 0);
            Segment(.90f, 0, 1, .12f);
            Segment(1, .12f, 1, 1);
            Segment(1, 1, 0, 1);
        }
    }

    // Fixed-size furniture batches clip independently of the outside shell.
    void BuildResidence(RoverMesh m, RoverMesh joinery)
    {
        var axis = Room(-1.69f, 3.46f, 1.40f);
        m.Box(Room(-.47f, 3.56f, -.01f), V(11.91f, .11f, 11.04f), SmokedAsh);
        for (int i = 0; i < 48; i++)
        {
            float x = -6.28f + i * .247f;
            m.Box(Room(x, 3.483f, -.02f), V(.225f, .075f, 11.0f), i % 6 == 3 ? OldTeak : Walnut);
        }
        Moulding(m, axis - U * .13f, 2.48f, 2.26f, .15f, .15f, SmokedAsh);
        Moulding(m, axis - U * .135f, 2.395f, 2.175f, .084f, .072f, Frosted);
        Moulding(m, axis - U * .157f, 2.346f, 2.126f, .048f, .144f, AgedGold);
        Moulding(m, axis - U * .062f, 1.91f, 1.71f, .026f, .072f, Brass);
        for (int j = 0; j < 3; j++)
        {
            float a = j * Mathf.PI * 2 / 3;
            var p = axis + V(.91f * Mathf.Cos(a), 0, .91f * Mathf.Sin(a));
            m.Bar(p, p - U * .622f, .008f, Iron, 7);
            Shaft(m, p - U * .08f, p + U * .03f, .038f, Brass, 12);
        }
        // A shipwright's gyroscope is suspended over the flatweave. The lit ring stays
        // fixed while its inner armature follows a slow clock mounted in the spindle.
        var center = axis - U * .66f;
        Moulding(m, center, .857f, .857f, .116f, .069f, AgedGold);
        Moulding(m, center - U * .028f, .879f, .879f, .072f, .031f, Frosted);
        Moulding(m, center + U * .008f, .814f, .814f, .033f, .047f, Iron);
        Shaft(m, axis - U * .60f, axis, .012f, Iron, 8);
        Shaft(m, axis - U * .745f, axis - U * .555f, .045f, Brass, 16);
        var turn = new RoverMesh();
        Moulding(turn, Vector3.zero, .59f, .59f, .027f, .035f, Brass, Quaternion.Euler(21, 0, 0));
        Moulding(
            turn,
            Vector3.zero,
            .38f,
            .38f,
            .016f,
            .027f,
            Frosted,
            Quaternion.Euler(-39, 0, 0)
        );
        turn.Bar(-X * .605f, X * .605f, .013f, AgedGold, 7);
        turn.Oval(Vector3.zero, V(.22f, .22f, .22f), Frosted);
        turn.Oval(X * .60f, V(.113f, .113f, .113f), Celadon);
        turn.Oval(-X * .38f, V(.077f, .077f, .077f), Coral);
        orbitLight = Render(turn, Root, "Saltglass / suspended tidal gyroscope");
        orbitLight.localPosition = center;
        Lamp(center - U * .22f, new Color(1, .72f, .44f), 4.85f, 2.05f);

        for (int k = -1; k <= 1; k += 2)
        {
            float x = k < 0 ? -6.215f : 5.292f;
            // Crown and concealed channel above the tall sidewalls.
            m.Box(Room(x, 3.325f, 0), V(.33f, .347f, 10.95f), SmokedAsh);
            m.Box(Room(x - k * .172f, 3.275f, 0), V(.038f, .062f, 10.95f), Frosted);
            m.Box(Room(x - k * .176f, 3.175f, 0), V(.043f, .055f, 10.95f), Brass);
            for (int j = 0; j < 6; j++)
            {
                float z = -4.66f + j * 1.836f;
                m.Box(Room(x, 3.143f, z), V(.19f, .019f, .19f), Ink);
                m.Lens(Room(x, 3.124f, z), -U, .076f, Frosted, 18);
            }
        }
        // Floor ventilation at the panoramic wall, clear of the moving track.
        for (int side = -1; side <= 1; side += 2)
        {
            var p = Room(DoorCentre + side * 3.47f, .009f, 4.85f);
            m.Box(p, V(4.25f, .008f, .137f), Iron);
            for (int j = 0; j < 4; j++)
                m.Box(p + V(0, .008f, -.05f + j * .033f), V(4.19f, .011f, .009f), Brass);
            for (int j = 0; j < 10; j++)
                m.Box(p + V(-2.076f + .46f * j, .011f, 0), V(.02f, .012f, .147f), Brass);
        }
        m.Box(Room(-.39f, 3.258f, 5.207f), V(11.94f, .473f, .107f), BlueStone);
        m.Box(Room(-.39f, 3.028f, 5.139f), V(11.94f, .042f, .021f), Brass);
        m.Box(Room(-.39f, 3.437f, 5.143f), V(11.91f, .042f, .022f), Frosted);
        for (int j = 0; j < 5; j++)
        {
            float x = -5.054f + j * 2.33f;
            m.Box(Room(x, 3.24f, 5.145f), V(2.01f, .19f, .027f), Ink);
            for (int z = 0; z < 4; z++)
                m.Box(Room(x, 3.18f + z * .045f, 5.124f), V(1.96f, .012f, .026f), Brass);
        }
        ReadingWall(m, joinery);
        Breakfast(m, joinery);
        Instrument(joinery);
    }

    Material saltglassPaper;
    RoverMesh suiteLabels;

    void PrintHouseArt(RoverMesh m, string name)
    {
        if (!saltglassPaper)
        {
            saltglassPaper = Own(new Material(building));
            saltglassPaper.name = "Daybreak / commissioned enamel and paper";
            saltglassPaper.SetTexture(
                "_Prints",
                Resources.Load<Texture2D>("FirstLight/SaltglassPaper")
            );
        }
        Render(m, Root, name, saltglassPaper);
    }

    static void EnamelPlate(
        RoverMesh m,
        RoverMesh paper,
        Vector3 center,
        Vector3 face,
        float w,
        int tile,
        float emissive = 0
    )
    {
        var q = Quaternion.LookRotation(face, U);
        float hw = w * .50f;
        float rim = Mathf.Clamp(w * .022f, .006f, .027f);
        m.Box(center - face * (rim * .51f), V(w + rim * 2, hw + rim * 2, rim), AgedGold, q);
        paper.Mark(
            center + face * .001f,
            (q * X) * hw,
            U * hw * .5f,
            tile % 4,
            tile / 4,
            Coat(255, 255, 255, .02f, .36f, 5, emissive)
        );
    }

    void ReadingWall(RoverMesh m, RoverMesh details)
    {
        suiteLabels = new RoverMesh();
        // Ochre-tinted ribs follow the returns of recessed green plaster niches.
        for (int k = 0; k < 2; k++)
        {
            float x = k == 0 ? 5.422f : -6.344f;
            float z = k == 0 ? 1.87f : -.70f;
            var n = k == 0 ? -X : X;
            var wall = new Front(Room(x, 0, z), n);
            wall.Box(m, 0, 1.56f, 0, 3.46f, 3.11f, .025f, BlueStone);
            foreach (int side in new[] { -1, 1 })
            {
                wall.Box(m, 1.72f * side, 1.57f, .09f, .062f, 3.13f, .224f, AgedGold);
                wall.Box(m, 1.67f * side, 1.57f, .053f, .017f, 3.08f, .10f, Frosted);
                float length = k == 0 ? 1.31f : 1.08f;
                int count = k == 0 ? 12 : 9;
                wall.Box(
                    m,
                    (1.75f + .5f * length) * side,
                    1.57f,
                    .035f,
                    length,
                    3.1f,
                    .060f,
                    SmokedAsh
                );
                for (int j = 0; j < count; j++)
                    wall.Box(
                        m,
                        (1.80f + (length - .08f) * j / (count - 1)) * side,
                        1.57f,
                        .072f,
                        .054f,
                        3.10f,
                        .088f,
                        j % 5 == 1 ? OldTeak : Walnut
                    );
            }
            for (int j = 0; j < 4; j++)
                wall.Box(m, 0, .154f + j * .019f, .031f, 3.38f, .008f, .017f, j == 3 ? Brass : Ink);
        }
        // An alcove for the coast pilot’s brass instrument, photo books and a gauge.
        var at = Room(-6.09f, 0, 2.65f);
        details.Box(at + U * 1.5f, V(.15f, 3.04f, 2.68f), SmokedAsh);
        for (int side = -1; side <= 1; side += 2)
            details.Box(at + V(.15f, 1.54f, side * 1.28f), V(.45f, 3.09f, .063f), Walnut);
        for (int i = 0; i < 4; i++)
        {
            var level = at + V(.14f, .60f + i * .70f, 0);
            details.Box(level, V(.46f, .053f, 2.55f), OldTeak);
            details.Box(level + V(.205f, -.035f, 0), V(.014f, .015f, 2.37f), Frosted);
            details.Box(level + V(.23f, .008f, 0), V(.014f, .015f, 2.52f), Brass);
            if (i >= 3)
                continue;
            for (int j = 0; j < 8; j++)
            {
                float h = .24f + .126f * (.5f + .5f * Mathf.Cos(i * 42 + j * 2.1f));
                Vector3 p = level + V(.203f, .027f + h * .5f, (i == 1 ? .86f : -1.16f) + j * .043f);
                details.Box(
                    p,
                    V(.254f, h, .039f),
                    j % 3 == 0 ? Clay
                        : j % 2 == 0 ? Storm
                        : Canvas
                );
                details.Box(p + V(.128f, h * .26f, 0), V(.003f, .015f, .036f), Brass);
            }
            var card = level + V(.17f, .206f, -.20f + i * .10f);
            EnamelPlate(details, suiteLabels, card, X, .632f, 8 + i);
            Vessel(
                details,
                level + V(.15f, .027f, i == 1 ? -.88f : .87f),
                .128f,
                i == 2 ? .28f : .40f,
                i == 0 ? Celadon : Stone,
                .54f
            );
        }
        Block(at + V(.13f, 1.52f, 0), V(.49f, 3.1f, 2.67f));
        // A real reading lamp bulb and shade neck, the records below sit on felt glides.
        var neck = Room(5.02f, 1.126f, .36f);
        details.Oval(neck + U * .07f, V(.116f, .143f, .116f), Frosted);
        details.Bar(neck + U * .081f, neck + U * .107f, .20f, Brass, 24);
        Lamp(neck - X * .23f, new Color(1, .68f, .38f), 2.54f, .88f);

        var panel = Room(5.22f, 2.36f, -1.39f);
        EnamelPlate(details, suiteLabels, panel, -X, .44f, 12, .14f);
        details.Box(panel + X * .133f, V(.21f, .29f, .56f), Ink);

        // Recessed wardrobe panels pick up the folding latches along the lift wall.
        for (int i = 0; i < 3; i++)
        {
            var door = Room(5.35f, .10f, -5.04f + i * .59f);
            details.Box(door + U * 1.41f, V(.165f, 2.82f, .573f), i == 2 ? BlueStone : Walnut);
            details.Box(door + V(-.094f, 1.41f, -.264f), V(.034f, 2.80f, .016f), AgedGold);
            details.Bar(
                door + V(-.134f, .71f, .17f),
                door + V(-.134f, 1.25f, .17f),
                .014f,
                Brass,
                8
            );
            for (int k = 0; k < 2; k++)
                details.Bar(
                    door + V(-.136f, .71f + k * .54f, .17f),
                    door + V(-.073f, .71f + k * .54f, .17f),
                    .013f,
                    Brass
                );
        }
    }

    void Breakfast(RoverMesh m, RoverMesh details)
    {
        var galley = Room(-1.45f, 0, -5.08f);
        Solid(m, galley + U * .46f, V(2.81f, .9f, .64f), SmokedAsh);
        Cushion(m, galley + U * .922f, V(2.89f, .081f, .73f), .039f, Salt);
        m.Box(galley + V(0, 1.38f, -.296f), V(2.81f, .87f, .042f), BlueStone);
        m.Box(galley + V(0, 2.167f, -.147f), V(2.81f, .7f, .354f), Ink);
        m.Box(galley + V(0, 1.807f, .005f), V(2.62f, .014f, .054f), Warm);
        for (int j = 0; j < 4; j++)
        {
            float x = -1.036f + j * .69f;
            m.Box(galley + V(x, .491f, .338f), V(.677f, .729f, .034f), Walnut);
            m.Box(
                galley + V(x, 2.165f, .062f),
                V(.678f, .677f, .079f),
                j % 2 == 0 ? Storm : Celadon
            );
            m.Box(galley + V(x, 1.866f, .111f), V(.32f, .026f, .041f), Brass);
            m.Box(galley + V(x, .773f, .367f), V(.33f, .028f, .036f), Brass);
        }
        var tap = galley + V(-.36f, .962f, -.21f);
        Cushion(details, tap + Z * .232f, V(.57f, .026f, .368f), .089f, Iron);
        Cushion(details, tap + U * .016f + Z * .232f, V(.545f, .018f, .34f), .082f, Ink);
        details.Bar(tap, tap + U * .30f, .017f, Brass, 10);
        details.Bar(tap + U * .30f, tap + U * .30f + Z * .176f, .016f, Brass, 10);
        Shaft(details, tap + U * .306f + Z * .176f, tap + U * .252f + Z * .176f, .023f, Chrome);
        var meal = galley + V(.83f, .968f, .02f);
        Vessel(details, meal, .196f, .13f, OldTeak, 1);
        for (int j = 0; j < 4; j++)
            details.Oval(
                meal + V(.076f * Mathf.Sin(j * 2f), .143f + j * .008f, .076f * Mathf.Cos(j * 2f)),
                V(.127f, .107f, .127f),
                j == 0 ? Celadon : Coral
            );
        Mug(details, galley + V(1.18f, .964f, .13f), Cloth);
        for (int j = 0; j < 3; j++)
            Vessel(
                details,
                galley + V(-1.23f + j * .165f, .965f, -.08f),
                .07f,
                .18f + .059f * j,
                j == 1 ? Canvas : Enamel,
                .46f
            );

        var p = Room(2.81f, .944f, -3.50f);
        EnamelPlate(details, suiteLabels, p + U * .126f, Z, .404f, 15, .68f);
        details.Box(p + V(0, .126f, -.033f), V(.438f, .235f, .041f), Iron);
        details.Box(p + V(0, -.01f, -.02f), V(.47f, .022f, .134f), Ink);
        var cable = p + V(.23f, .036f, 0);
        for (int i = 0; i < 11; i++)
        {
            float t = (i + 1) / 11f;
            var dest =
                p
                + V(
                    .23f + t * .27f,
                    .008f - .017f * Mathf.Sin(t * 2.04f),
                    .05f * t + .028f * Mathf.Sin(7 * t)
                );
            details.Bar(cable, dest, .005f, Iron, 5);
            cable = dest;
        }
        PrintHouseArt(suiteLabels, "Saltglass / galley, tide charts and keepsakes");
        suiteLabels = null;
    }

    void Instrument(RoverMesh m)
    {
        // Brass drift scope pointed away from the suite into the harbor.
        var p = Room(1.95f, 0, 4.15f);
        for (int j = 0; j < 3; j++)
        {
            float a = (j + .12f) * Mathf.PI * 2 / 3;
            var tip = p + V(.454f * Mathf.Cos(a), .027f, .454f * Mathf.Sin(a));
            var mount = p + U * 1.135f;
            Shaft(m, tip, Vector3.Lerp(tip, mount, .73f), .028f, Walnut, 9);
            Shaft(m, Vector3.Lerp(tip, mount, .73f), mount, .019f, Brass, 9);
            Shaft(m, tip, Vector3.Lerp(tip, mount, .073f), .033f, Iron, 9);
            m.Bar(Vector3.Lerp(tip, mount, .36f), p + U * .441f, .012f, Iron, 7);
        }
        Shaft(m, p + U * 1.073f, p + U * 1.442f, .053f, AgedGold, 14);
        var pivot = p + U * 1.425f;
        var dir = V(-.29f, .16f, .95f).normalized;
        Shaft(m, pivot - dir * .42f, pivot + dir * .54f, .093f, SmokedAsh, 26);
        Shaft(m, pivot - dir * .57f, pivot - dir * .39f, .054f, Brass, 18);
        for (int j = 0; j < 4; j++)
        {
            var pt = pivot + dir * (-.42f + j * .30f);
            Shaft(m, pt, pt + dir * .056f, .104f, j == 2 ? Chrome : AgedGold, 26);
        }
        Shaft(m, pivot - dir * .62f, pivot - dir * .572f, .066f, Ink, 18);
        m.Lens(pivot - dir * .622f, -dir, .046f, BlueStone, 18);
        m.Lens(pivot + dir * .544f, dir, .079f, Aqua, 22);
        Block(p + U * .82f, V(.74f, 1.73f, .84f));
    }
}
