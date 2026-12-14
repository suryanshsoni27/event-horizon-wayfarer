using UnityEngine;
using F = RoverMesh.Finish;

internal sealed partial class RoverVehicleArt
{
    public Mesh Scanner()
    {
        if (scanner != null)
            return scanner;
        var b = new RoverMesh();
        b.Turned(
            Vector3.zero,
            new[]
            {
                new Vector2(.123f, 0),
                new Vector2(.155f, .03f),
                new Vector2(.156f, .13f),
                new Vector2(.127f, .165f),
            },
            20,
            basalt
        );
        b.Bar(P(-.182f, .139f, 0), P(.184f, .139f, 0), .075f, alloy, 10);
        Pressing(
            b,
            0,
            new[]
            {
                S(.137f, .10f, .228f, -.147f),
                S(.20f, .095f, .245f, -.083f),
                S(.185f, .098f, .242f, .10f),
                S(.162f, .12f, .224f, .154f),
            },
            chalk,
            .63f,
            16
        );
        b.Bar(P(.045f, .168f, .131f), P(.045f, .168f, .203f), .056f, basalt, 16);
        b.Lens(P(.045f, .168f, .206f), Z, .043f, blue, 16);
        b.Lens(P(-.090f, .17f, .157f), Z, .024f, amber, 12);
        b.Lens(P(0, .161f, -.151f), -Z, .040f, blue, 12);
        return scanner = Save(b, "Survey 06 / articulated dual-band survey head");
    }

    public Mesh Wiper()
    {
        if (wiper != null)
            return wiper;
        var b = new RoverMesh();
        b.Bar(-Z * .012f, Z * .014f, .049f, basalt, 14);
        b.Bar(P(.011f, .0f, .01f), P(.062f, .53f, .010f), .014f, alloy);
        b.Bar(P(-.020f, .0f, .015f), P(.032f, .53f, .016f), .011f, basalt);
        b.Bar(P(.042f, .49f, .012f), P(.06f, .85f, .017f), .019f, grip);
        b.Bar(P(.012f, .32f, .021f), P(.082f, 1.07f, .018f), .018f, grip);
        return wiper = Save(b, "Survey 06 / wet-weather pantograph and rubber blade");
    }
}
