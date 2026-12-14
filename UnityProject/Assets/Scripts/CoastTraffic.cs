using UnityEngine;
using static GlassCoast;

internal sealed partial class CoastViaduct
{
    sealed class Traveller
    {
        public int link,
            sign,
            destination;
        public float s,
            speed,
            cruise;
        public Vector2 location;
        public Quaternion facing;
        public DawnportFleet.Car model;
    }

    readonly Traveller[] cars = new Traveller[68];
    DawnportFleet fleet;
    FirstLightLighting lighting;
    readonly DawnportFleet.Car[] motorPool = new DawnportFleet.Car[3];
    public float TrafficMetres { get; private set; }
    float clock,
        solarMinute = 404;
    readonly ListCache visibility = new ListCache();

    sealed class ListCache
    {
        readonly System.Collections.Generic.List<Transform> minor =
            new System.Collections.Generic.List<Transform>();
        float refresh;

        public void Include(Transform t) => minor.Add(t);

        public void Refresh(float dt, Vector3 position, int quality)
        {
            refresh -= dt;
            if (refresh > 0)
                return;
            refresh = .28f;
            float range =
                quality == 0 ? 410
                : quality == 1 ? 580
                : 735;
            foreach (var t in minor)
            {
                float far = t.gameObject.activeSelf ? range + 45 : range;
                bool show = (t.position - position).sqrMagnitude < far * far;
                if (t.gameObject.activeSelf != show)
                    t.gameObject.SetActive(show);
            }
        }
    }

    int playerModel = -1;
    public int Moving { get; private set; }

    public Vector3 Starlight { get; private set; }

    public void SetOrbital(bool active)
    {
        if (Valid)
            root.gameObject.SetActive(!active);
        if (!active)
            return;
        lighting?.Dispose();
        lighting = null;
        var key = GameObject.Find("Warm key");
        Starlight = key ? -key.transform.forward : DawnportLayout.Up;
    }

    void BuildTraffic()
    {
        fleet = new DawnportFleet();
        for (int k = 0; k < cars.Length; k++)
        {
            int id = k % Links.Length;
            if (id == Spur)
                id = k % 2 == 0 ? 14 : 0;
            var link = Links[id];
            var c = cars[k] = new Traveller
            {
                link = id,
                sign = (k / Links.Length) % 2 == 0 ? 1 : -1,
                s = link.Length * (.125f + .23f * (k / Links.Length)),
                speed = 14,
                cruise = 16 + (k * 7 % 9),
                destination = (k * 13 + 3) % Harbour,
            };
            c.location = link.At(c.s, c.sign * 2.78f);
            c.facing = Facing(id, c.s) * Quaternion.Euler(0, c.sign == 1 ? 0 : 180, 0);
        }
    }

