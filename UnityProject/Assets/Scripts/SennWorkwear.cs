using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The public side of the apron, its crossed webbing and the folded service towel use
// the performer's chest, spine and pelvis. Their bind poses are sampled on this body.
internal sealed partial class SennWorkwear : System.IDisposable
{
    static readonly RoverMesh.Finish Clay = Paint(.60f, .205f, .115f),
        Piping = Paint(.83f, .47f, .26f),
        Garnet = Paint(.37f, .105f, .07f),
        Bone = Paint(.86f, .78f, .60f),
        Coal = Paint(.11f, .13f, .13f),
        Copper = new RoverMesh.Finish(new Color(.75f, .52f, .28f), .67f, .50f),
        Alloy = new RoverMesh.Finish(new Color(.56f, .61f, .59f), .73f, .51f),
        Enamel = new RoverMesh.Finish(new Color(.19f, .40f, .40f), .21f, .57f),
        Window = new RoverMesh.Finish(new Color(.10f, .17f, .17f), .31f, .72f),
        Red = new RoverMesh.Finish(new Color(1, .245f, .055f), .08f, .48f, .27f);

    static RoverMesh.Finish Paint(float r, float g, float b) =>
        new RoverMesh.Finish(new Color(r, g, b), .005f, .25f);

    readonly List<Mesh> pieces = new List<Mesh>(5);
    readonly Material canvas,
        detailTextile;
    Material coils;
    readonly Transform recorder,
        spindle;
    readonly Transform model;
    readonly Material hardware;

    public SennWorkwear(Transform actor, Animator animator, Material coating)
    {
        model = animator.transform;
        hardware = coating;
        canvas = new Material(Shader.Find("Universal Render Pipeline/Lit"))
        {
            name = "Senn / waxed sea-green apron and printed linen",
        };
        canvas.SetTexture("_BaseMap", Resources.Load<Texture2D>("FirstLight/SennApron"));
        canvas.SetFloat("_Smoothness", .235f);
        canvas.SetFloat("_Cull", 0);
        detailTextile = new Material(canvas)
        {
            name = "Senn / indigo-printed cotton and tide recorder graphics",
        };
        detailTextile.SetTexture(
            "_BaseMap",
            Resources.Load<Texture2D>("FirstLight/SennCounterDetails")
        );
        Apron(animator);
        Coiffure(animator);
        Textiles(animator);
        var cloth = new RoverMesh();
        Kerchief(cloth);
        Mounted(
            cloth,
            "Senn / knotted headscarf and brass hoops",
            animator.GetBoneTransform(HumanBodyBones.Head)
        );
        var instrument = new RoverMesh();
        Instrument(instrument);
        recorder = Part(instrument, "Pier seven / tide recorder", actor);
        DeckPlate(recorder);
        var wheel = new RoverMesh();
        for (int i = 0; i < 3; i++)
        {
            float a = i * Mathf.PI * 2 / 3;
            wheel.Bar(
                Vector3.zero,
                new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .013f,
                .0023f,
                Bone,
                5
            );
        }
        spindle = Part(wheel, "Tide recorder / playing spool", recorder);
        spindle.localPosition = new Vector3(-.030f, .034f, .009f);
        recorder.gameObject.SetActive(false);
    }

    Transform Part(RoverMesh geometry, string name, Transform parent)
    {
        var mesh = geometry.FinishMesh(name);
        pieces.Add(mesh);
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = hardware;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        return go.transform;
    }

    void Mounted(RoverMesh geometry, string name, Transform bone)
    {
        if (!bone)
            return;
        // Geometry is laid out in the imported -Z-forward rest pose, including the ear and nape.
        var node = Part(geometry, name, model);
        node.SetParent(bone, true);
    }

    public void ShowRecorder(bool visible, Vector3 position, Quaternion rotation, float replay)
    {
        if (recorder.gameObject.activeSelf != visible)
            recorder.gameObject.SetActive(visible);
        if (!visible)
            return;
        recorder.SetPositionAndRotation(position, rotation);
        spindle.localRotation = Quaternion.AngleAxis(replay * 255, Vector3.up);
    }

