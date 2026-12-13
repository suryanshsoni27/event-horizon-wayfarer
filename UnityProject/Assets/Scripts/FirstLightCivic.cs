using UnityEngine;
using static QuayStop;

// The port's staffed counter, footways and signal run on the campaign clock. Residents keep
// their positions, appointments and queue numbers when the district is streamed out or saved.
public sealed partial class FirstLightCivic : System.IDisposable
{
    public const int Count = 9;
    internal const int FirstId = 12,
        StopCount = 20;
    const float Left = -77.5f,
        Right = -50,
        Radius = .93f,
        RoadZ = 159.35f;
    internal const float Circuit = 2 * (Right - Left + Mathf.PI * Radius);
    public static readonly Vector2 Crossing = new Vector2(-66.5f, RoadZ);
    public static readonly Vector2 CustomerCounter = new Vector2(-63, 166.4f),
        ServiceCounter = new Vector2(-60.6f, 166.4f),
        Dockwork = new Vector2(-93, 180);
    static readonly Vector2[] Places =
    {
        new Vector2(-75.8f, 152.6f),
        new Vector2(-66.5f, 156.45f),
        new Vector2(-66.5f, 162.18f),
        new Vector2(-65.5f, 162.75f),
        new Vector2(-64.05f, 163.84f),
        new Vector2(-63.56f, 165.05f),
        CustomerCounter,
        ServiceCounter,
        new Vector2(-67.65f, 163.38f),
        new Vector2(-77.8f, 165.1f),
        new Vector2(-87.6f, 175.2f),
        Dockwork,
        new Vector2(-53, 123),
        new Vector2(-68.9f, 164.2f),
        new Vector2(-62.74f, 163.40f),
        new Vector2(-77.58f, 154.05f),
        new Vector2(-56.2f, 147.30f),
        new Vector2(-56.2f, 123.30f),
        new Vector2(-59.60f, 163.35f),
        new Vector2(-75.90f, 156.10f),
    };
    static readonly (QuayStop, QuayStop)[] Links =
    {
        (Home, LobbyWalk),
        (LobbyWalk, SouthCurb),
        (Home, HomeCover),
        (SouthCurb, RampHead),
        (RampHead, RampFoot),
        (RampFoot, Street),
        (SouthCurb, NorthCurb),
        (NorthCurb, CafeDoor),
        (NorthCurb, Awning),
        (CafeDoor, QueueBack),
        (QueueBack, QueueNext),
        (QueueNext, Counter),
        (CafeDoor, CafeExit),
        (CafeExit, Counter),
        (CafeExit, BarAisle),
        (BarAisle, Bar),
        (Awning, Terrace),
        (Terrace, Boardwalk),
        (Boardwalk, Warehouse),
        (Warehouse, Crane),
        (Boardwalk, Awning),
    };
    static readonly int[,] Next = Paths();
    static readonly QuayStop[] Starts =
    {
        Bar,
        QueueNext,
        SouthCurb,
        Warehouse,
        Crane,
        Home,
        CafeDoor,
        Terrace,
        NorthCurb,
    };
    static readonly string[] Names =
    {
        "Senn · Coffee steward",
        "Lio · Deck apprentice",
        "Idris · Pilot",
        "Ren · Cargo porter",
        "Tavi · Dock mechanic",
        "Mara · Night pilot",
        "Asha · Quartermaster",
        "Venn · Port surveyor",
        "Paz · Harbor technician",
    };
    readonly DawnportArchitecture city;
    readonly bool simulateOnly;
    readonly FirstLightCivicState state;
    readonly Vector2[] previous = new Vector2[Count];
    readonly QuayAct[] actions = new QuayAct[Count];
    FirstLightQuay quay;
    FirstLightCivicFurniture district;

    public FirstLightCivic(DawnportArchitecture city, FirstLightCivicState state)
    {
        this.city = city;
        this.state = state ?? new FirstLightCivicState();
    }

    internal FirstLightCivic(FirstLightCivicState saved)
    {
        state = saved;
        simulateOnly = true;
        if (state.version == 0)
            Initialize();
    }