    public void Tick(
        float dt,
        Vector3 player,
        int quality,
        float rain,
        bool drive,
        bool motion,
        int sky = 0,
        bool skyray = false
    )
    {
        clock += dt;
        if ((drive || skyray) && !HasSound)
            BuildSound();
        SoundLight(skyray && HasSound, quality);
        if (HasSound)
        {
            TickHarbourFleet(dt, player, quality);
            TickSkyTransit(dt, player, quality);
            TickQuayLife(dt, player, quality);
        }
        visibility.Refresh(dt, player, quality);
        if (drive)
        {
            if (lighting == null && skyray)
                solarMinute = 1069;
            lighting ??= new FirstLightLighting();
            lighting.Motion = motion;
            float target =
                sky == 1 ? 1188
                : sky == 2 ? 563
                : skyray ? 1069 + Mathf.Sin(clock * 0.015f) * 12
                : 404 + Mathf.Sin(clock * .009f) * 41;
            solarMinute = Mathf.MoveTowards(solarMinute, target, dt * 238);
            lighting.Tick(solarMinute, rain, skyray);
        }
        else if (lighting != null)
        {
            lighting.Dispose();
            lighting = null;
        }
        foreach (var r in rotors)
            r.Rotate(0, 0, (motion ? 23 : 8) * dt, Space.Self);
        ShiftChange(dt, player, rain);
        Vector2 chart = Chart(player);
        Moving = 0;
        float radius =
            quality <= 0 ? 196
            : quality <= 2 ? 305
            : 405;
        for (int k = 0; k < cars.Length; k++)
        {
            var c = cars[k];
            var link = Links[c.link];
            int node = c.sign > 0 ? link.B : link.A;
            float remaining = c.sign > 0 ? link.Length - c.s : c.s;
            Vector2 f = link.Tangent(c.s) * c.sign;
            float gap = 100;
            void Yield(Vector2 other)
            {
                Vector2 delta = other - c.location;
                float ahead = Vector2.Dot(f, delta);
                if (ahead > 0 && ahead < gap && Mathf.Abs(Vector2.Dot(Right(f), delta)) < 2.41f)
                    gap = ahead;
            }
            Yield(chart);
            for (int j = 0; j < cars.Length; j++)
                if (j != k && (cars[j].location - c.location).sqrMagnitude < 1250)
                    Yield(cars[j].location);
            float cruise = Mathf.Lerp(
                7,
                (c.cruise + (c.link == 0 ? 12 : 0)) * (1 - rain * .21f),
                Smooth(10, 58, remaining)
            );
            // Give the earliest arrival the crossing. A vehicle already exiting
            // an intersection clears it before the next movement is admitted.
            if (remaining < 24)
            {
                for (int j = 0; j < cars.Length; j++)
                {
                    if (k == j)
                        continue;
                    var other = cars[j];
                    var connection = Links[other.link];
                    if (connection.Other(node) < 0)
                        continue;
                    float dist = node == connection.A ? other.s : connection.Length - other.s;
                    if (dist > 22)
                        continue;
                    bool leaving = (other.sign > 0) == (node == connection.A);
                    if (
                        leaving && dist < 9
                        || !leaving
                            && (
                                dist < remaining - .1f
                                || Mathf.Abs(remaining - dist) <= .1f && j < k
                            )
                    )
                        gap = Mathf.Min(gap, Mathf.Max(0, remaining - 6));
                }
            }
            float target = Mathf.Min(cruise, Mathf.Max(0, (gap - 6.2f) * 1.28f));
            bool braking = target < c.speed - 1;
            c.speed = Mathf.MoveTowards(c.speed, target, (braking ? 10 : 3.4f) * dt);
            float move = c.speed * dt;
            TrafficMetres += move;
            if (move >= remaining)
            {
                // Do not reverse on reaching a delivery. Take another through route.
                int next = Next(node, c.destination);
                for (
                    int attempt = 0;
                    attempt < Harbour && (node == c.destination || next == c.link || next == Spur);
                    attempt++
                )
                {
                    c.destination = (c.destination + 5) % Harbour;
                    next = Next(node, c.destination);
                }
                c.link = next;
                link = Links[next];
                c.sign = node == link.A ? 1 : -1;
                c.s = c.sign > 0 ? 0 : link.Length;
                move -= remaining;
            }
            c.s = Mathf.Clamp(c.s + move * c.sign, 0, link.Length);
            float lane = 2.78f * c.sign * Smooth(0, 12, Mathf.Min(c.s, link.Length - c.s));
            c.location = link.At(c.s, lane);
            float d = (chart - c.location).sqrMagnitude;
            if (d > radius * radius)
            {
                if (c.model != null && c.model.root.gameObject.activeSelf)
                    c.model.root.gameObject.SetActive(false);
                continue;
            }
            if (c.model == null)
                c.model = fleet.Create(root, (k * 7 + k / Links.Length) % 4);
            var t = c.model.root;
            if (!t.gameObject.activeSelf)
                t.gameObject.SetActive(true);
            var heading = Facing(c.link, c.s, lane) * Quaternion.Euler(0, c.sign > 0 ? 0 : 180, 0);
            if (d > radius * radius * .82f)
                c.facing = heading;
            c.facing = Quaternion.Slerp(c.facing, heading, 1 - Mathf.Exp(-12 * dt));
            t.SetLocalPositionAndRotation(Deck(c.link, c.s, lane, .027f), c.facing);
            float bend =
                -Vector2.SignedAngle(link.Tangent(c.s - 3), link.Tangent(c.s + 3)) * c.sign;
            fleet.Animate(c.model, dt, move, c.speed, bend, braking || c.speed < .35f, rain, clock);
            if (c.speed > 1)
                Moving++;
        }
    }

    // A soft following assist limits closing speed, never throttle on an empty road.
    public float FollowingLimit(Vector3 p, Vector3 heading)
    {
        Vector2 here = Chart(p);
        Vector2 f = new Vector2(
            Vector3.Dot(heading, DawnportLayout.Right),
            Vector3.Dot(heading, DawnportLayout.Forward)
        ).normalized;
        float limit = 100;
        foreach (var car in cars)
        {
            Vector2 delta = car.location - here;
            if (delta.sqrMagnitude > 68 * 68)
                continue;
            float ahead = Vector2.Dot(delta, f);
            if (ahead <= 0 || Mathf.Abs(Vector2.Dot(Right(f), delta)) > 2.2f)
                continue;
            float pace = car.speed * Vector2.Dot(Links[car.link].Tangent(car.s) * car.sign, f);
            if (pace < -.3f)
                continue;
            limit = Mathf.Min(
                limit,
                Mathf.Sqrt(Mathf.Max(0, pace * pace + 2 * 16 * (ahead - 5.7f)))
            );
        }
        return limit;
    }

    public void Motor(
        int id,
        Vector3 world,
        Quaternion facing,
        float dt,
        float speed,
        float steer,
        bool brake,
        float rain
    )
    {
        if (id != playerModel && playerModel >= 0)
            motorPool[playerModel].root.gameObject.SetActive(false);
        playerModel = id;
        if (id < 0)
            return;
        var c = motorPool[id] ??= fleet.Create(
            root,
            id == 0 ? 2
                : id == 1 ? 0
                : 3
        );
        c.root.gameObject.SetActive(true);
        var normal = (world - Planet.body.P).normalized;
        if (Sample(world, out var road, out var n))
        {
            normal = n;
            world = Vector3.Lerp(
                road + normal * .025f,
                world - normal * .93f,
                Mathf.InverseLerp(1, 1.32f, (world - road).magnitude)
            );
        }
        else
            world -= normal * .93f;
        c.root.SetPositionAndRotation(world, facing);
        fleet.Animate(c, dt, speed * dt, Mathf.Abs(speed), steer, brake, rain, clock);
    }
}
