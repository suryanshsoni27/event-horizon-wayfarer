using UnityEngine;

// Each optic receives a cast emblem on its curved face. The copy at the street ticket
// office shares the finished mesh. Saves store the three possible impressions as flags.
public sealed partial class FirstLightQuay
{
    readonly Transform[] lineMarkers = new Transform[3];
    int shownLenses;

    public bool StationLensLit(int id) =>
        id >= 0
        && id < lineMarkers.Length
        && lineMarkers[id]
        && lineMarkers[id].gameObject.activeSelf;

    public void StationOptics(int mask)
    {
        if (shownLenses == mask)
            return;
        shownLenses = mask;
        for (int i = 0; i < lineMarkers.Length; i++)
            lineMarkers[i].gameObject.SetActive((mask & (1 << i)) != 0);
    }

    static void CastSeal(RoverMesh m, Vector3 centre, float radius, int choice)
    {
        Vector3 Point(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float h =
                r < .52f
                    ? Mathf.Lerp(.14f, .122f, r / .52f)
                    : Mathf.Lerp(.122f, .092f, (r - .52f) / .37f);
            return centre + V(-x * radius, h + .004f, -y * radius);
        }
        void Stroke(float x1, float y1, float x2, float y2, float gauge, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n,
                    b = (i + 1) / (float)n;
                m.Bar(
                    Point(Mathf.Lerp(x1, x2, a), Mathf.Lerp(y1, y2, a)),
                    Point(Mathf.Lerp(x1, x2, b), Mathf.Lerp(y1, y2, b)),
                    gauge * radius,
                    BluedSteel
                );
            }
        }
        void Ring(float x, float y, float r, float gauge, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * 2 * Mathf.PI / n,
                    b = (i + 1) * 2 * Mathf.PI / n;
                m.Bar(
                    Point(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r),
                    Point(x + Mathf.Cos(b) * r, y + Mathf.Sin(b) * r),
                    gauge * radius,
                    BluedSteel,
                    5
                );
            }
        }
        Ring(0, 0, .792f, .017f, 40);
        if (choice == 0)
        {
            // The Pelagos tide mark. Two coastlines and the rising sun.
            Ring(0, .215f, .242f, .034f, 24);
            for (int j = 0; j < 2; j++)
            {
                float d = .525f - j * .142f;
                for (int i = 0; i < 16; i++)
                {
                    float u = i / 16f,
                        v = (i + 1) / 16f;
                    Stroke(
                        (u * 2 - 1) * d,
                        .063f * Mathf.Sin(u * 9.42f) - .166f - j * .208f,
                        (v * 2 - 1) * d,
                        .063f * Mathf.Sin(v * 9.42f) - .166f - j * .208f,
                        .036f,
                        1
                    );
                }
            }
        }
        else if (choice == 1)
        {
            Ring(0, 0, .263f, .052f, 17);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * .25f;
                Stroke(
                    .426f * Mathf.Cos(a),
                    .426f * Mathf.Sin(a),
                    .611f * Mathf.Cos(a),
                    .611f * Mathf.Sin(a),
                    .045f,
                    1
                );
            }
        }
        else
        {
            Ring(0, .21f, .285f, .053f, 23);
            Stroke(.28f, .23f, .201f, -.245f, .054f, 4);
            Stroke(.201f, -.245f, .054f, -.423f, .054f, 2);
            Stroke(.054f, -.423f, -.217f, -.496f, .054f, 2);
        }
    }

    void StationDisplay(RoverMesh m, Front f)
    {
        f.Box(m, -3.51f, 1.66f, .099f, 2.93f, 1.92f, .18f, PaintedIron);
        f.Box(m, -3.51f, 1.66f, .201f, 2.86f, 1.84f, .036f, BluedSteel);
        f.Box(m, -3.51f, .66f, .187f, 3.01f, .129f, .43f, Brass);
        LanternSign(m, f, -3.51f, 2.18f, .231f, 2.51f, .619f, 2);
        for (int i = 0; i < 3; i++)
        {
            var p = f.At(-2.61f - i * .905f, 1.311f, .23f);
            m.Bar(p, p + X * .055f, .401f, Brass, 24);
            m.Lens(p + X * .056f, X, .384f, NightTile, 24);
            m.Lens(p + X * .059f, X, .355f, Ink, 24);
            m.Lens(p + X * .061f, X, .266f, DarkCopper, 24);
            m.Lens(p + X * .062f, X, .239f, BluedSteel, 24);
            for (int j = 0; j <= i; j++)
                m.Lens(p + X * .067f + V(0, -.486f, (j - i * .5f) * .097f), X, .019f, OpalLight);
        }
        // A blade fixed under the original arch puts Line 03 on the path from the café.
        var landing = new Front(V(14.25f, 0, StairStart), Z);
        landing.Box(m, 0, 3.87f, 0, .178f, .62f, .105f, Brass);
        LanternSign(m, landing, 0, 3.53f, .052f, 2.73f, .661f, 0, false);
    }

    void FitStationLens(int i)
    {
        var panel = new Front(V(StopX + 2.44f, PlazaLevel, -29.4f), X);
        var optic = Node(Root, "Station optic / " + i, panel.At(-2.61f - i * .905f, 1.311f, .305f));
        optic.localRotation = Quaternion.LookRotation(-U, X);
        optic.localScale = Vector3.one * (i == 1 ? .766f : .871f);
        var mesh = firedGlass[i].GetComponent<MeshFilter>().sharedMesh;
        optic.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        optic.gameObject.AddComponent<MeshRenderer>().sharedMaterial = worksMaterial;
        Triangles += (int)(mesh.GetIndexCount(0) / 3);
        lineMarkers[i] = optic;
        optic.gameObject.SetActive(false);
    }
}
