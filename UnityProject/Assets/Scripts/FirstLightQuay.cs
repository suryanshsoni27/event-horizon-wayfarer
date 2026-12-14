using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The room, lift and boardwalk form one planet-relative piece of the open Dawnport waterfront.
// Coordinates are metres in the original Dawnport survey. The native body may rebase at any time.
public sealed partial class FirstLightQuay : IDisposable
{
    public enum Spot
    {
        Wake,
        Window,
        Badge,
        Landing,
        Lift,
        Arrival,
        Cafe,
        Counter,
        Dock,
        Street,
        Balcony,
    }

    public const float ApartmentFloor = 14.4f;
    public static readonly Vector2 Anchor = new Vector2(-82, 155);
    static readonly Rect Deck = Rect.MinMaxRect(-14.6f, -7.55f, 32.5f, 25.9f);
    static readonly Rect Pier = Rect.MinMaxRect(-14.5f, 23, -7.2f, 49.5f);
    static readonly Rect Suite = Rect.MinMaxRect(-6.53f, -5.55f, 6.84f, 7.3f);
    static readonly Rect BalconyDeck = Rect.MinMaxRect(-6.3f, 5.40f, 5.45f, 9.35f);
    static readonly Rect Car = Rect.MinMaxRect(6.72f, -3.93f, 9.83f, -.87f);
    readonly PlanetExpedition.Planet planet;
    readonly List<Bounds> solids = new List<Bounds>(100);
    readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
    readonly List<Light> lamps = new List<Light>(5);
    readonly Transform[] upperDoors = new Transform[2],
        lowerDoors = new Transform[2],
        cabinDoors = new Transform[2];
    readonly Dictionary<Spot, Vector3> locations = new Dictionary<Spot, Vector3>
    {
        [Spot.Wake] = new Vector3(-3.65f, ApartmentFloor, -1.70f),
        [Spot.Balcony] = new Vector3(-.375f, ApartmentFloor, 8.30f),
        [Spot.Window] = new Vector3(.85f, ApartmentFloor, 4.55f),
        [Spot.Badge] = new Vector3(2.45f, ApartmentFloor, -1.65f),
        [Spot.Landing] = new Vector3(5.85f, ApartmentFloor, -2.4f),
        [Spot.Lift] = new Vector3(8.25f, 0, -2.4f),
        [Spot.Arrival] = new Vector3(6.18f, 0, -2.4f),
        [Spot.Cafe] = new Vector3(16.5f, 0, 7),
        [Spot.Counter] = new Vector3(19, 0, 11.4f),
        [Spot.Dock] = new Vector3(-11, 0, 25),
        [Spot.Street] = new Vector3(29, 0, -32),
    };
    Material building,
        glazing;
    Transform cabin;
    float rampEnd,
        clock,
        lightClock,
        upperOpening,
        lowerOpening;
    public Transform Root { get; }
    public float LiftHeight { get; private set; } = ApartmentFloor;
    public float CurtainOpen { get; private set; }
    public float DoorsOpen { get; private set; }
    public int SolidCount => solids.Count;
    public int Triangles { get; private set; }
    public PlanetExpedition.Planet Planet => planet;

    public Vector3 Local(Vector3 world) => Root.InverseTransformPoint(world);

    public Vector3 World(Vector3 local) => Root.TransformPoint(local);

    public static bool Reserved(Vector2 chart, float radius)
    {
        var p = chart - Anchor;
        return LanternReservation(p, radius)
            || DistrictReservation(chart, radius)
            || RoadReservation(chart, radius)
            || Rect.MinMaxRect(-15 - radius, -8 - radius, 33 + radius, 27 + radius).Contains(p)
            || Rect.MinMaxRect(-16 - radius, 25 - radius, -6 + radius, 51 + radius).Contains(p)
            || Rect.MinMaxRect(22 - radius, -35 - radius, 32 + radius, -6 + radius).Contains(p)
            || Rect.MinMaxRect(-9 - radius, 23, 9 + radius, 51 + radius).Contains(p);
    }

