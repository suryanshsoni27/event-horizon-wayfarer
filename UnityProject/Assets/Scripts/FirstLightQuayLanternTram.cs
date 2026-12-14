using UnityEngine;

public sealed partial class FirstLightQuay
{
    const float TrackHeight = PlazaLevel + 5.68f;
    const float TrackZ = -26.68f;

    void UpperLoop()
    {
        // The original shuttle remains local until someone calls at the west lift.
        worksMaterial = Own(new Material(tradeMaterial));
        worksMaterial.name = "Daybreak Glass / vitreous enamel and copper";
        worksMaterial.SetTexture(
            "_Prints",
            Resources.Load<Texture2D>("FirstLight/GlassworksPrints")
        );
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
            float end = side == 1 ? 16.33f : WorksX - 4.60f;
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
        Render(steel, Root, "Upper Loop / station viaduct", lanternFinish);
        WestExtension();
        StationLift();
        Glassworks();
        LineCoach(car);
    }

    void AnimateLanternSteps(float time, float weather)
    {
        if (!westCar || !vane)
            return;
        if (!LineActive)
        {
            float cycle = Mathf.Repeat(time - lastArrival, 33);
            float pass = StepTime(2.5f, 14.5f, cycle) - StepTime(18, 30, cycle);
            TramPose(Mathf.Lerp(StopX, 12.73f, pass), 0);
        }
        if (ovenRack)
            ovenRack.localRotation = Quaternion.Euler(0, time * 18, 0);
        vane.localRotation = Quaternion.Euler(
            0,
            time * 9.8f,
            (2 + weather * 5) * Mathf.Sin(time * .65f)
        );
    }
}
