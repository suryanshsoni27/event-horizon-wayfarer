using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static GlassCoast;
using M = MotorPanels;

// An engineered deck above the spherical terrain. It is authored in metres, including
// the underside, abutments and rail gaps. No Unity colliders in the native integrator.
internal sealed partial class CoastViaduct : IDisposable
{
    public readonly PlanetExpedition.Planet Planet;
    readonly Transform root;
    readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
    readonly float[][] heights = new float[Links.Length][];
    readonly float[] levels = new float[Stops.Length];
    readonly Material bitumen,
        metal;
    readonly float radius;
    static readonly Vector3 X = Vector3.right,
        Y = Vector3.up,
        Z = Vector3.forward;
    static readonly RoverMesh.Finish wall = M.Coat(0xa7a598, .04f, .29f),
        beam = M.Coat(0x384754, .56f, .38f),
        bronze = M.Coat(0xc56739, .44f, .38f),
        blue = M.Coat(0x49ddeb, .2f, .48f, 0, 1.48f);
    public int Triangles { get; private set; }
    public bool Valid => root && Planet.root;

    public CoastViaduct(PlanetExpedition.Planet home)
    {
        Planet = home;
        radius = (float)home.body.radius;
        root = Child(home.root.transform, "GLASS COAST  /  Pelagos transport authority");
        bitumen = Track(new Material(Resources.Load<Shader>("FirstLight/QuayAsphalt")));
        bitumen.SetTexture(
            "_Aggregate",
            Resources.Load<Texture2D>("Surfaces/dawnport_pavement_v1")
        );
        bitumen.SetTexture("_Chip", Resources.Load<Texture2D>("Surfaces/rock_diff"));
        metal = Track(new Material(Resources.Load<Shader>("GlassCoast")));
        metal.SetTexture("_Chip", Resources.Load<Texture2D>("Surfaces/bedrock_diff"));
        metal.SetTexture("_Plate", Resources.Load<Texture2D>("Surfaces/hull_diff"));
        Survey();
        for (int i = 0; i < Links.Length; i++)
        {
            var l = Links[i];
            for (int j = 0; j < l.S.Length - 1; j += 66)
                BuildSpan(i, j, Math.Min(j + 66, l.S.Length - 1));
        }
        for (int i = 0; i < Harbour; i++)
            JunctionDeck(i);
        BuildLandmarks();
        BuildTraffic();
    }

    T Track<T>(T obj)
        where T : UnityEngine.Object
    {
        owned.Add(obj);
        return obj;
    }

