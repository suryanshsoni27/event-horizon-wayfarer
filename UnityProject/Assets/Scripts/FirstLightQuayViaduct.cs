using UnityEngine;

public sealed partial class FirstLightQuay
{
    // The line crosses the western basin on eleven deep parallel chords with braced piers.
    // Keep the collision bounds at the actual supports, not across the rail's whole shadow.
    void WestExtension()
    {
        Vector3 Rail(float x, float h, float z) => V(x, TrackHeight + h, TrackZ + z);
        var extension = new RoverMesh();
        const float begin = -15,
            end = WorksX - 5.7f;
        float length = begin - end,
            middle = (begin + end) / 2;
        for (int side = -1; side <= 1; side += 2)
        {
            extension.Box(Rail(middle, -.20f, .61f * side), V(length, .34f, .21f), PaintedIron);
            extension.Box(Rail(middle, -.021f, .61f * side), V(length, .076f, .13f), Chrome);
            extension.Box(Rail(middle, -.79f, .71f * side), V(length, .82f, .13f), Cobalt);
            extension.Box(Rail(middle, -1.23f, .71f * side), V(length, .22f, .34f), PaintedIron);
            extension.Box(
                Rail(middle, -.39f, .61f * side),
                V(length, .083f, .28f),
                DistressedBrass
            );
            extension.Box(Rail(middle, -.186f, .723f * side), V(length, .048f, .032f), OpalLight);
            for (int i = 0; i < 53; i++)
            {
                float x = begin - (i + .5f) * length / 53;
                extension.Bar(
                    Rail(x - 1.12f, -1.14f, .81f * side),
                    Rail(x, -.42f, .81f * side),
                    .077f,
                    Patina,
                    5
                );
                extension.Bar(
                    Rail(x + 1.12f, -1.14f, .81f * side),
                    Rail(x, -.42f, .81f * side),
                    .077f,
                    Patina,
                    5
                );
            }
        }
        int sleepers = Mathf.CeilToInt(length / .665f);
        for (int i = 0; i < sleepers; i++)
            extension.Box(
                Rail(begin - (i + .5f) * length / sleepers, -0.293f, 0),
                V(.12f, .12f, 1.57f),
                DarkCopper
            );
        for (int i = 0; i < 10; i++)
        {
            float x = -20 - i * 12.4f;
            float h = Mathf.Max(5, TrackHeight - Native(x, TrackZ).y + 1.25f);
            var foot = Rail(x, -h, 0);
            extension.Box(foot + U * .7f, V(2.25f, 2.4f, 2.88f), HarbourStone);
            extension.Box(foot + U * 1.9f, V(2.48f, .37f, 3.13f), DarkCopper);
            extension.Box(foot + U * (h - 1.6f) * .5f, V(.82f, h - 1.6f, .93f), Limestone);
            Block(foot + U * (h - 1.6f) * .5f, V(.86f, h - 1.6f, 1.29f));
            extension.Box(Rail(x, -1.54f, 0), V(2.4f, .44f, 2.28f), DarkCopper);
            extension.Box(Rail(x, -2.01f, 0), V(1.17f, .87f, 1.48f), Patina);
            for (int side = -1; side <= 1; side += 2)
            {
                extension.Bar(
                    Rail(x, -5.6f, 0),
                    Rail(x + 2.84f * side, -1.29f, 0),
                    .235f,
                    PaintedIron,
                    8
                );
                extension.Bar(
                    foot + Z * (side * .514f),
                    Rail(x, -1.8f, .514f * side),
                    .148f,
                    PaintedIron,
                    8
                );
                extension.Box(Rail(x, -2, .77f * side), V(.48f, .20f, .1f), HoneyLight);
            }
        }
        Render(extension, Root, "Line 03 / tidal trestle with paired bracing", worksMaterial);
    }

