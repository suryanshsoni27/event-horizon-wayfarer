using UnityEngine;
using M = MotorPanels;

internal sealed partial class RoverVehicleArt
{
    static Vector3 WheelPoint(float axial, float radius, float radians) =>
        P(axial, radius * Mathf.Cos(radians), radius * Mathf.Sin(radians));

    Mesh BuildFieldWheel()
    {
        // The contact radius is the native solver's 0.52 m. The rubber carcass is smaller, so
        // pavement still meets the crowns of the directional lugs as the actual axle rotates.
        var b = new RoverMesh();
        const int segments = 40;
        Vector2 R(float x, float r) => new Vector2(x, r);
        b.TireRing(
            new[]
            {
                R(-.199f, .246f),
                R(-.222f, .275f),
                R(-.235f, .359f),
                R(-.222f, .425f),
                R(-.192f, .46f),
                R(-.135f, .486f),
                R(-.050f, .491f),
                R(.05f, .491f),
                R(.135f, .486f),
                R(.192f, .46f),
                R(.222f, .425f),
                R(.235f, .359f),
                R(.222f, .275f),
                R(.199f, .246f),
            },
            segments,
            M.Sidewall
        );
        foreach (int s in new[] { -1, 1 })
        {
            void Ring(Vector2[] points, RoverMesh.Finish finish)
            {
                for (int i = 0; i < points.Length; i++)
                    points[i].x *= s;
                if (s < 0)
                    System.Array.Reverse(points);
                b.TireRing(points, segments, finish);
            }
            Ring(
                new[] { R(.234f, .347f), R(.243f, .338f), R(.245f, .314f), R(.233f, .306f) },
                M.Carbon
            );
            Ring(
                new[] { R(.232f, .307f), R(.249f, .293f), R(.248f, .281f), R(.211f, .267f) },
                M.Satin
            );
            Ring(new[] { R(.233f, .305f), R(.254f, .309f), R(.249f, .289f) }, M.Ember);
            Ring(new[] { R(.209f, .275f), R(.167f, .266f), R(.144f, .258f) }, M.Tub);
            b.Bar(P(s * .122f, 0, 0), P(s * .151f, 0, 0), .247f, M.Carbon, 24);
            b.Lens(P(s * .152f, 0, 0), s * X, .246f, M.Seam, 24);
            b.Bar(P(s * .145f, 0, 0), P(s * .233f, 0, 0), .122f, M.Tub, 18);
            b.Lens(P(s * .236f, 0, 0), s * X, .122f, M.Satin, 18);
            b.Lens(P(s * .238f, 0, 0), s * X, .097f, M.Seam, 18);
            b.Lens(P(s * .239f, 0, 0), s * X, .066f, M.Ember, 6);
            b.Lens(P(s * .241f, 0, 0), s * X, .034f, M.Carbon, 6);
            for (int j = 0; j < 6; j++)
            {
                float a = j * Mathf.PI / 3;
                var p = WheelPoint(s * .237f, .102f, a - .34f);
                var q = WheelPoint(s * .217f, .272f, a - .097f);
                var r = WheelPoint(s * .224f, .28f, a + .293f);
                var d = WheelPoint(s * .234f, .108f, a + .076f);
                b.Face(p, q, r, d, s * X, j == 0 ? M.Ember : M.Satin);
                b.Face(
                    p,
                    q,
                    q - X * s * .029f,
                    p - X * s * .02f,
                    WheelPoint(0, 1, a - Mathf.PI * .5f),
                    M.Tub
                );
                b.Face(
                    Vector3.Lerp(p, d, .51f),
                    Vector3.Lerp(q, r, .39f) + X * s * .009f,
                    Vector3.Lerp(q, r, .53f) + X * s * .009f,
                    Vector3.Lerp(p, d, .69f) + X * s * .005f,
                    s * X,
                    M.Carbon
                );
                b.Lens(WheelPoint(s * .244f, .082f, a), s * X, .012f, M.Satin, 6);
                for (int k = 0; k < 2; k++)
                    b.Lens(
                        WheelPoint(s * .255f, .319f, a + k * Mathf.PI / 6),
                        s * X,
                        .012f,
                        M.Satin,
                        6
                    );
            }
            // Molded sidewall bars and one pale factory balance mark make axle rotation readable.
            for (int j = 0; j < 12; j++)
            {
                float a = j * Mathf.PI / 6;
                var ends = new[]
                {
                    WheelPoint(s * .232f, .326f, a - .054f),
                    WheelPoint(s * .237f, .36f, a - .041f),
                    WheelPoint(s * .235f, .397f, a + .024f),
                    WheelPoint(s * .232f, .412f, a + .040f),
                };
                CastRail(b, ends, .0055f, j == 2 ? M.Ceramic : contact, 4);
            }
        }
        const int count = 23;
        for (int j = 0; j < count; j++)
            foreach (int side in new[] { -1, 1 })
            {
                float a = (j + (side < 0 ? .41f : 0)) * 2 * Mathf.PI / count;
                Lug(b, side, a);
            }
        return Save(
            b,
            "Survey 06 / open alloy hub, bead lock, radial sidewall and self-cleaning lugs"
        );
    }

    static void Lug(RoverMesh b, int side, float a)
    {
        // A trapezoidal saddle winds across the crown and folds down onto the shoulder.
        float[] axial = { .007f, .12f, .184f, .216f };
        float[] radial = { .520f, .514f, .484f, .445f };
        float[] sweep = { -.051f, .046f, .105f, .123f };
        float[] half = { .059f, .070f, .065f, .052f };
        Vector3 At(int k, int edge, float inset) =>
            WheelPoint(side * axial[k], radial[k] - inset, a + sweep[k] + edge * half[k]);
        for (int k = 0; k < axial.Length - 1; k++)
        {
            var a0 = At(k, -1, 0);
            var a1 = At(k, 1, 0);
            var b0 = At(k + 1, -1, 0);
            var b1 = At(k + 1, 1, 0);
            var n = new Vector3(side * k * .29f, Mathf.Cos(a), Mathf.Sin(a));
            b.Face(a0, b0, b1, a1, n, contact);
            var tangent = new Vector3(0, -Mathf.Sin(a), Mathf.Cos(a));
            b.Face(a1, b1, At(k + 1, 1, .026f), At(k, 1, .026f), tangent, grip);
            b.Face(a0, At(k, -1, .026f), At(k + 1, -1, .026f), b0, -tangent, grip);
        }
        b.Face(At(0, -1, 0), At(0, 1, 0), At(0, 1, .026f), At(0, -1, .026f), -side * X, grip);
        b.Face(At(3, -1, 0), At(3, -1, .026f), At(3, 1, .026f), At(3, 1, 0), side * X, grip);
    }
}
