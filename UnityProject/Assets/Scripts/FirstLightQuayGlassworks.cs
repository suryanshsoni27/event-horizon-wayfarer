using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    static readonly F Ember = Coat(255, 97, 22, .09f, .49f, 6, 1.66f),
        HoneyGlass = Coat(255, 184, 61, .51f, .86f, 6, .51f),
        FerryGlass = Coat(42, 177, 213, .57f, .88f, 6, 1.16f),
        BluedSteel = Coat(47, 67, 74, .64f, .49f, 6);

    void Glassworks()
    {
        var m = new RoverMesh();
        var sky = new RoverMesh();
        var at = V(WorksX, LineDeck, -38.67f);
        Vector3 P(float x, float h, float z) => at + V(x, h, z);
        m.Box(at - U * 1.04f, V(33.44f, 1.95f, 21.64f), PortBrick);
        m.Box(at - U * .072f, V(33.29f, .144f, 21.72f), HarbourStone);
        m.Box(P(0, -.71f, 10.92f), V(33.23f, .84f, .33f), Peacock);
        // Cast-in expansion joints divide the slab. The inlaid rails lead to the press.
        for (int i = -6; i <= 6; i++)
        {
            m.Box(P(i * 2.47f, .002f, 0), V(.026f, .006f, 21.64f), DarkCopper);
            if (i % 2 == 0)
                m.Box(P(0, .002f, i * 1.59f), V(33.19f, .006f, .024f), DarkCopper);
        }
        m.Box(P(0, .008f, 4.07f), V(2.47f, .014f, 13.17f), GlazedTile);
        m.Box(P(0, .031f, 10.14f), V(33.11f, .045f, .35f), GoldenTile);
        var gate = new Front(P(0, 0, 10.19f), -Z);
        gate.Box(m, 0, 3.13f, 0, 6.54f, .78f, .44f, PaintedIron);
        LanternSign(m, gate, 0, 3.12f, .232f, 3.43f, .75f, 13);
        for (int s = -1; s <= 1; s += 2)
        {
            m.Box(P(.95f * s, .018f, 4.07f), V(.082f, .011f, 13.17f), Brass);
            for (int j = 0; j < 26; j++)
                m.Box(P(1.16f * s, .017f, -2 + j * .48f), V(.11f, .024f, .31f), DarkCopper);
            gate.Box(m, 2.89f * s, 1.56f, 0, .33f, 3.12f, .38f, Patina);
            gate.Box(m, 2.89f * s, 1.90f, .21f, .069f, 1.32f, .059f, OpalLight);
            Rails(m, P(1.18f * s, 0, 10.67f), P(16.43f * s, 0, 10.67f));
            Rails(m, P(16.43f * s, 0, 10.67f), P(16.43f * s, 0, -10.71f));
            Rails(m, P(16.43f * s, 0, -10.71f), P(0, 0, -10.71f));
            for (int j = 0; j < 3; j++)
            {
                float z = j * 8 - 8;
                Vector3 foot = P(s * 12.8f, 0, z);
                float depth = Mathf.Max(9, foot.y - Native(foot.x, foot.z).y + 3);
                m.Box(foot - U * depth * .5f, V(2.7f, depth, 3.37f), Limestone);
                m.Box(foot - U * 2.75f, V(3.89f, 1.81f, 4.18f), BluedSteel);
                m.Bar(foot - U * 12, foot - X * s * 7.8f - U * 2.1f, .72f, PaintedIron, 8);
                m.Bar(foot, foot + U * 5.84f, .29f, DarkCopper, 10);
                m.Bar(foot, foot + U * .97f, .44f, GoldenTile, 10);
                Block(foot + U * 2, V(.78f, 4, .78f));
                m.Bar(foot + U * 2.82f, foot + U * 5.61f - X * s * 3.31f, .18f, Patina, 8);
            }
            CoolingCircuit(m, at, s);
            RotaryKiln(m, P(s * 8.05f, 0, -6.74f), s);
            var drums = P(s * 11.76f, 0, 2.82f);
            Block(drums + U * .84f, V(4.34f, 1.7f, 1.72f));
            Cushion(m, drums + U * .21f, V(4.3f, .42f, 1.5f), .17f, Oak);
            for (int j = -2; j <= 2; j++)
            {
                var top = drums + X * .76f * j;
                m.Bar(top + U * .42f, top + U * 1.58f, .334f, Peacock, 12);
                m.Bar(top + U * 1.58f, top + U * 1.66f, .355f, Brass, 12);
                m.Lens(top + U * 1.66f, U, .32f, DarkCopper, 12);
                m.Box(top + V(0, 1.22f, .344f), V(.38f, .23f, .03f), OldLime);
            }
        }
        // The roof's copper ribs follow a shallow barrel vault. Each bay is glazed separately.
        const int ribs = 14;
        for (int i = 0; i < ribs; i++)
        {
            float a = i * Mathf.PI / ribs,
                b = (i + 1) * Mathf.PI / ribs;
            Vector3 A(float angle, float z) =>
                P(12.8f * Mathf.Cos(angle), 5.65f + 5.14f * Mathf.Sin(angle), z);
            m.Bar(A(a, -10.6f), A(a, 8.65f), .081f, Brass, 6);
            sky.Face(A(a, -10.6f), A(a, 8.65f), A(b, 8.65f), A(b, -10.6f), -U, HarborGlass);
            for (int j = 0; j < 3; j++)
            {
                float bay = -8 + j * 8;
                m.Bar(A(a, bay), A(b, bay), .21f, PaintedIron, 7);
                m.Bar(A(a, bay) - U * .55f, A(b, bay) - U * .55f, .087f, Patina, 6);
                m.Bar(A(a, bay) - U * .55f, A(b, bay), .058f, Brass, 5);
            }
        }
        var back = new Front(P(0, 0, -9.7f), Z);
        back.Box(m, 0, 3.8f, -.36f, 11.24f, 7.6f, .72f, PortBrick);
        Block(P(0, 3, -10.06f), V(11.26f, 6, .72f));
        back.Box(m, 0, 6.4f, .06f, 10.02f, 1.63f, .31f, NightTile);
        LanternSign(m, back, 0, 6.4f, .23f, 9.89f, 1.50f, 2);
        for (int i = -13; i <= 13; i++)
        {
            float h = 2.14f + Mathf.Cos(.69f * i) * .68f;
            var top = back.At(i * .369f, 5.57f, .32f);
            m.Bar(top, top - U * h, .116f, i % 4 == 0 ? HoneyGlass : Patina, 9);
            m.Bar(top - U * h, top - U * (h + .18f), .13f, Brass, 9);
            m.Bar(
                top - U * (h + .17f),
                top - U * (h + .58f),
                .069f,
                i % 2 == 0 ? Ember : FerryGlass,
                8
            );
        }
        LensPress(m);
        Render(m, Root, "Daybreak Glass / kiln gallery, moulds and annealing line", worksMaterial);
        Render(sky, Root, "Daybreak Glass / glazed vault", glazing);
    }

    void RotaryKiln(RoverMesh m, Vector3 at, int side)
    {
        Block(at + U * 3, V(6.08f, 6, 5.84f));
        // Terracotta flues with a neck of salt-glazed tile and a refractory hearth.
        m.Turned(
            at,
            new[]
            {
                new Vector2(3.10f, 0),
                new Vector2(3.1f, .75f),
                new Vector2(2.82f, 1.03f),
                new Vector2(2.82f, 4.2f),
                new Vector2(1.72f, 5.71f),
                new Vector2(1.35f, 6.22f),
                new Vector2(1.17f, 14.61f + side * 1.68f),
            },
            24,
            PortBrick
        );
        for (int i = 0; i < 4; i++)
            m.Bar(
                at + U * (1.02f + i),
                at + U * (1.18f + i),
                2.93f,
                i % 2 == 0 ? Patina : DarkCopper,
                24
            );
        for (int i = 0; i < 3; i++)
            m.Bar(
                at + U * (13.50f + 1.68f * side + i * .59f),
                at + U * (13.83f + 1.68f * side + i * .59f),
                1.41f,
                Brass,
                16
            );
        var throat = at + V(0, 2.3f, 2.85f);
        var turn = Quaternion.Euler(90, 0, 0);
        m.Turned(
            throat,
            new[]
            {
                new Vector2(1.53f, -.62f),
                new Vector2(1.42f, .18f),
                new Vector2(1.26f, .34f),
                new Vector2(1.09f, .32f),
                new Vector2(.93f, .09f),
            },
            28,
            BluedSteel,
            turn
        );
        m.Lens(throat + Z * .07f, Z, .93f, Ember, 28);
        for (int k = 0; k < 16; k++)
        {
            var p = throat + Quaternion.AngleAxis(22.5f * k, Z) * U * 1.17f;
            m.Bar(p + Z * .32f, p + Z * .44f, .056f, Brass, 6);
        }
        for (int i = -3; i <= 3; i++)
            m.Box(throat + V(i * .27f, 0, .28f), V(.078f, 2.06f, .15f), DarkCopper);
        var plaque = new Front(at + Z * 2.93f, Z);
        plaque.Box(m, 0, 4.36f, 0, 2.76f, .83f, .24f, BluedSteel);
        LanternSign(m, plaque, 0, 4.36f, .13f, 2.57f, .73f, side < 0 ? 8 : 9);
        Lamp(throat + Z * 1.72f, new Color(1, .39f, .094f), 7.6f, 8.1f);
    }

    void LensPress(RoverMesh m)
    {
        var press = Annealer - Z * 1.46f;
        var f = new Front(press, Z);
        Block(press + U * 1.53f, V(2.62f, 3.06f, 1.85f));
        Cushion(m, press + U * .42f, V(2.60f, .86f, 1.81f), .24f, Peacock);
        f.Box(m, 0, .24f, .93f, 2.22f, .41f, .09f, DarkCopper);
        LanternSign(m, f, 0, .25f, .98f, 1.57f, .38f, 3);
        m.Bar(press + U * .85f, press + U * .93f, .86f, Brass, 24);
        m.Lens(press + U * .93f, U, .86f, Ink, 24);
        GoldPressTrim(m, press);
        var rack = new RoverMesh();
        rack.Bar(-U * .025f, U * .04f, .68f, Chrome, 32);
        rack.Lens(U * .041f, U, .67f, BluedSteel, 32);
        for (int i = 0; i < 36; i++)
        {
            var rot = Quaternion.AngleAxis(i * 10, U);
            rack.Box(
                rot * Z * .605f + U * .042f,
                V(.027f, .017f, i % 3 == 0 ? .146f : .063f),
                Marigold,
                rot
            );
        }
        ovenRack = Render(rack, Root, "Calibrated turntable", worksMaterial);
        ovenRack.localPosition = press + U * .96f;
        for (int d = -1; d <= 1; d += 2)
        {
            var foot = press + X * d * 1.06f;
            m.Bar(foot, foot + U * 2.9f, .133f, Chrome, 14);
            for (int j = 0; j < 5; j++)
                m.Bar(
                    foot + U * (.83f + j * .081f),
                    foot + U * (.87f + j * .081f),
                    .166f,
                    Brass,
                    10
                );
            m.Box(foot + V(0, 1.33f, .26f), V(.18f, .56f, .14f), PaintedIron);
            for (int j = 0; j < 4; j++)
                m.Lens(foot + V(0, 1.17f + j * .109f, .339f), Z, .038f, j == 3 ? Ember : OpalLight);
        }
        Cushion(m, press + U * 2.91f, V(2.88f, .45f, 1.16f), .24f, Peacock);
        LanternSign(m, f, 0, 2.91f, .588f, 1.57f, .39f, 14);
        var piston = new RoverMesh();
        piston.Bar(Vector3.zero, U * 1.97f, .206f, Chrome, 18);
        piston.Turned(
            Vector3.zero,
            new[]
            {
                new Vector2(.49f, 0),
                new Vector2(.51f, .12f),
                new Vector2(.37f, .27f),
                new Vector2(.31f, .36f),
                new Vector2(.193f, .36f),
            },
            24,
            DarkCopper
        );
        piston.Bar(U * .032f, U * .077f, .529f, Ember, 24);
        piston.Lens(Vector3.zero, -U, .49f, Brass, 24);
        mandrel = Render(piston, Root, "Hydraulic die", worksMaterial);
        mandrel.localPosition = press + U * 2.08f;
        for (int i = 0; i < 3; i++)
        {
            var optic = new RoverMesh();
            int count = i == 1 ? 2 : 1;
            for (int j = 0; j < count; j++)
            {
                float r = count == 2 ? .203f : .384f;
                Vector3 center = count == 2 ? X * (j == 0 ? -.23f : .23f) : Vector3.zero;
                var glow =
                    i == 2 ? FerryGlass
                    : i == 1 ? Ember
                    : HoneyGlass;
                optic.Turned(
                    center,
                    new[]
                    {
                        new Vector2(r, 0),
                        new Vector2(r, .056f),
                        new Vector2(r * .89f, .092f),
                        new Vector2(r * .52f, .122f),
                        new Vector2(.001f, .14f),
                    },
                    24,
                    glow
                );
                CastSeal(optic, center, r, i);
                optic.Bar(center, center + U * .024f, r + .008f, Brass, 24);
                for (int k = 0; k < 4; k++)
                {
                    var rot = Quaternion.AngleAxis(k * 90, U);
                    optic.Box(
                        center + rot * Z * (r + .01f) + U * .041f,
                        V(.078f, .086f, .046f),
                        Brass,
                        rot
                    );
                }
            }
            firedGlass[i] = Render(optic, Root, "Signal lens / " + i, worksMaterial);
            firedGlass[i].localPosition = press + U * 1.01f;
            firedGlass[i].gameObject.SetActive(false);
            FitStationLens(i);
        }
        Lamp(press + V(.07f, 2.43f, .67f), new Color(1, .76f, .52f), 4.5f, 5.4f);
    }
}
