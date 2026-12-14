using UnityEngine;
using F = RoverMesh.Finish;

// A body station is a transverse section at a specific axle-relative distance.
// Thin, folded skins and returned edges stay in the same vertex-colour draw as the hull.
internal static class MotorPanels
{
    public static F Paint(uint c, float clear = .71f) => Coat(c, .34f, clear, -2);

    public static F Coat(uint c, float metal, float satin, float kind = 0, float energy = 0) =>
        new F(
            new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255),
            metal,
            satin,
            energy,
            kind
        );

    public static readonly F Carbon = Coat(0x242d31, .18f, .42f, -3),
        Ceramic = Paint(0xe9e6d6),
        Seam = Coat(0x11191f, .14f, .31f),
        Window = Coat(0x112731, .39f, .92f, -4),
        Satin = Coat(0xb1bfc0, .68f, .53f, -5),
        Sidewall = Coat(0x30363b, .012f, .33f, -6),
        Stencil = Coat(0xffffff, .18f, .47f, -7),
        Print = Coat(0xffffff, .045f, .39f, -7, .85f),
        Ember = Paint(0xfc6b23),
        Tub = Paint(0x354856, .61f),
        Oxide = Paint(0x943b21),
        Tail = Coat(0xff3526, .07f, .65f, 1, 4.2f),
        Run = Coat(0xff402c, .08f, .68f, 0, 1.2f),
        White = Coat(0xd0f6ff, .16f, .61f, 0, 2.18f),
        Signal = Coat(0xff8b27, .12f, .55f, 0, 1.61f);

    public static void Bind(Material m)
    {
        m.SetTexture("_MotorPrint", Resources.Load<Texture2D>("WayfarerUI/MotorPrint"));
        m.SetTexture("_FieldWear", Resources.Load<Texture2D>("WayfarerUI/FieldRoverCoating"));
    }

    // A pressed panel is defined by its visible outline. Return the edge, roll
    // into a small bevel, then close the front without a zero-area triangle.
    public static void Panel(
        RoverMesh b,
        Vector3 n,
        float depth,
        F paint,
        F edge,
        params Vector3[] outline
    )
    {
        n.Normalize();
        Vector3 mid = Vector3.zero;
        foreach (var pt in outline)
            mid += pt;
        mid /= outline.Length;
        float r = Mathf.Min(depth * .28f, .016f);
        Vector3 lip(Vector3 p) =>
            Vector3.MoveTowards(p, mid, Mathf.Min(r, (mid - p).magnitude * .09f));
        for (int j = 0; j < outline.Length; j++)
        {
            Vector3 a = outline[j],
                c = outline[(j + 1) % outline.Length],
                p = lip(a),
                q = lip(c);
            Vector3 outwards = Vector3.ProjectOnPlane((a + c) * .5f - mid, n).normalized;
            b.Face(a - n * depth, c - n * depth, c - n * r, a - n * r, outwards, edge);
            b.Face(a - n * r, c - n * r, q, p, outwards + n, paint);
            b.Face(mid, p, (p + q) * .5f, q, n, paint);
        }
    }

    // The section can move outward as it approaches an axle. The four vertical
    // levels break reflections over a chine and a narrow rolled top shoulder.
    public readonly struct Section
    {
        public readonly float z,
            inside,
            outside,
            low,
            high;

        public Section(float at, float from, float to, float bottom, float top)
        {
            z = at;
            inside = from;
            outside = to;
            low = bottom;
            high = top;
        }

        public Vector3 Point(int side, int j)
        {
            float w = outside - inside,
                h = high - low;
            float dw = Mathf.Min(.078f, w * .19f);
            float dh = Mathf.Min(.079f, h * .33f);
            float station = z;
            Vector3 point(float x, float y) => new Vector3(side * x, y, station);
            switch (j)
            {
                case 0:
                    return point(inside, low);
                case 1:
                    return point(outside - dw, low);
                case 2:
                    return point(outside, low + dh);
                case 3:
                    return point(outside, high - dh);
                case 4:
                    return point(outside - .75f * dw, high - .23f * dh);
                case 5:
                    return point(outside - 1.63f * dw, high);
                default:
                    return point(inside, high);
            }
        }
    }

    public static void Wing(
        RoverMesh m,
        int side,
        F deck,
        F flank,
        F keel,
        params Section[] sections
    )
    {
        Vector3 x = Vector3.right * side,
            y = Vector3.up;
        for (int i = 0; i < sections.Length - 1; i++)
        {
            var a = sections[i];
            var b = sections[i + 1];
            for (int j = 0; j < 7; j++)
            {
                int k = (j + 1) % 7;
                var n =
                    j == 0 ? -y
                    : j == 1 ? x - y
                    : j == 2 ? x
                    : j == 3 ? x + y
                    : j == 4 || j == 5 ? y
                    : -x;
                var f =
                    j < 2 || j == 6 ? keel
                    : j == 2 ? flank
                    : deck;
                m.Face(
                    a.Point(side, j),
                    b.Point(side, j),
                    b.Point(side, k),
                    a.Point(side, k),
                    n,
                    f
                );
            }
        }
        foreach (int end in new[] { -1, 1 })
        {
            var s = sections[end < 0 ? 0 : sections.Length - 1];
            Vector3 mid = (s.Point(side, 0) + s.Point(side, 4)) * .5f;
            for (int i = 0; i < 7; i++)
            {
                var p = s.Point(side, i);
                var q = s.Point(side, (i + 1) % 7);
                m.Face(mid, p, (p + q) * .5f, q, Vector3.forward * end, flank);
            }
        }
    }
}
