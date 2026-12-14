using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    const float DoorLine = 5.63f;
    const float DoorCentre = -.375f;
    const float DoorTravel = 2.29f;
    const float GlassWidth = 2.29f;
    Transform slidingGlass;
    float doorStroke;
    bool approachingBalcony;
    public float BalconyOpen => Mathf.SmoothStep(0, 1, doorStroke);

    // For a smooth threshold, both the actuator and the swept obstruction use the
    // same stroke. Hysteresis keeps the door out of the way as a player turns around.
    public void SenseBalcony(Vector3 localFeet, float dt)
    {
        if (!slidingGlass)
            return;
        float breadth = Mathf.Abs(localFeet.x - DoorCentre);
        float approach = Mathf.Abs(localFeet.z - DoorLine);
        bool occupied =
            Mathf.Abs(localFeet.y - ApartmentFloor) < 1.2f
            && approach <= (approachingBalcony ? 3.5f : 2.9f)
            && breadth < (approachingBalcony ? 2.96f : 2.49f);
        if (approach < .61f && breadth < 4.15f && Mathf.Abs(localFeet.y - ApartmentFloor) < 1.2f)
            occupied = true;
        approachingBalcony = occupied;
        float target = occupied ? 1 : 0;
        float travel =
            dt <= 0 ? target : Mathf.MoveTowards(doorStroke, target, dt * (occupied ? 2f : 1.12f));
        if (Mathf.Abs(doorStroke - travel) < .00001f)
            return;
        doorStroke = travel;
        slidingGlass.localPosition = Vector3.left * (DoorTravel * BalconyOpen);
    }

    Bounds BalconyPane =>
        new Bounds(
            Room(DoorCentre - DoorTravel * BalconyOpen, 1.49f, DoorLine),
            V(GlassWidth, 2.98f, .067f)
        );

    static void Shaft(RoverMesh m, Vector3 a, Vector3 b, float r, F finish, int n = 10)
    {
        var u = (b - a).normalized;
        m.Bar(a, b, r, finish, n);
        m.Lens(a, -u, r, finish, n);
        m.Lens(b, u, r, finish, n);
    }

    void OpenBalcony(RoverMesh m, RoverMesh glass)
    {
        // Two fixed glazing pairs and a full-height sliding centre light. The leaf
        // moves outboard so the linen curtains stay clear of its recessed rail.
        for (int j = 0; j <= 5; j++)
        {
            float x = -6.20f + j * 2.33f;
            m.Box(Room(x, 1.51f, 5.52f), V(.065f, 3.02f, .145f), Ink);
            m.Box(Room(x + .018f, 1.51f, 5.444f), V(.014f, 3.01f, .011f), Brass);
            if (j == 5 || j == 2)
                continue;
            glass.Face(
                Room(x + .033f, .078f, 5.52f),
                Room(x + 2.297f, .078f, 5.52f),
                Room(x + 2.297f, 3.01f, 5.52f),
                Room(x + .033f, 3.01f, 5.52f),
                Z,
                Enamel
            );
            m.Box(Room(x + 1.165f, .052f, 5.51f), V(2.30f, .104f, .254f), Walnut);
            m.Box(Room(x + 1.165f, .108f, 5.51f), V(2.30f, .012f, .266f), Brass);
        }
        Block(Room(-3.96f, 1.5f, 5.53f), V(4.91f, 3.2f, .16f));
        Block(Room(3.14f, 1.5f, 5.53f), V(4.77f, 3.2f, .16f));
        m.Box(Room(DoorCentre, .012f, 5.585f), V(2.275f, .023f, .41f), Iron);
        for (int k = 0; k < 4; k++)
            m.Box(Room(DoorCentre, .026f, 5.463f + k * .084f), V(2.275f, .007f, .018f), Chrome);
        slidingGlass = Node(Root, "Suite 05 / weather-sealed sliding door", Vector3.zero);
        var frame = new RoverMesh();
        var pane = new RoverMesh();
        Vector3 At(float x, float y, float z = 0) => Room(DoorCentre + x, y, DoorLine + z);
        for (int k = -1; k <= 1; k += 2)
        {
            frame.Box(At(k * 1.126f, 1.51f), V(.038f, 2.96f, .064f), Ink);
            frame.Box(At(k * 1.108f, 1.51f, -.027f), V(.009f, 2.96f, .011f), Brass);
            frame.Box(At(0, 1.51f + 1.452f * k), V(2.26f, .052f, .068f), Iron);
            frame.Bar(At(1.074f, .89f, k * .083f), At(1.074f, 1.34f, k * .083f), .018f, Brass, 10);
            for (int z = 0; z < 2; z++)
                frame.Bar(
                    At(1.074f, .89f + z * .45f, k * .083f),
                    At(1.115f, .89f + z * .45f),
                    .017f,
                    Brass,
                    8
                );
        }
        pane.Face(
            At(-1.114f, .077f),
            At(1.114f, .077f),
            At(1.114f, 2.96f),
            At(-1.114f, 2.96f),
            Z,
            Enamel
        );
        Render(frame, slidingGlass, "Balcony / brushed pulls and track wheels");
        Render(pane, slidingGlass, "Balcony / moving laminated light", glazing);
        // Finish the outboard half of the slab with a slatted deck and a thin scupper.
        m.Box(Room(-.43f, -.15f, 8.38f), V(11.94f, .28f, 2.15f), Shale);
        m.Box(Room(-.43f, -.294f, 7.42f), V(11.97f, .109f, 4.12f), Iron);
        m.Box(Room(-.43f, -.149f, 9.468f), V(11.97f, .177f, .042f), Brass);
        for (int i = 0; i < 21; i++)
            m.Box(
                Room(-.43f, .005f, 5.84f + i * .172f),
                V(11.92f, .023f, .166f),
                i % 5 == 2 ? Oak : Coat(142, 108, 79, .04f, .41f, 1)
            );
        m.Box(Room(-.42f, .009f, 9.365f), V(11.83f, .022f, .107f), Iron);
        for (int k = 0; k < 9; k++)
        {
            float x = -6.21f + k * 1.444f;
            Shaft(m, Room(x, .01f, 9.32f), Room(x, 1.12f, 9.32f), .032f, Iron);
            m.Box(Room(x, .063f, 9.32f), V(.082f, .113f, .093f), Brass);
            m.Box(Room(x, 1.09f, 9.32f), V(.09f, .065f, .084f), Brass);
            if (k == 8)
                continue;
            glass.Face(
                Room(x + .031f, .112f, 9.32f),
                Room(x + 1.413f, .112f, 9.32f),
                Room(x + 1.413f, 1.08f, 9.32f),
                Room(x + .031f, 1.08f, 9.32f),
                Z,
                Enamel
            );
            m.Box(Room(x + .722f, .093f, 9.32f), V(1.40f, .035f, .057f), Iron);
        }
        Shaft(m, Room(-6.23f, 1.122f, 9.32f), Room(5.38f, 1.122f, 9.32f), .036f, Brass);
        Block(Room(-.43f, .57f, 9.32f), V(11.78f, 1.2f, .13f));
        for (int k = -1; k <= 1; k += 2)
        {
            float x = -.43f + 5.78f * k;
            Block(Room(x, .57f, 7.45f), V(.12f, 1.21f, 3.94f));
            Shaft(m, Room(x, 1.12f, 5.51f), Room(x, 1.12f, 9.32f), .036f, Brass);
            for (int j = 0; j < 4; j++)
            {
                float z = 5.52f + j * .95f;
                Shaft(m, Room(x, .01f, z), Room(x, 1.12f, z), .029f, Iron);
                glass.Face(
                    Room(x, .09f, z),
                    Room(x, .09f, z + .945f),
                    Room(x, 1.09f, z + .945f),
                    Room(x, 1.09f, z),
                    X * k,
                    Enamel
                );
            }
        }
        var daybed = Room(-4.63f, 0, 7.22f);
        Cushion(m, daybed + U * .23f, V(1.38f, .37f, 2.52f), .25f, Walnut);
        Cushion(m, daybed + U * .47f, V(1.37f, .17f, 2.49f), .22f, Cloth);
        Cushion(m, daybed + V(-.46f, .81f, 0), V(.36f, .68f, 2.49f), .15f, Storm);
        Cushion(m, daybed + V(.08f, .68f, .68f), V(.58f, .25f, .62f), .15f, Canvas);
        Block(daybed + U * .55f, V(1.39f, 1.12f, 2.52f));
        var tray = Room(-3.11f, .03f, 7.86f);
        m.Turned(
            tray,
            new[]
            {
                new Vector2(.21f, 0),
                new Vector2(.23f, .05f),
                new Vector2(.069f, .38f),
                new Vector2(.37f, .43f),
                new Vector2(.36f, .475f),
                new Vector2(.001f, .48f),
            },
            36,
            Brass
        );
        Block(tray + U * .24f, V(.68f, .49f, .68f));
        Mug(m, tray + U * .48f, Cloth);
        for (int j = 0; j < 3; j++)
        {
            var planter = Room(j == 2 ? -5.63f : 4.84f, 0, j == 1 ? 6.43f : 8.54f);
            PlaceFurnishing("ParlourPlant", planter, j == 1 ? .96f : .67f, j * 111, true);
            Block(planter + U * .49f, V(.64f, .96f, .62f));
        }
        // A cantilevered slab carried back into the four-storey cliff-side posts.
        for (int i = 0; i < 4; i++)
        {
            float x = -5.86f + 3.42f * i;
            m.Bar(Room(x, -.35f, 8.85f), Room(x, -2.24f, 5.26f), .088f, Iron, 10);
            m.Bar(Room(x, -.53f, 8.50f), Room(x, -.46f, 8.63f), .112f, Brass, 10);
            m.Box(Room(x, -1.27f, 5.07f), V(.21f, 2.11f, .49f), Shale);
        }
    }
}
