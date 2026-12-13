using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The circuit is part of the open harbour, even with no race in progress. Road skin,
// timing planes, signs and physical barriers share the survey and its engineered grades.
public sealed partial class RallyDistrict : IDisposable
{
    const int Steel = 0,
        Ivory = 1,
        Charcoal = 2,
        Glass = 3,
        Teal = 4,
        Orange = 5,
        Blue = 6,
        Solar = 7;
    readonly PlanetExpedition.Planet planet;
    readonly Vector3 origin;
    readonly Quaternion inverse = Quaternion.Inverse(DawnportLayout.Rotation);
    readonly FrontierArt art = new FrontierArt();
    readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
    readonly List<Barrier> barriers = new List<Barrier>();
    readonly List<Vector3> signP = new List<Vector3>();
    readonly List<Vector2> signUv = new List<Vector2>();
    readonly List<int> signIndices = new List<int>();
    Transform wheel,
        lens,
        detail;
    float wheelAngle,
        lensAngle;
    public Transform Root { get; }
    public int RoadTriangles { get; private set; }
    public int BarrierCount => barriers.Count;
    public int MovementCount => (wheel != null ? 1 : 0) + (lens != null ? 1 : 0);
    public Vector3 TideWheelWorld => wheel.position;
    public Vector3 LighthouseWorld => lens.position;

    struct Barrier
    {
        public Vector3 a,
            b;
        public float radius,
            height;
    }

    public RallyDistrict(PlanetExpedition.Planet planet)
    {
        this.planet = planet;
        origin = DawnportLayout.Ground(planet, DawnportRallyCourse.Center);
        Root = new GameObject("Dawnport / coastal rally district").transform;
        Root.SetParent(planet.root.transform, false);
        Root.localPosition = origin;
        Root.localRotation = DawnportLayout.Rotation;
        art.porcelain.SetColor("_BaseColor", new Color(.68f, .64f, .51f));
        art.armor.SetColor("_BaseColor", new Color(.27f, .34f, .35f));
        art.gold.SetColor("_BaseColor", new Color(.78f, .24f, .053f));
        art.gold.SetFloat("_Glow", .045f);
        art.violet.SetColor("_BaseColor", new Color(.065f, .21f, .22f));
        art.violet.SetFloat("_Glow", .035f);
        art.armor.SetFloat("_Wear", .44f);
        art.porcelain.SetFloat("_Wear", .36f);
        BuildRoad();
        var fixtures = new FrontierArt.Batch();
        BuildRaceFurniture(fixtures);
        BuildPaddock(fixtures);
        BuildTideworks(fixtures);
        BuildBeacon(fixtures);
        art.Render(Root, fixtures, "Coastal civil works / steel, enamel and weathered concrete");
        BuildSignMesh();
        BuildVerge();
        BuildHabitat();
    }

    Vector3 Ground(Vector2 at, float lift = 0) =>
        inverse * (DawnportLayout.Ground(planet, at, lift) - origin);

    Vector3 Road(float s, float lateral = 0, float lift = 0) =>
        inverse * (DawnportRallyCourse.World(planet, s, lateral, lift) - planet.body.P - origin);

    static Vector3 Forward(float metres)
    {
        Vector2 direction = DawnportRallyCourse.Tangent(metres);
        return new Vector3(direction.x, 0, direction.y);
    }

    T Own<T>(T value)
        where T : UnityEngine.Object
    {
        owned.Add(value);
        return value;
    }

