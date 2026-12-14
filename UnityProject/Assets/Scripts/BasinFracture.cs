using UnityEngine;

// A small local-space fracture simulation. Standing pieces, airborne chips and
// sleeping rubble use one immutable mesh, independent of the native collision map.
internal sealed partial class RiftBasin
{
    struct Shard
    {
        internal Vector3 center,
            velocity,
            spin;
        internal Quaternion rotation;
        internal float radius,
            age;
        internal int first,
            end,
            bounces;
        internal bool moving;
    }

    const int ScarPixels = 384,
        Stands = 20,
        Sections = 4,
        Loose = 96;
    const float MapWidth = 80;
    readonly Vector3[] anchors = new Vector3[Stands];
    readonly bool[] split = new bool[Stands];
    readonly float[] shelfHeight = new float[Stands];
    readonly Shard[] pieces = new Shard[Stands * Sections + Loose];

    // One quaternion and translation per piece, independent of its vertex count.
    readonly Vector4[] rotation = new Vector4[Stands * Sections + Loose];
    readonly Vector4[] offset = new Vector4[Stands * Sections + Loose];
    static readonly int RotationId = Shader.PropertyToID("_ShardRotation");
    static readonly int OffsetId = Shader.PropertyToID("_ShardOffset");
    Material fragments;
    Mesh fracture;
    Texture2D scar;
    readonly byte[] coverage = new byte[ScarPixels * ScarPixels];
    int cursor;
    float lastTick;
    bool dirtyMap,
        dirtyMesh;
    internal int Rebound { get; private set; }
    internal int Broken { get; private set; }
    internal int Bounced { get; private set; }
    internal int ScarArea { get; private set; }
    internal int Released { get; private set; }

    void Section(int index, Vector3 center, float width, float height, int seed, bool cap)
    {
        ref Shard q = ref pieces[index];
        q.first = positions.Count;
        q.center = center;
        q.rotation = Quaternion.identity;
        q.radius = Mathf.Min(width, height * .36f);
        bool standing = index < Sections * Stands;
        int stratum = index % Sections;
        int sides = region == 2 ? 5 : 8;
        for (int i = 0; i < sides; i++)
        {
            Vector3 Vertex(int j, int ring)
            {
                float a = (j % sides) * 2 * Mathf.PI / sides;
                float irregular = 1 + .14f * Mathf.Sin(3 * a + seed);
                if (standing)
                {
                    // Shared cut planes keep the formation continuous until impact.
                    float t = (stratum + ring * .5f) / Sections;
                    float radial =
                        region == 0 ? 1.12f - .81f * t + .081f * Mathf.Sin(t * 17 + seed)
                        : region == 1 ? 1.26f - .55f * t + .141f * Mathf.Sin(t * 23 + seed)
                        : 1.07f - t * t * .99f;
                    float cut = Mathf.Cos(2 * a + seed + t * 7) * (region == 1 ? .063f : .153f);
                    float bevel = region == 1 && ring == 1 ? 1.08f : 1;
                    var lean = Ray(seed * 2.13f) * (t * t * height * 1.35f);
                    return anchors[seed]
                        + lean
                        + Vector3.up * height * (t * Sections + cut)
                        + Ray(a + seed * .317f + t * .32f) * (width * irregular * radial * bevel);
                }
                float w =
                    ring == 1 ? 1.08f
                    : ring == 2 && cap ? .065f
                    : .88f;
                float y = height * ((ring - 1) * .5f + .099f * Mathf.Cos(2 * a + seed));
                return center
                    + Vector3.up * y
                    + Ray(a + seed * .317f) * (width * w * irregular)
                    + (ring == 2 && cap ? Ray(seed) * width * .69f : Vector3.zero);
            }
            for (int r = 0; r < 2; r++)
            {
                int k = Add(Vertex(i, r), 10, .49f);
                Add(Vertex(i, r + 1), 10, .89f);
                Add(Vertex(i + 1, r + 1), 10, .9f);
                Add(Vertex(i + 1, r), 10, .56f);
                Quad(k, k + 1, k + 2, k + 3);
            }
            for (int r = 0; r <= 2; r += 2)
            {
                int k = Add(Vertex(i, r), 11, .65f);
                Add(Vertex(i + 1, r), 11, .79f);
                Vector3 capCenter = center + Vector3.up * (r - 1) * height * .49f;
                if (standing)
                {
                    float t = (stratum + r * .5f) / Sections;
                    capCenter =
                        anchors[seed]
                        + Ray(2.13f * seed) * (height * 1.35f * t * t)
                        + Vector3.up * height * t * Sections;
                }
                Add(capCenter, 11, 1);
                indices.Add(k);
                indices.Add(k + (r == 0 ? 1 : 2));
                indices.Add(k + (r == 0 ? 2 : 1));
            }
        }
        if (standing && region != 1)
        {
            var d = Ray(2.13f * seed);
            float t = (stratum + .5f) / Sections;
            var body =
                anchors[seed] + Vector3.up * (height * t * Sections) + d * (height * 1.35f * t * t);
            // The broken branch or satellite ice crystal travels with its parent.
            for (int j = 0; j < (region == 0 ? 2 : 3); j++)
            {
                var axis = Ray(seed + 2.4f * j + 1.77f * stratum);
                if (region == 0)
                {
                    var elbow = body + height * (axis * .83f + Vector3.up * .48f);
                    Limb(body, elbow, width * .43f, width * .18f, 10);
                    Limb(
                        elbow,
                        elbow + height * (axis * .28f + Vector3.up * .92f),
                        width * .19f,
                        .012f,
                        10
                    );
                    Limb(
                        elbow,
                        elbow + height * (axis * .56f - Vector3.up * .06f),
                        width * .13f,
                        .012f,
                        11
                    );
                }
                else if (stratum < 3)
                {
                    var tip =
                        body
                        + height
                            * (
                                axis * (1.07f - t)
                                + Vector3.up * (1.28f + .4f * Mathf.Sin(j + seed))
                            );
                    Limb(body, tip, width * .49f, .004f, 11);
                }
            }
        }
        q.end = positions.Count;
    }

