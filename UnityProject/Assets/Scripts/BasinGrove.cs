using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Static sectors share a material. Position and normal are in the landing frame.
// Each blade carries its length coordinate, distance across the rib, species and vigor.
internal sealed partial class RiftBasin
{
    readonly List<Mesh> groves = new(12);
    Material foliage;
    Sprays[] beds;
    System.Random flora;
    readonly int fidelity;
    int blades;
    static readonly int Footfall = Shader.PropertyToID("_Footfall");
    static readonly int Slipstream = Shader.PropertyToID("_Slipstream");

    float Pick(float lo, float hi) => Mathf.Lerp(lo, hi, (float)flora.NextDouble());

    sealed class Sprays
    {
        readonly List<Vector3> p;
        readonly List<Vector3> n;
        readonly List<Vector4> ink;
        readonly List<int> triangles;

        internal Sprays(int capacity)
        {
            p = new(capacity);
            n = new(capacity);
            ink = new(capacity);
            triangles = new(capacity * 3);
        }

        public int Count { get; private set; }

        void Point(Vector3 at, Vector3 normal, float x, float t, float tissue, float vigor)
        {
            p.Add(at);
            n.Add(normal);
            ink.Add(new Vector4(x, t, tissue, vigor));
        }

        void Face(int x, int y, int z)
        {
            triangles.Add(x);
            triangles.Add(y);
            triangles.Add(z);
        }

        // A bowed lanceolate leaf. A raised rib catches the sun on one side.
        public void Leaf(
            Vector3 basePoint,
            Vector3 edge,
            Vector3 arch,
            Vector3 breadth,
            float kind,
            float tone
        )
        {
            Count++;
            int a = p.Count;
            var h = basePoint + edge * .47f + arch;
            var normal = Vector3.Cross(edge, breadth).normalized;
            if (normal.y < 0)
                normal = -normal;
            var twist = breadth.normalized * .39f;
            // Sub-five-centimetre pinnae use a single fold. Keep curved profiles
            // for broad fronds, where the rim can fill the bottom of the shot.
            if (kind >= 2 && (kind >= 3 || breadth.sqrMagnitude >= .0025f))
            {
                // The close leaves need a continuous roll along the rib and a rounded base.
                var width = breadth.magnitude;
                for (int row = 0; row <= 5; row++)
                {
                    float t = row * .2f;
                    float bulge = 4 * t * (1 - t);
                    float profile = .025f + .973f * bulge * (1.23f - .49f * t);
                    var center = basePoint + edge * t + arch * bulge;
                    var stem = Vector3.Cross(edge + arch * (4 - 8 * t), breadth).normalized;
                    if (Vector3.Dot(stem, normal) < 0)
                        stem = -stem;
                    int r = p.Count;
                    Point(center - breadth * profile, stem - twist, -1, t, kind, tone);
                    Point(center + stem * (width * .32f * profile), stem, 0, t, kind, tone);
                    Point(center + breadth * profile, stem + twist, 1, t, kind, tone);
                    if (row == 0)
                        continue;
                    Face(r - 3, r, r + 1);
                    Face(r - 3, r + 1, r - 2);
                    Face(r - 2, r + 1, r + 2);
                    Face(r - 2, r + 2, r - 1);
                }
                return;
            }
            Point(basePoint, normal * .94f - edge.normalized * .25f, 0, 0, kind, tone);
            Point(h - breadth, normal - twist, -1, .47f, kind, tone);
            Point(h + normal * (breadth.magnitude * .27f), normal, 0, .47f, kind, tone);
            Point(h + breadth + edge * .066f, normal + twist, 1, .51f, kind, tone);
            Point(basePoint + edge, normal + edge.normalized * .31f, 0, 1, kind, tone);
            Face(a, a + 1, a + 2);
            Face(a, a + 2, a + 3);
            Face(a + 1, a + 4, a + 2);
            Face(a + 2, a + 4, a + 3);
        }

