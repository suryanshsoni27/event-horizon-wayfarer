using UnityEngine;

public sealed partial class FirstLightQuay
{
    const float TrackHeight = PlazaLevel + 5.68f;
    const float TrackZ = -26.68f;

    void UpperLoop()
    {
        // A short cross-square shuttle connects the two hillside blocks. The tracks
        // terminate at buffers, keeping both termini and the turnaround visible.
        var steel = new RoverMesh();
        var car = new RoverMesh();
        Vector3 Track(float x, float h = 0, float offset = 0) =>
            V(x, TrackHeight + h, TrackZ + offset);
        for (int side = -1; side <= 1; side += 2)
        {
            steel.Box(Track(1.25f, -0.21f, side * .61f), V(32.5f, .34f, .21f), PaintedIron);
            steel.Box(Track(1.25f, -0.021f, side * .61f), V(32.5f, .076f, .13f), Chrome);
            steel.Box(Track(1.25f, -0.39f, side * .61f), V(32.5f, .083f, .27f), DistressedBrass);
            steel.Box(Track(1.25f, -0.186f, side * .723f), V(32.5f, .048f, .032f), OpalLight);
            float end = side == 1 ? 16.33f : -14.0f;
            steel.Box(Track(end, .34f), V(.28f, .68f, 1.62f), Coral);
            steel.Bar(Track(end + side * .53f), Track(end, .53f), .089f, Iron, 8);
        }
        for (int i = 0; i < 49; i++)
            steel.Box(Track(-14.75f + .665f * i, -0.293f), V(.12f, .12f, 1.57f), DarkCopper);
        foreach (float x in new[] { -12.55f, -4.07f, 4.41f, 10.74f })
        {
            const float foundation = -5.68f;
            // Cantilever the track over the street. The posts stay against the houses,
            // while passing cars clear both the projecting balconies and the lanterns.
            var pier = V(x, TrackHeight + foundation, -24.91f);
            steel.Box(pier + U * 2.53f, V(.30f, 5.06f, .32f), PaintedIron);
            steel.Box(pier + U * .32f, V(.48f, .64f, .51f), Limestone);
            Block(pier + U * 2.53f, V(.46f, 5.06f, .49f));
            steel.Box(Track(x, -0.49f, .52f), V(.34f, .28f, 2.91f), Patina);
            for (int j = -1; j <= 1; j += 2)
                steel.Bar(
                    pier + U * 3.83f,
                    Track(x + j * 1.36f, -0.40f, -0.61f),
                    .086f,
                    PaintedIron,
                    7
                );
        }
        // One warm pool at the top landing gives faces under the viaduct a readable rim.
        var beacon = Track(10.74f, -1.66f, -0.69f);
        steel.Bar(Track(10.74f, -0.5f), beacon, .032f, PaintedIron, 6);
        steel.Bar(beacon, beacon - U * .081f, .225f, DarkCopper, 10);
        steel.Bar(beacon - U * .081f, beacon - U * .16f, .168f, HoneyLight, 10);
        Lamp(beacon - U * .21f, new Color(1, .67f, .36f), 8.4f, 7.4f);
        Render(steel, Root, "Upper Loop / short route between hillside platforms", lanternFinish);
        car.Box(U * .33f, V(6.12f, .30f, 1.61f), Ink);
        car.Box(U * .16f, V(4.93f, .18f, 1.05f), PaintedIron);
        car.Box(U * .73f, V(5.94f, .57f, 1.83f), Cobalt);
        car.Box(U * .97f, V(5.97f, .125f, 1.86f), GoldenTile);
        car.Box(U * 1.615f, V(5.92f, 1.19f, 1.79f), LampGlass);
        car.Box(U * 2.23f, V(5.92f, .16f, 1.87f), OldLime);
        car.Box(U * 2.36f, V(5.68f, .15f, 1.65f), Patina);
        car.Box(U * 2.49f, V(2.53f, .14f, 1.19f), Iron);
        for (int i = 0; i < 12; i++)
            car.Box(V(-1.16f + i * .21f, 2.58f, 0), V(.081f, .067f, 1.12f), Chrome);
        for (int side = -1; side <= 1; side += 2)
        {
            var face = new Front(V(0, 0, .92f * side), Z * side);
            for (int i = 0; i < 7; i++)
            {
                float x = -2.94f + .98f * i;
                face.Box(car, x, 1.63f, 0, .093f, 1.23f, .097f, PaintedIron);
                if (i == 1 || i == 4)
                    face.Box(car, x + .49f, 1.55f, -0.012f, .837f, .92f, .069f, HarborGlass);
            }
            face.Box(car, 0, 1.93f, .012f, 5.94f, .053f, .062f, PaintedIron);
            face.Box(car, 0, .52f, .019f, 5.95f, .076f, .032f, OpalLight);
            LanternSign(car, face, 0, .754f, .037f, 1.74f, .35f, 6);
            for (int i = -1; i <= 1; i += 2)
            {
                var hub = V(i * 1.93f, .21f, .610f * side);
                car.Bar(hub - Z * .14f, hub + Z * .14f, .20f, Ink, 12);
                car.Bar(hub - Z * .145f, hub + Z * .145f, .11f, Brass, 12);
            }
            // Folded and raked end windscreens, with a recessed running-light band.
            var end = new Front(X * (2.95f * side), X * side);
            end.Box(car, 0, .72f, .144f, 1.68f, .59f, .29f, Cobalt);
            end.Box(car, 0, 1.57f, .05f, 1.74f, 1.13f, .108f, HarborGlass);
            end.Box(car, 0, .77f, .30f, 1.53f, .105f, .05f, HoneyLight);
            end.Box(car, 0, .39f, .20f, 1.41f, .17f, .31f, Iron);
            end.Box(car, 0, 1.58f, .12f, .04f, 1.13f, .05f, Chrome);
        }
        westCar = Render(car, Root, "Line 3 / Lantern Steps shuttle", lanternFinish);
    }

    void AnimateLanternSteps(float time, float weather)
    {
        if (!westCar || !vane)
            return;
        // Both destinations include five seconds to board before acceleration reverses.
        float cycle = Mathf.Repeat(time + 7.2f, 31);
        float outbound = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 10.5f, cycle));
        float inbound = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(15.5f, 26, cycle));
        westCar.localPosition = V(
            Mathf.Lerp(-10.40f, 12.73f, outbound - inbound),
            TrackHeight,
            TrackZ
        );
        vane.localRotation = Quaternion.Euler(
            0,
            time * 9.8f,
            (2 + weather * 5) * Mathf.Sin(time * .65f)
        );
    }
}
