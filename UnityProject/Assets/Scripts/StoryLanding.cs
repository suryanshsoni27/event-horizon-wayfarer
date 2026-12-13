using UnityEngine;

// A charted landing and its landmarks share planet-relative coordinates with the native solver.
public sealed class StoryLanding
{
    // The Pelagos archive sits west of the rail quarter. Keep this chart anchor independent
    // of mission stage so its launch pad, archivist and outcrops always travel together.
    static readonly Vector2 PelagosArchive = new Vector2(-136, 79);
    public static readonly Vector2 Log = new Vector2(-7, -8);
    public static readonly Vector2 Launcher = new Vector2(10, 0);
    public static readonly Vector2 Left = new Vector2(-6, 14);
    public static readonly Vector2 RightDesk = new Vector2(6, 14);
    public static readonly Vector2 Monument = new Vector2(0, 26);
    public static readonly Vector2 Pad = new Vector2(0, -29);
    public readonly float Radius;
    public readonly int TerrainSeed;
    public readonly Vector3 Up,
        Forward,
        Right,
        Center;
    public readonly Quaternion Rotation;
    static readonly Vector2[] Samples =
    {
        Pad,
        Log,
        Launcher,
        Left,
        RightDesk,
        Monument,
        new Vector2(17, 19),
    };

    public StoryLanding(PlanetStory story, float radius, int terrainSeed)
    {
        Radius = radius;
        TerrainSeed = terrainSeed;
        Up =
            story.Key == "CORE0:0"
                ? DawnportLayout.Direction(radius, PelagosArchive)
                : SelectGround(story.Seed);
        Forward = PlanetExpedition.SurfaceTangent(
            Up,
            story.Key == "CORE0:0" ? DawnportLayout.Forward : Vector3.forward
        );
        Right = Vector3.Cross(Up, Forward).normalized;
        Rotation = Quaternion.LookRotation(Forward, Up);
        Center = Point(Vector2.zero);
    }

    Vector3 SelectGround(int seed)
    {
        float best = float.MaxValue;
        Vector3 chosen = Vector3.up;
        float phase = seed % 997 * (2 * Mathf.PI / 997);
        for (int i = 0; i < 72; i++)
        {
            float y = 1 - 2 * (i + 0.5f) / 72;
            float a = phase + i * 2.39996323f;
            float ring = Mathf.Sqrt(1 - y * y);
            Vector3 up = new Vector3(ring * Mathf.Cos(a), y, ring * Mathf.Sin(a));
            Vector3 f = PlanetExpedition.SurfaceTangent(up, Vector3.forward),
                r = Vector3.Cross(up, f);
            float min = float.MaxValue,
                max = float.MinValue;
            foreach (var s in Samples)
            {
                Vector3 normal = (up * Radius + r * s.x + f * s.y).normalized;
                float h = PlanetExpedition.Height(normal, TerrainSeed, Radius);
                min = Mathf.Min(min, h);
                max = Mathf.Max(max, h);
            }
            // Prefer shallow, dry slopes. Broad hills surrounding the site stay ungraded.
            float sunlight = Vector3.Dot(up, CinematicPresentation.DirectionToSun);
            float cost =
                max
                - min
                + Mathf.Max(0, 0.48f - sunlight) * 28
                + Mathf.Max(0, 5 - min) * 8
                + Mathf.Max(0, max - Radius * 0.055f) * 0.065f;
            if (cost < best)
            {
                best = cost;
                chosen = up;
            }
        }
        return chosen;
    }

    public Vector3 Point(Vector2 at, float height = 0)
    {
        Vector3 normal = (Up * Radius + Right * at.x + Forward * at.y).normalized;
        return normal * (Radius + PlanetExpedition.Height(normal, TerrainSeed, Radius) + height);
    }

    public Vector3 InFrame(Vector2 at, float height = 0) =>
        Quaternion.Inverse(Rotation) * (Point(at, height) - Center);

    public bool Reserved(Vector3 local, float extra)
    {
        // Vegetation may call this with a direction scaled to the base radius, without elevation.
        if (Vector3.Dot(local, Up) <= Radius * 0.985f)
            return false;
        float scale = Radius / Vector3.Dot(local, Up);
        float x = Vector3.Dot(local, Right) * scale,
            z = Vector3.Dot(local, Forward) * scale;
        return Mathf.Abs(x) < 21 + extra && z > -35 - extra && z < 33 + extra;
    }
}
