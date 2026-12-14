using System;
using UnityEngine;
using UnityEngine.Rendering;

// A bounded, planet-local strip mesh follows the contact patches. Rebasing the origin
// moves its parent with the planet. Time and distance both expire old impressions.
public sealed class RoverTireTracks : IDisposable
{
    const int Segments = 224;
    readonly Vector3[] vertices = new Vector3[Segments * 8];
    readonly Vector2[] uv = new Vector2[Segments * 8];
    readonly Color[] ink = new Color[Segments * 8];
    readonly Vector2[] stamps = new Vector2[Segments * 8];
    readonly Vector3[] previous = new Vector3[4],
        current = new Vector3[4];
    static readonly int Clock = Shader.PropertyToID("_TrackClock");
    PlanetExpedition.Planet bound;
    GameObject root;
    Mesh mesh;
    Material material;
    bool joined;
    float mileage;
    int next;
    public int SegmentsWritten { get; private set; }

    void Bind(PlanetExpedition.Planet planet)
    {
        Clear();
        bound = planet;
        root = new GameObject("Transient rubber and wheel impressions");
        root.transform.SetParent(planet.root.transform, false);
        mesh = new Mesh { name = "Rear-axle contact strips" };
        mesh.MarkDynamic();
        int[] triangles = new int[Segments * 12];
        for (int i = 0; i < Segments * 2; i++)
        {
            int a = i * 4,
                b = i * 6;
            triangles[b] = a;
            triangles[b + 1] = a + 2;
            triangles[b + 2] = a + 1;
            triangles[b + 3] = a + 1;
            triangles[b + 4] = a + 2;
            triangles[b + 5] = a + 3;
        }
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.colors = ink;
        mesh.uv2 = stamps;
        mesh.triangles = triangles;
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (float)planet.body.radius * 2.8f);
        material = new Material(Resources.Load<Shader>("WheelImpressions"));
        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = root.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    internal void Step(
        PlanetExpedition.Planet planet,
        Vector3 point,
        Quaternion facing,
        float slip,
        int surface,
        bool road,
        float clock,
        CoastViaduct coast = null,
        bool compact = false
    )
    {
        if (planet == null || planet.root == null)
            return;
        if (bound != planet || root == null)
            Bind(planet);
        material.SetFloat(Clock, clock);
        float strength =
            road ? Mathf.InverseLerp(0.1f, 0.75f, slip) * 0.60f
            : surface == 2 ? 0.47f
            : 0.37f;
        if (strength < 0.025f)
        {
            joined = false;
            return;
        }
        for (int i = 0; i < 2; i++)
        {
            Vector3 wheel =
                point
                + facing * new Vector3((i == 0 ? -1 : 1) * (compact ? .846f : 1.8f), 0, -1.35f);
            Vector3 n = (wheel - planet.body.P).normalized;
            Vector3 ground;
            if (
                !road
                || !(
                    coast != null
                    && coast.Planet == planet
                    && coast.Sample(wheel, out ground, out _)
                ) && !DawnportRallyCourse.RoadPoint(planet, wheel, out ground)
            )
                ground =
                    planet.body.P
                    + (
                        planet.lod != null
                            ? planet.lod.SampleSurface(n)
                            : n
                                * (
                                    (float)planet.body.radius
                                    + PlanetExpedition.Height(
                                        n,
                                        planet.body.seed,
                                        planet.body.radius
                                    )
                                )
                    );
            // Tyres in the air cannot mark a surface, including a descending rover.
            if (Vector3.Dot(wheel - ground, n) > 1.43f)
            {
                joined = false;
                return;
            }
            Vector3 center = ground + n * 0.034f - planet.body.P,
                side = facing * Vector3.right * 0.17f;
            current[2 * i] = center - side;
            current[2 * i + 1] = center + side;
        }
        float distance = Vector3.Distance(current[0], previous[0]);
        if (!joined || distance > 4.6f)
        {
            Array.Copy(current, previous, 4);
            joined = true;
            return;
        }
        if (distance < 0.48f)
            return;
        Color shade =
            surface == 2
                ? new Color(0.24f, 0.37f, 0.46f, strength)
                : new Color(0.040f, 0.033f, 0.027f, strength);
        int offset = next * 8;
        for (int i = 0; i < 8; i++)
        {
            int trail = i / 4 * 2,
                edge = i % 2;
            bool front = i % 4 >= 2;
            vertices[offset + i] = (front ? current : previous)[trail + edge];
            uv[offset + i] = new Vector2(edge, mileage + (front ? distance : 0));
            stamps[offset + i] = new Vector2(clock, road ? 0 : 1);
            ink[offset + i] = shade;
        }
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.uv2 = stamps;
        mesh.colors = ink;
        Array.Copy(current, previous, 4);
        mileage += distance;
        next = (next + 1) % Segments;
        SegmentsWritten++;
    }

    public void Lift(float clock)
    {
        joined = false;
        if (material != null)
            material.SetFloat(Clock, clock);
    }

    public void Clear()
    {
        if (root != null)
            UnityEngine.Object.Destroy(root);
        if (mesh != null)
            UnityEngine.Object.Destroy(mesh);
        if (material != null)
            UnityEngine.Object.Destroy(material);
        bound = null;
        root = null;
        material = null;
        mesh = null;
        joined = false;
        next = 0;
        mileage = 0;
        SegmentsWritten = 0;
        Array.Clear(ink, 0, ink.Length);
    }

    public void Dispose() => Clear();
}
