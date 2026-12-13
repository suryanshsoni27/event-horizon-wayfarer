using System.Collections.Generic;
using UnityEngine;

// A survey in Dawnport's metre grid. The asphalt, native rover contact, timing lines and
// rival drivers sample this same closed, arc-length-parameterised centreline.
public static class DawnportRallyCourse
{
    public const int GateCount = 8;
    public const float Shoulder = 3.8f;
    const int Steps = 15;
    const float Cell = 32,
        SearchRadius = 18;
    const int Columns = 12,
        Rows = 10;
    const float OriginX = -176,
        OriginY = -320;
    static readonly string[] Sectors =
    {
        "Dry Dock",
        "Tideworks",
        "Spillway",
        "Salt Bend",
        "South Slip",
        "Relay Rise",
        "Signal Point",
        "Foundry Return",
    };

    public static string GateName(int gate) => Sectors[(gate % GateCount + GateCount) % GateCount];

    static readonly Vector2[] Survey =
    {
        new Vector2(0, -70),
        new Vector2(-60, -70),
        new Vector2(-103, -82),
        new Vector2(-127, -123),
        new Vector2(-112, -158),
        new Vector2(-95, -184),
        new Vector2(-102, -221),
        new Vector2(-74, -258),
        new Vector2(-22, -278),
        new Vector2(42, -280),
        new Vector2(91, -259),
        new Vector2(135, -228),
        new Vector2(151, -190),
        new Vector2(124, -150),
        new Vector2(92, -129),
        new Vector2(86, -101),
        new Vector2(61, -76),
    };
    static readonly Vector2[] positions,
        directions;
    static readonly float[] metres,
        halfWidths,
        level,
        camber;
    static readonly List<int>[] nearby = new List<int>[Columns * Rows];
    static double profiledSeed = double.NaN,
        profiledRadius;
    public static float Length => metres[metres.Length - 1];
    public static readonly Vector2 Center = new Vector2(9, -172);

    static DawnportRallyCourse()
    {
        int count = Survey.Length * Steps;
        positions = new Vector2[count + 1];
        metres = new float[count + 1];
        directions = new Vector2[count + 1];
        halfWidths = new float[count + 1];
        level = new float[count + 1];
        camber = new float[count + 1];
        for (int i = 0; i <= count; i++)
        {
            int k = (i / Steps) % Survey.Length;
            Vector2 a = Survey[(k + Survey.Length - 1) % Survey.Length],
                b = Survey[k],
                c = Survey[(k + 1) % Survey.Length],
                d = Survey[(k + 2) % Survey.Length];
            float t = (i % Steps) / (float)Steps;
            Vector2 f = 2 * a - 5 * b + 4 * c - d,
                g = -a + 3 * b - 3 * c + d;
            positions[i] = .5f * (2 * b + (-a + c) * t + f * t * t + g * t * t * t);
            directions[i] = (-a + c + 2 * f * t + 3 * g * t * t).normalized;
            if (i > 0)
                metres[i] = metres[i - 1] + Vector2.Distance(positions[i], positions[i - 1]);
            // Both passing zones broaden before the braking markers.
            float wide = Mathf.Max(
                Mathf.Exp(-Mathf.Pow((positions[i].y + 70) / 27, 2)),
                Mathf.Exp(-Mathf.Pow((positions[i].y + 278) / 29, 2))
            );
            halfWidths[i] = 5.9f + wide * 1.3f;
        }
        for (int i = 0; i < count; i++)
        {
            Vector2 lo = Vector2.Min(positions[i], positions[i + 1]) - Vector2.one * SearchRadius;
            Vector2 hi = Vector2.Max(positions[i], positions[i + 1]) + Vector2.one * SearchRadius;
            for (int y = Y(lo.y); y <= Y(hi.y); y++)
            for (int x = X(lo.x); x <= X(hi.x); x++)
            {
                int cell = y * Columns + x;
                if (nearby[cell] == null)
                    nearby[cell] = new List<int>();
                nearby[cell].Add(i);
            }
        }
    }

    static int X(float x) => Mathf.Clamp(Mathf.FloorToInt((x - OriginX) / Cell), 0, Columns - 1);

    static int Y(float y) => Mathf.Clamp(Mathf.FloorToInt((y - OriginY) / Cell), 0, Rows - 1);

    static Vector2 Right(Vector2 tangent) => new Vector2(tangent.y, -tangent.x);

    public static float GateDistance(int gate) =>
        metres[((gate % GateCount + GateCount) % GateCount) * 2 * Steps];

