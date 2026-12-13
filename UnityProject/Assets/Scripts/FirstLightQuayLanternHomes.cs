using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    // Windward balconies shelter salt-tolerant succulents. Laundry is kept close to the glazed
    // wall so the tall car on the upper line never hits it.
    static void WindowGarden(RoverMesh m, Front f, float x, float sill, int seed)
    {
        var patina =
            seed % 4 == 0 ? Patina
            : seed % 3 == 0 ? Aubergine
            : PortBrick;
        f.Box(m, x, sill + .048f, .38f, 1.36f, .235f, .318f, patina);
        f.Box(m, x, sill + .167f, .38f, 1.43f, .047f, .35f, DarkCopper);
        f.Box(m, x, sill + .183f, .38f, 1.32f, .024f, .271f, Ink);
        for (int j = 0; j < 6; j++)
        {
            var p = f.At(x - .56f + .219f * j, sill + .194f, .44f);
            for (int k = 0; k < 6; k++)
            {
                float t = k * 2.4f + seed * 1.93f + j * .48f;
                var side = f.across * Mathf.Cos(t) + f.face * Mathf.Sin(t);
                var cross = Vector3.Cross(side, U);
                var tip =
                    p + side * (.125f + .049f * k) + U * (.24f - .067f * k + .071f * Mathf.Cos(t));
                var bend = Vector3.Lerp(p, tip, .46f) + U * (.076f + .046f * Mathf.Cos(t));
                m.Face(
                    p,
                    bend - cross * .063f,
                    tip,
                    bend + cross * .064f,
                    U + f.face * .49f,
                    k % 3 == 0 ? LeafLight : Leaf
                );
            }
            if ((j + seed) % 3 == 1)
                m.Turned(
                    p + U * .21f,
                    new[]
                    {
                        new Vector2(.03f, 0),
                        new Vector2(.073f, .067f),
                        new Vector2(.04f, .095f),
                    },
                    6,
                    (j + seed) % 2 == 1 ? GoldenTile : Coral
                );
        }
    }

    static void DryingLine(RoverMesh m, Front f, float x, float y, float span, int seed)
    {
        // Fasten both ends to the masonry. A shallow catena tips each peg on its own tangent.
        Vector3 Cord(float t) =>
            f.At(x + (t - .5f) * span, y - .24f * Mathf.Sin(Mathf.PI * t), .82f);
        for (int edge = 0; edge <= 1; edge++)
        {
            var anchor = Cord(edge);
            m.Bar(anchor, anchor - f.face * .82f, .039f, DistressedBrass, 6);
            m.Bar(anchor, anchor - f.face * .79f - U * .45f, .024f, DarkCopper, 5);
        }
        for (int j = 0; j < 12; j++)
            m.Bar(Cord(j / 12f), Cord((j + 1) / 12f), .009f, Ink, 4);
        int count = Mathf.Max(3, Mathf.RoundToInt(span / 1.08f));
        for (int k = 0; k < count; k++)
        {
            int pick = (k + seed) % 5;
            var cloth =
                pick == 0 ? KelpCanvas
                : pick == 1 ? CreamCanvas
                : pick == 2 ? RustCanvas
                : pick == 3 ? DarkCloth
                : Canvas;
            float length = pick == 1 ? 1.14f : .52f + .118f * pick;
            Vector3 Hem(float u, float t)
            {
                float v = (k + .093f + .814f * u) / count;
                float roll = Mathf.Sin(13 * u + 1.5f * t + seed) * (.02f + .049f * t);
                float curl = Mathf.Sin(6 * u + t * 2.1f) * .043f * t * t;
                return Cord(v) - U * (length * t + curl) + f.face * (roll + .092f * t * t);
            }
            foreach (float u in new[] { .14f, .86f })
                m.Box(Hem(u, 0), V(.037f, .113f, .037f), Oak, f.turn);
            for (int j = 0; j < 8; j++)
            for (int row = 0; row < 5; row++)
            {
                float a = j / 8f,
                    b = (j + 1) / 8f,
                    lo = row * .2f,
                    hi = lo + .2f;
                m.Face(
                    Hem(a, lo),
                    Hem(b, lo),
                    Hem(b, hi),
                    Hem(a, hi),
                    f.face,
                    row == 3 && pick == 1 ? KelpCanvas : cloth
                );
            }
        }
    }

    static void RooftopReceiver(RoverMesh m, Front f, float top, float depth)
    {
        var at = f.At(1.98f, top + .23f, -depth * .72f);
        m.Bar(at, at + U * 2.36f, .065f, PaintedIron, 8);
        for (int j = 0; j < 2; j++)
        {
            var high = at + U * (1.86f + .44f * j);
            m.Bar(high - f.across * .94f, high + f.across * .94f, .033f, DarkCopper, 6);
            for (int k = 0; k < 5; k++)
            {
                var arm = high + f.across * (k * .43f - .86f);
                m.Bar(arm - f.face * .32f, arm + f.face * .32f, .017f, Chrome, 4);
            }
        }
    }
}
