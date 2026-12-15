using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// All energy wakes, impacts and attack tells share a bounded dynamic batch.
// The profile of each camera-facing ribbon is shaded in RiftPlasma.
internal sealed class RiftEffects : System.IDisposable
{
    internal enum Shape
    {
        Impact,
        Ring,
        Boundary,
        Break,
        Conduit,
        Corona,
        Rift,
        Volley,
        Spiral,
        Shield,
        Bolt,
        Intake,
    }

    public static readonly Color Cyan = new Color(.03f, .8f, 1.65f),
        Amber = new Color(1.75f, .37f, .024f),
        Violet = new Color(1.04f, .068f, 1.68f),
        Jade = new Color(.05f, 1.38f, .49f),
        Red = new Color(1.6f, .06f, .12f);

    struct Pulse
    {
        public Vector3 start,
            end,
            axis;
        public Color color;
        public float life,
            age,
            size;
        public Shape shape;
        public int seed;
    }

    readonly Pulse[] pool = new Pulse[128];
    readonly List<Vector3> verts = new(24576);
    readonly List<Vector2> tex = new(24576);
    readonly List<Color> tints = new(24576);
    readonly List<int> indices = new(65536);
    readonly Mesh mesh;
    readonly Material material;
    readonly GameObject batch;
    readonly MeshRenderer renderer;
    Vector3 eye,
        up,
        right;
    int head,
        tier;
    public int Spawned { get; private set; }
    public int Vertices => verts.Count;

    public RiftEffects()
    {
        mesh = new Mesh { name = "Rift / ion filaments" };
        mesh.MarkDynamic();
        material = new Material(Resources.Load<Shader>("RiftPlasma"));
        batch = new GameObject("Rift / energy wakes");
        batch.AddComponent<MeshFilter>().sharedMesh = mesh;
        renderer = batch.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.enabled = false;
    }

    public void Emit(
        Shape shape,
        Vector3 a,
        Vector3 b,
        Vector3 axis,
        Color tint,
        float size,
        float life
    )
    {
        int slot = head;
        head = (head + 1) % pool.Length;
        pool[slot] = new Pulse
        {
            shape = shape,
            start = a,
            end = b,
            axis = axis.sqrMagnitude < .001f ? Vector3.up : axis.normalized,
            color = tint,
            size = size,
            life = Mathf.Max(.04f, life),
            seed = (++Spawned * 139) % 521,
        };
    }

    public void Shift(Vector3 by)
    {
        for (int j = 0; j < pool.Length; j++)
        {
            pool[j].start -= by;
            pool[j].end -= by;
        }
    }

    void Vertex(Vector3 v, float side, float cap, Color tint)
    {
        verts.Add(v);
        tex.Add(new Vector2(side, cap));
        tints.Add(tint);
    }

    void Stroke(
        Vector3 a,
        Vector3 b,
        float wa,
        float wb,
        Color tint,
        float opacity,
        bool tips = false
    )
    {
        if (verts.Count >= 24572 || opacity < .003f)
            return;
        var cross = Vector3.Cross(b - a, eye - a).normalized;
        if (cross.sqrMagnitude < .01f)
            return;
        int start = verts.Count;
        tint.a = opacity;
        Vertex(a - cross * wa, -1, tips ? 0 : .5f, tint);
        Vertex(a + cross * wa, 1, tips ? 0 : .5f, tint);
        Vertex(b - cross * wb, -1, tips ? 1 : .5f, tint);
        Vertex(b + cross * wb, 1, tips ? 1 : .5f, tint);
        indices.Add(start);
        indices.Add(start + 1);
        indices.Add(start + 2);
        indices.Add(start + 2);
        indices.Add(start + 1);
        indices.Add(start + 3);
    }

    void Beam(Vector3 a, Vector3 b, float w, Color color, float fade)
    {
        Stroke(a, b, 2.3f * w, 1.65f * w, color, fade * .17f, true);
        Stroke(a, b, w, .72f * w, color, fade, true);
    }

    void Star(Vector3 p, float size, Color col, float opacity)
    {
        Stroke(
            p - right * size,
            p + right * size,
            size * .25f,
            size * .25f,
            col,
            opacity * .6f,
            true
        );
        Stroke(
            p - up * size * .65f,
            p + up * size * .65f,
            size * .08f,
            size * .08f,
            col,
            opacity * .55f,
            true
        );
        for (int i = -2; i <= 2; i++)
        {
            Vector3 dir = (right + up * (i * .47f)).normalized;
            Stroke(
                p - dir * size * .41f,
                p + dir * size * .41f,
                size * .49f,
                size * .49f,
                col,
                .13f * opacity,
                true
            );
        }
    }

