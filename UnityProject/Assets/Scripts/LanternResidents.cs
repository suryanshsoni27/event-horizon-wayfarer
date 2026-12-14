using System;
using UnityEngine;
using Duty = LanternDuty;

// The exchange, the public terraces and the stair are simulated in the same moving frame
// as the quay. No walkers are teleported between neighbourhood appointments.
public sealed class LanternResidents : IDisposable
{
    sealed class Person
    {
        internal readonly string Name;
        internal readonly int Model;
        internal readonly Duty Job;
        internal readonly Vector2[] Route;
        internal readonly int Partner;
        internal readonly float Pace;
        internal DawnportCrowd.Rig Rig;
        internal Vector2 At,
            Previous,
            Velocity,
            Facing;
        internal int Next;
        internal float Wait,
            Gait,
            Reply;
        internal bool Sheltered,
            HasVoice;

        internal Person(
            string name,
            int model,
            Duty job,
            Vector2 at,
            Vector2 direction,
            Vector2[] route = null,
            int next = 0,
            int partner = -1
        )
        {
            Name = name;
            Model = model;
            Job = job;
            Route = route;
            Next = next;
            At = Previous = at;
            Partner = partner;
            Facing = direction;
            Pace = 1.16f + 0.085f * (model % 6);
            Gait = Mathf.Repeat(model * 0.443f, 1);
        }
    }

    // One-way climbing and descending lanes prevent head-on swaps on the narrow causeway.
    // The public square has a tree well in the middle and sheltered arcades on two sides.
    static Vector2 P(float x, float z) => new Vector2(x, z);

    static readonly Vector2[] StairRoute =
    {
        P(13.72f, -4.16f),
        P(13.72f, -26.5f),
        P(8.61f, -27.2f),
        P(8.98f, -36.22f),
        P(11.75f, -37.24f),
        P(15.23f, -35.9f),
        P(15.18f, -25.8f),
        P(15.08f, -4.15f),
    };
    static readonly Vector2[] Arcade =
    {
        P(12.12f, -37.08f),
        P(3.6f, -35.98f),
        P(-3.52f, -35.55f),
        P(-11.57f, -35.02f),
        P(-13.58f, -33.2f),
        P(-10.04f, -30.47f),
        P(-10.34f, -27.02f),
        P(2, -26.8f),
        P(10.09f, -26.41f),
        P(14.81f, -30.88f),
        P(14.75f, -35.9f),
    };
    static readonly Vector2[] InnerRing =
    {
        P(9.15f, -37.25f),
        P(11.8f, -33.91f),
        P(11.1f, -29.88f),
        P(6.65f, -28.35f),
        P(2.13f, -28.13f),
        P(-0.24f, -31.4f),
        P(1.29f, -34.87f),
        P(6.79f, -34.92f),
    };
    static readonly Vector2[] Workshop =
    {
        P(-10.36f, -33.87f),
        P(-7.3f, -34.1f),
        P(-3.68f, -33.64f),
        P(-1.47f, -31.38f),
        P(-3.13f, -27.85f),
        P(-9, -27.72f),
        P(-13.48f, -26.89f),
        P(-10.18f, -31.58f),
    };
    readonly Person[] people =
    {
        new Person("Oran Vale", 78, Duty.Dispatcher, P(-1.5f, -42.1f), Vector2.up),
        new Person("Tiri Oss", 74, Duty.Shopper, P(8, -32.9f), Vector2.right, partner: 2),
        new Person("Daya Pell", 67, Duty.Commuter, P(9.19f, -32.73f), Vector2.left, partner: 1),
        new Person("Uhro West", 56, Duty.Porter, P(13.72f, -14), Vector2.down, StairRoute, 1),
        new Person("Yin Bera", 80, Duty.Commuter, P(15.1f, -18.85f), Vector2.up, StairRoute, 7),
        new Person("Lieve Arran", 79, Duty.Passenger, P(-9.28f, -37.69f), Vector2.up, partner: 6),
        new Person("Cal Vas", 64, Duty.Passenger, P(-8.12f, -37.69f), Vector2.up, partner: 5),
        new Person(
            "Tycho Sey",
            59,
            Duty.Photographer,
            P(8.67f, -28.84f),
            Vector2.left,
            InnerRing,
            3
        ),
        new Person("Rue Kav", 49, Duty.Inspector, P(5.1f, -36.15f), Vector2.left, Arcade, 1),
        new Person("Gwen Rill", 93, Duty.Performer, P(-6.4f, -30.7f), Vector2.right),
        new Person("Rohan Nel", 84, Duty.Caller, P(-12.63f, -31.64f), Vector2.right),
        new Person("Nira Foil", 63, Duty.Shopper, P(-2.4f, -30.2f), Vector2.up, Workshop, 4),
        new Person("Neve Crow", 69, Duty.Commuter, P(10.23f, -36.8f), Vector2.up, InnerRing, 1),
        new Person("Aer Su", 86, Duty.Porter, P(-7.5f, -35.03f), Vector2.left, Arcade, 3),
        new Person("Juno Low", 55, Duty.Inspector, P(13.72f, -6.25f), Vector2.down, StairRoute, 1),
        new Person(
            "Torren Al",
            89,
            Duty.Photographer,
            P(-8.1f, -28.03f),
            Vector2.left,
            Workshop,
            6
        ),
        new Person("Lera Boh", 68, Duty.Shopper, P(1.09f, -28.51f), Vector2.down, InnerRing, 5),
        new Person("Nai Faro", 72, Duty.Caller, P(13.7f, -37.38f), Vector2.up),
        new Person("Ilse Mon", 65, Duty.Commuter, P(-11.38f, -27.04f), Vector2.right, Arcade, 7),
        new Person("Rhea Way", 61, Duty.Shopper, P(15.12f, -27.14f), Vector2.up, StairRoute, 7),
        new Person("Ro Lase", 102, Duty.Commuter, P(-4.15f, -30.85f), Vector2.left, partner: 21),
        new Person("Noor Hel", 82, Duty.Shopper, P(-3.08f, -30.27f), Vector2.left, partner: 20),
        new Person("Ravi Kin", 98, Duty.Porter, P(4.53f, -26.48f), Vector2.right, Arcade, 8),
        new Person(
            "Elda Ruiz",
            77,
            Duty.Photographer,
            P(0.61f, -34.3f),
            Vector2.right,
            InnerRing,
            7
        ),
    };