    Transform Surface(
        Transform parent,
        Mesh mesh,
        Material material,
        string name,
        bool shadow = true
    )
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return obj.transform;
    }

    void BuildRoad()
    {
        const int across = 13;
        int rows = Mathf.CeilToInt(DawnportRallyCourse.Length / 1.7f);
        var vertices = new Vector3[(rows + 1) * across];
        var uvs = new Vector2[vertices.Length];
        var profile = new Vector2[vertices.Length];
        var faces = new int[rows * (across - 1) * 6];
        int k = 0;
        for (int row = 0; row <= rows; row++)
        {
            float s = row * DawnportRallyCourse.Length / rows;
            float w = DawnportRallyCourse.HalfWidth(s),
                shoulder = DawnportRallyCourse.Shoulder;
            for (int x = 0; x < across; x++)
            {
                float lateral =
                    x == 0 ? -w - shoulder
                    : x == 1 ? -w - shoulder * .65f
                    : x == 2 ? -w - shoulder * .30f
                    : x == 3 ? -w
                    : x == 4 ? -w * .66f
                    : x == 5 ? -w * .33f
                    : x == 6 ? 0
                    : x == 7 ? w * .33f
                    : x == 8 ? w * .66f
                    : x == 9 ? w
                    : x == 10 ? w + shoulder * .30f
                    : x == 11 ? w + shoulder * .65f
                    : w + shoulder;
                int a = row * across + x;
                vertices[a] = Road(s, lateral, .025f);
                uvs[a] = new Vector2(lateral, s);
                profile[a] = new Vector2(w, 0);
                if (row == rows || x == across - 1)
                    continue;
                faces[k++] = a;
                faces[k++] = a + across;
                faces[k++] = a + 1;
                faces[k++] = a + 1;
                faces[k++] = a + across;
                faces[k++] = a + across + 1;
            }
        }
        var mesh = Own(
            new Mesh { name = "Harbour circuit / surveyed camber and graded shoulders" }
        );
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.uv2 = profile;
        mesh.triangles = faces;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        RoadTriangles = faces.Length / 3;
        var mat = Own(new Material(Resources.Load<Shader>("RallyRoad")));
        mat.SetTexture("_Surface", Resources.Load<Texture2D>("Surfaces/dawnport_pavement_v1"));
        mat.SetFloat("_CourseLength", DawnportRallyCourse.Length);
        Surface(Root, mesh, mat, "Driveable asphalt, apron and sand shoulder", false);
    }

    void Obstacle(Vector3 a, Vector3 b, float radius, float height)
    {
        barriers.Add(
            new Barrier
            {
                a = a,
                b = b,
                radius = radius,
                height = height,
            }
        );
    }

    // Rectify the swept rover, astronaut or camera sphere against the same guard-rail spans
    // and foundations as the artwork. Open verge remains accessible for recovery and exploration.
    public bool Constrain(
        Vector3 fromWorld,
        Vector3 toWorld,
        float radius,
        out Vector3 correctedWorld,
        out Vector3 normal
    )
    {
        correctedWorld = toWorld;
        normal = Vector3.zero;
        if (
            Root == null
            || !Root.gameObject.activeInHierarchy
            || !DawnportRallyCourse.Near(planet, toWorld, 490)
        )
            return false;
        Vector3 from = Root.InverseTransformPoint(fromWorld),
            to = Root.InverseTransformPoint(toWorld);
        radius = Mathf.Max(.06f, radius);
        bool hit = false;
        Vector3 contacted = Vector3.zero;
        for (int n = 0; n < barriers.Count; n++)
        {
            var b = barriers[n];
            float sum = radius + b.radius;
            if (
                to.y - radius > Mathf.Max(b.a.y, b.b.y) + b.height
                || to.y + radius < Mathf.Min(b.a.y, b.b.y) - .3f
            )
                continue;
            Vector2 x = new Vector2(to.x, to.z),
                f = new Vector2(from.x, from.z),
                a = new Vector2(b.a.x, b.a.z),
                delta = new Vector2(b.b.x - b.a.x, b.b.z - b.a.z);
            float d2 = delta.sqrMagnitude;
            if (
                Mathf.Max(f.x, x.x) < Mathf.Min(b.a.x, b.b.x) - sum
                || Mathf.Min(f.x, x.x) > Mathf.Max(b.a.x, b.b.x) + sum
                || Mathf.Max(f.y, x.y) < Mathf.Min(b.a.z, b.b.z) - sum
                || Mathf.Min(f.y, x.y) > Mathf.Max(b.a.z, b.b.z) + sum
            )
                continue;
            float along = d2 > .001f ? Mathf.Clamp01(Vector2.Dot(x - a, delta) / d2) : 0;
            Vector2 anchor = a + delta * along;
            float ground = Mathf.Lerp(b.a.y, b.b.y, along);
            if (to.y - radius > ground + b.height || to.y + radius < ground - .3f)
                continue;
            Vector2 separation = x - anchor;
            float length = separation.magnitude;
            Vector2 safe;
            if (length < sum)
            {
                safe = length > .0001f ? separation / length : (f - anchor).normalized;
                if (safe.sqrMagnitude < .1f)
                    safe = d2 > .001f ? new Vector2(delta.y, -delta.x).normalized : Vector2.right;
            }
            else
            {
                // A long camera boom may cross a thin guardrail with its endpoint already beyond it.
                Vector2 path = x - f;
                float denom = path.x * delta.y - path.y * delta.x;
                if (Mathf.Abs(denom) < .00001f)
                    continue;
                Vector2 between = a - f;
                float time = (between.x * delta.y - between.y * delta.x) / denom;
                float rail = (between.x * path.y - between.y * path.x) / denom;
                if (time <= 0 || time > 1 || rail < 0 || rail > 1)
                    continue;
                if (
                    Mathf.Lerp(from.y, to.y, time) - radius
                    > Mathf.Lerp(b.a.y, b.b.y, rail) + b.height
                )
                    continue;
                anchor = a + delta * rail;
                safe = new Vector2(delta.y, -delta.x).normalized;
                if (Vector2.Dot(f - anchor, safe) < 0)
                    safe = -safe;
            }
            x = anchor + safe * (sum + .025f);
            to.x = x.x;
            to.z = x.y;
            contacted = new Vector3(safe.x, 0, safe.y);
            hit = true;
        }
        if (hit)
        {
            correctedWorld = Root.TransformPoint(to);
            normal = Root.TransformDirection(contacted);
        }
        return hit;
    }

    public void Tick(Vector3 focus, float dt, int quality, bool racing, float weather)
    {
        bool close = DawnportRallyCourse.Near(planet, focus, quality == 0 ? 255 : 410);
        if (detail != null && detail.gameObject.activeSelf != close)
            detail.gameObject.SetActive(close);
        TickPaddock(focus, dt, quality, racing, weather);
        if (dt <= 0)
            return;
        wheelAngle = Mathf.Repeat(wheelAngle + Mathf.Min(.1f, dt) * (5.7f + 2.8f * weather), 360);
        lensAngle = Mathf.Repeat(lensAngle + Mathf.Min(.1f, dt) * 31, 360);
        wheel.localRotation = Quaternion.AngleAxis(wheelAngle, Vector3.right);
        lens.localRotation = Quaternion.Euler(0, lensAngle, 0);
    }

    public void Dispose()
    {
        DisposePaddock();
        if (Root != null)
            UnityEngine.Object.Destroy(Root.gameObject);
        art.Dispose();
        foreach (var asset in owned)
            if (asset != null)
                UnityEngine.Object.Destroy(asset);
        owned.Clear();
    }
}
