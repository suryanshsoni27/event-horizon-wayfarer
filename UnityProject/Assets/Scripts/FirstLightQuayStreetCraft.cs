using UnityEngine;

public sealed partial class FirstLightQuay
{
    void TradeRoof(RoverMesh m, Front f, float w, float d, float roof, int shop)
    {
        if (shop == 4)
        {
            // A limewashed ghost sign and a lead-clad dormered mansard distinguish the chandler on the corner.
            var flank = new Front(f.At(w * .5f + .044f, 0, -d * .51f), f.across);
            m.Mark(
                flank.At(0, 3.92f, .019f),
                flank.across * d * .405f,
                U * 1.63f,
                3,
                3,
                Coat(255, 255, 255, 0, .24f, 11)
            );
            float peak = roof + 1.83f;
            var nearBase = f.At(-w * .5f - .21f, roof + .05f, .29f);
            var nearTop = f.At(-w * .5f + .77f, peak, -.70f);
            var farBase = f.At(-w * .5f - .21f, roof + .05f, -d - .29f);
            var farTop = f.At(-w * .5f + .77f, peak, -d + .70f);
            var opposite = f.across * (w - 1.54f);
            m.Face(
                nearBase,
                nearBase + f.across * (w + .42f),
                nearTop + opposite,
                nearTop,
                U + f.face,
                Patina
            );
            m.Face(
                farBase,
                farTop,
                farTop + opposite,
                farBase + f.across * (w + .42f),
                U - f.face,
                DarkCopper
            );
            m.Face(nearBase, nearTop, farTop, farBase, -f.across, DarkCopper);
            m.Face(
                nearBase + f.across * (w + .42f),
                farBase + f.across * (w + .42f),
                farTop + opposite,
                nearTop + opposite,
                f.across,
                Patina
            );
            m.Face(nearTop, nearTop + opposite, farTop + opposite, farTop, U, DarkCopper);
            for (int j = 0; j < 17; j++)
            {
                float t = j / 16f;
                m.Bar(
                    nearBase + f.across * ((w + .42f) * t) + U * .012f,
                    nearTop + opposite * t + U * .012f,
                    .029f,
                    DarkCopper,
                    6
                );
            }
            for (int j = -1; j <= 1; j += 2)
            {
                float x = w * .245f * j;
                f.Box(m, x, roof + .76f, -.14f, 1.52f, 1.20f, 1.06f, OldLime);
                f.Box(m, x, roof + .70f, .42f, 1.16f, .89f, .11f, HarborGlass);
                f.Box(m, x, roof + .70f, .49f, .045f, .87f, .06f, Weatherboard);
                f.Box(m, x, roof + 1.37f, -.08f, 1.81f, .16f, 1.27f, Patina);
            }
            // A coiled natural-fibre hawser and a rack of coloured fenders identify the stock.
            var coil = f.At(w * .23f, .91f, -.13f);
            for (int k = 0; k < 68; k++)
            {
                float a = k * .29f,
                    b = (k + 1) * .29f;
                Vector3 Rope(float t) =>
                    coil
                    + f.across * (Mathf.Cos(t) * (.18f + .006f * t))
                    + f.face * (Mathf.Sin(t) * (.14f + .0035f * t))
                    + U * (.008f * t);
                m.Bar(Rope(a), Rope(b), .026f, Canvas, 6);
            }
            for (int k = 0; k < 5; k++)
            {
                var hook = f.At(-w * .27f + k * .35f, 2.38f, -.03f);
                m.Bar(hook, hook - U * (.27f + k % 3 * .10f), .017f, Brass, 6);
                m.Oval(
                    hook - U * (.52f + k % 3 * .10f),
                    V(.28f, .56f, .28f),
                    k % 2 == 0 ? Coral : OldLime
                );
            }
        }
        else if (shop == 3)
        {
            // The bow window has angled cheeks and a ribbed cap; each pane has an interior reveal.
            const float bottom = 4.04f,
                height = 1.86f;
            Vector2[] outline =
            {
                new Vector2(-1.40f, .02f),
                new Vector2(-1.38f, .58f),
                new Vector2(-.82f, 1.02f),
                new Vector2(.82f, 1.02f),
                new Vector2(1.38f, .58f),
                new Vector2(1.40f, .02f),
            };
            for (int j = 0; j < outline.Length - 1; j++)
            {
                var p = outline[j];
                var q = outline[j + 1];
                Vector3 A(Vector2 v, float y, float factor = 1) =>
                    f.At(v.x * factor, y, v.y * factor);
                var n = (f.across * (p.x + q.x) * .48f + f.face).normalized;
                m.Face(
                    A(p, bottom),
                    A(q, bottom),
                    A(q, bottom + height),
                    A(p, bottom + height),
                    n,
                    j == 2 ? LampGlass : HarborGlass
                );
                m.Face(
                    A(p, bottom - .22f, 1.08f),
                    A(q, bottom - .22f, 1.08f),
                    A(q, bottom + .07f),
                    A(p, bottom + .07f),
                    n,
                    DarkCopper
                );
                m.Face(
                    A(p, bottom + height - .07f),
                    A(q, bottom + height - .07f),
                    A(q, bottom + height + .15f, 1.10f),
                    A(p, bottom + height + .15f, 1.10f),
                    n,
                    DarkCopper
                );
                m.Face(
                    A(p, bottom + height + .15f, 1.1f),
                    A(q, bottom + height + .15f, 1.1f),
                    A(q, bottom + height + .77f, .5f),
                    A(p, bottom + height + .77f, .5f),
                    U + n * .5f,
                    Patina
                );
                m.Bar(A(p, bottom + .02f), A(p, bottom + height), .05f, Weatherboard, 7);
                m.Bar(
                    A(p, bottom + height * .63f, 1.035f),
                    A(q, bottom + height * .63f, 1.035f),
                    .036f,
                    Weatherboard,
                    7
                );
            }
            for (int j = -1; j <= 1; j += 2)
                f.Beam(
                    m,
                    f.At(j * .91f, bottom - .80f, .06f),
                    f.At(j * .94f, bottom - .22f, .92f),
                    .14f,
                    .20f,
                    DarkCopper
                );
            var h = f.At(-w * .32f, roof + .13f, -d * .55f);
            m.Turned(
                h,
                new[]
                {
                    new Vector2(.72f, 0),
                    new Vector2(.57f, .20f),
                    new Vector2(.54f, .78f),
                    new Vector2(.78f, .86f),
                    new Vector2(.83f, 1.02f),
                    new Vector2(.16f, 1.34f),
                },
                16,
                Patina
            );
        }
        else
        {
            var h = f.At(-w * .28f, roof + .12f, -d * .50f);
            m.Turned(
                h,
                new[]
                {
                    new Vector2(.42f, 0),
                    new Vector2(.38f, .23f),
                    new Vector2(.30f, 1.93f),
                    new Vector2(.49f, 2.04f),
                    new Vector2(.48f, 2.12f),
                    new Vector2(.057f, 2.43f),
                },
                12,
                DarkCopper
            );
        }
    }