    readonly FirstLightQuay quay;
    readonly LanternWardrobe wardrobe;
    int fitted,
        disposition,
        phase;
    float clock;
    bool wet,
        evening;

    public int Count { get; private set; }
    public int MovingCount { get; private set; }
    public int PairCount { get; private set; }
    public int ShelteringCount { get; private set; }
    public float Travel { get; private set; }
    public Vector3 ClerkEyes => people[0].Rig.Eyes;
    public Vector3 ClerkForward => people[0].Rig.Root.forward;
    public float LocalVoice { get; set; } = -1;
    public int LastSpeakerIndex { get; private set; } = -1;
    public Vector3 LastSpeaker =>
        LastSpeakerIndex >= 0 ? people[LastSpeakerIndex].Rig.Eyes : ClerkEyes;
    public string LastSpeakerName => LastSpeakerIndex >= 0 ? people[LastSpeakerIndex].Name : "";
    public bool LastSpeakerFemale =>
        LastSpeakerIndex >= 0 && DawnportWorkwear.Female(people[LastSpeakerIndex].Model);
    public string LastSpeakerRole =>
        LastSpeakerIndex >= 0 ? people[LastSpeakerIndex].Job.ToString() : "";

    public float ClerkGap => people[0].Rig.ClerkGap;

    public Vector3 OfferCentre(float time) => people[0].Rig.OfferCentre(time);

    public LanternResidents(FirstLightQuay quay, int quality)
    {
        this.quay = quay;
        wardrobe = new LanternWardrobe();
        // The dispatcher must be available on the same frame as a restored conversation.
        Fit(0);
        Count = 1;
    }

    void Fit(int i)
    {
        var a = people[i];
        a.Rig = wardrobe.Dress(quay.Root, a.Name, a.Model, a.Job, i);
        a.Rig.Root.localPosition = Feet(a);
        a.Rig.Root.localRotation = Quaternion.LookRotation(new Vector3(a.Facing.x, 0, a.Facing.y));
        fitted++;
    }

    public void SelectDaya()
    {
        LastSpeakerIndex = 2;
        people[2].Reply = 4.6f;
    }

    public void AddressClerk(Vector3 listenerEyes, float talking, float gestureTime) =>
        people[0].Rig.Attend(listenerEyes, talking, gestureTime);

    Vector3 Feet(Person a)
    {
        float height = quay.LanternHeight(a.At.y);
        if (a.At.y > -7.50f)
            height += 0.024f;
        return new Vector3(a.At.x, height, a.At.y);
    }

    static bool Covered(Vector2 p) => (p.x < -13.18f && p.y < -27.4f) || (p.x > 7 && p.y < -36.76f);