    public FirstLightQuay(PlanetExpedition.Planet body)
    {
        planet = body;
        Root = new GameObject("Saltglass House and First Light Quay").transform;
        Root.SetParent(planet.root.transform, false);
        Root.localPosition = DawnportLayout.Ground(planet, Anchor, 2.65f);
        Root.localRotation = DawnportLayout.Rotation;
        rampEnd =
            Local(planet.body.P + SurveyPoint(planet, Anchor.x + 25.8f, Anchor.y - 32)).y + .035f;
        building = Own(new Material(Resources.Load<Shader>("FirstLight/SaltglassInterior")));
        building.SetTexture(
            "_Materials",
            Resources.Load<Texture2D>("FirstLight/SaltglassMaterials")
        );
        building.SetTexture("_Surface", Resources.Load<Texture2D>("FirstLight/SaltglassSurface"));
        building.SetTexture("_Prints", Resources.Load<Texture2D>("FirstLight/SaltglassPrints"));
        glazing = Own(new Material(Resources.Load<Shader>("FirstLight/SaltglassGlazing")));
        BuildRoad();
        BuildHouse();
        BuildPromenade();
        BuildTradeDistrict();
        BuildLanternSteps();
        BuildSeaMarks();
        BuildStrait();
        BuildLift();
        BuildCurtains();
        IndexSolids();
        Tick(0, 0, 0, 1);
    }

    T Own<T>(T item)
        where T : UnityEngine.Object
    {
        owned.Add(item);
        return item;
    }

    Vector3 Native(float x, float z) =>
        Local(planet.body.P + DawnportLayout.Ground(planet, Anchor + new Vector2(x, z)));

    public Vector3 World(Spot spot, float aboveFloor = 0)
    {
        var p = locations[spot];
        if (spot == Spot.Lift)
            p.y = LiftHeight;
        if (spot == Spot.Street)
            p = Local(planet.body.P + SurveyPoint(planet, Anchor.x + p.x, Anchor.y + p.z));
        return World(p + Vector3.up * aboveFloor);
    }

    public bool TryFloor(Vector3 world, out Vector3 surfaceWorld, out Vector3 normal)
    {
        Vector3 local = Local(world);
        normal = Root.up;
        surfaceWorld = world;
        var p = new Vector2(local.x, local.z);
        float y;
        if (Car.Contains(p) && local.y >= LiftHeight - .65f && local.y <= LiftHeight + 3.75f)
            y = LiftHeight;
        else if (
            (Suite.Contains(p) || BalconyDeck.Contains(p))
            && local.y >= ApartmentFloor - 1.25f
            && local.y <= ApartmentFloor + 5
        )
            y = ApartmentFloor;
        else if (LanternFloor(local, out var terrace))
            y = terrace;
        else if (TradeFloor(local, out var tradeSurface))
            y = tradeSurface;
        else if ((Deck.Contains(p) || Pier.Contains(p)) && local.y < 5.5f)
            y = 0;
        else if (
            p.x > 22.76f
            && p.x < 28.84f
            && p.y >= -32
            && p.y < -7.45f
            && local.y < rampEnd + 5.5f
        )
        {
            y = Mathf.Lerp(rampEnd, 0, Mathf.InverseLerp(-32, -7.55f, p.y));
            normal = Root.TransformDirection(new Vector3(0, 1, rampEnd / 24.45f).normalized);
        }
        else
            return TradeStreetSurface(world, out surfaceWorld, out normal)
                || SampleQuayRoad(planet, world, out surfaceWorld, out normal);
        local.y = y;
        surfaceWorld = World(local);
        return true;
    }

