using UnityEngine;
using F = RoverMesh.Finish;
using M = MotorPanels;

internal sealed partial class DawnportFleet
{
    // The flat floor sits inside the swept volume of the front wheels. Each side is
    // a continuous skin with two real cutouts and a return into each wheel tub.
    static void Saloon(RoverMesh b, F paint, bool coupe, bool taxi, float hood)
    {
        float tail = coupe ? .895f : .959f;
        float Width(float z)
        {
            float axle = Mathf.Exp(-Mathf.Pow((Mathf.Abs(z) - 1.25f) * 2.25f, 2));
            return .925f
                + .084f * axle
                - .17f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.66f, 2.058f, Mathf.Abs(z)));
        }
        float Crest(float z)
        {
            float core =
                coupe ? .825f
                : taxi ? .943f
                : .885f;
            float peak = Mathf.Exp(-Mathf.Pow((Mathf.Abs(z) - 1.259f) * 2.28f, 2));
            float drop = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.456f, 2.082f, Mathf.Abs(z)));
            float y = Mathf.Lerp(core, Mathf.Max(core + .017f, .914f), peak);
            return Mathf.Lerp(y, z < 0 ? tail - .142f : hood - .052f, drop);
        }
        b.Shell(
            new[]
            {
                R(.704f, .222f, .74f, -2.046f),
                R(.585f, .164f, tail, -1.728f),
                R(.578f, .157f, .855f, -.687f),
                R(.574f, .152f, coupe ? .811f : .852f, .716f),
                R(.584f, .178f, hood + .097f, 1.43f),
                R(.72f, .24f, hood - .073f, 2.051f),
            },
            paint,
            .095f
        );
        b.Shell(
            new[]
            {
                R(.676f, .15f, .291f, -2.085f),
                R(.761f, .149f, .295f, -1.796f),
                R(.562f, .141f, .221f, -1.682f),
                R(.551f, .117f, .253f, 1.656f),
                R(.785f, .119f, .294f, 1.867f),
                R(.715f, .141f, .255f, 2.103f),
            },
            M.Carbon,
            .155f
        );
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 side = X * s;
            Vector3[] row = new Vector3[9],
                prev = new Vector3[9],
                norms = new Vector3[9],
                prior = new Vector3[9];
            bool first = true;
            void draw(float z, float baseY, bool well)
            {
                float width = Width(z),
                    y = Crest(z),
                    h = y - baseY;
                float atHood = Mathf.InverseLerp(.54f, 1.626f, z);
                float deck = Mathf.Lerp(Mathf.Min(y - .048f, .871f), hood + .038f, atHood);
                if (z > 1.63f)
                    deck = Mathf.Lerp(deck, hood - .084f, Mathf.InverseLerp(1.63f, 2.05f, z));
                Vector3 v(float x, float yy) => P(s * x, yy, z);
                row[0] = v(.554f, baseY);
                row[1] = v(width - .02f, baseY);
                row[2] = v(width, baseY + Mathf.Min(.031f, h * .22f));
                row[3] = v(width - .022f, baseY + h * .52f);
                row[4] = v(width + .005f, y - Mathf.Min(.086f, h * .29f));
                row[5] = v(width - .009f, y - Mathf.Min(.027f, h * .11f));
                row[6] = v(width - .07f, y);
                row[7] = v(width - .216f, Mathf.Lerp(y, deck, .43f));
                row[8] = v(.465f, deck);
                var bow = Z * (width - Width(z + .008f)) / .008f;
                norms[0] = norms[1] = -Y;
                norms[2] = (side + bow - Y * .26f).normalized;
                norms[3] = (side + bow - Y * .115f).normalized;
                norms[4] = (side + bow + Y * .092f).normalized;
                norms[5] = (side + bow + Y * .57f).normalized;
                norms[6] = (side * .235f + bow + Y).normalized;
                norms[7] = norms[8] = (Y + Z * (y - Crest(z + .01f)) / .01f).normalized;
                if (!first)
                {
                    for (int j = 0; j < 8; j++)
                    {
                        int k = j + 1;
                        F coat =
                            j == 0 ? M.Seam
                            : j == 1 ? (well ? M.Carbon : M.Tub)
                            : paint;
                        b.SmoothFace(
                            prev[j],
                            row[j],
                            row[k],
                            prev[k],
                            prior[j],
                            norms[j],
                            norms[k],
                            prior[k],
                            coat
                        );
                    }
                }
                if (first || z > 2.04f)
                {
                    for (int j = 0; j < 8; j++)
                        b.Face(
                            v(.525f, baseY + .02f),
                            row[j + 1],
                            (row[j + 1] + row[j]) * .5f,
                            row[j],
                            first ? -Z : Z,
                            paint
                        );
                }
                first = false;
                (prev, row) = (row, prev);
                (prior, norms) = (norms, prior);
            }
            draw(-2.047f, .234f, false);
            draw(-1.936f, .202f, false);
            draw(-1.791f, .169f, false);
            foreach (float z in new[] { -1.247f, 1.244f })
            {
                draw(z - .476f, .172f, false);
                for (int i = 0; i <= 22; i++)
                {
                    float a = Mathf.Lerp(-1.681f, 1.681f, i / 22f);
                    draw(z + .447f * Mathf.Sin(a), .388f + .436f * Mathf.Cos(a), true);
                }
                draw(z + .476f, .157f, false);
                if (z < 0)
                {
                    draw(-.63f, .173f, false);
                    draw(-.27f, .187f, false);
                    draw(.33f, .177f, false);
                    draw(.648f, .16f, false);
                }
            }
            draw(1.785f, .162f, false);
            draw(1.922f, .214f, false);
            draw(2.05f, .228f, false);
            Vector3 pt(float x, float y, float z) => P(s * x, y, z);
            // Sill returns, leading edge, recessed door pulls, shoulder pinstriping.
            b.Bar(pt(.941f, .192f, -.799f), pt(.942f, .185f, .786f), .056f, M.Carbon, 7);
            b.Bar(
                pt(.985f, .198f, -.74f),
                pt(.985f, .193f, .745f),
                .012f,
                coupe ? M.Ember : M.Satin,
                5
            );
            foreach (float z in coupe ? new[] { -.68f } : new[] { -.643f, .128f })
            {
                var at = pt(Width(z) - .003f, Crest(z) - .162f, z + .076f);
                b.Box(at, P(.034f, .048f, .193f), M.Seam);
                b.Bar(
                    at + side * .021f - Z * .071f,
                    at + side * .021f + Z * .071f,
                    .014f,
                    M.Satin,
                    7
                );
                if (z > 0)
                    b.Bar(pt(.939f, .215f, z), pt(.939f, Crest(z) - .069f, z), .006f, M.Seam, 5);
            }
            if (coupe)
            {
                b.Bar(pt(.489f, .799f, -1.748f), pt(.604f, 1.007f, -1.964f), .028f, M.Tub, 7);
                b.Box(
                    pt(.393f, 1.024f, -1.962f),
                    P(.789f, .051f, .231f),
                    M.Carbon,
                    Quaternion.Euler(-9, 0, 0)
                );
                M.Panel(
                    b,
                    side,
                    .05f,
                    M.Seam,
                    M.Carbon,
                    pt(.965f, .261f, -.723f),
                    pt(.963f, .612f, -.712f),
                    pt(.946f, .505f, -.385f),
                    pt(.946f, .306f, -.192f)
                );
                for (int j = 0; j < 3; j++)
                    b.Bar(
                        pt(.965f, .316f, -.625f + j * .081f),
                        pt(.965f, .535f - j * .026f, -.67f + j * .081f),
                        .018f,
                        M.Tub,
                        5
                    );
            }
        }
    }
}