    static void Basis(Vector3 axis, out Vector3 x, out Vector3 y)
    {
        x = Vector3.Cross(axis, Mathf.Abs(axis.y) > .91f ? Vector3.right : Vector3.up).normalized;
        y = Vector3.Cross(axis, x);
    }

    void Orbit(
        Vector3 p,
        Vector3 normal,
        float r,
        float width,
        Color color,
        float fade,
        float phase = 0,
        float arc = 6.283185f
    )
    {
        Basis(normal, out var a, out var b);
        int n = tier == 0 ? 22 : 42;
        Vector3 last = p + (a * Mathf.Cos(phase) + b * Mathf.Sin(phase)) * r;
        for (int i = 1; i <= n; i++)
        {
            float t = (float)i / n,
                angle = phase + arc * t;
            Vector3 pt = p + (a * Mathf.Cos(angle) + b * Mathf.Sin(angle)) * r;
            Stroke(last, pt, width, width, color, fade * (arc < 6 ? 0.15f + 0.85f * t : 1));
            last = pt;
        }
    }

    void Render(Pulse e, bool motion)
    {
        float t = Mathf.Clamp01(e.age / e.life),
            fade = 1 - t,
            ease = 1 - fade * fade * fade,
            r = e.size;
        Color col = e.color;
        Vector3 p = e.start,
            dir = (e.end - p).normalized,
            n = e.axis;
        if ((eye - p).sqrMagnitude > 1400 * 1400)
            return;
        if (e.shape == Shape.Bolt)
        {
            Beam(p, e.end, r, col, fade);
            Star(e.end, r * 1.4f, col, fade);
            return;
        }
        if (e.shape == Shape.Conduit || e.shape == Shape.Spiral || e.shape == Shape.Volley)
        {
            var end = Vector3.LerpUnclamped(p, e.end, Mathf.Clamp01(t * 6 + 0.12f));
            Basis(dir, out var x, out var y);
            float weight = .68f + .32f * Mathf.Sin(t * 3.14f);
            if (e.shape != Shape.Volley)
                Beam(p, end, r * weight, col, fade);
            Star(p, r * 1.74f, col, fade);
            int count = e.shape == Shape.Volley ? 5 : 3;
            int slices = tier == 0 ? 13 : 25;
            for (int k = 0; k < count; k++)
            {
                var previous = p;
                for (int j = 1; j <= slices; j++)
                {
                    float u = (float)j / slices;
                    float twist =
                        e.shape == Shape.Volley ? 1.5f
                        : e.shape == Shape.Spiral ? 15
                        : 24;
                    float angle = 6.28319f * k / count + u * twist - t * (motion ? 8 : 0);
                    float a =
                        e.shape == Shape.Volley ? 2.2f
                        : e.shape == Shape.Spiral ? .93f
                        : .51f;
                    var pt =
                        Vector3.Lerp(p, end, u)
                        + (x * Mathf.Cos(angle) + y * Mathf.Sin(angle))
                            * r
                            * a
                            * Mathf.Sin(u * Mathf.PI);
                    Stroke(
                        previous,
                        pt,
                        r * (e.shape == Shape.Volley ? .38f : .14f),
                        r * .098f,
                        col,
                        fade * .99f
                    );
                    previous = pt;
                }
            }
            Star(end, r * 2, col, fade);
            return;
        }
        var view = (eye - p).normalized;
        if (e.shape == Shape.Boundary)
        {
            Orbit(p, n, r, .074f, col, fade);
            return;
        }
        if (e.shape == Shape.Ring || e.shape == Shape.Rift)
        {
            float expansion = e.shape == Shape.Rift ? Mathf.Clamp01(t * 2.6f) : ease;
            Orbit(p, n, r * expansion, r * .063f, col, fade);
            Orbit(p, n, r * expansion * .87f, r * .034f, col, fade * .53f);
            if (e.shape == Shape.Rift)
            {
                Orbit(p, view, r * expansion * .7f, r * .092f, col, fade);
                Star(p, r * .81f, col, fade * fade);
            }
            return;
        }
        if (e.shape == Shape.Intake)
        {
            // Trace the inhalation around the jaw edges so the face stays readable.
            // Ground telegraphs retain the authoritative timing and blast radius.
            var side = Vector3.Cross(view, n).normalized;
            if (side.sqrMagnitude < .01f)
                side = right;
            var rise = Vector3.Cross(side, view).normalized;
            float phase = motion ? t : .63f;
            int motes = tier == 0 ? 9 : 18;
            for (int j = 0; j < motes; j++)
            {
                float turn = j * 2.399963f + e.seed * 1.337f;
                float w = Mathf.Repeat(j * .39f + e.seed * .219f, 1);
                float reach = (.32f + w * .71f) * (1.46f - .71f * phase);
                var edge = side * (Mathf.Cos(turn) < 0 ? -1 : 1);
                var q =
                    p
                    + r * (edge * (.57f + reach * .81f) + rise * (Mathf.Sin(turn) * reach - .18f));
                var tangent =
                    (p - q) * (.059f + .13f * w)
                    + rise * (Mathf.Cos(3 * turn + phase * 4) * r * .156f);
                var mid = q + tangent * .54f + rise * .047f * r;
                float stroke = r * (.018f + .029f * w);
                Stroke(q, mid, .003f, stroke, col, fade * .43f);
                Stroke(mid, q + tangent, stroke, .002f, col, fade * .92f);
            }
            return;
        }
        if (e.shape == Shape.Corona || e.shape == Shape.Shield)
        {
            Orbit(p, view, r * (.96f + t * .47f), r * .071f, col, fade * .78f);
            for (int k = 0; k < 4; k++)
            {
                var axis = Quaternion.AngleAxis(45 * k, n) * right;
                Orbit(
                    p,
                    (axis + n * .3f).normalized,
                    r * (1 + t * .12f),
                    r * .086f,
                    col,
                    fade * .82f,
                    k + 3 * t,
                    3.7f
                );
            }
            return;
        }
        bool large = e.shape == Shape.Break;
        Star(p, r * (1.32f - t), col, fade * fade);
        Orbit(p, large ? n : view, r * ease, r * .068f * (1 - .5f * t), col, fade);
        if (large)
            Orbit(p, view, r * ease * .72f, r * .034f, col, fade);
        int rays = (large ? 31 : 13) * (tier == 0 ? 1 : 2);
        for (int j = 0; j < rays; j++)
        {
            float phase = j * 2.399963f + e.seed;
            float v = 2f * (j + .5f) / rays - 1;
            float s = Mathf.Sqrt(1 - v * v);
            Vector3 burst = new Vector3(Mathf.Cos(phase) * s, v, Mathf.Sin(phase) * s);
            float speed = .34f + 1.12f * Mathf.Repeat(phase * .7321f, 1);
            float d = r * (.09f + ease * speed);
            Vector3 spark = p + burst * d - n * (r * .31f * t * t);
            Stroke(
                spark,
                spark - burst * r * .32f * fade,
                r * .025f,
                .001f,
                j % 4 == 0 ? Amber : col,
                fade
            );
        }
    }

    public void Tick(Camera cam, float dt, int quality, bool motion)
    {
        if (!cam || !renderer)
            return;
        eye = cam.transform.position;
        up = cam.transform.up;
        right = cam.transform.right;
        tier = quality;
        verts.Clear();
        tints.Clear();
        indices.Clear();
        tex.Clear();
        // Prioritize the latest impacts if the arena reaches its vertex cap.
        for (int i = 0; i < pool.Length; i++)
        {
            int j = (head + pool.Length - i - 1) % pool.Length;
            var p = pool[j];
            if (p.age >= p.life)
                continue;
            if (verts.Count < 24572)
                Render(p, motion);
            pool[j].age += dt;
        }
        renderer.enabled = verts.Count > 0;
        if (!renderer.enabled)
            return;
        mesh.Clear(false);
        mesh.SetVertices(verts);
        mesh.SetUVs(0, tex);
        mesh.SetColors(tints);
        mesh.SetTriangles(indices, 0, true);
    }

    public void Dispose()
    {
        if (batch)
            Object.Destroy(batch);
        if (material)
            Object.Destroy(material);
        if (mesh)
            Object.Destroy(mesh);
    }
}