    public bool Active => simulateOnly || quay != null && quay.Root != null;
    internal FirstLightCivicFurniture Furniture => district;
    public float Minutes => state.minutes;
    public QuayInterval Signal => state.interval;
    public bool WalkLight => Signal == QuayInterval.Walk;
    internal bool ReturnShift { get; set; }
    public bool CafeOpen => Minutes >= 345 && Minutes < 1245;
    public QuayShift Shift => ShiftAt(Minutes);
    public int CupsServed => state.served;
    public int CargoDeliveries => state.deliveries;
    public int PedestrianPhases => state.pedestrianPhases;
    public int VehiclePasses => state.vehiclePasses;
    public int StoppedCarts { get; private set; }
    public int MovingCarts { get; private set; }
    public int OnCrossing { get; private set; }
    public int InShelter { get; private set; }
    public int QueueLength { get; private set; }
    public int AtCounter { get; private set; }
    public float TotalWalking { get; private set; }
    public string ShiftName =>
        Shift switch
        {
            QuayShift.NightWatch => "Night watch",
            QuayShift.FirstShift => "First shift",
            QuayShift.DockShift => "Morning freight",
            QuayShift.Lunch => "Lunch service",
            QuayShift.SecondShift => "Afternoon freight",
            _ => "Supper service",
        };

    public static QuayShift ShiftAt(float minute) =>
        minute < 345 || minute >= 1245 ? QuayShift.NightWatch
        : minute < 510 ? QuayShift.FirstShift
        : minute < 690 ? QuayShift.DockShift
        : minute < 825 ? QuayShift.Lunch
        : minute < 1080 ? QuayShift.SecondShift
        : QuayShift.Supper;

    public void Attach(FirstLightQuay next)
    {
        if (next != null && next.Root == null)
            next = null;
        if (quay == next)
            return;
        district?.Dispose();
        district = null;
        quay = next;
        StewardSeen = false;
        if (!Active)
            return;
        if (state.version == 0)
            Initialize();
        district = new FirstLightCivicFurniture(quay.Root, this);
        for (int i = 0; i < state.cartDistance.Length; i++)
        {
            float d = state.cartDistance[i];
            Vector2 p = Lane(d);
            district.Cart(
                i,
                p,
                (Lane(d + .15f) - p).normalized,
                state.cartSpeed[i],
                state.cartSpeed[i] < .15f,
                0
            );
        }
        district.Signals(Signal);
    }

    void Initialize()
    {
        state.version = 1;
        state.minutes = 372;
        state.people = new FirstLightCivicState.Resident[Count];
        state.cartDistance = new[] { 4.55f, Circuit * .5f + 3.4f };
        state.cartSpeed = new[] { 2.25f, 2.5f };
        for (int i = 0; i < Count; i++)
        {
            var stop = Starts[i];
            var a = new FirstLightCivicState.Resident
            {
                node = (int)stop,
                next = (int)stop,
                position = Places[(int)stop],
                heading = i == 0 ? Vector2.left : Vector2.up,
                gait = i * .271f,
                cargo = i == 3,
            };
            state.people[i] = a;
        }
        state.people[1].ticket = ++state.nextTicket;
        state.people[6].ticket = ++state.nextTicket;
    }

    static int[,] Paths()
    {
        var hops = new int[StopCount, StopCount];
        var cost = new float[StopCount, StopCount];
        for (int a = 0; a < StopCount; a++)
        for (int b = 0; b < StopCount; b++)
        {
            cost[a, b] = a == b ? 0 : 10000;
            hops[a, b] = a;
        }
        foreach (var (a, b) in Links)
        {
            int i = (int)a,
                j = (int)b;
            cost[i, j] = cost[j, i] = Vector2.Distance(Places[i], Places[j]);
            hops[i, j] = j;
            hops[j, i] = i;
        }
        for (int k = 0; k < StopCount; k++)
        for (int i = 0; i < StopCount; i++)
        for (int j = 0; j < StopCount; j++)
            if (cost[i, k] + cost[k, j] < cost[i, j])
            {
                cost[i, j] = cost[i, k] + cost[k, j];
                hops[i, j] = hops[i, k];
            }
        return hops;
    }

    internal Vector3 World(Vector2 point, float height = 0)
    {
        Vector3 world = quay.World(new Vector3(point.x + 82, 0, point.y - 155));
        if (quay.TryFloor(world, out var surface, out var up))
            return surface + up * height;
        return city.Root.TransformPoint(city.Local(point, height));
    }

    public Vector3 CrossingWorld(float above = 0) => World(Crossing, above);

