using Unity.Collections;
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

    // Four matching interfaces per Blender source. Variants are stamped directly
    // into the existing rigid fragment buffer, with the same offsets and reset paths.
    sealed class Outcrops
    {
        const int Variants = 3;
        readonly NativeArray<float> values;
        readonly NativeArray<int> words;
        readonly int[] starts = new int[Sections * Variants];

        internal Outcrops(int region)
        {
            var asset = Resources.Load<TextAsset>("Predators/outcrop" + region);
            if (!asset || asset.dataSize < 16 || asset.dataSize % 4 != 0)
                throw new System.IO.InvalidDataException("Missing fracture geometry");
            var bytes = asset.GetData<byte>();
            words = bytes.Reinterpret<int>(1);
            values = bytes.Reinterpret<float>(1);
            if (
                words[0] != 0x314F4657
                || words[1] != region
                || words[2] != Variants
                || words[3] != Sections
            )
                throw new System.IO.InvalidDataException("Invalid formation header");
            int at = 4;
            for (int k = 0; k < starts.Length; k++)
            {
                if (at > words.Length - 2)
                    throw new System.IO.InvalidDataException("Missing section");
                starts[k] = at;
                int points = words[at++],
                    count = words[at++];
                if (
                    points < 3
                    || points > 4096
                    || count < 3
                    || count > 65535
                    || count % 3 != 0
                    || at + points * 5 + count > words.Length
                )
                    throw new System.IO.InvalidDataException("Invalid section size");
                at += points * 5 + count;
            }
            if (at != words.Length)
                throw new System.IO.InvalidDataException("Unexpected formation data");
        }

        internal void Stamp(
            RiftBasin host,
            int seed,
            int cut,
            Vector3 anchor,
            float scale,
            float radius
        )
        {
            int at = starts[seed % Variants * Sections + cut];
            int points = words[at++],
                count = words[at++];
            int first = host.positions.Count;
            float angle = seed * 2.13f;
            Vector3 right = Ray(angle) * scale,
                forward = Ray(angle + Mathf.PI / 2) * scale,
                up = Vector3.up * scale;
            ref var q = ref host.pieces[seed * Sections + cut];
            q.first = first;
            q.radius = Mathf.Min(radius, scale * .36f);
            q.rotation = Quaternion.identity;
            // All accents inherit the same rigid transform, including the hanging pods.
            Vector3 mass = Vector3.zero;
            for (int i = 0; i < points; i++)
            {
                Vector3 p =
                    anchor + right * values[at] + up * values[at + 1] + forward * values[at + 2];
                host.Add(p, Mathf.RoundToInt(values[at + 3]), values[at + 4]);
                mass += p - anchor;
                at += 5;
            }
            q.center = anchor + mass / points;
            q.end = host.positions.Count;
            for (int i = 0; i < count; i++)
            {
                int vertex = words[at++];
                if ((uint)vertex >= (uint)points)
                    throw new System.IO.InvalidDataException("Invalid fracture index");
                host.indices.Add(first + vertex);
            }
        }
    }

    void Chip(int index, float width, float height)
    {
        ref Shard q = ref pieces[index];
        q.first = positions.Count;
        q.center = Vector3.zero;
        q.rotation = Quaternion.identity;
        q.radius = Mathf.Min(width, height * .36f);
        int seed = index;
        int sides = region == 2 ? 5 : 8;
        for (int i = 0; i < sides; i++)
        {
            Vector3 Vertex(int j, int ring)
            {
                float a = (j % sides) * 2 * Mathf.PI / sides;
                float irregular = 1 + .14f * Mathf.Sin(3 * a + seed);
                float w =
                    ring == 1 ? 1.08f
                    : ring == 2 ? .065f
                    : .88f;
                float y = height * ((ring - 1) * .5f + .099f * Mathf.Cos(2 * a + seed));
                return Vector3.up * y
                    + Ray(a + seed * .317f) * (width * w * irregular)
                    + (ring == 2 ? Ray(seed) * width * .69f : Vector3.zero);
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
                Vector3 capCenter = Vector3.up * (r - 1) * height * .49f;
                Add(capCenter, 11, 1);
                indices.Add(k);
                indices.Add(k + (r == 0 ? 1 : 2));
                indices.Add(k + (r == 0 ? 2 : 1));
            }
        }
        q.end = positions.Count;
    }

    void BuildFractures()
    {
        positions.Clear();
        tags.Clear();
        indices.Clear();
        var formations = new Outcrops(region);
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
                formations.Stamp(this, i, j, at, span, r);
        }
        for (int i = Stands * Sections; i < pieces.Length; i++)
        {
            float r = Range(.056f, .25f);
            Chip(i, r, r * Range(.78f, 2.41f));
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
        if (positions.Count >= 65535)
            fracture.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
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
