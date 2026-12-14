using UnityEngine;

public sealed partial class FirstLightQuay
{
    const int RoadStart = -63,
        RoadEnd = 17,
        RoadRows = RoadEnd - RoadStart + 1;
    const float RoadShoulder = 2.0f;
    static readonly float[] roadway = new float[RoadRows],
        crossfall = new float[RoadRows];
    static double roadSeed = double.NaN,
        roadRadius;

    // An unobstructed municipal route from the district ramp to the existing expedition berth.
    // Width allows vehicles to turn around at both ends, with a gentle crown for drainage.
    static float RoadCenter(float x)
    {
        float t = Mathf.Clamp01((x + 53) / 60);
        return 123f - (x + 53) * 7 / 60f + .85f * Mathf.Sin(Mathf.PI * t);
    }

    static float RoadWidth(float x)
    {
        float turnout = Mathf.Max(
            1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2, 12, Mathf.Abs(x + 53))),
            1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2, 12, Mathf.Abs(x - 7)))
        );
        return 4.12f + turnout * 1.67f;
    }

    static bool RoadReservation(Vector2 p, float footprint) =>
        p.x > RoadStart - 5 - footprint
        && p.x < RoadEnd + 5 + footprint
        && Mathf.Abs(p.y - RoadCenter(p.x)) < RoadWidth(p.x) + RoadShoulder + 4.5f + footprint;

    static float QuayTerrain(PlanetExpedition.Planet p, float x, float z) =>
        PlanetExpedition.Height(
            DawnportLayout.Direction((float)p.body.radius, new Vector2(x, z)),
            p.body.seed,
            p.body.radius
        );

    static void SurveyRoad(PlanetExpedition.Planet p)
    {
        if (p.body.seed == roadSeed && p.body.radius == roadRadius)
            return;
        for (int i = 0; i < RoadRows; i++)
        {
            int x = RoadStart + i;
            float z = RoadCenter(x),
                w = RoadWidth(x);
            float a = QuayTerrain(p, x, z - w),
                b = QuayTerrain(p, x, z + w);
            crossfall[i] = Mathf.Clamp((b - a) / (2 * w), -.035f, .035f);
            roadway[i] =
                Mathf.Max(
                    QuayTerrain(p, x, z),
                    Mathf.Max(a + crossfall[i] * w, b - crossfall[i] * w)
                ) + .17f;
        }
        // Lift the lower observations along the profile. This preserves clearance over the
        // native bed and bounds the gradient even on a regenerated legacy planet seed.
        for (int i = 1; i < RoadRows; i++)
            roadway[i] = Mathf.Max(roadway[i], roadway[i - 1] - .13f);
        for (int i = RoadRows - 2; i >= 0; i--)
            roadway[i] = Mathf.Max(roadway[i], roadway[i + 1] - .13f);
        roadSeed = p.body.seed;
        roadRadius = p.body.radius;
    }

    static Vector3 SurveyPoint(PlanetExpedition.Planet p, float x, float z, float lift = 0)
    {
        SurveyRoad(p);
        float s = Mathf.Clamp(x - RoadStart, 0, RoadRows - 1);
        int i = Mathf.Min(Mathf.FloorToInt(s), RoadRows - 2);
        float t = s - i;
        float lateral = z - RoadCenter(x),
            w = RoadWidth(x);
        float h =
            Mathf.Lerp(roadway[i], roadway[i + 1], t)
            + lateral * Mathf.Lerp(crossfall[i], crossfall[i + 1], t);
        h += .061f * Mathf.Clamp01(1 - lateral * lateral / (w * w));
        float shoulder = Mathf.InverseLerp(w, w + RoadShoulder, Mathf.Abs(lateral));
        if (shoulder > 0)
            h = Mathf.Lerp(h, QuayTerrain(p, x, z) + .042f, Mathf.SmoothStep(0, 1, shoulder));
        return DawnportLayout.Direction((float)p.body.radius, new Vector2(x, z))
            * ((float)p.body.radius + h + lift);
    }

    public static bool SampleQuayRoad(
        PlanetExpedition.Planet planet,
        Vector3 world,
        out Vector3 road,
        out Vector3 normal
    )
    {
        road = world;
        normal = DawnportLayout.Up;
        if (planet == null || planet.key != "HOME" || planet.body.radius < 100)
            return false;
        Vector3 local = world - planet.body.P;
        if (Vector3.Dot(local, DawnportLayout.Up) < planet.body.radius * .98)
            return false;
        Vector2 p = DawnportLayout.Coordinates(planet, local);
        if (
            p.x < RoadStart
            || p.x > RoadEnd
            || Mathf.Abs(p.y - RoadCenter(p.x)) > RoadWidth(p.x) + RoadShoulder
        )
            return false;
        var center = SurveyPoint(planet, p.x, p.y);
        road = planet.body.P + local.normalized * center.magnitude;
        Vector3 along = SurveyPoint(planet, p.x + .25f, p.y) - SurveyPoint(planet, p.x - .25f, p.y);
        Vector3 side = SurveyPoint(planet, p.x, p.y + .25f) - SurveyPoint(planet, p.x, p.y - .25f);
        normal = Vector3.Cross(side, along).normalized;
        if (Vector3.Dot(normal, local) < 0)
            normal = -normal;
        return true;
    }

    void BuildRoad()
    {
        const int columns = 11;
        var vertices = new Vector3[RoadRows * columns];
        var uv = new Vector2[vertices.Length];
        var data = new Vector2[vertices.Length];
        var faces = new int[(RoadRows - 1) * (columns - 1) * 6];
        int n = 0;
        Vector3 At(float x, float z, float above = 0) =>
            Local(planet.body.P + SurveyPoint(planet, x, z, above));
        for (int j = 0; j < RoadRows; j++)
        {
            float x = RoadStart + j,
                z = RoadCenter(x),
                w = RoadWidth(x);
            for (int k = 0; k < columns; k++)
            {
                float lateral =
                    k == 0 ? -w - RoadShoulder
                    : k == 1 ? -w - RoadShoulder * .50f
                    : k == 2 ? -w
                    : k <= 7 ? Mathf.Lerp(-w, w, (k - 2) / 6f)
                    : k == 8 ? w
                    : k == 9 ? w + RoadShoulder * .50f
                    : w + RoadShoulder;
                int i = j * columns + k;
                vertices[i] = At(x, z + lateral);
                uv[i] = new Vector2(lateral, x - RoadStart);
                data[i] = new Vector2(w, 0);
                if (k == columns - 1 || j == RoadRows - 1)
                    continue;
                faces[n++] = i;
                faces[n++] = i + 1;
                faces[n++] = i + columns;
                faces[n++] = i + 1;
                faces[n++] = i + columns + 1;
                faces[n++] = i + columns;
            }
        }
        var mesh = Own(new Mesh { name = "Harbour Road / surveyed asphalt, crown and shoulder" });
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.uv2 = data;
        mesh.triangles = faces;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var mat = Own(new Material(Resources.Load<Shader>("FirstLight/QuayAsphalt")));
        mat.SetTexture("_Aggregate", Resources.Load<Texture2D>("Surfaces/dawnport_pavement_v1"));
        mat.SetTexture("_Chip", Resources.Load<Texture2D>("Surfaces/rock_diff"));
        var strip = Node(Root, "Harbour road / ramp to flight berth", Vector3.zero);
        strip.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        strip.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
        Triangles += faces.Length / 3;
        var edge = new RoverMesh();
        for (int j = 0; j < RoadRows - 1; j += 2)
        {
            float x = RoadStart + j,
                z = RoadCenter(x),
                w = RoadWidth(x);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                if (
                    Mathf.Abs(x + 53) < 6
                    || Mathf.Abs(x - 7) < 6
                    || (sign > 0 && Mathf.Abs(x + 4) < 9)
                )
                    continue;
                Vector3 a = At(x, z + sign * (w + .19f)),
                    b = At(x + 1.90f, RoadCenter(x + 1.90f) + sign * (RoadWidth(x + 1.90f) + .19f));
                edge.Box(
                    (a + b) * .5f + U * .055f,
                    V(.25f, .11f, (b - a).magnitude),
                    Shale,
                    Quaternion.LookRotation(b - a, U)
                );
            }
            if (j % 10 == 0)
            {
                var s = At(x, z - w + .13f, .025f);
                edge.Box(s, V(.76f, .020f, .25f), Ink);
                for (int i = 0; i < 6; i++)
                    edge.Box(s + V(-.307f + i * .122f, .017f, 0), V(.030f, .019f, .23f), Chrome);
            }
        }
        for (int j = 0; j < 4; j++)
        {
            if (j == 3)
                continue;
            float x = -43 + j * 13.2f,
                z = RoadCenter(x) + RoadWidth(x) + 2.41f;
            var p = Native(x - Anchor.x, z - Anchor.y);
            edge.Bar(p, p + U * 1.03f, .069f, Iron, 9);
            edge.Box(p + U * .75f, V(.17f, .16f, .17f), Warm);
        }
        Render(edge, Root, "Harbour road / gully grates, kerbs and retroreflectors");
    }
}