    void StationLift()
    {
        var beams = new RoverMesh();
        var shade = new RoverMesh();
        var carriage = new RoverMesh();
        var frame = V(StopX, PlazaLevel, -29.4f);
        var threshold = new Front(frame + X * 2.44f, X);
        // Counterweighted passenger elevator. The road-level portal faces the sundial.
        threshold.Box(beams, 0, -3.2f, -3.42f, 6.96f, 6.4f, 7.02f, HarbourStone);
        threshold.Box(beams, 0, 1.72f, -6.45f, 6.96f, 3.48f, .73f, PortBrick);
        threshold.Box(beams, 3.06f, 2.8f, -3.3f, .73f, 5.6f, 6.68f, PortBrick);
        threshold.Box(beams, -3.48f, 2.8f, -3.3f, 3.60f, 5.6f, 6.68f, GlazedTile);
        threshold.Box(beams, -3.48f, 1.5f, -.33f, 3.60f, 3.1f, .73f, HarborGlass);
        threshold.Box(beams, 0, 3.58f, 0, 5.76f, .74f, .68f, NightTile);
        for (int s = -1; s <= 1; s += 2)
        {
            threshold.Box(beams, 1.57f * s, 1.82f, 0, .38f, 3.68f, .61f, DarkCopper);
            threshold.Box(beams, 1.57f * s, 1.59f, .34f, .22f, 3.18f, .12f, GoldenTile);
            threshold.Box(beams, 1.57f * s, 1.60f, .423f, .053f, 2.65f, .036f, HoneyLight);
            threshold.Box(beams, 1.57f * s, .32f, .17f, .51f, .64f, .53f, Iron);
            for (int j = 0; j < 2; j++)
            {
                var foot = frame + V(j == 0 ? -1.48f : 1.48f, 0, 1.54f * s);
                beams.Bar(foot, foot + U * 8.58f, .116f, PaintedIron, 8);
                beams.Bar(foot + X * .17f, foot + X * .17f + U * 8.56f, .027f, Chrome, 7);
                for (int k = 0; k < 4; k++)
                    beams.Box(foot + U * (.45f + 1.75f * k), V(.36f, .20f, .28f), Patina);
            }
        }
        threshold.Box(beams, 0, .005f, -.48f, 3.4f, .045f, 1.88f, Iron);
        threshold.Box(beams, 0, .042f, .54f, 3.20f, .018f, .19f, GoldenTile);
        threshold.Box(beams, 0, .05f, .54f, 2.37f, .012f, .046f, OpalLight);
        threshold.Box(beams, 0, 3.17f, .44f, 5.38f, .13f, 1.17f, Patina);
        threshold.Box(beams, 0, 3.086f, .79f, 4.12f, .029f, .26f, HoneyLight);
        StationDisplay(beams, threshold);
        LanternSign(beams, threshold, 0, 3.92f, .48f, 4.05f, 1.18f, 0);
        LanternSign(beams, threshold, 1.65f, 1.68f, .57f, .85f, .45f, 10);
        LanternSign(beams, new Front(frame - X * 1.54f, X), 0, 1.69f, 0, 1.92f, .81f, 7);
        beams.Box(frame + U * 8.73f, V(3.41f, .24f, 3.22f), Patina);
        beams.Box(frame + U * 8.59f, V(2.94f, .06f, .65f), HoneyLight);
        // The lift wall can be seen from the plaza even while the floor is upstairs.
        Block(frame + X * 2.41f + U * 2.37f, V(.36f, 5, 7));
        Block(V(-15.05f, PlazaLevel + 2, -25.89f), V(.38f, 4.1f, 3.32f));
        for (int s = -1; s <= 1; s += 2)
        {
            var guard = new Front(new Vector3(-1.39f, 0, s * .15f), X);
            guard.Box(carriage, s * .68f, .49f, 0, 1.42f, 1, .085f, NightTile);
            guard.Box(carriage, s * .68f, .95f, .08f, 1.42f, .084f, .113f, Brass);
            var rear = new Front(-Z * 1.35f, Z);
            rear.Box(carriage, s * .69f, .41f, 0, 1.4f, .79f, .087f, GlazedTile);
            rear.Box(carriage, s * .69f, .96f, 0, 1.4f, .084f, .107f, DarkCopper);
            if (s < 0)
                shade.Face(
                    frame - X * 1.61f + Z * 1.47f,
                    frame - X * 1.61f - Z * 1.47f,
                    frame - X * 1.61f - Z * 1.47f + U * 8.56f,
                    frame - X * 1.61f + Z * 1.47f + U * 8.56f,
                    X,
                    HarborGlass
                );
        }
        carriage.Box(-U * .099f, V(2.93f, .20f, 3.13f), Iron);
        carriage.Box(-U * .01f, V(2.73f, .041f, 3.12f), Oak);
        for (int k = 0; k < 9; k++)
            carriage.Box(V(k * .30f - 1.2f, .009f, 0), V(.026f, .015f, 2.96f), DarkCopper);
        carriage.Box(V(0, .012f, 1.36f), V(2.74f, .015f, .094f), GoldenTile);
        upperLift = Render(
            carriage,
            Root,
            "Lantern west / counterweight passenger lift",
            worksMaterial
        );
        upperLift.localPosition = frame;
        Render(beams, Root, "Lantern west / vaulted station", worksMaterial);
        Render(shade, Root, "Lantern west / glass guard", glazing);
        Lamp(frame + U * 2.82f, new Color(1, .71f, .43f), 6.1f, 5.7f);
        Lamp(frame + U * 7.98f, new Color(.73f, .87f, 1), 5.9f, 5.8f);
    }
}