    void BuildFractures()
    {
        positions.Clear();
        tags.Clear();
        indices.Clear();
        for (int i = 0; i < Stands; i++)
        {
            float a = i * 2.399963f + .13f;
            var at = Ray(a) * (i < 8 ? 8.8f : Range(12, 20));
            if (Mathf.Abs(at.x) < 3.6f)
                at.x = at.x < 0 ? -3.6f : 3.6f;
            at.y = Height(at) - .16f;
            anchors[i] = at;
            float span = Range(.42f, .78f) * (i < 8 ? .61f : 1);
            float r =
                span
                * (
                    region == 0 ? .49f
                    : region == 1 ? 1.18f
                    : .68f
                );
            shelfHeight[i] = span * (region == 0 ? 5.37f : 4.53f);
            for (int j = 0; j < Sections; j++)
            {
                float t = (j + .5f) / Sections;
                var c =
                    at + Vector3.up * ((j + .5f) * span) + Ray(i * 2.13f) * (span * 1.35f * t * t);
                Section(i * Sections + j, c, r, span, i, j == 3 && region != 1);
            }
        }
        for (int i = Stands * Sections; i < pieces.Length; i++)
        {
            float r = Range(.056f, .25f);
            Section(i, Vector3.zero, r, r * Range(.78f, 2.41f), i, true);
        }
        var id = new Vector2[positions.Count];
        for (int i = 0; i < pieces.Length; i++)
        {
            ref var piece = ref pieces[i];
            rotation[i] = new Vector4(0, 0, 0, 1);
            offset[i] = i < Stands * Sections ? piece.center : new Vector3(0, -100, 0);
            for (int k = piece.first; k < piece.end; k++)
            {
                id[k] = new Vector2(i, 0);
                positions[k] -= piece.center;
            }
        }
        fracture = new Mesh { name = "Hunt / rigid fragments" };
        fracture.SetVertices(positions);
        fracture.SetUVs(1, id);
        fracture.SetUVs(0, tags);
        fracture.SetTriangles(indices, 0);
        fracture.RecalculateNormals();
        fracture.bounds = new Bounds(Vector3.zero, Vector3.one * 146);
        fracture.UploadMeshData(true);
        fragments = new Material(material);
        fragments.EnableKeyword("WF_FRAGMENTS");
        fragments.SetVectorArray(RotationId, rotation);
        fragments.SetVectorArray(OffsetId, offset);
        var go = new GameObject("Breakable shelves and scree");
        go.transform.SetParent(root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = fracture;
        go.AddComponent<MeshRenderer>().sharedMaterial = fragments;
        scar = new Texture2D(ScarPixels, ScarPixels, TextureFormat.R8, false, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            name = "Hunt / scorched ground",
        };
        scar.SetPixelData(coverage, 0);
        scar.Apply(false);
        material.SetTexture("_Scars", scar);
    }

    // The fracture geometry deliberately has no gameplay colliders. Test the
    // chase segment against standing formations in their own reference frame.
    internal Vector3 ClearBoom(Vector3 pilot, Vector3 eye)
    {
        var a = root.transform.InverseTransformPoint(pilot);
        var b = root.transform.InverseTransformPoint(eye);
        var ray = b - a;
        ray.y = 0;
        float length2 = ray.sqrMagnitude;
        if (length2 < .01f)
            return eye;
        float lift = 0;
        for (int i = 0; i < Stands; i++)
        {
            if (split[i])
                continue;
            var delta = anchors[i] - a;
            delta.y = 0;
            float along = Vector3.Dot(delta, ray) / length2;
            if (along < .08f || along > 1.39f)
                continue;
            float side = (delta - ray * along).magnitude;
            float top = shelfHeight[i];
            float r = top * .48f + .38f;
            float blend = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(r, r + 1.7f, side));
            blend *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.09f, 1.39f, along));
            float t = Mathf.Clamp(along, .26f, 1);
            float needed = (anchors[i].y + top + .71f - Mathf.Lerp(a.y, b.y, t)) / t;
            lift = Mathf.Max(lift, blend * Mathf.Clamp(needed, 0, 5.4f));
        }
        return eye + site.Up * lift;
    }

    void Stamp(Vector3 p, float radius)
    {
        float ppm = ScarPixels / MapWidth;
        float cx = p.x * ppm + ScarPixels * .5f,
            cy = p.z * ppm + ScarPixels * .5f;
        float r = radius * ppm;
        int endX = Mathf.Min(ScarPixels - 1, Mathf.CeilToInt(cx + 1.25f * r));
        int endY = Mathf.Min(ScarPixels - 1, Mathf.CeilToInt(cy + 1.25f * r));
        for (int y = Mathf.Max(0, (int)(cy - r * 1.25f)); y <= endY; y++)
        for (int x = Mathf.Max(0, (int)(cx - r * 1.25f)); x <= endX; x++)
        {
            float dx = x - cx,
                dy = y - cy;
            float d = Mathf.Sqrt(dx * dx + dy * dy) / r;
            float ray = Mathf.Sin(Mathf.Atan2(dy, dx) * 9 + 2.1f * d + Mathf.Sin(d * 9));
            float border = .82f + .13f * ray + .24f * Mathf.Pow(Mathf.Abs(ray), 17);
            int k = x + y * ScarPixels;
            byte strength = (byte)(255 * Mathf.Clamp01((border - d) * 3));
            if (strength <= coverage[k])
                continue;
            if (coverage[k] == 0)
                ScarArea++;
            coverage[k] = strength;
            dirtyMap = true;
        }
    }

    void Kick(ref Shard q, Vector3 outward, float force)
    {
        q.velocity = outward * force + Vector3.up * Range(2.3f, 7.8f);
        q.spin = Ray(Range(0, 6.28f)) * Range(140, 490);
        q.bounces = 0;
        q.age = 0;
        q.moving = true;
        Released++;
    }

    internal void Fracture(Vector3 world, float radius)
    {
        Vector3 p = root.transform.InverseTransformPoint(world);
        p.y = SupportHeight(p);
        Stamp(p, radius);
        for (int j = 0; j < Stands; j++)
        {
            if (split[j])
                continue;
            var delta = anchors[j] - p;
            delta.y = 0;
            if (delta.magnitude > radius * 1.48f + 1.16f)
                continue;
            split[j] = true;
            Broken++;
            for (int k = 0; k < Sections; k++)
                Kick(
                    ref pieces[j * Sections + k],
                    delta.normalized + Ray(k) * .28f,
                    2.45f + .69f * k
                );
        }
        for (int i = 0; i < pieces.Length; i++)
        {
            ref var stone = ref pieces[i];
            if (stone.moving || stone.age <= 0)
                continue;
            var d = stone.center - p;
            d.y = 0;
            if (d.sqrMagnitude > radius * radius * 1.52f)
                continue;
            Kick(ref stone, d.normalized, 1.4f + radius * .57f);
            stone.velocity.y *= .67f;
            Rebound++;
        }
        for (int j = 0; j < 9; j++)
        {
            ref var shard = ref pieces[Stands * Sections + cursor];
            cursor = (cursor + 1) % Loose;
            Vector3 eject = Ray(j * 2.39996f + cursor);
            shard.center = p + eject * (radius * Range(.12f, .74f));
            shard.center.y = SupportHeight(shard.center) + .21f;
            Kick(ref shard, eject, Range(1.88f, 6.72f));
        }
    }

    void UpdateFractures(float age)
    {
        float dt = Mathf.Clamp(age - lastTick, 0, .08f);
        lastTick = age;
        if (dirtyMap)
        {
            scar.SetPixelData(coverage, 0);
            scar.Apply(false);
            dirtyMap = false;
        }
        for (int i = 0; i < pieces.Length; i++)
        {
            ref var q = ref pieces[i];
            if (!q.moving)
                continue;
            dirtyMesh = true;
            for (float remaining = dt; remaining > 0 && q.moving; remaining -= .02f)
            {
                float h = Mathf.Min(remaining, .02f);
                q.age += h;
                q.velocity.y -= h * 15.1f;
                q.center += q.velocity * h;
                q.rotation = Quaternion.Euler(q.spin * h) * q.rotation;
                float floor = SupportHeight(q.center) + q.radius;
                if (q.center.y < floor)
                {
                    q.center.y = floor;
                    if (q.velocity.y < 0)
                    {
                        q.velocity *= .55f;
                        q.velocity.y *= -.52f;
                        q.spin *= .49f;
                        Bounced++;
                        if (++q.bounces >= 3 || q.velocity.magnitude < .49f)
                            q.moving = false;
                    }
                }
                if (q.age >= 3.2f)
                {
                    q.center.y = floor;
                    q.moving = false;
                }
            }
            var r = q.rotation;
            rotation[i] = new Vector4(r.x, r.y, r.z, r.w);
            offset[i] = q.center;
        }
        if (!dirtyMesh)
            return;
        fragments.SetVectorArray(RotationId, rotation);
        fragments.SetVectorArray(OffsetId, offset);
        dirtyMesh = false;
    }
}
