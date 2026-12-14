using System;
using System.Collections.Generic;
using UnityEngine;

// Survey coordinates are in Dawnport's tangent chart. Edges are bidirectional. The same
// splines drive the road mesh, contact solver, traffic, dispatch routing and navigation.
internal static class GlassCoast
{
    public readonly struct Stop
    {
        public readonly string Name,
            Cargo;
        public readonly Vector2 Point;

        public Stop(string name, string cargo, float east, float north)
        {
            Name = name;
            Cargo = cargo;
            Point = new Vector2(east, north);
        }
    }

    public static readonly Stop[] Stops =
    {
        new Stop("Tidegate", "Ferry manifests", 70, 445),
        new Stop("Calder Quay", "Diving bells", -726, 445),
        new Stop("Kite Harbour", "Rescue kites", -1210, 885),
        new Stop("The Pinwheels", "Turbine bearings", -686, 1320),
        new Stop("Northstar", "Lens housings", -4, 1120),
        new Stop("Echo Point", "Deep field plates", 674, 1450),
        new Stop("Sea Garden", "Mangrove cuttings", 774, 867),
        new Stop("Copper Heights", "Solar glass", 417, 387),
        new Stop("The Cut", "Cable drums", 217, 16),
        new Stop("Solstice", "Aurora sensors", 366, -365),
        new Stop("White Salt", "Desalination cells", 339, -821),
        new Stop("Lantern Sound", "Beacon lenses", -401, -780),
        new Stop("Lock Nine", "Hull sections", -1070, -373),
        new Stop("West Market", "Ice-packed catch", -726, -98),
        new Stop("Dawnport", "Survey batteries", -4, 118),
    };

    public const int Harbour = 14;
    public const float HalfWidth = 5.7f,
        Edge = 7.5f,
        Junction = 16;
    const int Cell = 40;

    static Vector2 P(float x, float z) => new Vector2(x, z);

    public static readonly Link[] Links =
    {
        new Link(0, 1, P(-45, 445), P(-626, 445)),
        new Link(1, 2, P(-884, 445), P(-1097, 525), P(-1284, 591), P(-1290, 735)),
        new Link(2, 3, P(-1101, 1020), P(-1056, 1179), P(-891, 1300)),
        new Link(3, 4, P(-501, 1324), P(-288, 1215), P(-150, 1120)),
        new Link(4, 5, P(135, 1120), P(296, 1203), P(407, 1388), P(549, 1476)),
        new Link(5, 6, P(751, 1380), P(760, 1246), P(701, 1086), P(773, 963)),
        new Link(6, 7, P(731, 783), P(539, 732), P(404, 623), P(396, 506)),
        new Link(7, 8, P(412, 304), P(328, 214), P(228, 135)),
        new Link(8, 9, P(237, -92), P(314, -181), P(403, -255)),
        new Link(9, 10, P(287, -436), P(276, -533), P(391, -697)),
        new Link(10, 11, P(197, -840), P(44, -759), P(-182, -786)),
        new Link(11, 12, P(-572, -747), P(-882, -710), P(-1036, -586)),
        new Link(12, 13, P(-1011, -213), P(-903, -107), P(-816, -98)),
        new Link(13, 1, P(-726, 0), P(-726, 229)),
        new Link(0, 4, P(70, 561), P(117, 681), P(71, 802), P(-4, 970)),
        new Link(0, 7, P(174, 445), P(291, 387)),
        new Link(1, 3, P(-726, 519), P(-618, 729), P(-686, 1085)),
        new Link(14, 0, P(-4, 180), P(39, 231), P(70, 277), P(70, 355)),
        new Link(13, 11, P(-610, -98), P(-449, -159), P(-431, -308), P(-517, -553)),
        new Link(12, 2, P(-1252, -204), P(-1517, 76), P(-1540, 600), P(-1346, 870)),
    };
    public const int Spur = 17;
    static readonly Dictionary<Vector2Int, List<int>> cells =
        new Dictionary<Vector2Int, List<int>>();
    static readonly float[,] cost = new float[Stops.Length, Stops.Length];
    public static readonly float Total;

    public static Vector2 Right(Vector2 f) => new Vector2(f.y, -f.x);

    public sealed class Link
    {
        public readonly int A,
            B;
        public readonly Vector2[] Path,
            Forward;
        public readonly float[] S;
        public float Length => S[S.Length - 1];

        public Link(int a, int b, params Vector2[] via)
        {
            A = a;
            B = b;
            var v = new List<Vector2> { Stops[a].Point };
            v.AddRange(via);
            v.Add(Stops[b].Point);
            var path = new List<Vector2>();
            for (int i = 0; i < v.Count - 1; i++)
            {
                Vector2 p = v[i],
                    q = v[i + 1],
                    d = q - p;
                float length = d.magnitude;
                Vector2 m = i == 0 ? d : (q - v[i - 1]).normalized * length;
                Vector2 n = i + 2 == v.Count ? d : (v[i + 2] - p).normalized * length;
                int steps = Mathf.CeilToInt(length / 3.5f);
                for (int j = 0; j < steps; j++)
                {
                    float t = j / (float)steps;
                    path.Add(p + t * (m + t * (3 * d - 2 * m - n + t * (m + n - 2 * d))));
                }
            }
            path.Add(Stops[b].Point);
            Path = path.ToArray();
            S = new float[Path.Length];
            Forward = new Vector2[Path.Length];
            for (int i = 0; i < Path.Length; i++)
            {
                if (i > 0)
                    S[i] = S[i - 1] + Vector2.Distance(Path[i - 1], Path[i]);
                Forward[i] = (
                    Path[Math.Min(i + 1, Path.Length - 1)] - Path[Math.Max(i - 1, 0)]
                ).normalized;
            }
        }