        public void Grass(Vector3 foot, Vector3 lift, Vector3 spread, Vector3 side, float tone)
        {
            Count++;
            int a = p.Count;
            var mid = foot + lift * .67f + spread * .23f;
            var normal = (Vector3.up * .61f + spread.normalized * .7f).normalized;
            Point(foot - side, normal, -1, 0, 1, tone);
            Point(foot + side, normal, 1, 0, 1, tone);
            Point(mid - side * .71f, normal, -.81f, .59f, 1, tone);
            Point(mid + side * .69f, normal, .81f, .59f, 1, tone);
            Point(foot + lift + spread, normal + Vector3.up * .23f, 0, 1, 1, tone);
            Face(a, a + 1, a + 2);
            Face(a + 2, a + 1, a + 3);
            Face(a + 2, a + 3, a + 4);
        }

        public Mesh Compile(string title)
        {
            if (p.Count == 0)
                return null;
            var mesh = new Mesh
            {
                name = title,
                indexFormat = p.Count > 65534 ? IndexFormat.UInt32 : IndexFormat.UInt16,
            };
            mesh.SetVertices(p);
            mesh.SetNormals(n);
            mesh.SetUVs(0, ink);
            mesh.SetTriangles(triangles, 0);
            var bounds = mesh.bounds;
            bounds.Expand(2f);
            mesh.bounds = bounds;
            mesh.UploadMeshData(true);
            return mesh;
        }
    }

    void BeginGrove(int seed)
    {
        if (region == 0)
            shade = new byte[Atlas * Atlas];
        flora = new System.Random(8573 + seed * 389 + region * 97);
        beds = new Sprays[12];
        for (int i = 0; i < beds.Length; i++)
            beds[i] = new Sprays(
                region != 0 ? (i < 8 ? 0 : 12900)
                : i < 8 ? (fidelity < 2 ? 14000 : 50000)
                : fidelity <= 1 ? 75000
                : 184000
            );
    }

    Sprays Bed(Vector3 p, bool canopy = false)
    {
        if (canopy)
        {
            float azimuth = Mathf.Atan2(p.z, p.x);
            return beds[Mathf.FloorToInt(azimuth * (4 / Mathf.PI) + 8) & 7];
        }
        return beds[8 + (p.x > 0 ? 2 : 0) + (p.z > 0 ? 1 : 0)];
    }

    void FinishGrove()
    {
        foliage = new Material(Resources.Load<Shader>("BasinGrove"));
        foliage.SetTexture("_Scars", scar);
        foliage.SetFloat("_Field", region);
        foliage.SetColor("_Mist", material.GetColor("_Atmosphere"));
        foliage.SetTexture("_Mottle", Resources.Load<Texture2D>("Surfaces/grass_diff"));
        for (int i = 0; i < beds.Length; i++)
        {
            string label = (i < 8 ? "High boughs / " : "Ground cover / ") + i;
            var mesh = beds[i].Compile(label);
            if (!mesh)
                continue;
            blades += beds[i].Count;
            groves.Add(mesh);
            var node = new GameObject(label);
            node.transform.SetParent(root.transform, false);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = node.AddComponent<MeshRenderer>();
            r.sharedMaterial = foliage;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        beds = null;
        flora = null;
    }

    void MoveGrove(Vector3 player, List<SurfaceOperations.Foe> foes)
    {
        var foot = root.transform.InverseTransformPoint(player);
        foliage.SetVector(Footfall, new Vector4(foot.x, foot.y, foot.z, 1));
        Vector4 wake = Vector4.zero;
        for (int i = 0; i < foes.Count; i++)
        {
            var foe = foes[i];
            if (foe.dead || foe.kind != 2 || foe.view == null)
                continue;
            var body = foe.view.root;
            var at = root.transform.InverseTransformPoint(body.position);
            wake = new Vector4(at.x, at.y, at.z, 1 / Mathf.Max(body.lossyScale.y, .1f));
            break;
        }
        foliage.SetVector(Slipstream, wake);
    }

    void DisposeGrove()
    {
        if (foliage)
            Object.Destroy(foliage);
        foreach (var mesh in groves)
            Object.Destroy(mesh);
        groves.Clear();
    }
}