    public Vector3 ClearCart(Vector3 world, float radius)
    {
        if (quay == null || quay.Root == null)
            return world;
        Vector3 local = quay.Local(world);
        if (local.y < -.25f || local.y > 1.37f + radius)
            return world;
        Vector2 chart = new Vector2(local.x, local.z) + FirstLightQuay.Anchor;
        if (
            Mathf.Abs(chart.y - RoadZ) > 2.35f + radius
            || chart.x < Left - 2.5f - radius
            || chart.x > Right + 2.5f + radius
        )
            return world;
        Vector2 original = chart;
        for (int i = 0; i < 2; i++)
        {
            float d = state.cartDistance[i];
            Vector2 center = Lane(d),
                f = (Lane(d + .10f) - center).normalized,
                s = new Vector2(f.y, -f.x);
            Vector2 v = chart - center;
            float along = Vector2.Dot(v, f),
                across = Vector2.Dot(v, s),
                sideGap = .62f + radius - Mathf.Abs(across),
                endGap = 1.03f + radius - Mathf.Abs(along);
            if (sideGap <= 0 || endGap <= 0)
                continue;
            if (sideGap < endGap)
                chart += s * (across < 0 ? -sideGap : sideGap);
            else
                chart += f * (along < 0 ? -endGap : endGap);
        }
        Vector2 offset = chart - original;
        return offset.sqrMagnitude < .000001f
            ? world
            : world + quay.Root.TransformVector(new Vector3(offset.x, 0, offset.y));
    }

    public Vector3 CitizenWorld(int slot) =>
        World(state.people[Mathf.Clamp(slot, 0, Count - 1)].position, .035f);

    public Vector3 CartWorld(int index) =>
        World(Lane(state.cartDistance[Mathf.Clamp(index, 0, 1)]));

    public string CitizenName(int slot) => Names[Mathf.Clamp(slot, 0, Count - 1)];

    internal static bool InRoster(int id) => id >= FirstId && id < FirstId + Count;

    internal FirstLightCivicState.Resident Person(int slot) => state.people[slot];

    internal QuayAct Action(int slot) => actions[slot];