        public int Span(float s, out float t)
        {
            int lo = 0,
                hi = S.Length - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (s < S[mid])
                    hi = mid;
                else
                    lo = mid;
            }
            t = Mathf.InverseLerp(S[lo], S[hi], s);
            return lo;
        }

        public Vector2 At(float s, float offset = 0)
        {
            int j = Span(s, out float t);
            return Vector2.Lerp(Path[j], Path[j + 1], t)
                + Right(Vector2.Lerp(Forward[j], Forward[j + 1], t).normalized) * offset;
        }

        public Vector2 Tangent(float s)
        {
            int j = Span(s, out float t);
            return Vector2.Lerp(Forward[j], Forward[j + 1], t).normalized;
        }

        public int Other(int node) =>
            node == A ? B
            : node == B ? A
            : -1;
    }

    static Vector2Int Key(Vector2 v) =>
        new Vector2Int(Mathf.FloorToInt(v.x / Cell), Mathf.FloorToInt(v.y / Cell));

    static GlassCoast()
    {
        int count = Stops.Length;
        for (int a = 0; a < count; a++)
        for (int b = 0; b < count; b++)
            cost[a, b] = a == b ? 0 : float.PositiveInfinity;
        for (int id = 0; id < Links.Length; id++)
        {
            var l = Links[id];
            cost[l.A, l.B] = cost[l.B, l.A] = l.Length;
            Total += l.Length;
            for (int i = 0; i < l.S.Length - 1; i++)
            {
                var low = Key(Vector2.Min(l.Path[i], l.Path[i + 1]) - Vector2.one * 42);
                var high = Key(Vector2.Max(l.Path[i], l.Path[i + 1]) + Vector2.one * 42);
                for (int x = low.x; x <= high.x; x++)
                for (int y = low.y; y <= high.y; y++)
                {
                    var key = new Vector2Int(x, y);
                    if (!cells.TryGetValue(key, out var list))
                        cells.Add(key, list = new List<int>());
                    list.Add(id << 16 | i);
                }
            }
        }
        for (int k = 0; k < count; k++)
        for (int i = 0; i < count; i++)
        for (int j = 0; j < count; j++)
            cost[i, j] = Mathf.Min(cost[i, j], cost[i, k] + cost[k, j]);
    }

    public static float Distance(int a, int b) => cost[a, b];

    public static int Next(int node, int goal)
    {
        int best = -1;
        float shortest = float.PositiveInfinity;
        for (int i = 0; i < Links.Length; i++)
        {
            int other = Links[i].Other(node);
            if (other < 0)
                continue;
            float d = Links[i].Length + cost[other, goal];
            if (d < shortest)
            {
                best = i;
                shortest = d;
            }
        }
        return best;
    }

    public readonly struct Hit
    {
        public readonly int Id;
        public readonly float S,
            Side,
            Gap;
        public Link Road => Links[Id];

        public Hit(int id, float s, float side, float gap)
        {
            Id = id;
            S = s;
            Side = side;
            Gap = gap;
        }

        public int Closest => S < Road.Length * .5f ? Road.A : Road.B;
        public float EndDistance => Mathf.Min(S, Road.Length - S);

        public int Towards(int goal) =>
            S + Distance(Road.A, goal) < Road.Length - S + Distance(Road.B, goal) ? Road.A : Road.B;
    }

    public static bool Find(Vector2 p, out Hit hit)
    {
        hit = default;
        if (!cells.TryGetValue(Key(p), out var list))
            return false;
        float best = 42 * 42,
            along = 0,
            side = 0;
        int id = -1;
        foreach (int code in list)
        {
            var link = Links[code >> 16];
            int i = code & 65535;
            Vector2 v = link.Path[i + 1] - link.Path[i],
                offset = p - link.Path[i];
            float t = Mathf.Clamp01(Vector2.Dot(offset, v) / v.sqrMagnitude);
            Vector2 delta = offset - t * v;
            float d = delta.sqrMagnitude;
            if (d >= best)
                continue;
            best = d;
            id = code >> 16;
            along = Mathf.Lerp(link.S[i], link.S[i + 1], t);
            side = Vector2.Dot(delta, Right(v.normalized));
        }
        if (id < 0)
            return false;
        hit = new Hit(id, along, side, Mathf.Sqrt(best));
        return true;
    }

    public static bool Reserved(Vector2 p, float radius)
    {
        if (
            p.x < -1650 - radius
            || p.x > 900 + radius
            || p.y < -950 - radius
            || p.y > 1560 + radius
        )
            return false;
        if (Find(p, out var hit) && hit.Gap <= 10 + radius)
            return true;
        foreach (var stop in Stops)
            if ((p - stop.Point).sqrMagnitude < (radius + 57) * (radius + 57))
                return true;
        return false;
    }
}