    static int Interval(float distance, out float t)
    {
        distance = Mathf.Repeat(distance, Length);
        int lo = 0,
            hi = metres.Length - 1;
        while (lo + 1 < hi)
        {
            int mid = (lo + hi) / 2;
            if (metres[mid] <= distance)
                lo = mid;
            else
                hi = mid;
        }
        t = (distance - metres[lo]) / (metres[lo + 1] - metres[lo]);
        return lo;
    }

    public static Vector2 Point(float distance)
    {
        int j = Interval(distance, out float t);
        return Vector2.Lerp(positions[j], positions[j + 1], t);
    }

    public static Vector2 Tangent(float distance)
    {
        int j = Interval(distance, out float t);
        return Vector2.Lerp(directions[j], directions[j + 1], t).normalized;
    }

    public static float HalfWidth(float distance)
    {
        int j = Interval(distance, out float t);
        return Mathf.Lerp(halfWidths[j], halfWidths[j + 1], t);
    }

    public static float Nearest(
        Vector2 point,
        out float signedLateral,
        float maxDistance = float.PositiveInfinity
    )
    {
        var local = nearby[Y(point.y) * Columns + X(point.x)];
        bool restricted =
            local != null
            && point.x >= OriginX
            && point.x < OriginX + Columns * Cell
            && point.y >= OriginY
            && point.y < OriginY + Rows * Cell;
        float best = float.PositiveInfinity,
            bestT = 0;
        int bestSegment = 0;
        void Inspect(List<int> segments)
        {
            int count = segments?.Count ?? positions.Length - 1;
            for (int n = 0; n < count; n++)
            {
                int j = segments == null ? n : segments[n];
                Vector2 d = positions[j + 1] - positions[j];
                float t = Mathf.Clamp01(Vector2.Dot(point - positions[j], d) / d.sqrMagnitude);
                float score = (point - (positions[j] + d * t)).sqrMagnitude;
                if (score < best)
                {
                    best = score;
                    bestSegment = j;
                    bestT = t;
                }
            }
        }
        if (restricted)
            Inspect(local);
        // Cell entries include each segment's entire search band. Height-only queries can
        // reject distant terrain without traversing the full circuit.
        if (maxDistance > SearchRadius && (!restricted || best > SearchRadius * SearchRadius))
            Inspect(null);
        if (float.IsPositiveInfinity(best) || best > maxDistance * maxDistance)
        {
            signedLateral = 0;
            return float.NaN;
        }
        int k = bestSegment;
        Vector2 at = Vector2.Lerp(positions[k], positions[k + 1], bestT);
        Vector2 tangent = Vector2.Lerp(directions[k], directions[k + 1], bestT).normalized;
        signedLateral = Vector2.Dot(point - at, Right(tangent));
        return Mathf.Lerp(metres[k], metres[k + 1], bestT);
    }

    public static bool Near(PlanetExpedition.Planet planet, Vector3 world, float range = 520)
    {
        if (planet == null || planet.key != "HOME" || planet.body.radius < 100)
            return false;
        Vector3 center =
            planet.body.P
            + DawnportLayout.Direction((float)planet.body.radius, Center)
                * ((float)planet.body.radius + 14);
        return (world - center).sqrMagnitude < range * range;
    }

    public static bool Reserved(Vector2 point, float footprint)
    {
        float tidal = 15 + footprint,
            pump = 9 + footprint,
            beacon = 6 + footprint;
        if (
            (point - new Vector2(-175, -151)).sqrMagnitude < tidal * tidal
            || (point - new Vector2(-178, -131)).sqrMagnitude < pump * pump
            || (point - new Vector2(172, -198)).sqrMagnitude < beacon * beacon
            || (point - new Vector2(169.6f, -189)).sqrMagnitude < beacon * beacon
            || Mathf.Abs(point.x) < 6 + footprint
                && point.y > -72 - footprint
                && point.y < -37 + footprint
        )
            return true;
        if (
            point.x < -165 - footprint
            || point.x > 176 + footprint
            || point.y < -298 - footprint
            || point.y > -49 + footprint
        )
            return false;
        float along = Nearest(point, out _, 7.2f + Shoulder + footprint + 1.0f);
        if (float.IsNaN(along))
            return false;
        float safe = HalfWidth(along) + Shoulder + footprint + 1.0f;
        return (point - Point(along)).sqrMagnitude < safe * safe;
    }

    static float Natural(PlanetExpedition.Planet planet, Vector2 point)
    {
        Vector3 dir = DawnportLayout.Direction((float)planet.body.radius, point);
        return PlanetExpedition.Height(dir, planet.body.seed, planet.body.radius);
    }

