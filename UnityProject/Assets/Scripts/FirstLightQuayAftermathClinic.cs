using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    void BuildMutual()
    {
        firstAid = Node(aftermath, "Clinic / light circuit", Vector3.zero);
        mealService = Node(aftermath, "Clinic / cooker circuit", Vector3.zero);
        var fixedGear = new RoverMesh();
        var ready = new RoverMesh();
        var waiting = new RoverMesh();
        var intake = ReliefTable + V(0, 0.028f, 1.50f);
        ReliefTent(fixedGear, intake);
        var freezer = intake + X * 0.67f;
        Cushion(fixedGear, intake + U * 0.46f, V(4.71f, 0.86f, 1.00f), 0.14f, RescueTeal);
        Cushion(fixedGear, intake + U * 0.94f, V(4.83f, 0.104f, 1.10f), 0.12f, OldLime);
        Block(intake + U * 0.50f, V(4.83f, 1, 1.10f));
        for (int i = 0; i < 3; i++)
        {
            var panel = intake + V(-1.52f + 1.53f * i, 0.45f, -0.513f);
            fixedGear.Box(panel, V(1.38f, 0.72f, 0.036f), PaintedIron);
            fixedGear.Box(panel + U * 0.26f - Z * 0.038f, V(0.43f, 0.06f, 0.08f), Chrome);
            for (int s = 0; s < 4; s++)
                fixedGear.Box(
                    panel - U * (0.13f + s * 0.061f) - Z * 0.028f,
                    V(1.05f, 0.028f, 0.03f),
                    Ink
                );
        }
        Notice(fixedGear, intake + V(-1.54f, 0.45f, -0.551f), -Z, 1.06f, 0.49f, 2);
        // A dock waiting for the cell. On delivery the actual latches close and the fan starts.
        var cradle = freezer + U * 0.99f;
        Cushion(fixedGear, cradle + U * 0.036f, V(0.93f, 0.072f, 0.61f), 0.075f, IndigoIron);
        for (int j = -1; j <= 1; j += 2)
        {
            fixedGear.Bar(
                cradle + V(0.38f * j, 0.15f, -0.23f),
                cradle + V(0.38f * j, 0.15f, 0.25f),
                0.047f,
                RescueBand,
                10
            );
            fixedGear.Box(cradle + V(0.38f * j, 0.105f, 0), V(0.07f, 0.15f, 0.44f), Iron);
        }
        for (int j = 0; j < 7; j++)
            waiting.Box(cradle + V(-0.24f + 0.08f * j, 0.082f, 0), V(0.043f, 0.023f, 0.34f), Brass);
        var cell = new RoverMesh();
        LanternCargo.PowerCell(cell);
        var battery = Render(cell, firstAid, "Oran’s cell / live dock", building);
        battery.localPosition = cradle + U * 0.198f;
        battery.localRotation = Quaternion.Euler(0, 180, 0);
        var lightBus = new RoverMesh();
        var heater = new RoverMesh();
        for (int j = -1; j <= 1; j += 2)
        {
            var clamp = cradle + X * (j * 0.29f);
            lightBus.Box(clamp + U * 0.16f, V(0.08f, 0.24f, 0.201f), IndigoIron);
            lightBus.Box(clamp + U * 0.28f, V(0.089f, 0.051f, 0.183f), RescueBand);
            lightBus.Bar(clamp + U * 0.24f, clamp + U * 0.24f - X * (j * 0.076f), 0.022f, Brass, 9);
        }
        for (int k = 0; k < 3; k++)
        {
            var p = intake + V(-2.18f + k * 2.14f, 2.96f, -0.11f);
            fixedGear.Box(p, V(1.63f, 0.077f, 0.14f), IndigoIron);
            lightBus.Box(p - U * 0.047f, V(1.47f, 0.038f, 0.144f), Warm);
        }
        lightBus.Box(cradle + V(0, 0.13f, -0.304f), V(0.157f, 0.036f, 0.02f), GreenBulb);
        heater.Box(intake + V(-1.54f, 0.81f, -0.533f), V(0.72f, 0.067f, 0.043f), WarningBulb);
        Render(lightBus, firstAid, "Unit 7 / examination lamps and cell clamps", notices);
        Practical(
            firstAid,
            intake + V(0.05f, 2.29f, -0.02f),
            new Color(1, 0.74f, 0.47f),
            5.6f,
            3.2f
        );
        var display = intake + V(1.72f, 1.266f, -0.19f);
        fixedGear.Box(display + Z * 0.095f, V(0.90f, 0.496f, 0.18f), DarkCopper);
        fixedGear.Bar(display - U * 0.292f + Z * 0.095f, display + Z * 0.095f, 0.058f, Ink, 9);
        Notice(waiting, display, -Z, 0.849f, 0.42f, 3, 0.63f);
        Notice(ready, display, -Z, 0.849f, 0.42f, 4, 1.4f);
        // Wall-hung medicine cases, ready meals, water and signed intake slips.
        for (int j = 0; j < 2; j++)
        {
            var caseAt = intake + V(j == 0 ? -2.54f : 2.51f, 1.51f, 1.93f);
            Cushion(fixedGear, caseAt, V(1.48f, 1.04f, 0.31f), 0.095f, IndigoIron);
            fixedGear.Box(caseAt - Z * 0.17f, V(1.39f, 0.92f, 0.054f), OldLime);
            for (int k = 0; k < 3; k++)
            {
                var shelf = caseAt + V(0, -0.397f + k * 0.274f, -0.231f);
                fixedGear.Box(shelf, V(1.37f, 0.026f, 0.201f), Walnut);
                for (int vial = 0; vial < 5; vial++)
                {
                    var at = shelf + V(-0.54f + vial * 0.267f, 0.016f, -0.019f);
                    bool glass = (vial + j * 3 + k * 2) % 3 == 0;
                    if (glass)
                    {
                        Vessel(fixedGear, at, 0.057f, 0.17f, RescueTeal);
                        fixedGear.Bar(at + U * 0.164f, at + U * 0.193f, 0.044f, Brass, 8);
                    }
                    else
                    {
                        var tint = vial % 2 == 0 ? RescueOchre : RescueTeal;
                        fixedGear.Box(at + U * 0.08f, V(0.21f, 0.16f, 0.121f), tint);
                        fixedGear.Box(
                            at + U * 0.118f - Z * 0.062f,
                            V(0.201f, 0.032f, 0.011f),
                            CreamCanvas
                        );
                    }
                }
            }
        }
        for (int j = 0; j < 5; j++)
            fixedGear.Box(
                intake + V(-0.50f + j * 0.016f, 1.001f + j * 0.008f, -0.064f),
                V(0.316f, 0.008f, 0.435f),
                j % 2 == 0 ? CreamCanvas : Cloth,
                Quaternion.Euler(0, -6 + 3 * j, 0)
            );
        fixedGear.Bar(
            intake + V(-0.53f, 1.054f, -0.22f),
            intake + V(-0.42f, 1.054f, -0.035f),
            0.014f,
            DarkCopper,
            7
        );
        Vessel(fixedGear, intake + V(-0.054f, 0.996f, 0.115f), 0.12f, 0.35f, Patina);
        Mug(fixedGear, intake + V(0.059f, 0.996f, -0.157f), Cloth);
        var hub = intake + V(1.53f, 0.472f, -0.585f);
        fixedGear.Lens(hub, -Z, 0.325f, Ink, 32);
        var fan = new RoverMesh();
        for (int blade = 0; blade < 7; blade++)
        {
            float angle = blade * 360f / 7;
            var r = Quaternion.Euler(0, 0, angle);
            fan.Box(
                r * U * 0.153f,
                V(0.093f, 0.225f, 0.021f),
                Chrome,
                r * Quaternion.Euler(-6, 9, -23)
            );
        }
        fan.Lens(-Z * 0.032f, -Z, 0.082f, Brass, 18);
        rotor = Render(fan, aftermath, "Cold store / compressor impeller", notices);
        rotor.localPosition = hub - Z * 0.009f;
        for (int k = -4; k <= 4; k++)
        {
            float x = k * 0.068f,
                y = Mathf.Sqrt(0.326f * 0.326f - x * x);
            fixedGear.Bar(hub + V(x, -y, -0.076f), hub + V(x, y, -0.076f), 0.010f, IndigoIron, 6);
        }
        // Prepared baskets stay below the cook's reach and clear of the main counter.
        var service = intake + V(-1.49f, 0.992f, 0.021f);
        Stockpot(fixedGear, service);
        heater.Bar(service + U * 0.006f, service + U * 0.029f, 0.268f, WarningBulb, 28);
        for (int k = 0; k < 2; k++)
        {
            var radiant = intake + V(k == 0 ? -2.08f : 2.08f, 2.42f, 1.73f);
            fixedGear.Box(radiant, V(1.23f, 0.24f, 0.19f), IndigoIron);
            for (int row = -1; row <= 1; row += 2)
                heater.Box(
                    radiant + V(0, row * 0.051f, -0.104f),
                    V(1.11f, 0.033f, 0.02f),
                    WarningBulb
                );
            for (int bar = -5; bar <= 5; bar++)
                fixedGear.Box(
                    radiant + V(bar * 0.106f, 0, -0.13f),
                    V(0.016f, 0.222f, 0.017f),
                    Chrome
                );
        }
        Render(heater, mealService, "Unit 7 / ward radiators and hotplate", notices);
        for (int i = 0; i < 4; i++)
            fixedGear.Turned(
                service + V(0.49f, 0.043f * i, 0.02f),
                new[]
                {
                    new Vector2(0.025f, 0),
                    new Vector2(0.072f, 0.012f),
                    new Vector2(0.145f, 0.09f),
                    new Vector2(0.134f, 0.10f),
                    new Vector2(0.108f, 0.05f),
                },
                15,
                OldLime
            );
        var cart = intake + V(3.12f, 0, 0.24f);
        InsulatedCart(fixedGear, cart);
        Block(cart + U * 0.61f, V(1.07f, 1.37f, 1.44f));
        for (int j = 0; j < 2; j++)
        for (int k = 0; k <= j; k++)
        {
            var crate = intake + V(-3.38f + 1.12f * k, 0.50f * (1 - j), 1.63f);
            Crate(ready, new Front(crate, -Z), 0, 0, 0, 0.91f);
            for (int w = 0; w < 6; w++)
                ready.Oval(
                    crate + V(-0.23f + 0.216f * (w % 3), 0.48f, 0.11f * (w < 3 ? -1 : 1)),
                    V(0.206f, 0.227f, 0.22f),
                    w % 2 == 0 ? RescueBand : RescueOchre
                );
        }
        // The stock platform exists before and after delivery.
        var platform = intake + V(-2.82f, 0.076f, 1.63f);
        fixedGear.Box(platform, V(2.25f, 0.125f, 0.96f), Walnut);
        Block(platform + U * 0.29f, V(2.28f, 0.91f, 0.96f));
        RollSupplies(fixedGear, intake + V(2.9f, 0, 1.74f));
        Block(intake + V(2.9f, 0.52f, 1.74f), V(1.34f, 1.1f, 0.82f));
        // Mark the active route with canvas, then raise the powered lantern strings.
        var cafe = V(12.62f, 3.23f, 9.63f);
        var residence = V(1.38f, 6.77f, 5.22f);
        var mast = intake + V(-3.71f, 4.83f, -1.11f);
        var loft = V(29.29f, 7.98f, 19.5f);
        var starboard = intake + V(3.71f, 4.83f, -1.11f);
        Pennants(fixedGear, residence, mast, 13, 0.79f);
        Pennants(fixedGear, cafe, starboard, 11, 0.49f);
        Garland(ready, mast, loft, 25, 0.74f, true);
        Garland(ready, starboard, V(2.35f, 5.72f, 32.14f), 15, 0.91f, true);
        Garland(ready, V(5.36f, 6.75f, 5.18f), V(29.40f, 7.82f, 15.60f), 23, 1.57f, true);
        Garland(ready, V(-12.2f, 4.47f, 20.12f), mast, 13, 0.78f, true);
        HungMessage(fixedGear, V(15.60f, 3.27f, 6.85f), -Z, 1, 2.21f, 0.73f, 0.10f);
        HungMessage(fixedGear, V(7.94f, 3.55f, 30.88f), -Z, 14, 4.55f, 1.11f, 0.18f);
        // Nell's lamp is a single small one at the corner of the blue awning Senn remembers.
        Canopy(
            fixedGear,
            new Front(V(12.44f, 0, 13.38f), -X),
            0,
            3.41f,
            0.09f,
            4.69f,
            1.12f,
            Coat(40, 92, 137, 0.03f, 0.27f, 3)
        );
        Garland(ready, V(11.34f, 2.86f, 12.51f), V(11.34f, 2.86f, 13.07f), 1, 0.015f, true);
        HungMessage(ready, V(23.26f, 3.27f, 6.85f), -Z, 15, 2.54f, 0.74f, 0.43f);
        Notice(ready, intake + V(-0.14f, 0.457f, -0.57f), -Z, 1.19f, 0.55f, 5, 0.23f);
        Render(fixedGear, aftermath, "Daybreak Mutual / canvas infirmary and kitchen", notices);
        Render(ready, liveCircuit, "Full cupboards / shiplights over the square", notices);
        Render(waiting, deadCircuit, "Idle dock / bridge the open contacts", notices);
        SetClinicCircuit(0);
        StaffMutual();
    }

    static readonly F MetalLoop = Coat(144, 147, 141, 0.62f, 0.49f);

    static void Stockpot(RoverMesh m, Vector3 at)
    {
        m.Turned(
            at,
            new[]
            {
                new Vector2(0.154f, 0),
                new Vector2(0.274f, 0.035f),
                new Vector2(0.282f, 0.285f),
                new Vector2(0.299f, 0.302f),
                new Vector2(0.283f, 0.324f),
                new Vector2(0.263f, 0.29f),
            },
            23,
            MetalLoop
        );
        m.Lens(at + U * 0.288f, U, 0.268f, RescueOchre, 24);
        m.Bar(at + V(0.15f, 0.25f, 0), at + V(0.22f, 0.51f, 0.13f), 0.016f, Walnut, 8);
        for (int j = -1; j <= 1; j += 2)
            m.Box(at + V(0.329f * j, 0.234f, 0), V(0.134f, 0.036f, 0.104f), IndigoIron);
    }

    static void RollSupplies(RoverMesh m, Vector3 at)
    {
        m.Box(at + U * 0.258f, V(1.25f, 0.48f, 0.69f), Walnut);
        for (int j = 0; j < 5; j++)
        {
            var roll = at + V((j % 3 - 1) * 0.37f + 0.19f * (j / 3), 0.678f + 0.32f * (j / 3), 0);
            var cloth = j % 2 == 0 ? RescueTeal : CreamCanvas;
            m.Bar(roll - Z * 0.31f, roll + Z * 0.31f, 0.183f, cloth, 14);
            foreach (int side in new[] { -1, 1 })
            {
                m.Lens(roll + Z * (side * 0.31f), Z * side, 0.182f, cloth, 14);
                m.Lens(
                    roll + Z * (side * 0.316f),
                    Z * side,
                    0.129f,
                    side == 1 ? Canvas : Walnut,
                    14
                );
                m.Lens(roll + Z * (side * 0.32f), Z * side, 0.117f, cloth, 14);
                m.Bar(
                    roll + Z * (side * 0.163f),
                    roll + Z * (side * 0.209f),
                    0.19f,
                    DarkCopper,
                    14
                );
            }
        }
    }

    static void InsulatedCart(RoverMesh m, Vector3 at)
    {
        foreach (int s in new[] { 1, -1 })
        foreach (int t in new[] { 1, -1 })
        {
            var wheel = at + V(s * 0.422f, 0.15f, t * 0.43f);
            m.Bar(wheel - X * 0.066f, wheel + X * 0.066f, 0.142f, Ink, 14);
            m.Lens(wheel + X * s * 0.066f, X * s, 0.134f, Ink, 14);
            m.Lens(wheel + X * s * 0.069f, X * s, 0.086f, Chrome, 14);
        }
        Cushion(m, at + U * 0.28f, V(1.03f, 0.113f, 1.24f), 0.094f, PaintedIron);
        foreach (int s in new[] { 1, -1 })
            m.Bar(
                at + V(0.41f * s, 0.28f, 0.54f),
                at + V(0.41f * s, 1.18f, 0.81f),
                0.028f,
                Brass,
                7
            );
        m.Bar(at + V(-0.41f, 1.18f, 0.81f), at + V(0.41f, 1.18f, 0.81f), 0.033f, IndigoIron, 8);
        for (int i = 0; i < 2; i++)
        {
            var crate = at + U * (0.512f + i * 0.38f);
            Cushion(m, crate, V(0.91f, 0.35f, 0.93f), 0.092f, i == 0 ? RescueOchre : Enamel);
            Cushion(m, crate + U * 0.134f, V(0.963f, 0.065f, 0.97f), 0.086f, IndigoIron);
            foreach (int s in new[] { -1, 1 })
                m.Box(crate + V(s * 0.324f, 0.063f, -0.489f), V(0.07f, 0.14f, 0.033f), Chrome);
            Notice(m, crate + V(0, -0.035f, -0.48f), -Z, 0.419f, 0.145f, 2);
        }
    }

    static void Pennants(RoverMesh m, Vector3 a, Vector3 b, int count, float sag)
    {
        Vector3 At(float t) => Vector3.Lerp(a, b, t) - U * (4 * sag * t * (1 - t));
        var face = Vector3.Cross((b - a).normalized, U);
        for (int j = 0; j < count; j++)
        {
            var p = At(j / (float)count);
            var q = At((j + 1f) / count);
            m.Bar(p, q, 0.013f, Ink, 5);
            var c =
                (p + q) * 0.5f
                - U * (0.36f + 0.059f * Mathf.Sin(j))
                + face * (0.075f * Mathf.Cos(j));
            var color =
                j % 3 == 0 ? RescueTeal
                : j % 3 == 1 ? RescueOchre
                : CreamCanvas;
            for (int s = -1; s <= 1; s += 2)
                m.Face(
                    Vector3.Lerp(p, q, 0.19f),
                    Vector3.Lerp(p, q, 0.81f),
                    c + X * 0.011f,
                    c - X * 0.011f,
                    face * s,
                    color
                );
        }
    }

    void ReliefTent(RoverMesh m, Vector3 intake)
    {
        const float radius = 3.71f;
        for (int side = -1; side <= 1; side += 2)
        for (int back = 0; back <= 1; back++)
        {
            var foot = intake + V(side * radius, 0, -1.11f + 3.30f * back);
            m.Bar(foot, foot + U * (back == 0 ? 4.87f : 3.47f), 0.053f, IndigoIron, 10);
            m.Bar(foot, foot + U * 0.46f, 0.091f, Brass, 10);
            m.Bar(foot + U * 2.53f, foot + U * 3.18f - X * (side * 0.75f), 0.032f, PaintedIron, 7);
            m.Oval(foot + U * (back == 0 ? 4.87f : 3.47f), V(0.144f, 0.19f, 0.144f), RescueBand);
            Block(foot + U * 1.70f, V(0.13f, 3.4f, 0.13f));
        }
        // Double-skinned, tensioned canvas. Each bay hangs lower between the high spars.
        Vector3 Roof(float u, float v)
        {
            float half = Mathf.Repeat(u * 2, 1);
            float rise = 1.26f * Mathf.Pow(Mathf.Sin(Mathf.PI * half), 1.8f);
            return intake
                + V(
                    Mathf.Lerp(-3.86f, 3.86f, u),
                    3.13f + rise + 0.075f * Mathf.Cos(v * 19.1f) * Mathf.Sin(u * 22),
                    Mathf.Lerp(-1.30f, 2.35f, v)
                );
        }
        for (int j = 0; j < 32; j++)
        for (int k = 0; k < 6; k++)
        {
            float l = j / 32f,
                r = (j + 1) / 32f,
                a = k / 6f,
                b = (k + 1) / 6f;
            F colour = j % 8 == 0 || j % 8 == 7 ? RescueOchre : CreamCanvas;
            var p = Roof(l, a);
            var q = Roof(r, a);
            var s = Roof(r, b);
            var t = Roof(l, b);
            m.Face(p, q, s, t, U, colour);
            m.Face(p, q, s, t, -U, colour);
            if (k != 0)
                continue;
            m.Bar(p, q, 0.033f, RescueBand, 6);
            m.Face(p, q, q - U * 0.19f, p - U * 0.19f, -Z, RescueTeal);
            if (j % 4 == 0)
                m.Bar(p, t + Z * 3.01f, 0.018f, OldLime, 5);
        }
        m.Bar(
            intake + V(-3.73f, 3.09f, -1.13f),
            intake + V(3.73f, 3.09f, -1.13f),
            0.044f,
            IndigoIron,
            8
        );
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -1.91f : 1.91f;
            m.Bar(intake + V(x, 4.32f, -1.33f), intake + V(x, 4.32f, 2.35f), 0.049f, IndigoIron, 8);
            foreach (int sign in new[] { -1, 1 })
                m.Bar(
                    intake + V(x, 4.32f, -1.11f),
                    intake + V(x + sign * 1.86f, 3.09f, -1.11f),
                    0.034f,
                    IndigoIron,
                    8
                );
        }
        var rearCurtain = intake + V(0, 1.57f, 2.17f);
        for (int j = 0; j < 29; j++)
        {
            float x0 = -radius + 2 * radius * j / 29,
                x1 = -radius + 2 * radius * (j + 1) / 29;
            Vector3 Curtain(float x, float h) =>
                rearCurtain + V(x, h, 0.058f * Mathf.Sin(x * 13 + h * 0.19f));
            var paint =
                j < 5 || j > 23 ? RescueTeal
                : j % 9 == 0 ? RescueOchre
                : CreamCanvas;
            foreach (int s in new[] { 1, -1 })
                m.Face(
                    Curtain(x0, 1.56f),
                    Curtain(x1, 1.56f),
                    Curtain(x1, -1.52f),
                    Curtain(x0, -1.52f),
                    Z * s,
                    paint
                );
        }
        Block(rearCurtain, V(radius * 2, 3.13f, 0.13f));
        HungMessage(m, intake + V(0, 3.09f, -1.19f), -Z, 0, 3.12f, 0.84f, 0.20f);
    }
}