    void Apron(Animator animator)
    {
        var skin = new GameObject(
            "Senn / cut and sewn skinned apron"
        ).AddComponent<SkinnedMeshRenderer>();
        skin.transform.SetParent(model, false);
        var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        var spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        var chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        var bones = new[] { hips, spine ? spine : hips, chest ? chest : spine };
        var poses = new Matrix4x4[bones.Length];
        for (int i = 0; i < bones.Length; i++)
            poses[i] = bones[i].worldToLocalMatrix * skin.transform.localToWorldMatrix;
        var positions = new List<Vector3>();
        var uv = new List<Vector2>();
        var weights = new List<BoneWeight>();
        var triangles = new List<int>();
        void Add(Vector3 p, Vector2 tex)
        {
            positions.Add(p);
            uv.Add(tex);
            float y = p.y;
            int a = y < 1.14f ? 0 : 1;
            float mix =
                a == 0 ? Mathf.InverseLerp(.91f, 1.14f, y) : Mathf.InverseLerp(1.14f, 1.36f, y);
            weights.Add(
                new BoneWeight
                {
                    boneIndex0 = a,
                    weight0 = 1 - mix,
                    boneIndex1 = a + 1,
                    weight1 = mix,
                }
            );
        }
        void Panel(int nx, int ny, System.Func<float, float, Vector3> point, float minU, float maxU)
        {
            int start = positions.Count;
            for (int j = 0; j <= ny; j++)
            for (int i = 0; i <= nx; i++)
            {
                float u = i / (float)nx,
                    v = j / (float)ny;
                Add(
                    point(u, v),
                    new Vector2(Mathf.Lerp(minU, maxU, u), Mathf.Lerp(.006f, .994f, v))
                );
                if (j == 0 || i == 0)
                    continue;
                int d = start + j * (nx + 1) + i,
                    a = d - nx - 2;
                triangles.Add(a);
                triangles.Add(d);
                triangles.Add(a + 1);
                triangles.Add(a);
                triangles.Add(d - 1);
                triangles.Add(d);
            }
        }
        var width = new AnimationCurve(
            new Keyframe(0, .237f),
            new Keyframe(.35f, .210f),
            new Keyframe(.56f, .178f),
            new Keyframe(.66f, .137f),
            new Keyframe(1, .129f)
        );
        var depth = new AnimationCurve(
            new Keyframe(0, .153f),
            new Keyframe(.30f, .150f),
            new Keyframe(.54f, .155f),
            new Keyframe(.71f, .184f),
            new Keyframe(.83f, .207f),
            new Keyframe(1, .164f)
        );
        Panel(
            24,
            25,
            (u, v) =>
            {
                float x = u * 2 - 1;
                float folds =
                    .009f * Mathf.Sin(x * 12 + v * .75f) + .0035f * Mathf.Sin(x * 26 - v * 2.8f);
                float bottom = (1 - v) * (1 - v);
                float y =
                    Mathf.Lerp(.638f, 1.428f, v) + bottom * (.009f * Mathf.Cos(x * 10) + .009f * x);
                float z =
                    depth.Evaluate(v)
                    - Mathf.Pow(Mathf.Abs(x), 2.7f) * .070f
                    + folds * (.18f + .82f * bottom);
                return new Vector3(x * width.Evaluate(v), y, -z);
            },
            .006f,
            .771f
        );
        for (int side = -1; side <= 1; side += 2)
        {
            int sign = side;
            Panel(
                3,
                12,
                (u, v) =>
                {
                    float rise = Mathf.Sin(v * Mathf.PI);
                    float x =
                        Mathf.Lerp(
                            .089f,
                            -.11f,
                            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.46f, 1, v))
                        ) * sign
                        + (u - .5f) * .027f;
                    float y =
                        v < .45f
                            ? Mathf.Lerp(1.416f, 1.477f, Mathf.Sin(v / .45f * Mathf.PI * .5f))
                            : Mathf.Lerp(1.477f, 1.039f, Mathf.Pow((v - .45f) / .55f, 1.23f));
                    float z =
                        v < .48f
                            ? Mathf.Lerp(-.166f, .065f, v / .48f)
                            : .075f + .098f * Mathf.Sin(((v - .48f) / .52f) * Mathf.PI * .65f);
                    return new Vector3(x + sign * rise * .019f, y, z);
                },
                .783f,
                .916f
            );
        }
        Panel(
            32,
            2,
            (u, v) =>
            {
                float a = (1 - u) * Mathf.PI * 2;
                return new Vector3(
                    Mathf.Sin(a) * .194f,
                    1.035f + v * .038f + Mathf.Sin(a) * .009f,
                    -Mathf.Cos(a) * .158f + .014f
                );
            },
            .784f,
            .914f
        );
        Panel(
            8,
            10,
            (u, v) =>
            {
                float x = .111f + .082f * u - (1 - v) * .019f;
                return new Vector3(
                    x,
                    .765f + .294f * v + .013f * Mathf.Sin(u * 6),
                    -.140f + (x - .13f) * .39f - .016f * Mathf.Sin(u * 10) - (1 - v) * .015f
                );
            },
            .928f,
            .993f
        );
        var mesh = new Mesh { name = "Saltglass / weighted apron panels, straps and towel" };
        mesh.SetVertices(positions);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.boneWeights = weights.ToArray();
        mesh.bindposes = poses;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        skin.bones = bones;
        skin.rootBone = hips;
        skin.sharedMesh = mesh;
        skin.sharedMaterial = canvas;
        skin.localBounds = new Bounds(new Vector3(0, 1.04f, 0), new Vector3(.85f, 1.17f, .85f));
        skin.quality = SkinQuality.Bone2;
        pieces.Add(mesh);
    }

    static void Kerchief(RoverMesh m)
    {
        var knot = new Vector3(.079f, 1.681f, .060f);
        m.Oval(knot, new Vector3(.045f, .032f, .033f), Garnet);
        m.Face(
            knot + Vector3.right * .002f,
            knot + new Vector3(.022f, -.003f, .003f),
            knot + new Vector3(.011f, -.064f, .043f),
            knot + new Vector3(-.008f, -.055f, .039f),
            Vector3.right,
            Clay
        );
        m.Face(
            knot,
            knot + new Vector3(.007f, 0, .023f),
            knot + new Vector3(-.009f, -.039f, .062f),
            knot + new Vector3(-.018f, -.028f, .049f),
            Vector3.forward,
            Piping
        );
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 p = new Vector3(side * .080f, 1.626f, .004f);
            for (int j = 0; j < 14; j++)
            {
                float a = j * 2 * Mathf.PI / 14f,
                    b = (j + 1) * 2 * Mathf.PI / 14f;
                Vector3 Ring(float k) =>
                    p
                    + Vector3.up * (Mathf.Cos(k) * .013f)
                    + new Vector3(side * .003f, 0, .010f) * Mathf.Sin(k);
                m.Bar(Ring(a), Ring(b), .0018f, Copper, 6);
            }
        }
    }

    static void Instrument(RoverMesh m)
    {
        RecorderHousing(m);
        m.Box(new Vector3(-.019f, .030f, .004f), new Vector3(.084f, .005f, .059f), Window);
        for (int side = -1; side <= 1; side += 2)
        {
            m.Bar(
                new Vector3(.056f, .029f, side * .027f),
                new Vector3(.056f, .038f, side * .027f),
                .013f,
                side > 0 ? Copper : Alloy,
                14
            );
            m.Box(
                new Vector3(side * .075f, -.002f, -.049f),
                new Vector3(.018f, .042f, .009f),
                Copper
            );
            m.Lens(new Vector3(-.019f + side * .018f, .033f, .009f), Vector3.up, .014f, Alloy, 14);
        }
        for (int i = 0; i < 5; i++)
            m.Box(
                new Vector3(.025f, .030f, .024f - i * .009f),
                new Vector3(.010f, .003f, .0025f),
                Coal
            );
        m.Box(new Vector3(.002f, .031f, -.034f), new Vector3(.023f, .003f, .005f), Red);
        for (int i = 0; i < 13; i++)
        {
            float a = i * 2 * Mathf.PI / 13f,
                b = (i + 1) * 2 * Mathf.PI / 13f;
            Vector3 Cord(float theta) =>
                new Vector3(
                    -.088f + .023f * Mathf.Cos(theta),
                    .002f + .003f * Mathf.Sin(2 * theta),
                    .022f + .011f * Mathf.Sin(theta)
                );
            m.Bar(Cord(a), Cord(b), .0025f, Garnet, 5);
        }
    }

    public void Dispose()
    {
        foreach (var piece in pieces)
            Object.Destroy(piece);
        Object.Destroy(canvas);
        Object.Destroy(detailTextile);
        if (coils)
            Object.Destroy(coils);
    }
}