    // Swept XZ slab intervals use the interpolated vertical coordinate to distinguish the
    // occupied apartment from its public undercroft, even for long third-person camera rays.
    static bool Sweep(
        Bounds box,
        Vector3 a,
        Vector3 d,
        float radius,
        out float entry,
        out Vector3 normal
    )
    {
        Vector3 lo = box.min,
            hi = box.max;
        lo.x -= radius;
        lo.z -= radius;
        hi.x += radius;
        hi.z += radius;
        entry = 0;
        normal = Vector3.zero;
        float leave = 1;
        for (int axis = 0; axis < 3; axis += 2)
        {
            float v = d[axis];
            if (Mathf.Abs(v) < .00001f)
            {
                if (a[axis] <= lo[axis] || a[axis] >= hi[axis])
                    return false;
                continue;
            }
            float t1 = (lo[axis] - a[axis]) / v,
                t2 = (hi[axis] - a[axis]) / v;
            if (t1 > t2)
                (t1, t2) = (t2, t1);
            if (t1 > entry)
            {
                entry = t1;
                normal = Vector3.zero;
                normal[axis] = v > 0 ? -1 : 1;
            }
            leave = Mathf.Min(leave, t2);
            if (leave < entry)
                return false;
        }
        float y = a.y + d.y * entry;
        return normal.sqrMagnitude > .4f
            && leave >= 0
            && entry <= 1
            && y + radius > lo.y
            && y - radius < hi.y;
    }

    const float CellSize = 12;
    readonly Dictionary<Vector2Int, List<Bounds>> blocks =
        new Dictionary<Vector2Int, List<Bounds>>();
    Bounds occupied;

    static Vector2Int Cell(Vector3 local) =>
        new Vector2Int(Mathf.FloorToInt(local.x / CellSize), Mathf.FloorToInt(local.z / CellSize));

    void IndexSolids()
    {
        if (solids.Count == 0)
            return;
        occupied = solids[0];
        foreach (var wall in solids)
        {
            occupied.Encapsulate(wall);
            var lo = Cell(wall.min);
            var hi = Cell(wall.max);
            for (int x = lo.x; x <= hi.x; x++)
            for (int z = lo.y; z <= hi.y; z++)
            {
                var key = new Vector2Int(x, z);
                if (!blocks.TryGetValue(key, out var list))
                    blocks[key] = list = new List<Bounds>();
                list.Add(wall);
            }
        }
    }

    public bool Constrain(Vector3 from, Vector3 to, float radius, out Vector3 corrected) =>
        Constrain(from, to, radius, out corrected, out _);

    public bool Constrain(
        Vector3 from,
        Vector3 to,
        float radius,
        out Vector3 corrected,
        out Vector3 contact
    )
    {
        corrected = to;
        contact = Vector3.zero;
        var a = Local(from);
        var end = Local(to);
        var margin = Vector3.one * radius;
        var boundsMin = occupied.min - margin;
        var boundsMax = occupied.max + margin;
        if (
            Mathf.Min(a.x, end.x) > boundsMax.x
            || Mathf.Max(a.x, end.x) < boundsMin.x
            || Mathf.Min(a.z, end.z) > boundsMax.z
            || Mathf.Max(a.z, end.z) < boundsMin.z
        )
            return false;
        bool blocked = false;
        for (int pass = 0; pass < 3; pass++)
        {
            var delta = end - a;
            float first = 2;
            var normal = Vector3.zero;
            void Inspect(Bounds b)
            {
                if (Sweep(b, a, delta, radius, out float time, out var hit) && time < first)
                {
                    first = time;
                    normal = hit;
                }
            }
            var low = Cell(Vector3.Max(occupied.min, Vector3.Min(a, end) - margin));
            var high = Cell(Vector3.Min(occupied.max, Vector3.Max(a, end) + margin));
            for (int x = low.x; x <= high.x; x++)
            for (int z = low.y; z <= high.y; z++)
                if (blocks.TryGetValue(new Vector2Int(x, z), out var nearby))
                    foreach (var wall in nearby)
                        Inspect(wall);
            Inspect(BalconyPane);
            Inspect(Threshold(ApartmentFloor, upperOpening, -1));
            Inspect(Threshold(ApartmentFloor, upperOpening, 1));
            Inspect(Threshold(0, lowerOpening, -1));
            Inspect(Threshold(0, lowerOpening, 1));
            Inspect(Threshold(LiftHeight, DoorsOpen, -1, true));
            Inspect(Threshold(LiftHeight, DoorsOpen, 1, true));
            if (first > 1)
                break;
            blocked = true;
            contact += normal;
            a += delta * first + normal * .012f;
            var tail = delta * (1 - first);
            end = a + tail - normal * Vector3.Dot(normal, tail);
        }
        if (blocked)
        {
            corrected = World(end);
            contact = Root.TransformDirection(contact.normalized);
        }
        return blocked;
    }