    void Walk(Person a, int id, Vector2 focus, float dt)
    {
        a.Reply = Mathf.Max(0, a.Reply - dt);
        a.Wait = Mathf.Max(0, a.Wait - dt);
        a.Sheltered = false;
        if (a.Route == null)
            return;
        bool duty = a.Job == Duty.Porter || a.Job == Duty.Inspector;
        bool rush = disposition == 1 && phase > 0 && phase < 3 && duty;
        Vector2 goal = a.Route[a.Next];
        var delta = goal - a.At;
        if (delta.sqrMagnitude < 0.115f)
        {
            if (Covered(a.At) && !duty && (wet || evening))
            {
                a.Sheltered = wet;
                if (wet)
                    a.Wait = 1;
                else if (a.Wait <= 0)
                    a.Wait = 4.2f + id % 4;
            }
            else if (!rush && a.Wait <= 0 && ((a.Next + id) % 4 == 0 || Covered(a.At)))
                a.Wait = duty ? 1.7f : 2.7f + id % 4;
            if (!wet || duty || !a.Sheltered)
                a.Next = (a.Next + 1) % a.Route.Length;
        }
        float pace =
            a.Pace
            * (
                rush ? 1.23f
                : wet ? 1.16f
                : evening ? 0.86f
                : 1
            );
        bool pause = a.Reply > 0 || a.Wait > 0;
        Vector2 steer = pause ? Vector2.zero : (a.Route[a.Next] - a.At).normalized * pace;
        Vector2 correction = Vector2.zero;
        Vector2 forward = steer.normalized;
        Vector2 right = new Vector2(forward.y, -forward.x);
        for (int j = 1; j < Count; j++)
        {
            if (j == id)
                continue;
            var separation = a.At - people[j].Previous;
            if (separation.sqrMagnitude > 2.56f)
                continue;
            float d = Mathf.Max(0.001f, separation.magnitude);
            correction += separation / d * Mathf.Max(0, 0.87f - d) * 3.65f;
            // Anticipate the next half second. Pick the open shoulder before two
            // walkers catch in a symmetric face-to-face standstill.
            if (!pause && Vector2.Dot(separation, forward) < 0)
            {
                float side = Vector2.Dot(separation, right);
                float room = 1 - Mathf.Clamp01(Mathf.Abs(side) / 0.83f);
                float sign = side < -0.11f ? -1 : 1;
                if (a.At.x < -13 && right.x * sign < 0 || a.At.x > 15.1f && right.x * sign > 0)
                    sign = -sign;
                correction += right * (sign * room * (1.62f - d) * 1.49f);
            }
        }
        var away = a.At - focus;
        if (away.sqrMagnitude < 1.32f * 1.32f)
            correction += away.normalized * (1.32f - away.magnitude) * 2.7f;
        a.Velocity = Vector2.MoveTowards(
            a.Velocity,
            Vector2.ClampMagnitude(steer + correction, pace),
            dt * (pause ? 6 : 3.9f)
        );
        Vector2 next = a.At + a.Velocity * dt;
        // Keep the next step outside the neighbouring body. Resolve against neighbours
        // already stepped and unstepped in this tick, so narrow entrances remain stable.
        for (int j = 1; j < Count; j++)
        {
            if (j == id)
                continue;
            var separation = next - people[j].At;
            if (separation.sqrMagnitude >= 0.61f * 0.61f)
                continue;
            var direction = separation.sqrMagnitude > 0.00001f ? separation.normalized : right;
            next = people[j].At + direction * 0.61f;
        }
        if (next.y > -24.5f)
        {
            if (a.Route != StairRoute)
                next.y = -24.7f;
            else
                next.x = Mathf.Clamp(next.x, 13.40f, 15.60f);
        }
        // Leave the doorway, tree bed and station furniture a full shoulder of clearance.
        var gate = next - P(-13.48f, -29.37f);
        if (gate.sqrMagnitude < 2.09f * 2.09f)
            next.x = Mathf.Max(next.x, -13.48f + Mathf.Sqrt(2.09f * 2.09f - gate.y * gate.y));
        var tree = P(4.5f, -31.4f);
        var offset = next - tree;
        if (offset.sqrMagnitude < 2.57f * 2.57f)
            next = tree + offset.normalized * 2.57f;
        next.y = Mathf.Clamp(next.y, -37.44f, -3.87f);
        next.x = Mathf.Clamp(next.x, -13.72f, 15.70f);
        var move = next - a.At;
        float stride = move.magnitude;
        if (stride > 0.0001f)
        {
            a.Gait = Mathf.Repeat(a.Gait + stride / (duty ? 1.34f : 1.52f), 1);
            if (a.Velocity.sqrMagnitude > 0.0625f)
                a.Facing = move / stride;
        }
        a.At = next;
        Travel += stride;
    }