    static Transform Child(Transform parent, string name)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    void Apply(Transform t, Mesh mesh, Material material, bool cast = true)
    {
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = Track(mesh);
        var renderer = t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        if (!cast)
            renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    void Fit(
        Transform parent,
        string name,
        RoverMesh kit,
        Vector3 p,
        Quaternion rotation = default,
        bool cast = true
    )
    {
        if (kit.Triangles == 0)
            return;
        var t = Child(parent, name);
        t.localPosition = p;
        if (rotation != default)
            t.localRotation = rotation;
        if (name == "Spandrels, flash rails and marine lights")
            visibility.Include(t);
        Triangles += kit.Triangles;
        Apply(t, kit.FinishMesh(name), metal, cast);
    }

    public void Dispose()
    {
        if (HasSound)
        {
            SoundLight(false, 0);
            DisposeQuayLife();
        }
        foreach (var actor in porters)
            actor?.Dispose();
        Font.textureRebuilt -= Atlas;
        if (root)
            UnityEngine.Object.Destroy(root.gameObject);
        foreach (var o in owned)
            if (o)
                UnityEngine.Object.Destroy(o);
        fleet?.Dispose();
        lighting?.Dispose();
    }

    float Terrain(Vector2 p) =>
        PlanetExpedition.Height(DawnportLayout.Direction(radius, p), Planet.body.seed, radius);

    Vector3 Local(Vector2 p, float level) => DawnportLayout.Direction(radius, p) * (radius + level);

    static float Smooth(float a, float b, float x) =>
        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

    void Survey()
    {
        // The wide intersections have one shared elevation. Forward and backward
        // grade passes propagate the highest approach without cutting into native rock.
        for (int i = 0; i < Stops.Length; i++)
        {
            levels[i] = 5.4f;
            for (int k = 0; k < 20; k++)
            {
                float a = k * Mathf.PI / 10;
                levels[i] = Mathf.Max(
                    levels[i],
                    Terrain(Stops[i].Point + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 17) + .65f
                );
            }
        }
        for (int id = 0; id < Links.Length; id++)
        {
            var r = Links[id];
            var h = heights[id] = new float[r.Path.Length];
            for (int j = 0; j < h.Length; j++)
            {
                var p = r.Path[j];
                var across = Right(r.Forward[j]) * Edge;
                float natural = Mathf.Max(
                    Terrain(p),
                    Mathf.Max(Terrain(p + across), Terrain(p - across))
                );
                float sea = 4.8f;
                if (id == 0)
                    sea += 18 * Smooth(30, 305, Mathf.Min(r.S[j], r.Length - r.S[j]));
                if (id == 14 || id == 19)
                    sea += 9 * Smooth(30, 240, Mathf.Min(r.S[j], r.Length - r.S[j]));
                h[j] = Mathf.Max(sea, natural + .76f);
            }
        }
        for (int pass = 0; pass < 4; pass++)
        for (int id = 0; id < Links.Length; id++)
        {
            var r = Links[id];
            var h = heights[id];
            int last = h.Length - 1;
            h[0] = levels[r.A];
            h[last] = levels[r.B];
            for (int i = 1; i <= last; i++)
                h[i] = Mathf.Max(h[i], h[i - 1] - Grade(r, i));
            for (int i = last; i > 0; i--)
                h[i - 1] = Mathf.Max(h[i - 1], h[i] - Grade(r, i));
            levels[r.A] = h[0];
            levels[r.B] = h[last];
        }
        for (int id = 0; id < Links.Length; id++)
        {
            var r = Links[id];
            var h = heights[id];
            int last = h.Length - 1;
            if (id == Spur)
            {
                var world = Planet.body.P + Local(Stops[Harbour].Point, 0);
                FirstLightQuay.SampleQuayRoad(Planet, world, out var contact, out _);
                levels[Harbour] = (contact - Planet.body.P).magnitude - radius;
                for (int j = 0; j <= last && r.S[j] < 22; j++)
                    h[j] = Mathf.Lerp(levels[Harbour], h[j], Smooth(3, 22, r.S[j]));
            }
            // A short vertical curve takes the edge off an abrupt change in gradient.
            for (int pass = 0; pass < 3; pass++)
            {
                float prev = h[0];
                for (int i = 1; i < last; i++)
                {
                    float old = h[i];
                    h[i] = 0.5f * old + .25f * (prev + h[i + 1]);
                    prev = old;
                }
            }
        }
    }

    static float Grade(Link r, int i)
    {
        if ((r.A != Harbour && r.S[i - 1] < Junction + 2) || r.Length - r.S[i] < Junction + 2)
            return 0;
        return (r.S[i] - r.S[i - 1]) * .162f;
    }

    float Level(int id, float s, float x)
    {
        var r = Links[id];
        int i = r.Span(s, out float u);
        var h = heights[id];
        float crown =
            .056f
            * Mathf.Clamp01(1 - x * x / (HalfWidth * HalfWidth))
            * Smooth(15, 26, Mathf.Min(s, r.Length - s));
        return Mathf.Lerp(h[i], h[i + 1], u) + crown;
    }

    public Vector3 Deck(int id, float s, float x = 0, float lift = 0) =>
        Local(Links[id].At(s, x), Level(id, s, x) + lift);

    public Quaternion Facing(int id, float s, float lane = 0)
    {
        var p = Deck(id, s, lane);
        return Quaternion.LookRotation(Deck(id, s + 1, lane) - Deck(id, s - 1, lane), p.normalized);
    }

    public Vector2 Chart(Vector3 world) =>
        DawnportLayout.Coordinates(Planet, world - Planet.body.P);

    public bool Locate(Vector3 world, out Hit hit)
    {
        hit = default;
        var local = world - Planet.body.P;
        return Vector3.Dot(local, DawnportLayout.Up) > radius * .89f
            && Find(DawnportLayout.Coordinates(Planet, local), out hit);
    }

    public bool Sample(Vector3 world, out Vector3 road, out Vector3 normal)
    {
        road = default;
        normal = default;
        if (!Locate(world, out var hit))
            return false;
        var p = Chart(world);
        bool crossing =
            hit.Closest != Harbour
            && (p - Stops[hit.Closest].Point).sqrMagnitude <= Junction * Junction;
        if (!crossing && (hit.Gap > Edge || (hit.Id == Spur && p.y < Stops[Harbour].Point.y - .2f)))
            return false;
        Vector3 up = (world - Planet.body.P).normalized;
        float height = crossing ? levels[hit.Closest] : Level(hit.Id, hit.S, hit.Side);
        road = Planet.body.P + up * (radius + height);
        normal = up;
        if (!crossing)
        {
            int j = hit.Road.Span(hit.S, out _);
            float slope =
                (heights[hit.Id][j + 1] - heights[hit.Id][j]) / (hit.Road.S[j + 1] - hit.Road.S[j]);
            Vector2 f = hit.Road.Tangent(hit.S);
            Vector3 along = PlanetExpedition.SurfaceTangent(
                up,
                DawnportLayout.Right * f.x + DawnportLayout.Forward * f.y
            );
            normal = (up - along * slope).normalized;
        }
        return true;
    }

    // A swept chassis stays on the elevated span. The exit is deliberately open at the quay.
    public bool Rail(
        Vector3 from,
        Vector3 to,
        float clearance,
        out Vector3 corrected,
        out Vector3 inward
    )
    {
        corrected = to;
        inward = default;
        if (!Locate(to, out var hit) || hit.Gap <= Edge - clearance - .34f)
            return false;
        Vector2 p = Chart(to);
        if (hit.Id == Spur && hit.S < 10)
            return false;
        Vector2 node = Stops[hit.Closest].Point;
        float limit = Edge - clearance - .34f;
        Vector2 inside = hit.Road.At(hit.S, Mathf.Sign(hit.Side) * limit);
        // The circular apron also has a curb between exits. At the tip of a
        // wide turn the nearest centreline can be a full junction radius away.
        if ((p - node).sqrMagnitude < (Junction + 1.3f) * (Junction + 1.3f))
        {
            if ((p - node).sqrMagnitude < Mathf.Pow(Junction - clearance - .2f, 2))
                return false;
            var disc = node + (p - node).normalized * (Junction - clearance - .2f);
            if ((disc - p).sqrMagnitude < (inside - p).sqrMagnitude)
                inside = disc;
        }
        else if (hit.Gap > Edge + 1.7f)
            return false;
        Vector3 local = to - Planet.body.P;
        float y = local.magnitude - radius - Level(hit.Id, hit.S, hit.Side);
        if (y < -.15f || y > 3.6f || !Sample(from, out _, out _))
            return false;
        corrected = Planet.body.P + DawnportLayout.Direction(radius, inside) * local.magnitude;
        inward = (corrected - to).normalized;
        return true;
    }

    void BuildSpan(int id, int begin, int end)
    {
        var r = Links[id];
        Vector3 pivot = Deck(id, r.S[begin]);
        const int cols = 7;
        var pos = new Vector3[(end - begin + 1) * cols];
        var uv = new Vector2[pos.Length];
        var profile = new Vector2[pos.Length];
        var idx = new int[(end - begin) * 6 * (cols - 1)];
        var kit = new RoverMesh();
        int tri = 0;
        for (int j = begin; j <= end; j++)
        {
            float s = r.S[j],
                nearest = Mathf.Min(s, r.Length - s);
            for (int k = 0; k < cols; k++)
            {
                float x =
                    k == 0 ? -Edge
                    : k == 6 ? Edge
                    : (k - 3) * HalfWidth * .5f;
                int a = (j - begin) * cols + k;
                pos[a] = Deck(id, s, x, -.022f * (1 - Smooth(11, 16, nearest))) - pivot;
                uv[a] = new Vector2(x, s);
                profile[a] = new Vector2(HalfWidth, 1 - Smooth(14, 21, nearest));
                if (k == cols - 1 || j == end)
                    continue;
                idx[tri++] = a;
                idx[tri++] = a + cols;
                idx[tri++] = a + 1;
                idx[tri++] = a + 1;
                idx[tri++] = a + cols;
                idx[tri++] = a + cols + 1;
            }
            if (j == end)
                continue;
            float next = r.S[j + 1];
            Vector3 up = (pivot + pos[(j - begin) * cols + 3]).normalized;
            for (int side = -1; side <= 1; side += 2)
            {
                var a = Deck(id, s, side * Edge) - pivot;
                var b = Deck(id, next, side * Edge) - pivot;
                Vector3 outward = (a + pivot - Deck(id, s)).normalized;
                kit.Face(a, b, b - up * .99f, a - up * .99f, outward, beam);
                if (heights[id][j] - Terrain(r.Path[j]) < 5.6f)
                    kit.Face(a - up * .99f, b - up * .99f, b - up * 9, a - up * 9, outward, wall);
                if (nearest < 17 || (id == Spur && s < 12))
                    continue;
                var rot = Quaternion.LookRotation(b - a, up);
                float length = (b - a).magnitude;
                Vector3 mid = (a + b) * .5f - outward * .21f;
                kit.Box(mid + up * .17f, new Vector3(.43f, .37f, length + .045f), wall, rot);
                kit.Bar(
                    a + up * .77f - outward * .19f,
                    b + up * .77f - outward * .19f,
                    .083f,
                    M.Satin,
                    5
                );
                kit.Bar(a - outward * .19f, a + up * .83f - outward * .19f, .092f, beam, 5);
                if (j % 3 == 0)
                    kit.Box(
                        a + up * .65f - outward * .24f,
                        new Vector3(.19f, .14f, .16f),
                        side < 0 ? M.Signal : blue,
                        rot
                    );
                if (j % 12 == (side > 0 ? 0 : 6))
                {
                    var foot = a - outward * .36f;
                    var top = foot + up * 7.25f;
                    var tip = top - outward * 2.43f + up * .64f;
                    kit.Bar(foot, top, .102f, beam);
                    kit.Bar(top, tip, .077f, beam);
                    kit.Bar(top - up * 1.04f, tip + outward * .82f, .045f, M.Satin, 4);
                    kit.Box(tip + outward * .56f, new Vector3(1.35f, .16f, .37f), beam, rot);
                    kit.Box(
                        tip + outward * .56f - up * .092f,
                        new Vector3(1.2f, .046f, .31f),
                        M.White,
                        rot
                    );
                }
            }
            if (j % 6 == 0 && nearest > 18)
            {
                Vector3 c = Deck(id, s) - pivot,
                    d = (Deck(id, s, 1) - pivot - c).normalized;
                float depth = Mathf.Max(1, heights[id][j] - Terrain(r.Path[j]) + 3);
                if (depth > 6)
                {
                    var rot = Quaternion.LookRotation(Vector3.Cross(d, up), up);
                    kit.Box(c - up * .78f, new Vector3(15.18f, 1.38f, 2.12f), wall, rot);
                    for (int k = -1; k <= 1; k += 2)
                        kit.Bar(
                            c + d * (k * 4) - up,
                            c + d * (k * 2.4f) - up * depth,
                            1.08f,
                            wall,
                            8
                        );
                }
            }
            var l = Deck(id, s, -Edge) - pivot;
            var f = Deck(id, s, Edge) - pivot;
            kit.Face(
                l - up * .96f,
                f - up * .96f,
                Deck(id, next, Edge) - pivot - up * .96f,
                Deck(id, next, -Edge) - pivot - up * .96f,
                -up,
                beam
            );
        }
        var mesh = new Mesh
        {
            name = "Coast / surveyed road bed",
            vertices = pos,
            uv = uv,
            uv2 = profile,
            triangles = idx,
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.UploadMeshData(true);
        var t = Child(root, Stops[r.A].Name + " to " + Stops[r.B].Name);
        t.localPosition = pivot;
        Apply(t, mesh, bitumen, false);
        Triangles += idx.Length / 3;
        Fit(root, "Spandrels, flash rails and marine lights", kit, pivot);
    }

    void JunctionDeck(int id)
    {
        const int steps = 48;
        var p = Stops[id].Point;
        float h = levels[id];
        var center = Local(p, h + .015f);
        var vertices = new Vector3[steps + 1];
        var uv = new Vector2[steps + 1];
        var profile = new Vector2[steps + 1];
        var triangles = new int[steps * 3];
        var wallKit = new RoverMesh();
        Vector3 up = center.normalized;
        for (int i = 0; i <= steps; i++)
        {
            profile[i] = new Vector2(24, 1);
            if (i == 0)
                continue;
            float angle = (i - 1) * Mathf.PI * 2 / steps;
            uv[i] = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * Junction;
            vertices[i] = Local(p + uv[i], h + .015f) - center;
            triangles[3 * i - 3] = 0;
            triangles[3 * i - 2] = i;
            triangles[3 * i - 1] = 1 + i % steps;
        }
        for (int i = 1; i <= steps; i++)
        {
            var a = vertices[i];
            var b = vertices[1 + i % steps];
            var mid = (a + b) / 2;
            wallKit.Face(a, b, b - up * (h + 4), a - up * (h + 4), mid, wall);
            if (Find(p + (uv[i] + uv[1 + i % steps]) * .5f, out var hit) && hit.Gap > Edge + .88f)
            {
                var rot = Quaternion.LookRotation(b - a, up);
                wallKit.Box(
                    mid + up * .29f,
                    new Vector3(.53f, .65f, (b - a).magnitude + .05f),
                    beam,
                    rot
                );
                wallKit.Bar(a + up * .66f, b + up * .66f, .049f, M.Signal, 5);
            }
        }
        var mesh = new Mesh
        {
            name = "Transfer apron",
            vertices = vertices,
            uv = uv,
            uv2 = profile,
            triangles = triangles,
        };
        mesh.RecalculateNormals();
        mesh.UploadMeshData(true);
        var t = Child(root, Stops[id].Name);
        t.localPosition = center;
        Apply(t, mesh, bitumen, false);
        Triangles += steps;
        Fit(root, "Apron / wave break", wallKit, center);
    }
}
