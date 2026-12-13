using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A complete rover section is one indexed mesh. Vertex attributes carry the coating,
// roughness and lamp response, so bolts, tread blocks and decals cost no extra draw calls.
internal sealed partial class RoverMesh
{
    internal readonly struct Finish
    {
        public readonly Color32 color;
        public readonly Vector4 surface;

        public Finish(Color32 color, float metal, float smooth, float glow = 0, float action = 0)
        {
            this.color = color;
            surface = new Vector4(metal, smooth, glow, action);
        }
    }

    readonly List<Vector3> points = new List<Vector3>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<Vector4> surface = new List<Vector4>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<int> indices = new List<int>();
    static readonly Vector3 X = Vector3.right,
        Y = Vector3.up,
        Z = Vector3.forward;
    internal int Triangles => indices.Count / 3;

    int Add(Vector3 p, Vector3 n, Finish finish, Vector2 tex)
    {
        int k = points.Count;
        points.Add(p);
        normals.Add(n);
        colors.Add(finish.color);
        surface.Add(finish.surface);
        uv.Add(tex);
        return k;
    }

    void Indices(int a, int b, int c, int d, bool clockwise)
    {
        if (clockwise)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
            indices.Add(a);
            indices.Add(c);
            indices.Add(d);
        }
        else
        {
            indices.Add(a);
            indices.Add(c);
            indices.Add(b);
            indices.Add(a);
            indices.Add(d);
            indices.Add(c);
        }
    }

    public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Finish finish)
    {
        Vector3 n = Vector3.Cross(b - a, d - a).normalized;
        if (n.sqrMagnitude < .5f)
            return;
        bool correct = Vector3.Dot(n, outward) > 0;
        if (!correct)
            n = -n;
        int start = Add(a, n, finish, Vector2.zero);
        Add(b, n, finish, Vector2.right);
        Add(c, n, finish, Vector2.one);
        Add(d, n, finish, Vector2.up);
        Indices(start, start + 1, start + 2, start + 3, correct);
    }

    public void SmoothFace(
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 d,
        Vector3 na,
        Vector3 nb,
        Vector3 nc,
        Vector3 nd,
        Finish finish
    )
    {
        int start = Add(a, na, finish, Vector2.zero);
        Add(b, nb, finish, Vector2.right);
        Add(c, nc, finish, Vector2.one);
        Add(d, nd, finish, Vector2.up);
        Indices(
            start,
            start + 1,
            start + 2,
            start + 3,
            Vector3.Dot(Vector3.Cross(b - a, d - a), na + nb + nc + nd) >= 0
        );
    }

    public void Mark(Vector3 center, Vector3 across, Vector3 up, int column, int row, Finish finish)
    {
        Vector3 n = Vector3.Cross(across, up).normalized;
        // An exterior camera sees the horizontal face tangent from the opposite direction.
        float x0 = (column + .985f) / 4,
            x1 = (column + .015f) / 4;
        float y1 = 1 - (row + .015f) / 4,
            y0 = 1 - (row + .985f) / 4;
        int i = Add(center - across - up, n, finish, new Vector2(x0, y0));
        Add(center + across - up, n, finish, new Vector2(x1, y0));
        Add(center + across + up, n, finish, new Vector2(x1, y1));
        Add(center - across + up, n, finish, new Vector2(x0, y1));
        Indices(i, i + 1, i + 2, i + 3, true);
    }

    public void Box(Vector3 p, Vector3 size, Finish f, Quaternion rotation = default)
    {
        if (rotation == default)
            rotation = Quaternion.identity;
        Vector3 x = rotation * X * size.x * .5f,
            y = rotation * Y * size.y * .5f,
            z = rotation * Z * size.z * .5f;
        void Side(Vector3 n, Vector3 u, Vector3 v)
        {
            Vector3 at = p + n;
            Face(at - u - v, at + u - v, at + u + v, at - u + v, n, f);
        }
        Side(z, x, y);
        Side(-z, -x, y);
        Side(x, -z, y);
        Side(-x, z, y);
        Side(y, x, -z);
        Side(-y, x, z);
    }

    public void Bar(Vector3 a, Vector3 b, float radius, Finish finish, int sides = 6)
    {
        Vector3 axis = b - a;
        if (axis.sqrMagnitude < .000001f)
            return;
        Vector3 n = axis.normalized;
        Vector3 tangent = Vector3.Cross(n, Mathf.Abs(n.y) > .85f ? X : Y).normalized;
        Vector3 bitangent = Vector3.Cross(n, tangent);
        for (int i = 0; i < sides; i++)
        {
            float s = 2 * Mathf.PI * i / sides,
                t = 2 * Mathf.PI * (i + 1) / sides;
            Vector3 r = (tangent * Mathf.Cos(s) + bitangent * Mathf.Sin(s)) * radius;
            Vector3 q = (tangent * Mathf.Cos(t) + bitangent * Mathf.Sin(t)) * radius;
            Face(a + r, a + q, b + q, b + r, r + q, finish);
        }
    }

    public void Lens(Vector3 center, Vector3 outward, float radius, Finish finish, int sides = 10)
    {
        var n = outward.normalized;
        var u = Vector3.Cross(n, Mathf.Abs(n.y) > .85f ? X : Y).normalized;
        var v = Vector3.Cross(n, u);
        int middle = Add(center, n, finish, Vector2.one * .5f);
        for (int j = 0; j <= sides; j++)
        {
            float angle = j * 2 * Mathf.PI / sides;
            var q = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
            int i = Add(center + q * radius, (n + q * .14f).normalized, finish, Vector2.zero);
            if (j > 0)
            {
                indices.Add(middle);
                indices.Add(i - 1);
                indices.Add(i);
            }
        }
    }

    public void Oval(Vector3 center, Vector3 size, Finish finish)
    {
        const int rings = 7,
            slices = 12;
        int first = points.Count;
        for (int j = 0; j <= rings; j++)
        {
            float h = Mathf.PI * j / rings;
            for (int k = 0; k <= slices; k++)
            {
                float a = 2 * Mathf.PI * k / slices;
                var n = new Vector3(
                    Mathf.Sin(h) * Mathf.Cos(a),
                    Mathf.Cos(h),
                    Mathf.Sin(h) * Mathf.Sin(a)
                );
                int current = Add(center + Vector3.Scale(size, n) * .5f, n, finish, Vector2.zero);
                if (j == 0 || k == 0)
                    continue;
                int above = current - slices - 1;
                Indices(above - 1, above, current, current - 1, true);
            }
        }
    }

    // Flat chamfered cross sections give panels clean silhouette breaks and mask mechanical cavities.
    // Section values are half width, bottom, top, longitudinal position.
    public void Shell(Vector4[] stations, Finish finish, float shoulder = .19f)
    {
        Vector2[] a =
        {
            new Vector2(-1, .23f),
            new Vector2(-1, .77f),
            new Vector2(-1 + shoulder, 1),
            new Vector2(1 - shoulder, 1),
            new Vector2(1, .77f),
            new Vector2(1, .23f),
            new Vector2(1 - shoulder, 0),
            new Vector2(-1 + shoulder, 0),
        };
        Vector3 P(Vector4 station, int j) =>
            new Vector3(station.x * a[j].x, Mathf.Lerp(station.y, station.z, a[j].y), station.w);
        for (int k = 0; k < stations.Length - 1; k++)
        for (int j = 0; j < a.Length; j++)
        {
            int next = (j + 1) % a.Length;
            Vector2 middle = (a[j] + a[next]) * .5f;
            var n = new Vector3(middle.x, (middle.y - .5f) * 2, 0);
            Face(
                P(stations[k], j),
                P(stations[k], next),
                P(stations[k + 1], next),
                P(stations[k + 1], j),
                n,
                finish
            );
        }
        for (int end = 0; end < 2; end++)
        {
            var st = stations[end == 0 ? 0 : stations.Length - 1];
            Vector3 c = new Vector3(0, (st.y + st.z) * .5f, st.w),
                n = end == 0 ? -Z : Z;
            for (int j = 0; j < 8; j += 2)
                Face(c, P(st, j), P(st, (j + 1) % 8), P(st, (j + 2) % 8), n, finish);
        }
    }

    public void TireRing(Vector2[] profile, int segments, Finish f)
    {
        var first = points.Count;
        for (int k = 0; k < profile.Length; k++)
        {
            Vector2 d =
                profile[Mathf.Min(profile.Length - 1, k + 1)] - profile[Mathf.Max(0, k - 1)];
            for (int j = 0; j <= segments; j++)
            {
                float a = 2 * Mathf.PI * j / segments;
                Vector3 r = new Vector3(0, Mathf.Cos(a), Mathf.Sin(a));
                Vector3 n = (r * d.x - X * d.y).normalized;
                Add(
                    X * profile[k].x + r * profile[k].y,
                    n,
                    f,
                    new Vector2((float)j / segments, (float)k / (profile.Length - 1))
                );
                if (k == 0 || j == 0)
                    continue;
                int cur = first + k * (segments + 1) + j,
                    back = cur - segments - 1;
                Indices(back - 1, back, cur, cur - 1, true);
            }
        }
    }

    public void Turned(
        Vector3 center,
        Vector2[] profile,
        int slices,
        Finish finish,
        Quaternion rotation = default
    )
    {
        if (rotation == default)
            rotation = Quaternion.identity;
        int first = points.Count;
        for (int j = 0; j < profile.Length; j++)
        {
            Vector2 slope =
                profile[Mathf.Min(j + 1, profile.Length - 1)] - profile[Mathf.Max(0, j - 1)];
            for (int k = 0; k <= slices; k++)
            {
                float angle = 2 * Mathf.PI * k / slices;
                var ray = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var normal = rotation * (ray * slope.y - Y * slope.x).normalized;
                int current = Add(
                    center + rotation * (ray * profile[j].x + Y * profile[j].y),
                    normal,
                    finish,
                    new Vector2((float)k / slices, (float)j / (profile.Length - 1))
                );
                if (j > 0 && k > 0)
                {
                    var previous = current - slices - 1;
                    Indices(previous - 1, previous, current, current - 1, false);
                }
            }
        }
    }

    public void CylinderMark(
        float angle,
        float radius,
        float from,
        float to,
        float angleWidth,
        int column,
        int row,
        Finish finish
    )
    {
        int first = points.Count;
        for (int i = 0; i <= 8; i++)
        {
            float t = i / 8f,
                a = (angle + (t - .5f) * angleWidth) * Mathf.Deg2Rad;
            var n = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            float u = (column + Mathf.Lerp(.015f, .985f, t)) / 4;
            Add(n * radius + Y * from, n, finish, new Vector2(u, 1 - (row + .985f) / 4));
            Add(n * radius + Y * to, n, finish, new Vector2(u, 1 - (row + .015f) / 4));
            if (i > 0)
            {
                int k = first + i * 2;
                Indices(k - 2, k - 1, k + 1, k, true);
            }
        }
    }

    public Mesh FinishMesh(string name, bool readable = false)
    {
        var mesh = new Mesh { name = name };
        if (points.Count > 65535)
            mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetUVs(0, uv);
        mesh.SetUVs(1, surface);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateBounds();
        mesh.UploadMeshData(!readable);
        return mesh;
    }
}
