using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    const float PlazaLevel = 5.10f;
    const float StairStart = -7.50f;
    const float Landing = -24.5f;
    const float ExchangeFront = -38.5f;
    const float StairWest = 11f;
    const float StairEast = 17.5f;
    const float RampWest = 13.10f;
    const float RampEast = 15.90f;
    const int Steps = 34;
    static readonly F NightTile = Coat(37, 68, 83, .08f, .49f, 7),
        Aubergine = Coat(103, 60, 65, .03f, .32f, 2),
        GoldenTile = Coat(224, 156, 68, .06f, .51f, 7),
        Limestone = Coat(220, 199, 159, .03f, .35f, 9),
        DistressedBrass = Coat(189, 129, 62, .67f, .48f, 6),
        Cobalt = Coat(42, 77, 114, .27f, .46f, 6),
        HoneyLight = Coat(255, 187, 94, .07f, .40f, 0, 1.85f),
        OpalLight = Coat(121, 239, 221, .04f, .42f, 0, 1.65f),
        PaperSign = Coat(248, 244, 229, .02f, .37f, 5, .26f),
        TubeSign = Coat(248, 244, 229, .015f, .42f, 5, 1.19f);
    Material lanternFinish;
    Transform westCar,
        vane;
    readonly Transform[] serviceKit = new Transform[3];

    // The mission, pedestrian graph and camera all use floor locations in the quay frame.
    public Vector3 LanternDesk => V(-1.5f, PlazaLevel, -40.25f);
    public Vector3 LanternPlaza => V(10, PlazaLevel, -29);

    public float LanternHeight(float z) => PlazaLevel * Mathf.InverseLerp(StairStart, Landing, z);

    static bool LanternReservation(Vector2 p, float radius) =>
        (p.x > -165 - radius && p.x < -106 + radius && p.y > -65 - radius && p.y < -1 + radius)
        || (p.x > -112 - radius && p.x < -17 + radius && Mathf.Abs(p.y - TrackZ) < 3 + radius)
        || p.x > -24.5f - radius
            && p.x < 22.42f + radius
            && p.y > -48.5f - radius
            && p.y < StairStart + radius;

    bool LanternFloor(Vector3 p, out float height)
    {
        height = LineDeck;
        if (InGlassworks(p))
            return true;
        height = PlazaLevel;
        if (p.z > StairStart || p.z < -45.62f || p.x > StairEast || p.x < -15)
            return false;
        if (p.z > Landing)
        {
            if (p.x < StairWest)
                return false;
            height = LanternHeight(p.z);
            if (p.x < RampWest || p.x > RampEast)
                height = Mathf.Ceil(height * Steps / PlazaLevel) * PlazaLevel / Steps;
        }
        else if (p.z < ExchangeFront && (p.x < -6.98f || p.x > 3.98f))
            return false;
        return p.y > height - 1.15f && p.y < height + 4.5f;
    }

    void BuildLanternSteps()
    {
        lanternFinish = Own(new Material(tradeMaterial));
        lanternFinish.name = "Lantern Steps / glazed brick, etched brass and enamel";
        lanternFinish.SetTexture("_Prints", Resources.Load<Texture2D>("FirstLight/LanternGold"));
        var streets = new RoverMesh();
        FoldedStreet(streets);
        PlazaPaving(streets);
        Render(
            streets,
            Root,
            "Lantern Steps / basalt stairs, street ramp and inlaid promenade",
            lanternFinish
        );
        LanternRow();
        SignalExchange();
        UpperLoop();
        SetLanternService(0);
    }

    public void SetLanternService(int disposition)
    {
        int service = Mathf.Clamp(disposition, 0, 2);
        for (int i = 0; i < serviceKit.Length; i++)
            if (serviceKit[i] && serviceKit[i].gameObject.activeSelf != (i == service))
                serviceKit[i].gameObject.SetActive(i == service);
    }

    // A sloped stone spine carries the freight path. Side flights use 150 mm risers,
    // which are sampled as steps for feet, beside a continuously graded wheelchair lane.
    void FoldedStreet(RoverMesh m)
    {
        Vector3 At(float x, float z) => V(x, LanternHeight(z), z);
        var lowLeft = At(RampWest, StairStart);
        var lowRight = At(RampEast, StairStart);
        var highLeft = At(RampWest, Landing);
        var highRight = At(RampEast, Landing);
        m.Face(lowLeft, lowRight, highRight, highLeft, U, HarbourStone);
        for (int i = 0; i < Steps; i++)
        {
            float z = Mathf.Lerp(StairStart, Landing, i / (float)Steps);
            float back = Mathf.Lerp(StairStart, Landing, (i + 1f) / Steps);
            float y = LanternHeight(back);
            for (int side = 0; side < 2; side++)
            {
                float left = side == 0 ? StairWest : RampEast;
                float right = side == 0 ? RampWest : StairEast;
                float x = (left + right) * .5f;
                m.Box(
                    V(x, y - .195f, (z + back) * .5f),
                    V(right - left, .39f, z - back),
                    Limestone
                );
                m.Box(
                    V(x, y - .037f, z + .009f),
                    V(right - left, .041f, .024f),
                    i % 5 == 0 ? GoldenTile : NightTile
                );
                m.Box(V(x, y + .004f, z - .04f), V(right - left, .009f, .067f), DarkCopper);
            }
            if (i % 2 == 0)
                m.Bar(At(RampWest, z) + U * .009f, At(RampEast, z) + U * .009f, .011f, OldLime, 4);
        }
        var across = new Front(V(14.25f, 0, StairStart), Z);
        LanternSign(m, across, 0, 4.58f, 0, 5.45f, 1.27f, 1);
        // The two vertical cuts in the old sea wall align exactly with the new stairheads.
        foreach (float x in new[] { StairWest, StairEast })
        {
            float inward = x == StairWest ? 1 : -1;
            var lower = At(x, StairStart);
            var upper = At(x, Landing);
            m.Box(lower + U * 2.63f, V(.24f, 5.28f, .26f), PaintedIron);
            m.Box(lower + U * 4.6f, V(.41f, 1.66f, .34f), DistressedBrass);
            m.Bar(lower + U * 3.69f, lower + U * 4.69f + X * inward, .046f, DarkCopper, 8);
            m.Box(lower + U * 5.41f, V(.47f, .18f, .40f), Patina);
            Block(lower + U * 2.64f, V(.24f, 5.28f, .25f));
            Block((lower + upper) * .5f + U * .05f, V(.16f, 9, 17));
            m.Face(lower - U * 3, upper - U * 6.5f, upper, lower, X * inward, PortBrick);
            m.Bar(lower + U * 1.03f, upper + U * 1.03f, .051f, DistressedBrass, 10);
            for (int j = 0; j <= 17; j++)
            {
                var p = Vector3.Lerp(lower, upper, j / 17f);
                m.Bar(p - U * .13f, p + U * 1.02f, .030f, PaintedIron, 6);
                if (j % 4 == 0)
                    m.Box(p + U * .42f + X * inward * .043f, V(.057f, .29f, .071f), HoneyLight);
            }
        }
        m.Box(across.At(0, 5.19f, 0), V(6.62f, .15f, .34f), PaintedIron);
        m.Box(across.At(0, 3.965f, 0), V(6.62f, .122f, .31f), PaintedIron);
        m.Bar(lowLeft + U * .032f, highLeft + U * .032f, .042f, Patina, 7);
        m.Bar(lowRight + U * .032f, highRight + U * .032f, .042f, Patina, 7);
        for (int i = 0; i < 4; i++)
        {
            float z = StairStart - 2.47f - i * 4.10f;
            var a = At(10.55f, z) + U * 5.83f;
            var b = At(17.95f, z) + U * 5.40f;
            Festoon(m, a, b, 6, i);
        }
        Lamp(across.At(0, 3.62f, -1.88f), new Color(1, .62f, .31f), 6.75f, 3.55f);
        Lamp(At(14.1f, -19.6f) + U * 3.21f, new Color(1, .61f, .33f), 6.67f, 4.80f);
    }

    static void LanternSign(
        RoverMesh mesh,
        Front facade,
        float x,
        float y,
        float z,
        float width,
        float height,
        int tile,
        bool lit = true
    )
    {
        facade.Box(mesh, x, y, z - .042f, width + .10f, height + .10f, .118f, PaintedIron);
        facade.Box(mesh, x, y, z + .023f, width + .034f, height + .034f, .024f, DistressedBrass);
        mesh.Mark(
            facade.At(x, y, z + .041f),
            facade.across * width * .5f,
            U * height * .5f,
            tile % 4,
            tile / 4,
            lit ? TubeSign : PaperSign
        );
    }

    static void Festoon(RoverMesh m, Vector3 a, Vector3 b, int count, int seed)
    {
        Vector3 Socket(float k) => Vector3.Lerp(a, b, k) - U * (Mathf.Sin(k * Mathf.PI) * .60f);
        for (int i = 0; i < count; i++)
        {
            var p = Socket((i + .5f) / count);
            m.Bar(Socket(i / (float)count), p, .012f, PaintedIron, 4);
            m.Bar(p, Socket((i + 1f) / count), .012f, PaintedIron, 4);
            m.Bar(p, p - U * .15f, .025f, DarkCopper, 5);
            m.Turned(
                p - U * .50f,
                new[]
                {
                    new Vector2(.053f, 0),
                    new Vector2(.127f, .062f),
                    new Vector2(.125f, .286f),
                    new Vector2(.056f, .36f),
                },
                8,
                (i + seed) % 5 == 0 ? OpalLight : HoneyLight
            );
            m.Bar(p - U * .53f, p - U * .48f, .072f, DistressedBrass, 7);
        }
    }

    void PlazaPaving(RoverMesh m)
    {
        var floor = V(1.25f, PlazaLevel, -31.50f);
        m.Box(floor - U * 3.76f, V(32.5f, 7.52f, 14), HarbourStone);
        var sandstone = Coat(180, 152, 117, .06f, .46f, 9);
        for (int j = 0; j < 3; j++)
        {
            float width = 29.7f - j * .23f,
                depth = 11.40f - j * .23f;
            for (int side = -1; side <= 1; side += 2)
            {
                m.Box(
                    floor + V(0, .007f, side * depth * .5f),
                    V(width, .012f, .099f),
                    j == 1 ? GoldenTile : NightTile
                );
                m.Box(
                    floor + V(side * width * .5f, .007f, 0),
                    V(.099f, .012f, depth),
                    j == 1 ? GoldenTile : NightTile
                );
            }
        }
        for (int i = 0; i < 25; i++)
        {
            var p = V(14.55f - i * 1.111f, PlazaLevel + .004f, -26.20f);
            m.Box(p, V(.185f, .009f, .185f), sandstone, Quaternion.Euler(0, 45, 0));
        }
        // Inlaid arcs record the municipal transmitter's original service radius.
        var beacon = V(4.5f, PlazaLevel, -31.4f);
        for (int i = 0; i < 5; i++)
        {
            float r = 2.02f + i * .154f;
            m.Turned(
                beacon,
                new[] { new Vector2(r, .012f), new Vector2(r + .085f, .012f) },
                64,
                i % 2 == 0 ? DarkCopper : GoldenTile
            );
        }
        var bowl = new[]
        {
            new Vector2(1.62f, 0),
            new Vector2(1.8f, .08f),
            new Vector2(1.69f, .46f),
            new Vector2(1.94f, .57f),
            new Vector2(1.94f, .69f),
            new Vector2(1.72f, .74f),
            new Vector2(.58f, .74f),
        };
        m.Turned(beacon, bowl, 32, NightTile);
        m.Turned(
            beacon,
            new[] { new Vector2(1.946f, .61f), new Vector2(1.946f, .65f) },
            32,
            DistressedBrass
        );
        m.Turned(
            beacon,
            new[]
            {
                new Vector2(.56f, .39f),
                new Vector2(.69f, .78f),
                new Vector2(.53f, .92f),
                new Vector2(.34f, 1.02f),
                new Vector2(.28f, 3.21f),
            },
            12,
            Patina
        );
        for (int i = 0; i < 8; i++)
        {
            var d = Quaternion.Euler(0, 45 * i, 0) * X;
            m.Bar(
                beacon + d * 1.60f + U * .75f,
                beacon + d * .33f + U * 1.4f,
                .054f,
                DistressedBrass,
                7
            );
        }
        Block(beacon + U * .48f, V(3.46f, 1, 3.46f));
        Block(beacon + U * 2.49f, V(1.05f, 4.25f, 1.05f));
        var spindle = new RoverMesh();
        for (int k = 0; k < 3; k++)
        {
            var tilt = Quaternion.Euler(30 + k * 28, 24 + k * 53, 4);
            float r = 1.33f - k * .238f;
            spindle.Turned(
                Vector3.zero,
                new[]
                {
                    new Vector2(r - .07f, -0.047f),
                    new Vector2(r, -0.044f),
                    new Vector2(r, .047f),
                    new Vector2(r - .07f, .049f),
                    new Vector2(r - .07f, -0.047f),
                },
                32,
                k == 1 ? HoneyLight : DistressedBrass,
                tilt
            );
            spindle.Oval(tilt * Z * r, V(.17f, .17f, .17f), OpalLight);
        }
        spindle.Oval(Vector3.zero, V(.69f, .69f, .69f), HoneyLight);
        vane = Render(spindle, Root, "Survey sundial / gyroscopic meridian", lanternFinish);
        vane.localPosition = beacon + U * 3.40f;
        Lamp(beacon + U * 2.62f, new Color(1, .62f, .28f), 8.7f, 7.6f);
        Bench(m, V(-8.8f, PlazaLevel, -37.74f), 2.5f);
        Planter(m, V(-11.83f, PlazaLevel, -37.82f), 2.50f);
        Planter(m, V(3.03f, PlazaLevel, -37.76f), 1.46f);
        for (int i = 0; i < 3; i++)
        {
            float x = -12.55f + i * 8.48f;
            StreetLamp(m, new Front(V(x, PlazaLevel, -24.88f), -Z));
            Block(V(x, PlazaLevel + 1.93f, -24.88f), V(.38f, 3.9f, .38f));
        }
        for (int i = 0; i < 3; i++)
        {
            float z = -27.95f - i * 4.50f;
            Festoon(
                m,
                V(-14.95f, PlazaLevel + 7.46f, z),
                V(17.52f, PlazaLevel + 7.72f, z - 1.15f),
                20,
                3 + i
            );
        }
    }
}
