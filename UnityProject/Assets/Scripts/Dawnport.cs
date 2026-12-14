using System;
using UnityEngine;

public sealed class Dawnport : IDisposable
{
    sealed class Vehicle
    {
        public DawnportFleet.Car car;
        public Transform Root => car.root;
        public float Distance,
            Speed;
    }

    const float LaneRadius = 2.65f;
    const float LaneEnd = 92;
    const float LaneStart = -39;
    const float Straight = LaneEnd - LaneStart;
    const float Turn = Mathf.PI * LaneRadius;
    const float Circuit = 2 * (Straight + Turn);
    readonly DawnportFleet fleet = new DawnportFleet();
    readonly Vehicle[] haulers = new Vehicle[4];
    readonly Transform[] drones = new Transform[3];
    float clock;

    internal Transform LaneVehicle(int i) => haulers[i].Root;

    public PlanetExpedition.Planet Planet { get; }
    public DawnportArchitecture Architecture { get; }
    public DawnportCrowd Crowd { get; }
    public FirstLightCivic Civic { get; }
    public int YieldingHaulers { get; private set; }
    public float TrafficTravel { get; private set; }

    public Dawnport(PlanetExpedition.Planet planet, FirstLightCivicState waterfront = null)
    {
        Planet = planet;
        Architecture = new DawnportArchitecture(planet);
        Civic = new FirstLightCivic(Architecture, waterfront);
        Crowd = new DawnportCrowd(Architecture, Civic);
        for (int i = 0; i < haulers.Length; i++)
            haulers[i] = new Vehicle
            {
                car = fleet.Create(Architecture.Root, i),
                Distance = (i + .4f) * Circuit / haulers.Length,
            };
        for (int i = 0; i < drones.Length; i++)
            drones[i] = Architecture.Courier();
        Traffic(0, new Vector2(0, 400), 0);
    }

    public Vector3 World(Vector2 p, float height = 0) =>
        Planet.body.P + DawnportLayout.Ground(Planet, p, height);

    public Vector2 Coordinates(Vector3 world) =>
        DawnportLayout.Coordinates(Planet, world - Planet.body.P);

    public bool Safe(Vector3 world) =>
        (world - Architecture.Root.position).sqrMagnitude < 150 * 150
        && DawnportLayout.InDistrict(Coordinates(world));

    public void Tick(
        float dt,
        Vector3 world,
        Vector3 velocity,
        bool rover,
        int quality,
        float weather = 0,
        float localMinutes = -1
    )
    {
        float distance = Vector3.Distance(world, World(new Vector2(0, 40)));
        Architecture.SetDetail(distance, quality);
        Vector2 focus = Coordinates(world);
        Vector2 movement = new Vector2(
            Vector3.Dot(velocity, DawnportLayout.Right),
            Vector3.Dot(velocity, DawnportLayout.Forward)
        );
        bool pedestrianOnDeck =
            !rover
            && Civic.Active
            && Mathf.Abs(Vector3.Dot(world - Civic.CrossingWorld(), Architecture.Root.up)) < 3.3f;
        Civic.Tick(dt, focus, pedestrianOnDeck, quality, weather, localMinutes);
        if (distance < 180)
            Crowd.Tick(dt, focus, movement, rover, quality, weather);
        Traffic(dt, focus, distance, weather);
    }

    static Vector2 Lane(float distance)
    {
        float d = Mathf.Repeat(distance, Circuit);
        if (d < Straight)
            return new Vector2(LaneRadius, LaneStart + d);
        d -= Straight;
        if (d < Turn)
        {
            float a = d / LaneRadius;
            return new Vector2(Mathf.Cos(a) * LaneRadius, LaneEnd + Mathf.Sin(a) * LaneRadius);
        }
        d -= Turn;
        if (d < Straight)
            return new Vector2(-LaneRadius, LaneEnd - d);
        float t = (d - Straight) / LaneRadius;
        return new Vector2(-Mathf.Cos(t) * LaneRadius, LaneStart - Mathf.Sin(t) * LaneRadius);
    }

    void Traffic(float dt, Vector2 focus, float distance, float weather = 0)
    {
        clock += dt;
        YieldingHaulers = 0;
        float speedLimit = Mathf.Lerp(4.0f, 2.1f, Mathf.InverseLerp(0.5f, 1, weather));
        foreach (var vehicle in haulers)
        {
            Vector2 ahead = Lane(vehicle.Distance + 4);
            bool yieldToPlayer = distance < 160 && (ahead - focus).sqrMagnitude < 4.1f * 4.1f;
            bool pedestrian = Crowd.Nearest(ahead, 2.65f) >= 0;
            float headway = Circuit;
            foreach (var other in haulers)
                if (other != vehicle)
                    headway = Mathf.Min(
                        headway,
                        Mathf.Repeat(other.Distance - vehicle.Distance, Circuit)
                    );
            float clearance = Mathf.Max(0, headway - 4.4f);
            float speed = yieldToPlayer || pedestrian ? 0 : Mathf.Min(speedLimit, clearance * .9f);
            if (speed == 0)
                YieldingHaulers++;
            vehicle.Speed = Mathf.MoveTowards(
                vehicle.Speed,
                speed,
                dt * (speed > vehicle.Speed ? 1.5f : 4.7f)
            );
            float step = Mathf.Min(clearance, vehicle.Speed * dt);
            TrafficTravel += step;
            vehicle.Distance = Mathf.Repeat(vehicle.Distance + step, Circuit);
            Vector2 p = Lane(vehicle.Distance);
            // Fit the chassis between both axle contacts so the nose follows changes in grade.
            Vector3 fore = Architecture.Local(Lane(vehicle.Distance + 1.244f), .026f);
            Vector3 aft = Architecture.Local(Lane(vehicle.Distance - 1.247f), .026f);
            Vector3 at = Architecture.Local(p, .026f);
            at.y = (fore.y + aft.y) * .5f;
            Vector3 f = fore - aft;
            Vector3 next = Architecture.Local(Lane(vehicle.Distance + 2.47f), .026f) - at;
            float bend = Vector3.SignedAngle(f, next, Vector3.up) * 1.65f;
            vehicle.Root.SetLocalPositionAndRotation(at, Quaternion.LookRotation(f, Vector3.up));
            fleet.Animate(
                vehicle.car,
                dt,
                step,
                vehicle.Speed,
                bend,
                speed < vehicle.Speed - .1f || speed < .1f,
                weather,
                clock
            );
        }
        for (int i = 0; i < drones.Length; i++)
        {
            float a = clock * (.11f + i * .013f) + i * 2.09f;
            float x = Mathf.Cos(a) * (67 + i * 9);
            float z = Mathf.Sin(a) * 75 + 34;
            Vector3 position = Architecture.Local(
                new Vector2(x, z),
                35 + i * 4 + Mathf.Sin(a * 3) * 2.6f
            );
            Vector3 forward = new Vector3(-Mathf.Sin(a), .015f * Mathf.Cos(a * 3), Mathf.Cos(a));
            drones[i]
                .SetLocalPositionAndRotation(
                    position,
                    Quaternion.LookRotation(forward) * Quaternion.Euler(0, 0, -11)
                );
        }
    }

    public void Dispose()
    {
        Crowd.Dispose();
        Civic.Dispose();
        Architecture.Dispose();
        fleet.Dispose();
    }
}