    internal float Serving => Mathf.Clamp01(state.service / 3.2f);
    internal Vector3 PresentedCup =>
        World(
            Vector2.Lerp(
                ServiceCounter + Vector2.left * .43f,
                CustomerCounter + Vector2.right * .76f,
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.63f, .95f, Serving))
            ),
            1.146f
        );

    internal string Talk(int slot)
    {
        var p = Person(slot);
        string line =
            p.shelter ? "We’re under cover until the front passes. The quay can wait."
            : slot == 0
                ? (
                    CafeOpen
                        ? "First pot is on. People hand me their cup when it’s their turn."
                        : "We open at 05:45. The night watch has its own flask."
                )
            : p.ticket > 0 ? "I’m waiting for a coffee before my shift."
            : p.cargo ? "This parcel is checked. Next stop is the crane berth."
            : p.cup ? "That first hot cup makes the crossing worth it."
            : WalkLight ? "Walking figure is lit. The carts will wait for us."
            : ShiftName + " today. Watch the signal before crossing the service lane.";
        return CitizenName(slot) + "  /  " + line;
    }

    public void Tick(
        float dt,
        Vector2 player,
        bool pedestrian,
        int quality,
        float weather,
        float localMinutes
    )
    {
        if (!Active)
        {
            // The stream may destroy the quay's GameObject before its managed owner is released.
            if (quay != null)
                Attach(null);
            return;
        }
        if (localMinutes >= 0)
            state.minutes = Mathf.Repeat(localMinutes, 1440);
        else
            state.minutes = Mathf.Repeat(state.minutes + dt * .65f, 1440);
        bool near = (player - Crossing).sqrMagnitude < 145 * 145;
        district?.Visible(near);
        if (!near || dt <= 0)
            return;
        dt = Mathf.Min(dt, .15f);
        state.elapsed += dt;
        int actors = Count;
        bool request =
            pedestrian
            && Mathf.Abs(player.x - Crossing.x) < 1.7f
            && Mathf.Abs(player.y - RoadZ) < 4.0f;
        bool occupied = pedestrian && RoadOccupied(player);
        foreach (var a in state.people)
        {
            occupied |= RoadOccupied(a.position);
            request |= CrossEdge(a.node, a.next) && (a.position - Places[a.node]).sqrMagnitude < 1;
        }
        SignalStep(dt, request, occupied);
        CartStep(dt, player, pedestrian);
        for (int i = 0; i < actors; i++)
            previous[i] = state.people[i].position;
        OnCrossing = InShelter = QueueLength = AtCounter = 0;
        for (int i = 0; i < actors; i++)
            MoveCitizen(i, dt, weather, player);
        Service(dt);
        district?.Signals(Signal);
    }

    static bool CrossEdge(int a, int b) =>
        a == (int)SouthCurb && b == (int)NorthCurb || a == (int)NorthCurb && b == (int)SouthCurb;

    static bool RoadOccupied(Vector2 pt) =>
        Mathf.Abs(pt.x - Crossing.x) < 1.95f && Mathf.Abs(pt.y - RoadZ) < 2.58f;

    void SignalStep(float dt, bool request, bool occupied)
    {
        state.phaseTime += dt;
        QuayInterval next = Signal;
        switch (Signal)
        {
            case QuayInterval.Freight:
                if ((request || occupied) && state.phaseTime >= 4.5f)
                    next = QuayInterval.Caution;
                break;
            case QuayInterval.Caution:
                if (state.phaseTime >= 1.45f)
                    next = QuayInterval.Clearing;
                break;
            case QuayInterval.Clearing:
                bool clear = true;
                foreach (float d in state.cartDistance)
                    if (Mathf.Abs(Lane(d).x - Crossing.x) < 2.75f)
                        clear = false;
                if (clear && state.phaseTime >= .55f)
                {
                    next = QuayInterval.Walk;
                    state.pedestrianPhases++;
                }
                break;
            case QuayInterval.Walk:
                if (state.phaseTime >= 6.0f)
                    next = QuayInterval.Finishing;
                break;
            case QuayInterval.Finishing:
                if (!occupied && state.phaseTime >= 2.0f)
                    next = QuayInterval.Freight;
                break;
        }
        if (next != Signal)
        {
            state.interval = next;
            state.phaseTime = 0;
        }
    }

    internal static Vector2 Lane(float distance)
    {
        float straight = Right - Left,
            turn = Mathf.PI * Radius,
            d = Mathf.Repeat(distance, Circuit);
        if (d < straight)
            return new Vector2(Left + d, RoadZ - Radius);
        if ((d -= straight) < turn)
        {
            float a = d / Radius;
            return new Vector2(Right + Mathf.Sin(a) * Radius, RoadZ - Mathf.Cos(a) * Radius);
        }
        if ((d -= turn) < straight)
            return new Vector2(Right - d, RoadZ + Radius);
        float b = (d - straight) / Radius;
        return new Vector2(Left - Mathf.Sin(b) * Radius, RoadZ + Mathf.Cos(b) * Radius);
    }

    void CartStep(float dt, Vector2 player, bool pedestrian)
    {
        MovingCarts = StoppedCarts = 0;
        float eastLine = Crossing.x - Left - 3.68f;
        float westLine = Right - Left + Mathf.PI * Radius + Right - Crossing.x - 3.68f;
        for (int i = 0; i < 2; i++)
        {
            float d = state.cartDistance[i];
            Vector2 p = Lane(d),
                dir = (Lane(d + .20f) - p).normalized;
            float speed = i == 0 ? 2.55f : 2.81f;
            float limit = Mathf.Min(
                Mathf.Repeat(eastLine - d, Circuit),
                Mathf.Repeat(westLine - d, Circuit)
            );
            if (Signal == QuayInterval.Freight)
                limit = Circuit;
            limit = Mathf.Min(
                limit,
                Mathf.Max(0, Mathf.Repeat(state.cartDistance[1 - i] - d, Circuit) - 3.15f)
            );
            Vector2 walk = player - p;
            float head = Vector2.Dot(walk, dir);
            if (
                pedestrian
                && head >= 0
                && head < 6
                && Mathf.Abs(walk.x * dir.y - walk.y * dir.x) < .88f
            )
                limit = Mathf.Min(limit, Mathf.Max(0, head - 1.65f));
            float target = Mathf.Min(speed, Mathf.Sqrt(2 * 3.0f * Mathf.Max(0, limit - .025f)));
            float v = Mathf.MoveTowards(
                state.cartSpeed[i],
                target,
                (target < state.cartSpeed[i] ? 3.35f : 1.35f) * dt
            );
            float step = Mathf.Min(limit, v * dt);
            state.cartDistance[i] = Mathf.Repeat(d + step, Circuit);
            state.cartSpeed[i] = step / dt;
            Vector2 n = Lane(state.cartDistance[i]);
            if ((p.x - Crossing.x) * (n.x - Crossing.x) < 0)
                state.vehiclePasses++;
            if (state.cartSpeed[i] < .15f)
                StoppedCarts++;
            else if (state.cartSpeed[i] > .60f)
                MovingCarts++;
            var tangent = (Lane(state.cartDistance[i] + .15f) - n).normalized;
            district?.Cart(i, n, tangent, state.cartSpeed[i], target < speed - .3f, dt);
        }
    }

    QuayStop Appointment(int slot, FirstLightCivicState.Resident a)
    {
        if (a.shelter)
            return a.position.y < RoadZ ? HomeCover
                : slot == 0 ? Bar
                : Awning;
        if (!CafeOpen)
            a.ticket = 0;
        if (slot == 0)
            return CafeOpen || ReturnShift ? Bar : Home;
        if (a.ticket > 0)
            return QueueStop(a.ticket);
        if (Shift == QuayShift.NightWatch)
            return slot == 3 || slot == 4
                ? a.cargo
                    ? Crane
                    : Warehouse
                : slot == 8 && a.itinerary % 2 == 0
                    ? Crane
                    : Home;
        if (slot == 3 || slot == 4)
            return a.cargo ? Crane : Warehouse;
        int leg = a.itinerary % 4;
        bool coffee =
            Shift == QuayShift.FirstShift ? leg == 0 || leg == 3 && slot == 1
            : Shift == QuayShift.Lunch || Shift == QuayShift.Supper ? leg == 0 || leg == 2
            : leg == 3;
        if (coffee && !a.cup)
        {
            // Queue order survives save/load and a worker never walks ahead of an earlier order.
            a.ticket = ++state.nextTicket;
            return QueueStop(a.ticket);
        }
        if (Shift == QuayShift.Lunch || Shift == QuayShift.Supper)
            return leg == 1 ? Terrace
                : leg == 3 ? Home
                : Boardwalk;
        if (leg == 1)
            return slot % 3 == 0 ? Crane
                : slot % 3 == 1 ? Warehouse
                : Street;
        if (leg == 2)
            return slot % 2 == 0 ? Home : Boardwalk;
        return slot % 2 == 0 ? Street : Terrace;
    }

    QuayStop QueueStop(int ticket)
    {
        int before = 0;
        foreach (var a in state.people)
            if (a.ticket > 0 && a.ticket < ticket)
                before++;
        return before == 0 ? Counter
            : before == 1 ? QueueNext
            : before == 2 ? QueueBack
            : CafeDoor;
    }

    static Vector2 StopFor(int slot, QuayStop node)
    {
        Vector2 p = Places[(int)node];
        if (node == SouthCurb || node == NorthCurb)
            p.x += (slot % 3 - 1) * .38f;
        else if (node == Awning || node == HomeCover || node == Home || node == Terrace)
            p += new Vector2((slot % 3 - 1) * .83f, (slot / 3 - 1) * .56f);
        else if (node == Warehouse || node == Crane || node == Street)
            p += new Vector2((slot % 2 - .5f) * .82f, (slot % 3 - 1) * .59f);
        return p;
    }

    void MoveCitizen(int slot, float dt, float weather, Vector2 player)
    {
        var a = state.people[slot];
        if (weather > .71f && slot != 0 || weather < .45f)
            a.shelter = weather > .71f;
        if (a.shelter)
            a.ticket = 0;
        var goal = Appointment(slot, a);
        bool arrived = Vector2.Distance(a.position, StopFor(slot, (QuayStop)a.next)) < .38f;
        if (arrived)
        {
            a.node = a.next;
            a.crossing = false;
            if (a.node != (int)goal)
            {
                a.dwell = 0;
                // Customers leave to the side so that the next order can come forward.
                a.next =
                    a.node == (int)Counter && goal != Counter && goal != QueueNext
                        ? (int)CafeExit
                        : Next[a.node, (int)goal];
            }
        }
        bool atJob = arrived && a.node == (int)goal && a.next == a.node;
        actions[slot] =
            a.cup ? QuayAct.Cup
            : a.cargo ? QuayAct.Carry
            : QuayAct.Street;
        if (slot == 0 && atJob && goal == Bar)
            actions[slot] = QuayAct.Pour;
        if (atJob && a.shelter)
        {
            actions[slot] = a.cup ? QuayAct.Cup : QuayAct.Rest;
            InShelter++;
        }
        if (atJob && !a.shelter && (goal == Warehouse || goal == Crane))
            actions[slot] = slot == 3 || slot == 4 ? QuayAct.Load : QuayAct.Inspect;
        if (a.ticket > 0)
            QueueLength++;
        if (atJob && goal == Counter && a.ticket > 0)
        {
            AtCounter++;
            if (Serving > .65f)
                actions[slot] = QuayAct.Receive;
        }
        if (atJob && !a.shelter && a.ticket == 0 && slot != 0)
        {
            a.dwell += dt;
            float stay =
                Shift == QuayShift.NightWatch && goal == Home ? 35
                : slot == 3 || slot == 4 ? 4.2f
                : 3.2f + slot % 4;
            if (a.dwell >= stay)
            {
                a.dwell = 0;
                a.itinerary++;
                if (goal == Crane && a.cargo)
                {
                    a.cargo = false;
                    state.deliveries++;
                }
                else if (goal == Warehouse && (slot == 3 || slot == 4))
                    a.cargo = true;
                else
                    a.cup = false;
            }
        }
        bool waiting = false;
        if (CrossEdge(a.node, a.next))
        {
            // A person admitted on WALK finishes even if the lamps change. A jostle at a
            // crowded curb does not give a waiting worker permission to enter the live lane.
            if (WalkLight)
                a.crossing = true;
            waiting = !a.crossing;
        }
        Vector2 delta = StopFor(slot, (QuayStop)a.next) - a.position;
        float maxSpeed = weather > .65f ? 1.86f : 1.18f + slot % 4 * .115f;
        Vector2 move =
            atJob || waiting ? Vector2.zero : Vector2.ClampMagnitude(delta * 3.1f, maxSpeed);
        for (int i = 0; i < Count; i++)
        {
            if (i == slot)
                continue;
            Vector2 apart = a.position - previous[i];
            float d = apart.magnitude;
            if (d < .75f && d > .001f)
                move += apart * (Mathf.Min(.8f, .75f - d) * 1.9f / d);
        }
        Vector2 away = a.position - player;
        float near = away.magnitude;
        if (near > .0001f && near < .87f)
            move += away * ((.87f - near) * 2 / near);
        a.velocity = Vector2.MoveTowards(
            a.velocity,
            Vector2.ClampMagnitude(move, maxSpeed),
            dt * 3.9f
        );
        Vector2 actual = a.velocity * dt;
        if (quay != null && actual.sqrMagnitude > .000001f)
        {
            Vector3 from = World(a.position, .90f),
                to = World(a.position + actual, .90f);
            if (quay.Constrain(from, to, .22f, out var corrected))
            {
                Vector3 local = quay.Local(corrected);
                actual = new Vector2(local.x, local.z) + FirstLightQuay.Anchor - a.position;
                a.velocity = actual / dt;
            }
        }
        a.position += actual;
        a.gait += actual.magnitude / 1.55f;
        TotalWalking += actual.magnitude;
        if (RoadOccupied(a.position))
            OnCrossing++;
        if (a.velocity.sqrMagnitude > .04f)
            a.heading = a.velocity.normalized;
        else if (goal == Bar)
            a.heading = Vector2.left;
        else if (goal == Counter || goal == QueueNext)
            a.heading = Vector2.right;
        else if (waiting)
            a.heading = (slot % 2 == 0 ? Vector2.right : Vector2.left);
        else if (goal == Crane)
            a.heading = new Vector2(-.6f, .8f);
    }

    void Service(float dt)
    {
        var steward = state.people[0];
        if (
            !CafeOpen
            || steward.node != (int)Bar
            || steward.next != (int)Bar
            || (steward.position - ServiceCounter).sqrMagnitude > 1.0f
        )
        {
            state.service = 0;
            return;
        }
        for (int i = 1; i < Count; i++)
        {
            var a = state.people[i];
            if (
                a.ticket <= 0
                || a.node != (int)Counter
                || a.next != (int)Counter
                || (a.position - CustomerCounter).sqrMagnitude > .62f * .62f
                || QueueStop(a.ticket) != Counter
            )
                continue;
            state.service += dt;
            if (state.service >= 3.2f)
            {
                state.service = 0;
                a.ticket = 0;
                a.cup = true;
                a.itinerary++;
                a.dwell = 0;
                state.served++;
            }
            return;
        }
        state.service = 0;
    }

    public void Dispose()
    {
        district?.Dispose();
        district = null;
        quay = null;
    }
}