    static Bounds Threshold(float floor, float open, int side, bool inner = false) =>
        new Bounds(
            new Vector3(inner ? 6.90f : 6.73f, floor + 1.25f, -2.4f + side * (.56f + 1.12f * open)),
            new Vector3(.14f, 2.50f, 1.13f)
        );

    Transform Node(Transform parent, string name, Vector3 at)
    {
        var n = new GameObject(name).transform;
        n.SetParent(parent, false);
        n.localPosition = at;
        return n;
    }

    Transform Render(
        RoverMesh g,
        Transform parent,
        string name,
        Material mat = null,
        bool collision = false
    )
    {
        var t = Node(parent, name, Vector3.zero);
        var mesh = Own(g.FinishMesh(name, collision));
        Triangles += g.Triangles;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        if (collision)
            t.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat == null ? building : mat;
        return t;
    }

    void Solid(RoverMesh mesh, Vector3 p, Vector3 size, RoverMesh.Finish finish)
    {
        mesh.Box(p, size, finish);
        solids.Add(new Bounds(p, size));
    }

    void Block(Vector3 p, Vector3 size) => solids.Add(new Bounds(p, size));

    public void Tick(float dt, float curtains, float liftProgress, float doors, float weather = 0)
    {
        clock += Mathf.Max(0, dt);
        CurtainOpen = Mathf.Clamp01(curtains);
        DoorsOpen = Mathf.Clamp01(doors);
        float f = Mathf.Clamp01(liftProgress);
        LiftHeight = ApartmentFloor * (1 - f);
        cabin.localPosition = Vector3.up * LiftHeight;
        if (liftIndicator)
            liftIndicator.localPosition = V(9.506f, 2.093f - f * .80f, -1.613f);
        upperOpening = DoorsOpen * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.001f, .035f, f)));
        lowerOpening = DoorsOpen * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.965f, .999f, f));
        for (int j = 0; j < 2; j++)
        {
            int sign = j * 2 - 1;
            upperDoors[j].localPosition = Threshold(ApartmentFloor, upperOpening, sign).center;
            lowerDoors[j].localPosition = Threshold(0, lowerOpening, sign).center;
            cabinDoors[j].localPosition = Threshold(0, DoorsOpen, sign, true).center;
        }
        UpdateCurtains(clock, CurtainOpen, weather);
        if (orbitLight)
            orbitLight.localRotation = Quaternion.Euler(0, clock * 6f, 0);
        AnimateTradeQuarter(clock, weather);
        AnimateLanternSteps(clock, weather);
        AnimateStrait(dt, clock, weather);
        WorkMarket(dt);
        building.SetFloat("_Curtains", CurtainOpen);
        lightClock -= dt;
        if (lightClock <= 0 || dt <= 0)
        {
            lightClock = .30f;
            Camera active = Camera.main;
            if (active != null)
                foreach (var light in lamps)
                    light.enabled =
                        (active.transform.position - light.transform.position).sqrMagnitude
                        < 28 * 28;
        }
    }

    public void Dispose()
    {
        DisposeAftermath();
        foreach (var worker in tradeCrew)
            worker?.Dispose();
        if (Root != null)
            UnityEngine.Object.Destroy(Root.gameObject);
        foreach (var asset in owned)
            if (asset != null)
                UnityEngine.Object.Destroy(asset);
        owned.Clear();
    }
}
