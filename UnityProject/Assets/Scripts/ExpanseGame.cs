using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class DefenseGame
{
    struct GalacticPoint
    {
        public double x,
            y,
            z;

        public GalacticPoint(double a, double b, double c)
        {
            x = a;
            y = b;
            z = c;
        }

        public static GalacticPoint operator +(GalacticPoint a, Vector3 b)
        {
            return new GalacticPoint(a.x + b.x, a.y + b.y, a.z + b.z);
        }

        public static Vector3 operator -(GalacticPoint a, GalacticPoint b)
        {
            return new Vector3((float)(a.x - b.x), (float)(a.y - b.y), (float)(a.z - b.z));
        }
    }

    static float WorldDistance(GalacticPoint a, GalacticPoint b)
    {
        return (a - b).magnitude;
    }

    sealed class StarSystem
    {
        public int id;
        public string name;
        public GalacticPoint location;
        public string key;
    }

    sealed class Port
    {
        public int system,
            index;
        public string key,
            name;
        public GalacticPoint global;
        public float radius;
        public int seed;
        public bool hole;
        public PlanetStory story;
    }

    bool expanseMainEngine;
    bool cruiseBraking;
    bool beautyShot,
        landingAssist;
    Vector3 expanseAction;
    bool legacyUniverse,
        chartOpen,
        chartWasPaused,
        cruising,
        expanseRecording;
    int chartSystem,
        chartPort,
        arrivalCount;
    List<GalacticPoint> routeWaypoints = new List<GalacticPoint>();
    int routeLeg;
    GalacticPoint routeGlobal;
    float routeDistance;
    List<StarSystem> catalog;
    List<Port> ports;
    string destinationName = "PELAGOS";
    float captureRs = 1;
    GalacticPoint OriginGlobal
    {
        get { return new GalacticPoint(cellX * 80.0, cellY * 80.0, cellZ * 80.0); }
    }

    GalacticPoint GlobalPosition
    {
        get
        {
            return new GalacticPoint(
                cellX * 80.0 + player.x,
                cellY * 80.0 + player.y,
                cellZ * 80.0 + player.z
            );
        }
    }

    static int StableSeed(string text)
    {
        unchecked
        {
            int h = 78193;
            foreach (char c in text)
                h = h * 31 + c;
            return h;
        }
    }

    void AddCatalogSystem(int id, string name, GalacticPoint center, string key)
    {
        var system = new StarSystem
        {
            id = id,
            name = name,
            location = center,
            key = key,
        };
        if (id == catalog.Count)
            catalog.Add(system);
        else
            catalog[id] = system;
        for (int j = 0; j < 4; j++)
        {
            bool hole = j == 3;
            Vector3 delta =
                j == 0 ? new Vector3(0, -6000, 0)
                : j == 1 ? new Vector3(32500, 2500, 15000)
                : j == 2 ? new Vector3(-30000, 6000, 32500)
                : new Vector3(47500, 7500, 55000);
            var story = PlanetStory.For(key, j);
            string label = hole
                ? (id == 0 ? "UMBRA" : name + " / ABYSS")
                : story.Text.name.ToUpperInvariant();
            var port = new Port
            {
                system = id,
                index = j,
                key = id == 0 && j == 0 ? "HOME" : "S" + id + "P" + j,
                name = label,
                story = story,
                global = center + delta,
                radius =
                    hole ? 200
                    : j == 0 ? 6000
                    : j == 1 ? 4500
                    : 5250,
                seed = unchecked((key.StartsWith("CORE") ? id * 19 : StableSeed(key)) + j * 7 + 4),
                hole = hole,
            };
            if (id * 4 + j == ports.Count)
                ports.Add(port);
            else
                ports[id * 4 + j] = port;
        }
    }

    void BuildCatalog()
    {
        catalog = new List<StarSystem>();
        ports = new List<Port>();
        string[] names =
        {
            "SOLACE",
            "KESTREL",
            "ORISON",
            "CALDERA",
            "LYRA",
            "VANTAGE",
            "VEGA REACH",
            "SABLE",
            "IRIDIA",
            "TALOS",
            "MEROPE",
            "AURELIA",
            "DRIFTER",
            "VESPER",
            "ARCADIA",
            "PERSEUS",
        };
        for (int i = 0; i < 32; i++)
        {
            double r = 400000 + (i / 4) * 160000,
                a = (i % 4) * Math.PI * .5 + (i / 4) * .35;
            var center = new GalacticPoint(
                Math.Cos(a) * r - 400000,
                Math.Sin(i * 2) * 1800,
                Math.Sin(a) * r
            );
            if (i == 0)
                center = new GalacticPoint(0, 0, 0);
            AddCatalogSystem(i, names[i % 16] + (i >= 16 ? " II" : ""), center, "CORE" + i);
        }
    }

    void DiscoverSystem()
    {
        var global = GlobalPosition;
        float closest = float.MaxValue;
        foreach (var system in catalog)
            closest = Mathf.Min(closest, WorldDistance(global, system.location));
        if (closest < 260000)
            return;
        long x = (long)Math.Floor(global.x / 500000),
            z = (long)Math.Floor(global.z / 500000);
        string key = x + "/" + z;
        if (catalog.Exists(a => a.key == key))
            return;
        int seed = SectorSeed(x, 0, z);
        var rng = new System.Random(seed);
        var center = new GalacticPoint(
            (x + .5) * 500000 + rng.NextDouble() * 9000 - 4500,
            rng.NextDouble() * 3500 - 1750,
            (z + .5) * 500000 + rng.NextDouble() * 9000 - 4500
        );
        int slot = catalog.Count;
        if (slot >= 128)
        {
            float far = 0;
            slot = -1;
            for (int i = 32; i < catalog.Count; i++)
                if (i != chartSystem && !sectors.ContainsKey("STAR" + i))
                {
                    float distance = WorldDistance(global, catalog[i].location);
                    if (distance > far)
                    {
                        far = distance;
                        slot = i;
                    }
                }

            if (slot < 0)
                return;
        }

        AddCatalogSystem(slot, "FRONTIER " + x + "/" + z, center, key);
    }

    Port Chosen
    {
        get { return ports[chartSystem * 4 + chartPort]; }
    }

    void StreamExpanse(bool force)
    {
        if (catalog == null)
            BuildCatalog();
        DiscoverSystem();
        GalacticPoint global = GlobalPosition;
        int nearest = 0;
        float best = float.MaxValue;
        foreach (var system in catalog)
        {
            float d = WorldDistance(global, system.location);
            if (d < best)
            {
                best = d;
                nearest = system.id;
            }
        }

        int second = chartSystem;
        if (second == nearest)
        {
            float min = float.MaxValue;
            foreach (var s in catalog)
                if (s.id != nearest)
                {
                    float d = WorldDistance(global, s.location);
                    if (d < min)
                    {
                        min = d;
                        second = s.id;
                    }
                }
        }

        var keys = new HashSet<string>();
        foreach (var port in ports)
            if ((port.system == nearest || port.system == second) && !port.hole)
                keys.Add(port.key);
        expedition.RemoveExcept(keys);
        foreach (var port in ports)
            if (keys.Contains(port.key))
            {
                if (!expedition.planets.Exists(p => p.key == port.key))
                    expedition.Add(
                        port.key,
                        port.name,
                        port.global - OriginGlobal,
                        port.radius,
                        port.seed,
                        port.story
                    );
                var planet = expedition.planets.Find(p => p.key == port.key);
                var body = planet.body;
                body.x = port.global.x - cellX * 80.0;
                body.y = port.global.y - cellY * 80.0;
                body.z = port.global.z - cellZ * 80.0;
                planet.body = body;
                planet.root.transform.position = body.P;
            }

        expedition.NativeBodies();
        var wanted = new HashSet<string> { "STAR" + nearest, "STAR" + second };
        var remove = new List<string>();
        foreach (var kv in sectors)
            if (!wanted.Contains(kv.Key))
                remove.Add(kv.Key);
        foreach (var k in remove)
        {
            DisposeSector(sectors[k]);
            sectors.Remove(k);
        }

        foreach (int id in new[] { nearest, second })
        {
            string key = "STAR" + id;
            // Restoring a checkpoint can replace the origin without going through
            // RebaseOrigin. Refresh the cached field as well as the proxy transform
            // so the native integrator, flight instruments and ray solver agree.
            var port = ports[id * 4 + 3];
            var field = new Hole
            {
                x = port.global.x - cellX * 80.0,
                y = port.global.y - cellY * 80.0,
                z = port.global.z - cellZ * 80.0,
                mu = 20 * port.radius * port.radius,
                capture = 1.8 * port.radius,
            };
            if (sectors.TryGetValue(key, out var resident))
            {
                resident.root.transform.position = catalog[id].location - OriginGlobal;
                resident.hole = field;
                continue;
            }

            var root = new GameObject("SYSTEM / " + catalog[id].name);
            root.transform.position = catalog[id].location - OriginGlobal;
            var holeRoot = new GameObject("Sector black-hole LOD");
            holeRoot.transform.SetParent(root.transform, false);
            holeRoot.transform.localPosition = port.global - catalog[id].location;
            Shape(
                "Event shadow / distant approximation",
                PrimitiveType.Sphere,
                Vector3.zero,
                Vector3.one * port.radius * 2,
                Color.black,
                holeRoot.transform
            );
            holeRoot.AddComponent<BlackHoleBeacon>().Initialize(port.radius);
            var sun = Shape(
                "Sun / unlandable light source",
                PrimitiveType.Sphere,
                new Vector3(-20000, 10000, -75000),
                Vector3.one * (DysonScale.Star * 2),
                new Color(1, .74f, .38f),
                root.transform
            );
            sun.GetComponent<Renderer>().sharedMaterial =
                frontierArt == null
                    ? M(new Color(1, .72f, .32f) * 3, true)
                    : new Material(frontierArt.star);
            CreateStellarCorona(sun);
            sectors.Add(
                key,
                new Sector
                {
                    x = id,
                    y = 0,
                    z = 0,
                    seed = id,
                    root = root,
                    hole = field,
                }
            );
            totalSectors++;
        }

        var fields = new List<Hole>();
        holeModels.Clear();
        foreach (var a in sectors.Values)
        {
            fields.Add(a.hole);
            holeModels.Add(a.root.transform.Find("Sector black-hole LOD").gameObject);
        }

        world.holes = fields.ToArray();
        bh_set_holes(world.holes, world.holes.Length);
        bh_set_gravity_window(60, 100);
        sector = catalog[nearest].name + " SYSTEM";
    }

    void ToggleChart()
    {
        chartOpen = !chartOpen;
        releaseFire = true;
        if (chartOpen)
        {
            chartWasPaused = paused;
            paused = true;
            Controls.SuppressUntilNeutral();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            paused = chartWasPaused;
            if (!paused)
                ResumeFlight();
        }
    }

    void EngageRoute()
    {
        if (RoverDeployed)
        {
            Notice("Retract the tires and climb before engaging cruise.");
            return;
        }

        if (expedition.OnFoot)
        {
            Notice("Board your ship before plotting a route.");
            return;
        }

        float gate = (float)expedition.Nearest(Pos(player)).body.atmosphere + 80;
        if (
            (Pos(player) - expedition.Nearest(Pos(player)).body.P).magnitude
                - expedition.Nearest(Pos(player)).body.radius
            < gate
        )
        {
            Notice("Climb clear of the atmosphere before engaging cruise.");
            return;
        }

        landingAssist = false;
        cruiseBraking = false;
        Port port = Chosen;
        if (DawnportEnabled && port.key == "HOME")
        {
            Vector3 normal = DawnportLayout.Direction(port.radius, DawnportLayout.LandingPad);
            CivilRoute(
                port.global + normal * (port.radius + 350),
                "PELAGOS / DAWNPORT",
                port,
                normal
            );
            return;
        }
        if (DawnportEnabled && port.story != null)
        {
            int seed = PlanetExpedition.SurfaceSeed(
                port.seed,
                port.radius,
                expedition.LandscapeVersion
            );
            var site = port.story.Landing(port.radius, seed);
            Vector3 pad = site.Point(StoryLanding.Pad);
            CivilRoute(
                port.global + pad + pad.normalized * 330,
                port.name + " / " + port.story.Text.place,
                port,
                pad.normalized
            );
            return;
        }
        routeWaypoints.Clear();
        routeLeg = 0;
        GalacticPoint current = GlobalPosition;
        Vector3 radial = (current - port.global).normalized;
        var near = expedition.Nearest(Pos(player));
        if (near != null && expedition.Alt(Pos(player)) < 3500)
        {
            GalacticPoint center = OriginGlobal + near.body.P;
            Vector3 up = (current - center).normalized,
                outgoing = (port.global - center).normalized;
            float safe = (float)near.body.radius + Mathf.Max(1100, (float)near.body.atmosphere * 2);
            if (port.key != near.key)
            {
                routeWaypoints.Add(center + up * safe);
                int arcs = Mathf.Max(1, Mathf.CeilToInt(Vector3.Angle(up, outgoing) / 40));
                for (int k = 1; k <= arcs; k++)
                    routeWaypoints.Add(
                        center + Vector3.Slerp(up, outgoing, (float)k / arcs) * safe
                    );
                radial = (routeWaypoints[routeWaypoints.Count - 1] - port.global).normalized;
            }
        }

        if (port.hole)
            radial = new Vector3(-1, .35f, -.6f).normalized;
        routeGlobal = port.global + radial * (port.radius + (port.hole ? port.radius * 17 : 1200));
        routeWaypoints.Add(routeGlobal);
        destinationName = port.name;
        cruising = true;
        chartOpen = false;
        paused = false;
        releaseFire = true;
        Notice("Cruise engaged to " + port.name + ". T disengages; arrival brakes automatically.");
    }

    Vector3 CruiseForce(float dt)
    {
        Vector3 delta = routeWaypoints[routeLeg] - GlobalPosition;
        routeDistance = WorldDistance(routeGlobal, GlobalPosition);
        Vector3 velocity = Vel(player);
        bool last = routeLeg == routeWaypoints.Count - 1;
        if (!last && delta.magnitude < 35 && velocity.magnitude < 100)
        {
            routeLeg++;
            delta = routeWaypoints[routeLeg] - GlobalPosition;
            last = routeLeg == routeWaypoints.Count - 1;
        }

        var nearby = expedition.Nearest(Pos(player));
        float max = 2200,
            altitude = (Pos(player) - nearby.body.P).magnitude - (float)nearby.body.radius;
        if (altitude < nearby.body.atmosphere + 400)
            max = 180;
        float speed = Mathf.Min(max, Mathf.Sqrt(Mathf.Max(0, delta.magnitude - 4) * 300) * .7f);
        Vector3 desired = delta.normalized * speed;
        Vector3 force =
            Vector3.ClampMagnitude((desired - velocity) * 3 - Gravity(Pos(player)), 1200) / .9f;
        if (delta.sqrMagnitude > 1)
            desiredRotation = Quaternion.LookRotation(delta, ShipUp);
        if (last && delta.magnitude < 10 && velocity.magnitude < 8)
        {
            cruising = false;
            arrivalCount++;
            throttle = 0;
            Notice(
                destinationName == "PELAGOS / DAWNPORT"
                    ? "Above the Dawnport landing pad. K / D-pad up engages VTOL descent."
                    : "Arrived at " + destinationName + ". Manual flight restored."
            );
        }

        return space == null
            ? force
            : Vector3.ClampMagnitude(force + space.Avoid(Pos(player), velocity), 1200 / .9f);
    }

    string Range(float value)
    {
        return value >= 1000 ? (value / 1000).ToString("F1") + " km" : value.ToString("F0") + " m";
    }

    Vector3 RecordedIntercept(Opponent target)
    {
        Vector3 r = Pos(target.state) - Pos(player),
            relative = Vel(target.state) - Vel(player);
        float a = relative.sqrMagnitude - 324,
            b = 2 * Vector3.Dot(r, relative),
            c = r.sqrMagnitude,
            t = 0,
            disc = b * b - 4 * a * c;
        if (disc >= 0 && Mathf.Abs(a) > .001f)
        {
            float x = (-b - Mathf.Sqrt(disc)) / (2 * a),
                y = (-b + Mathf.Sqrt(disc)) / (2 * a);
            t =
                x > 0 ? x
                : y > 0 ? y
                : 0;
        }

        return r + relative * Mathf.Clamp(t, 0, 4);
    }

    Vector3 CruiseBrake()
    {
        Vector3 v = Vel(player);
        if (v.magnitude < 30)
        {
            cruiseBraking = false;
            throttle = 0;
        }

        return Vector3.ClampMagnitude(-v * 3 - Gravity(Pos(player)), 1200) / .9f;
    }

    Vector3 LandingForce()
    {
        var body = expedition.Nearest(Pos(player));
        Vector3 up = (Pos(player) - body.body.P).normalized,
            v = Vel(player);
        float alt = expedition.Alt(Pos(player)) - .6f;
        float down = -Mathf.Min(28, Mathf.Sqrt(Mathf.Max(0, alt) * 4) * .7f);
        Vector3 want = up * down;
        Vector3 force = Vector3.ClampMagnitude((want - v) * 1.5f - Gravity(Pos(player)), 10) / .9f;
        Vector3 forward = PlanetExpedition.SurfaceTangent(up, ShipForward);
        if (forward.sqrMagnitude > .1f)
            desiredRotation = Quaternion.LookRotation(
                forward - up * Mathf.Clamp(alt / 600, 0, .35f),
                up
            );
        if (alt < .015f && v.magnitude < 1)
        {
            landingAssist = false;
            throttle = 0;
            Notice("Landed. 6 / D-pad down deploys tires. J / Triangle explores on foot.");
        }

        return force;
    }

    void DrawChart()
    {
        Panel(new Rect(90, 130, 1420, 720));
        Label(125, 155, "STELLAR ATLAS / CONNECTED SYSTEMS", big);
        Label(
            125,
            205,
            "D-pad left/right or L1/R1: systems / up/down: destination / Cross: cruise / Circle: back",
            text
        );
        float extent = 1900000;
        foreach (var system in catalog)
            extent = Mathf.Max(
                extent,
                (float)Math.Max(Math.Abs(system.location.x + 400000), Math.Abs(system.location.z))
                    * 1.1f
            );
        Rect map = new Rect(130, 270, 750, Chosen.story == null ? 510 : 300);
        GUI.color = new Color(.08f, .15f, .23f);
        GUI.DrawTexture(map, Texture2D.whiteTexture);
        GUI.color = Color.white;
        foreach (var system in catalog)
        {
            float x =
                    map.center.x
                    + ((float)(system.location.x + 400000)) / extent * map.width * .48f,
                y = map.center.y + (float)system.location.z / extent * map.height * .48f;
            bool chosen = system.id == chartSystem;
            GUI.color = chosen ? new Color(1, .7f, .3f) : new Color(.5f, .75f, .9f);
            if (GameButton(new Rect(x - 7, y - 7, 14, 14), ""))
            {
                chartSystem = system.id;
                chartPort = 0;
            }

            GUI.DrawTexture(new Rect(x - 3, y - 3, 6, 6), Texture2D.whiteTexture);
            if (chosen || system.id % 4 == 0)
                Label(x + 14, y - 10, system.name, small);
        }

        GUI.color = Color.white;
        Label(930, 275, catalog[chartSystem].name, big);
        if (GameButton(new Rect(930, 325, 235, 38), "← Previous system", button))
            chartSystem = (chartSystem + catalog.Count - 1) % catalog.Count;
        if (GameButton(new Rect(1180, 325, 245, 38), "Next system →", button))
            chartSystem = (chartSystem + 1) % catalog.Count;
        for (int i = 0; i < 4; i++)
        {
            var port = ports[chartSystem * 4 + i];
            if (
                GameButton(
                    new Rect(930, 390 + i * 58, 495, 48),
                    (chartPort == i ? "● " : "")
                        + port.name
                        + (
                            DawnportEnabled && port.key == "HOME" ? " / DAWNPORT"
                            : DragonAtlas.Nest(port.system, port.index) ? " [DRAGON]"
                            : SurfaceEcology.Civilization(port.key)
                            == SurfaceEcology.Society.Wildlife
                                ? ""
                            : " [INHABITED]"
                        )
                        + " / "
                        + Range(WorldDistance(GlobalPosition, port.global)),
                    button
                )
            )
                chartPort = i;
        }

        var target = Chosen;
        if (target.story != null)
            DrawStoryPreview(target);
        Label(
            930,
            650,
            target.hole ? "Black-hole approach. Stay outside the capture boundary."
                : DawnportEnabled && target.key == "HOME"
                    ? "Dawnport approach / dispatch, rover freight and repairs"
                : "Whole planet / "
                    + (
                        SurfaceEcology.Civilization(target.key) == SurfaceEcology.Society.Wildlife
                            ? "diameter " + Range(target.radius * 2)
                        : SurfaceEcology.Civilization(target.key)
                        == SurfaceEcology.Society.AurelianConcord
                            ? "Aurelian military outposts"
                        : "Astronaut military outposts"
                    ),
            small
        );
        if (GameButton(new Rect(930, 700, 495, 55), "ENGAGE CRUISE / T", button))
            EngageRoute();
        if (GameButton(new Rect(130, 793, 1295, 40), "M / RETURN TO FLIGHT", button))
            ToggleChart();
    }

    void DrawExpanseNavigation()
    {
        if (legacyUniverse)
            return;
        if (cruising)
        {
            Panel(new Rect(505, 105, 590, 55));
            Label(
                525,
                119,
                "CRUISE / " + destinationName + " / " + Range(routeDistance) + " / T disengages",
                text
            );
        }
        else if (!paused && !SurfaceVehicle)
        {
            Label(
                520,
                110,
                "M / Stellar atlas    T / Cruise to " + Chosen.name + "    K / VTOL descent",
                small
            );
        }

        if (expedition.OnFoot)
        {
            var body = expedition.Nearest(expedition.Focus);
            Vector3 n = (expedition.Focus - body.body.P).normalized;
            float lat = Mathf.Asin(n.y) * Mathf.Rad2Deg,
                lon = Mathf.Atan2(n.z, n.x) * Mathf.Rad2Deg;
            Label(
                575,
                107,
                body.name + "  " + lat.ToString("F2") + "° / " + lon.ToString("F2") + "°",
                small
            );
        }
    }
}