    static void SlipTools(RoverMesh hall, Front front, float w, float depth)
    {
        var side = new Front(front.At(-w * .50f - .028f, 0, -depth * .53f), -front.across);
        for (int j = 0; j < 2; j++)
        {
            float x = -1.20f + j * 1.97f;
            var at = side.At(x, .09f, .58f);
            hall.Turned(
                at,
                new[]
                {
                    new Vector2(.48f, 0),
                    new Vector2(.56f, .21f),
                    new Vector2(.62f, .39f),
                    new Vector2(.62f, 1.99f),
                    new Vector2(.52f, 2.19f),
                    new Vector2(.23f, 2.31f),
                    new Vector2(.13f, 2.31f),
                },
                18,
                j == 0 ? Patina : DarkCopper
            );
            for (int k = 0; k < 3; k++)
                hall.Turned(
                    at + U * (.42f + k * .70f),
                    new[] { new Vector2(.633f, 0), new Vector2(.633f, .056f) },
                    18,
                    PaintedIron
                );
            var valve = side.At(x, 1.50f, 1.27f);
            hall.Bar(valve - side.face * .35f, valve, .083f, Brass, 10);
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI / 6,
                    b = (k + 1) * Mathf.PI / 6;
                Vector3 R(float t) =>
                    valve + (side.across * Mathf.Cos(t) + U * Mathf.Sin(t)) * .24f;
                hall.Bar(R(a), R(b), .031f, Coral, 7);
                if (k % 3 == 0)
                    hall.Bar(valve, R(a), .021f, Coral, 6);
            }
            var water = side.At(x, 2.39f, .58f);
            hall.Bar(water, water + U * .69f, .091f, Patina, 11);
            hall.Bar(water + U * .69f, water + U * .69f - side.face * .48f, .093f, Patina, 10);
        }
        PortSign(hall, side, 0, 3.70f, .03f, 2.43f, .70f, 6);
    }

    // A local courier's front-loader has thin spokes, an enclosed chain and a timber freight cradle.
    void CargoCycle(RoverMesh m, Front f)
    {
        Vector3 Hub(float z, float r) => f.At(0, r + .045f, z);
        void Wheel(float z, float radius)
        {
            var h = Hub(z, radius);
            for (int j = 0; j < 34; j++)
            {
                float a = j * Mathf.PI * 2 / 34,
                    b = (j + 1) * Mathf.PI * 2 / 34;
                Vector3 Ray(float t) => U * Mathf.Cos(t) + f.face * Mathf.Sin(t);
                m.Bar(h + Ray(a) * radius, h + Ray(b) * radius, .039f, Ink, 6);
                m.Bar(
                    h + Ray(a) * (radius - .044f),
                    h + Ray(b) * (radius - .044f),
                    .014f,
                    Chrome,
                    5
                );
                if (j % 2 == 0)
                    m.Bar(
                        h + f.across * (j % 4 == 0 ? .034f : -.034f),
                        h + Ray(a + .13f) * (radius - .048f),
                        .0055f,
                        Chrome,
                        4
                    );
            }
            m.Bar(h - f.across * .075f, h + f.across * .075f, .042f, DarkCopper, 8);
        }
        Wheel(-.73f, .363f);
        Wheel(.98f, .28f);
        var rear = Hub(-.73f, .363f);
        var head = f.At(0, .85f, .05f);
        var seat = f.At(0, .88f, -.56f);
        var drive = f.At(0, .32f, -.30f);
        var nose = Hub(.98f, .28f);
        m.Bar(rear, seat, .037f, Patina, 8);
        m.Bar(seat, drive, .040f, Patina, 8);
        m.Bar(head, drive, .045f, Patina, 8);
        m.Bar(seat, head, .035f, Patina, 8);
        m.Bar(drive, rear, .035f, Patina, 8);
        m.Bar(drive, nose, .043f, DarkCopper, 8);
        m.Bar(nose, f.At(0, .64f, .75f), .036f, Patina, 8);
        m.Bar(head, f.At(0, 1.06f, .13f), .032f, Chrome, 7);
        m.Bar(f.At(-.33f, 1.059f, .11f), f.At(.33f, 1.059f, .11f), .024f, PaintedIron, 8);
        m.Oval(seat + U * .075f, V(.22f, .078f, .33f), Walnut);
        f.Box(m, 0, .51f, .52f, .60f, .064f, .86f, Walnut);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int j = 0; j < 3; j++)
                f.Box(m, side * .29f, .567f + j * .071f, .52f, .030f, .055f, .82f, Weatherboard);
            m.Bar(
                f.At(side * .28f, .49f, .12f),
                f.At(side * .29f, .80f, .89f),
                .025f,
                DarkCopper,
                6
            );
        }
        m.Bar(drive, drive + f.across * .17f + U * .12f, .025f, Chrome, 7);
        m.Bar(drive, drive - f.across * .17f - U * .12f, .025f, Chrome, 7);
        f.Box(m, .20f, .44f, -.30f, .14f, .035f, .072f, Ink);
        m.Bar(drive - U * .02f, drive - f.across * .21f - U * .295f, .019f, Iron, 6);
        m.Lens(f.At(0, .64f, .94f), f.face, .055f, Warm, 10);
        FrontBounds(f, 0, .53f, .10f, .71f, 1.06f, 2.05f);
    }
}
