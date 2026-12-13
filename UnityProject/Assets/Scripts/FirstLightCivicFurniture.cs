using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Shared, low-draw-call PBR geometry. Signal lenses, brake lamps, four wheels and the counter
// cup are driven by the same simulation that controls the right of way and the café orders.
internal sealed class FirstLightCivicFurniture : System.IDisposable
{
    static RoverMesh.Finish F(
        float r,
        float g,
        float b,
        float metal = .12f,
        float shine = .43f,
        float glow = 0,
        float signal = 0
    ) => new RoverMesh.Finish(new Color(r, g, b), metal, shine, glow, signal);

    static readonly RoverMesh.Finish Iron = F(.16f, .20f, .21f, .67f),
        Rubber = F(.062f, .075f, .073f, .04f, .22f),
        Cream = F(.84f, .81f, .65f),
        Silver = F(.64f, .71f, .71f, .80f),
        Ochre = F(.90f, .53f, .19f),
        Sea = F(.20f, .55f, .55f),
        Red = F(1, .10f, .04f, .08f, .68f, 2.8f),
        Green = F(.27f, .98f, .58f, .08f, .68f, 2.2f),
        Amber = F(1, .62f, .13f, .08f, .68f, 2.2f),
        Lamp = F(.92f, .95f, .75f, .19f, .66f, 1.12f),
        Brake = F(1, .13f, .06f, .17f, .64f, 2.4f, 1),
        Cargo = F(.57f, .38f, .23f, .10f, .30f);
    readonly FirstLightCivic city;
    readonly Transform root;
    readonly Transform[] carts = new Transform[2];
    readonly MeshRenderer[] hulls = new MeshRenderer[2];
    readonly Transform[,] wheels = new Transform[2, 4];
    readonly GameObject[] indications = new GameObject[5];
    readonly List<Mesh> meshes = new List<Mesh>();
    readonly MaterialPropertyBlock lighting = new MaterialPropertyBlock();
    readonly Mesh[] instruments = new Mesh[3];
    readonly Transform counterCup;
    readonly Transform[] delivered = new Transform[3];
    QuayInterval previous = (QuayInterval)(-1);
    public Material Finish { get; }

    public FirstLightCivicFurniture(Transform parent, FirstLightCivic city)
    {
        this.city = city;
        root = new GameObject("Lower Quay / crossing and harbor fleet").transform;
        root.SetParent(parent, false);
        root.SetPositionAndRotation(city.CrossingWorld(), parent.rotation);
        Finish = new Material(Resources.Load<Shader>("RoverCoachwork"))
        {
            name = "Dawnport / transit enamel and service pottery",
        };
        Crossing();
        instruments[0] = Build("Glazed harbor cup", Mug(false));
        instruments[1] = Build("Steel pour pot", Mug(true));
        instruments[2] = Build("Fresh stores / manifest and webbing", Parcel());
        counterCup = Part("Counter service / passing cup", instruments[0], root);
        var trolley = new RoverMesh();
        trolley.Box(Vector3.up * .64f, new Vector3(1.04f, .11f, .57f), Sea);
        for (int s = -1; s <= 1; s += 2)
        {
            trolley.Bar(
                new Vector3(s * .45f, .13f, .21f),
                new Vector3(s * .45f, .63f, .21f),
                .029f,
                Silver,
                8
            );
            trolley.Bar(
                new Vector3(s * .45f, .13f, -.21f),
                new Vector3(s * .45f, .63f, -.21f),
                .029f,
                Silver,
                8
            );
            for (int side = -1; side <= 1; side += 2)
            {
                var hub = new Vector3(s * .45f, .105f, side * .21f);
                trolley.Bar(
                    hub - Vector3.right * .04f,
                    hub + Vector3.right * .04f,
                    .10f,
                    Rubber,
                    12
                );
            }
        }
        var rack = Part(
            "Pier tally / checked incoming deliveries",
            Build("Trolley for the counted ship stores", trolley),
            root
        );
        rack.position = city.World(FirstLightCivic.Dockwork + new Vector2(-.42f, .68f));
        for (int i = 0; i < 3; i++)
        {
            delivered[i] = Part("Delivered provision case", instruments[2], rack);
            delivered[i].localPosition = new Vector3(
                i == 1 ? .23f : -.23f,
                .835f + (i == 2 ? .284f : 0),
                0
            );
        }
        var tires = Build("Cargo tractor / road tire", Wheel());
        for (int i = 0; i < 2; i++)
        {
            carts[i] = Part(
                i == 0 ? "Quay 12 / post tractor" : "Quay 24 / cargo tractor",
                Build("Port tractor coachwork " + i, Vehicle(i)),
                root
            );
            hulls[i] = carts[i].GetComponent<MeshRenderer>();
            for (int j = 0; j < 4; j++)
            {
                wheels[i, j] = Part("Articulated wheel", tires, carts[i]);
                wheels[i, j].localPosition = new Vector3(
                    j % 2 == 0 ? -.55f : .55f,
                    .285f,
                    j / 2 == 0 ? -.68f : .64f
                );
            }
        }
        Signals(QuayInterval.Freight);
    }