    public void Tick(
        float dt,
        Vector3 focus,
        int quality,
        float rain,
        float minutes,
        int disposition,
        int phase
    )
    {
        this.disposition = disposition;
        this.phase = phase;
        wet = rain > (wet ? 0.41f : 0.63f);
        evening = minutes >= 18 * 60 || minutes < 5 * 60;
        var local = quay.Local(focus);
        var player = P(local.x, local.z);
        int target =
            quality == 0 ? 12
            : quality == 1 ? 18
            : people.Length;
        // Saltglass has an opaque inland wall. Keep the appointments advancing without
        // building hidden skeletons. The cages populate progressively as the lift descends.
        bool upstairs =
            local.y > 13
            && local.y < 19
            && local.x > -7
            && local.x < 7
            && local.z > -6
            && local.z < 7.6f;
        for (int n = 0; n < 2 && fitted < target && !upstairs; n++)
            Fit(fitted);
        Count = target;
        int drawing = upstairs ? 0 : Mathf.Min(fitted, target);
        for (int i = drawing; i < fitted; i++)
            if (people[i].Rig.Root.gameObject.activeSelf)
                people[i].Rig.Root.gameObject.SetActive(false);
        MovingCount = PairCount = ShelteringCount = 0;
        KilnShift(local, dt);
        dt = Mathf.Clamp(dt, 0, 0.12f);
        clock += dt;
        for (int i = 0; i < Count; i++)
            people[i].Previous = people[i].At;
        for (int i = 0; i < Count; i++)
        {
            var a = people[i];
            Walk(a, i, player, dt);
            float speed = dt > 0.00001f ? Vector2.Distance(a.At, a.Previous) / dt : 0;
            if (speed > 0.2f)
                MovingCount++;
            if (a.Sheltered)
                ShelteringCount++;
            if (i >= drawing)
                continue;
            bool voiced = i == LastSpeakerIndex && LocalVoice >= 0;
            if (voiced || a.HasVoice)
            {
                if (!voiced)
                    a.Reply = 0;
                a.HasVoice = voiced;
                a.Rig.Attend(
                    focus + quay.Root.up * 1.55f,
                    voiced ? LocalVoice : 0,
                    voiced ? 4.6f - a.Reply : -1
                );
            }
            bool reply = a.Reply > 0 || voiced;
            if (i == 2 && quay.LineActive)
            {
                // Reuse Daya’s actual rig with the same clothing, voice and facial tracks.
                // She occupies exactly one place throughout the trip and timed casting.
                var pos = quay.DayaFeet;
                var toPlayer = local - pos;
                Vector2 look =
                    quay.DayaWalkSpeed > .05f
                        ? quay.DayaWalking
                        : new Vector2(toPlayer.x, toPlayer.z).normalized;
                float range = toPlayer.magnitude;
                a.Rig.Render(
                    pos,
                    look,
                    quay.DayaWalkSpeed,
                    quay.DayaStride,
                    voiced,
                    dt,
                    range,
                    attention: range < 4 ? focus + quay.Root.up * 1.55f : null
                );
                continue;
            }
            bool paired =
                a.Partner >= 0 && a.Partner < drawing && !(a.Partner == 2 && quay.LineActive);
            Vector2 face = a.Facing;
            Vector3? interest = null;
            if (paired)
            {
                var toward = (people[a.Partner].At - a.At).normalized;
                interest = people[a.Partner].Rig.Eyes;
                if (a.Job == Duty.Passenger)
                    toward = Vector2.Lerp(Vector2.up, toward, 0.28f);
                face = toward;
                float beat = Mathf.Repeat(clock + Mathf.Min(i, a.Partner) * 0.73f, 8.8f);
                bool turn = i < a.Partner ? beat < 3.52f : beat > 4.01f && beat < 8.21f;
                turn &= people[a.Partner].Reply <= 0;
                if (turn && !reply)
                    PairCount++;
                reply |= turn;
            }
            else if (a.Sheltered)
                face = a.At.x < 0 ? Vector2.right : Vector2.up;
            if (a.Reply > 0)
            {
                var toward = (player - a.At).normalized;
                face = a.Job == Duty.Passenger ? Vector2.Lerp(Vector2.up, toward, 0.245f) : toward;
                interest = focus + quay.Root.up * 1.55f;
            }
            else if (
                i != 0
                && !paired
                && a.Route != null
                && speed < 0.15f
                && (player - a.At).sqrMagnitude < 5f
            )
                face = player - a.At;
            var point = Feet(a);
            float slope = Mathf.Clamp01(Mathf.Min(-a.At.y - 7.50f, a.At.y + 24.50f) * 2.4f);
            Vector3 up = quay.Root.TransformDirection(new Vector3(0, 1, 0.30f * slope).normalized);
            float distance = Vector3.Distance(point, local);
            a.Rig.Render(
                point,
                face,
                speed,
                a.Gait,
                reply,
                dt,
                distance,
                surfaceNormal: up,
                attention: interest
            );
        }
    }