    static void Profile(PlanetExpedition.Planet planet)
    {
        if (planet.body.seed == profiledSeed && planet.body.radius == profiledRadius)
            return;
        int count = positions.Length - 1;
        for (int j = 0; j < count; j++)
        {
            int prev = (j - 1 + count) % count,
                next = (j + 1) % count;
            Vector2 side = Right(directions[j]),
                center = positions[j];
            float w = halfWidths[j];
            float left = Natural(planet, center - side * w),
                right = Natural(planet, center + side * w);
            float turn = Vector2.SignedAngle(directions[prev], directions[next]);
            // Crossfall sheds rain. An embankment supports the downhill edge instead of
            // sending a rover through the native slope on the uphill side.
            float bank =
                Mathf.Clamp((right - left) / (2 * w), -.045f, .045f)
                - Mathf.Clamp(turn * .0025f, -.026f, .026f);
            camber[j] = bank;
            level[j] =
                Mathf.Max(Natural(planet, center), Mathf.Max(left + w * bank, right - w * bank))
                + .23f;
        }
        camber[count] = camber[0];
        level[count] = level[0];
        profiledSeed = planet.body.seed;
        profiledRadius = planet.body.radius;
    }

    static Vector3 Local(PlanetExpedition.Planet planet, float distance, float lateral, float lift)
    {
        Profile(planet);
        int j = Interval(distance, out float t);
        Vector2 center = Vector2.Lerp(positions[j], positions[j + 1], t);
        Vector2 right = Right(Vector2.Lerp(directions[j], directions[j + 1], t).normalized);
        Vector2 p = center + right * lateral;
        float width = Mathf.Lerp(halfWidths[j], halfWidths[j + 1], t);
        float road =
            Mathf.Lerp(level[j], level[j + 1], t)
            + Mathf.Lerp(camber[j], camber[j + 1], t) * lateral;
        road += .065f * Mathf.Clamp01(1 - (lateral * lateral) / (width * width));
        float shoulder = Mathf.InverseLerp(width, width + Shoulder, Mathf.Abs(lateral));
        if (shoulder > 0)
            road = Mathf.Lerp(road, Natural(planet, p) + .055f, Mathf.SmoothStep(0, 1, shoulder));
        return DawnportLayout.Direction((float)planet.body.radius, p)
            * ((float)planet.body.radius + road + lift);
    }

    public static Vector3 World(
        PlanetExpedition.Planet planet,
        float metres,
        float lateral = 0,
        float height = 0
    ) => planet.body.P + Local(planet, metres, lateral, height);

    static bool LocateRoad(
        PlanetExpedition.Planet planet,
        Vector3 world,
        out float distance,
        out float lateral
    )
    {
        distance = lateral = 0;
        if (!Near(planet, world, 300))
            return false;
        Vector2 p = DawnportLayout.Coordinates(planet, world - planet.body.P);
        if (p.x < -150 || p.x > 168 || p.y < -298 || p.y > -53)
            return false;
        distance = Nearest(p, out lateral, 7.2f + Shoulder);
        if (float.IsNaN(distance))
            return false;
        float width = HalfWidth(distance) + Shoulder;
        return (p - Point(distance)).sqrMagnitude <= width * width;
    }

    public static bool RoadPoint(
        PlanetExpedition.Planet planet,
        Vector3 world,
        out Vector3 surfaceWorld
    )
    {
        surfaceWorld = Vector3.zero;
        if (!LocateRoad(planet, world, out var distance, out var lateral))
            return false;
        surfaceWorld =
            planet.body.P
            + (world - planet.body.P).normalized * Local(planet, distance, lateral, 0).magnitude;
        return true;
    }

    public static bool SampleRoad(
        PlanetExpedition.Planet planet,
        Vector3 world,
        out Vector3 surfaceWorld,
        out Vector3 normal
    )
    {
        surfaceWorld = Vector3.zero;
        normal = Vector3.up;
        if (!LocateRoad(planet, world, out var s, out var lateral))
            return false;
        Vector3 q = Local(planet, s, lateral, 0);
        Vector3 sideways =
            Local(planet, s, lateral + .40f, 0) - Local(planet, s, lateral - .40f, 0);
        Vector3 forward = Local(planet, s + .55f, lateral, 0) - Local(planet, s - .55f, lateral, 0);
        normal = Vector3.Cross(forward, sideways).normalized;
        if (Vector3.Dot(normal, q) < 0)
            normal = -normal;
        surfaceWorld = planet.body.P + (world - planet.body.P).normalized * q.magnitude;
        return true;
    }
}