    Mesh Build(string name, RoverMesh m)
    {
        var mesh = m.FinishMesh(name);
        meshes.Add(mesh);
        return mesh;
    }

    Transform Part(string name, Mesh mesh, Transform parent)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Finish;
        return t;
    }

    public Mesh Instrument(QuayAct a) =>
        a == QuayAct.Pour ? instruments[1]
        : a == QuayAct.Cup ? instruments[0]
        : instruments[2];

    void Crossing()
    {
        var paint = new RoverMesh();
        var leds = new[]
        {
            new RoverMesh(),
            new RoverMesh(),
            new RoverMesh(),
            new RoverMesh(),
            new RoverMesh(),
        };
        for (int i = -4; i <= 4; i++)
            paint.Box(new Vector3(0, .056f, i * .49f), new Vector3(2.20f, .012f, .225f), Cream);
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 1.54f,
                z = side * 2.77f;
            paint.Box(
                new Vector3(side * 3.37f, .056f, .94f * side),
                new Vector3(.16f, .014f, 1.52f),
                Cream
            );
            paint.Box(new Vector3(0, .024f, 2.45f * side), new Vector3(2.64f, .024f, .41f), Ochre);
            for (int j = 0; j < 17; j++)
            for (int k = 0; k < 2; k++)
                paint.Lens(
                    new Vector3(-1.20f + j * .15f, .041f, 2.45f * side + (k - .5f) * .145f),
                    Vector3.up,
                    .027f,
                    Iron,
                    6
                );
            Vector3 baseP = new Vector3(x, 0, z);
            paint.Box(baseP + Vector3.up * .07f, new Vector3(.31f, .14f, .31f), Iron);
            paint.Bar(baseP + Vector3.up * .10f, baseP + Vector3.up * 2.27f, .063f, Silver, 12);
            paint.Box(baseP + Vector3.up * 1.01f, new Vector3(.16f, .29f, .16f), Ochre);
            paint.Box(baseP + Vector3.up * 1.95f, new Vector3(.36f, .49f, .22f), Iron);
            Vector3 face = new Vector3(0, 0, -side);
            Vector3 lamp = baseP + Vector3.up * 1.94f + face * .121f;
            paint.Box(
                baseP + Vector3.up * 2.21f + face * .065f,
                new Vector3(.41f, .036f, .34f),
                Iron
            );
            // Walking figure and hand are separate shapes, allowing recognition without colour.
            var walk = leds[0];
            walk.Lens(lamp + Vector3.up * .11f, face, .043f, Green, 10);
            walk.Bar(lamp + Vector3.up * .058f, lamp - Vector3.up * .028f, .025f, Green, 8);
            walk.Bar(
                lamp - Vector3.up * .015f,
                lamp + new Vector3(-.088f, -.12f, 0),
                .017f,
                Green,
                8
            );
            walk.Bar(
                lamp - Vector3.up * .015f,
                lamp + new Vector3(.080f, -.135f, 0),
                .017f,
                Green,
                8
            );
            walk.Bar(
                lamp + Vector3.up * .04f,
                lamp + new Vector3(.086f, .002f, 0),
                .014f,
                Green,
                8
            );
            leds[1].Box(lamp, new Vector3(.11f, .099f, .018f), Red);
            for (int j = 0; j < 4; j++)
                leds[1]
                    .Box(
                        lamp
                            + new Vector3(
                                (j - 1.5f) * .029f,
                                .079f - Mathf.Abs(j - 1.5f) * .013f,
                                0
                            ),
                        new Vector3(.020f, .095f, .017f),
                        Red
                    );
            Vector3 axis = new Vector3(-side, 0, 0),
                head = baseP + Vector3.up * 2.32f;
            paint.Box(head, new Vector3(.25f, .55f, .20f), Rubber);
            for (int j = 0; j < 3; j++)
            {
                Vector3 centre = head + Vector3.up * (.17f - j * .17f) + axis * .135f;
                paint.Lens(centre, axis, .066f, Iron, 12);
                leds[2 + j]
                    .Lens(
                        centre + axis * .006f,
                        axis,
                        .052f,
                        j == 0 ? Red
                            : j == 1 ? Amber
                            : Green,
                        12
                    );
            }
        }
        Part(
            "Thermoplastic zebra / tactile curb and signal heads",
            Build("Paint, housings and studs", paint),
            root
        );
        for (int i = 0; i < leds.Length; i++)
            indications[i] = Part(
                "Crossing signal aspect " + i,
                Build("Signal LEDs " + i, leds[i]),
                root
            ).gameObject;
    }

    static RoverMesh Vehicle(int livery)
    {
        var m = new RoverMesh();
        var dye = livery == 0 ? Sea : Ochre;
        m.Shell(
            new[]
            {
                new Vector4(.45f, .26f, .51f, -1.01f),
                new Vector4(.57f, .22f, .67f, -.79f),
                new Vector4(.58f, .26f, .70f, .61f),
                new Vector4(.48f, .33f, .59f, 1.04f),
            },
            dye,
            .22f
        );
        m.Box(
            new Vector3(0, .68f, .48f),
            new Vector3(.79f, .24f, .54f),
            Iron,
            Quaternion.Euler(-9, 0, 0)
        );
        for (int k = 0; k < 5; k++)
            m.Box(
                new Vector3(0, .47f + k * .036f, 1.009f - k * .006f),
                new Vector3(.45f, .018f, .034f),
                Iron
            );
        m.Box(new Vector3(0, .73f, -.36f), new Vector3(1.0f, .11f, .88f), Cream);
        var carton = livery == 0 ? Cargo : Sea;
        for (int i = 0; i < 2; i++)
            m.Box(
                new Vector3((i - .5f) * .45f, .94f, -.38f),
                new Vector3(.411f, .36f, .64f),
                carton
            );
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * .39f;
            m.Bar(new Vector3(x, .67f, -.78f), new Vector3(x, 1.23f, -.78f), .026f, Silver, 8);
            m.Bar(new Vector3(x, 1.23f, -.78f), new Vector3(x, 1.23f, -.08f), .026f, Silver, 8);
            m.Bar(new Vector3(x, 1.23f, -.08f), new Vector3(x, .69f, -.08f), .025f, Silver, 8);
            m.Box(new Vector3(side * .226f, 1.131f, -.38f), new Vector3(.045f, .015f, .67f), Iron);
            m.Box(new Vector3(side * .442f, .55f, .98f), new Vector3(.17f, .09f, .07f), Lamp);
            m.Box(
                new Vector3(side * .407f, .49f, -1.013f),
                new Vector3(.185f, .072f, .045f),
                Brake
            );
            m.Box(new Vector3(side * .568f, .48f, .11f), new Vector3(.027f, .049f, .72f), Cream);
        }
        m.Oval(new Vector3(0, .866f, .43f), new Vector3(.42f, .092f, .20f), Rubber);
        m.Lens(new Vector3(0, .865f, .533f), Vector3.forward, .046f, Sea, 12);
        return m;
    }

    static RoverMesh Wheel()
    {
        var m = new RoverMesh();
        m.Bar(Vector3.left * .10f, Vector3.right * .10f, .27f, Rubber, 18);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector3 axis = Vector3.right * sign;
            m.Lens(axis * .107f, axis, .155f, Silver, 14);
            m.Lens(axis * .115f, axis, .092f, Iron, 12);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 2 * Mathf.PI / 5;
                m.Lens(
                    axis * .122f + new Vector3(0, Mathf.Cos(a), Mathf.Sin(a)) * .115f,
                    axis,
                    .017f,
                    Cream,
                    6
                );
            }
        }
        return m;
    }

    static RoverMesh Mug(bool pot)
    {
        var m = new RoverMesh();
        float r = pot ? .071f : .047f,
            h = pot ? .17f : .093f;
        m.Turned(
            Vector3.zero,
            new[]
            {
                new Vector2(r * .67f, -h * .46f),
                new Vector2(r, -h * .28f),
                new Vector2(r * .93f, h * .43f),
                new Vector2(r, h * .5f),
                new Vector2(r * .88f, h * .53f),
            },
            18,
            pot ? Silver : Cream
        );
        m.Lens(
            Vector3.up * (h * .48f),
            Vector3.up,
            r * .88f,
            pot ? Iron : F(.25f, .13f, .071f),
            16
        );
        for (int i = 0; i < 7; i++)
        {
            float a = Mathf.Lerp(-1.37f, 1.37f, i / 7f),
                b = Mathf.Lerp(-1.37f, 1.37f, (i + 1) / 7f);
            Vector3 P(float k) =>
                new Vector3(-r * (.94f + .61f * Mathf.Cos(k)), h * .29f * Mathf.Sin(k), 0);
            m.Bar(P(a), P(b), pot ? .009f : .006f, pot ? Iron : Cream, 8);
        }
        if (pot)
        {
            m.Bar(new Vector3(0, .011f, .05f), new Vector3(0, .071f, .144f), .019f, Silver, 10);
            m.Lens(new Vector3(0, .064f, 0), Vector3.up, .037f, Iron, 12);
        }
        else
            m.Turned(
                Vector3.zero,
                new[] { new Vector2(r * .97f, h * .11f), new Vector2(r * .96f, h * .19f) },
                18,
                Sea
            );
        return m;
    }

    static RoverMesh Parcel()
    {
        var m = new RoverMesh();
        m.Box(Vector3.zero, new Vector3(.43f, .27f, .30f), Cargo);
        m.Box(Vector3.up * .136f, new Vector3(.43f, .013f, .31f), Cream);
        for (int s = -1; s <= 1; s += 2)
        {
            m.Box(new Vector3(s * .13f, .143f, 0), new Vector3(.035f, .013f, .315f), Iron);
            m.Box(new Vector3(s * .13f, 0, .155f), new Vector3(.035f, .28f, .009f), Iron);
        }
        m.Box(new Vector3(0, .019f, .156f), new Vector3(.11f, .064f, .005f), Cream);
        for (int i = 0; i < 4; i++)
            m.Box(
                new Vector3(i * .014f - .024f, .019f, .160f),
                new Vector3(.006f, .035f, .003f),
                Iron
            );
        return m;
    }

    public void Visible(bool show)
    {
        if (root.gameObject.activeSelf != show)
            root.gameObject.SetActive(show);
    }

    public void Signals(QuayInterval phase)
    {
        if (previous != phase)
        {
            indications[0].SetActive(phase == QuayInterval.Walk);
            indications[1].SetActive(phase != QuayInterval.Walk);
            indications[2]
                .SetActive(phase != QuayInterval.Freight && phase != QuayInterval.Caution);
            indications[3].SetActive(phase == QuayInterval.Caution);
            indications[4].SetActive(phase == QuayInterval.Freight);
            previous = phase;
        }
        float t = city.Serving;
        counterCup.gameObject.SetActive(t > .025f);
        if (t > .025f)
            counterCup.position = city.PresentedCup;
        int ready = city.CargoDeliveries == 0 ? 0 : (city.CargoDeliveries - 1) % 3 + 1;
        for (int i = 0; i < delivered.Length; i++)
            if (delivered[i].gameObject.activeSelf != (i < ready))
                delivered[i].gameObject.SetActive(i < ready);
    }

    public void Cart(int i, Vector2 chart, Vector2 dir, float speed, bool braking, float dt)
    {
        Vector3 at = city.World(chart, .048f);
        Vector3 f = (city.World(chart + dir * .30f, .048f) - at).normalized;
        carts[i].SetPositionAndRotation(at, Quaternion.LookRotation(f, root.up));
        lighting.SetFloat("_Brake", braking ? 1 : 0);
        hulls[i].SetPropertyBlock(lighting);
        for (int j = 0; j < 4; j++)
            wheels[i, j].Rotate(Vector3.right, speed * dt / .27f * Mathf.Rad2Deg, Space.Self);
    }

    public void Dispose()
    {
        if (root != null)
            Object.Destroy(root.gameObject);
        foreach (var m in meshes)
            Object.Destroy(m);
        Object.Destroy(Finish);
    }
}