    public int NearbySpeaker(Vector3 playerFeet)
    {
        int nearest = -1;
        float range = 2.3f * 2.3f;
        Vector3 at = quay.Local(playerFeet);
        for (int i = 1; i < Mathf.Min(Count, fitted); i++)
        {
            if (!people[i].Rig.Root.gameObject.activeSelf)
                continue;
            float d2 = (Feet(people[i]) - at).sqrMagnitude;
            if (d2 >= range)
                continue;
            nearest = i;
            range = d2;
        }
        return nearest;
    }

    public bool TryChat(Vector3 playerFeet, out string response)
    {
        response = null;
        int nearest = NearbySpeaker(playerFeet);
        if (nearest < 0)
            return false;
        LastSpeakerIndex = nearest;
        var a = people[nearest];
        a.Reply = 4.6f;
        string text;
        if (wet && a.Sheltered)
            text = "Come under here. This awning held through the last tide.";
        else if (disposition == 1 && phase >= 3)
            text =
                nearest % 2 == 0
                    ? "The clinic lights just came on. I can finally call my sister."
                    : "My grandfather’s down there. I owe you a ferry ticket.";
        else if (disposition == 2 && phase >= 3)
            text =
                nearest % 2 == 0
                    ? "The station clock skipped a beat. Did you feel it?"
                    : "Oran's been replaying that tape since you left.";
        else if (disposition == 1)
            text =
                nearest % 2 == 0
                    ? "Nobody heard the siren in the net loft. Your warning got us out."
                    : "Blue windows at the top. Oran's keeping the last battery for the clinic.";
        else if (disposition == 2)
            text =
                nearest % 2 == 0
                    ? "They say the pier heard tomorrow’s last ferry before it sailed."
                    : "There's still a light in the exchange. Oran never takes the last train.";
        else
            text =
                a.Job == Duty.Passenger
                    ? "We keep missing the tram. Best seats on the square, though."
                    : "The exchange is upstairs. You can hear the relay hum through the floor.";
        response = a.Name + " · " + text;
        return true;
    }

    DawnportCrowd.Rig furnaceWorker,
        batchRunner;

    void KilnShift(Vector3 player, float dt)
    {
        bool near = (player - FirstLightQuay.WorksStop).sqrMagnitude < 65 * 65;
        if (!near)
        {
            if (furnaceWorker != null && furnaceWorker.Root.gameObject.activeSelf)
            {
                furnaceWorker.Root.gameObject.SetActive(false);
                batchRunner.Root.gameObject.SetActive(false);
            }
            return;
        }
        furnaceWorker ??= wardrobe.Dress(
            quay.Root,
            "Glassworks / annealing lead",
            94,
            Duty.Inspector,
            8
        );
        batchRunner ??= wardrobe.Dress(
            quay.Root,
            "Glassworks / batch carrier",
            63,
            Duty.Porter,
            12
        );
        var station = FirstLightQuay.WorksStop;
        float ct = Mathf.Sin(clock * .52f);
        var furnace = station + new Vector3(-6.3f, 0, -11.2f);
        var porter = station + new Vector3(5.72f + 3.16f * ct, 0, -4.74f);
        furnaceWorker.Render(
            furnace,
            new Vector2(-1, -.61f),
            0,
            0,
            ct > .1f,
            dt,
            (furnace - player).magnitude
        );
        batchRunner.Render(
            porter,
            Mathf.Cos(clock * .52f) > 0 ? Vector2.right : Vector2.left,
            1.64f * Mathf.Abs(Mathf.Cos(clock * .52f)),
            Mathf.Repeat(ct * 2.2f, 1),
            false,
            dt,
            (porter - player).magnitude
        );
    }

    public void Dispose()
    {
        furnaceWorker?.Dispose();
        batchRunner?.Dispose();
        for (int i = 0; i < fitted; i++)
            people[i].Rig.Dispose();
        wardrobe.Dispose();
    }
}
