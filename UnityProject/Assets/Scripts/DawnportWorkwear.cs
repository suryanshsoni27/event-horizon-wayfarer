using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Wardrobe and occupation props for Dawnport's human performers. Clothing retains the
// imported skeleton, facial texture coordinates and skin weights as the performer moves.
internal sealed partial class DawnportWorkwear
{
    static readonly Dictionary<(Mesh, int, int), Mesh> tailoring =
        new Dictionary<(Mesh, int, int), Mesh>();
    static readonly Mesh[,] accessories = new Mesh[6, 3];
    static Material coating;
    static int users;
    readonly Transform root,
        head,
        prop;
    readonly CharacterPerformance.Chain left,
        right;
    readonly ToolHand leftHand,
        rightHand;
    readonly MeshRenderer[] attachments = new MeshRenderer[3];
    readonly int role,
        identity;
    readonly bool seated;
    float work,
        clock;
    public bool Working => work > .42f;
    public bool HasHandContact { get; private set; }
    public Vector3 Eyes =>
        head == null
            ? root.position + root.up * 1.57f
            : head.position + root.up * .098f + root.forward * .135f;
    static readonly RoverMesh.Finish Ink = F(.09f, .125f, .14f),
        Amber = F(.94f, .55f, .18f),
        Brass = F(.67f, .48f, .26f, .58f),
        Steel = F(.54f, .62f, .64f, .72f),
        Teal = F(.20f, .53f, .55f),
        Canvas = F(.45f, .37f, .26f),
        Paper = F(.85f, .83f, .66f),
        Light = new RoverMesh.Finish(new Color(.48f, .91f, .84f), .13f, .65f, .28f),
        Glass = new RoverMesh.Finish(new Color(.10f, .24f, .27f), .45f, .86f);

    static RoverMesh.Finish F(float r, float g, float b, float m = .04f) =>
        new RoverMesh.Finish(new Color(r, g, b), m, m > .4f ? .58f : .30f);

    internal static bool Female(int id) => (id + id / 6) % 2 == 0;

    public static Mesh Tailor(
        SkinnedMeshRenderer renderer,
        Transform model,
        int role,
        int variation,
        bool steward = false,
        bool urban = false
    )
    {
        Mesh original = SkinnedCharacterArt.Garment(renderer);
        var key = (
            original,
            urban ? role + 12
            : steward ? role + 6
            : role,
            variation
        );
        if (tailoring.TryGetValue(key, out var known))
            return known;
        var result = Object.Instantiate(original);
        result.name = "Dawnport / tailored workwear " + role + " / face " + variation;
        var vertex = result.vertices;
        var bind = (Vector3[])vertex.Clone();
        var normals = result.normals;
        var transform = model.worldToLocalMatrix * renderer.localToWorldMatrix;
        var inverse = transform.inverse;
        float floor = float.MaxValue,
            top = float.MinValue;
        foreach (var v in vertex)
        {
            float y = transform.MultiplyPoint3x4(v).y;
            floor = Mathf.Min(floor, y);
            top = Mathf.Max(top, y);
        }
        float height = Mathf.Max(.001f, top - floor);
        bool[] bare = new bool[vertex.Length],
            extremity = new bool[vertex.Length];
        foreach (int i in original.GetTriangles(1))
            bare[i] = true;
        foreach (int i in original.GetTriangles(2))
            extremity[i] = true;
        var groups = new int[vertex.Length];
        var pattern = new List<Vector4>(vertex.Length);
        var neighbors = new Vector3[vertex.Length];
        var count = new int[vertex.Length];
        var indices = original.triangles;
        // Relax the underlying musculature where an overshirt bridges the body instead of
        // imprinting every muscle. Keep authored face, hands, collar and silhouette boundaries.
        for (int i = 0; i < indices.Length; i += 3)
        for (int j = 0; j < 3; j++)
        {
            int a = indices[i + j];
            neighbors[a] += vertex[indices[i + (j + 1) % 3]] + vertex[indices[i + (j + 2) % 3]];
            count[a] += 2;
        }
        for (int i = 0; i < vertex.Length; i++)
        {
            var p = transform.MultiplyPoint3x4(vertex[i]);
            float y = (p.y - floor) / height;
            pattern.Add(new Vector4(p.x / height, y, -p.z / height, role));
            // The café uniform has its sleeves rolled clear of the forearms and fingers.
            bool bareForearm = steward && Mathf.Abs(p.x) > .427f && y > .67f;
            bool bareNeck = steward && p.y > 1.461f && Mathf.Abs(p.x) < .080f;
            bool hand =
                bareForearm || bareNeck || extremity[i] && y > .30f && role != 1 && role != 3;
            groups[i] =
                bare[i] || hand ? 1
                : extremity[i] ? 2
                : y
                < (
                    role == 5 ? .435f
                    : role == 2 ? .47f
                    : .52f
                )
                    ? 3
                : 0;
            if (bare[i])
            {
                // A softer jaw, wider cheekbones and a differently shaped bridge create readable
                // silhouettes in profile as well as head-on. Eyes keep their original UVs and sockets.
                float jaw = Mathf.Exp(-Mathf.Pow((y - .862f) / .036f, 2));
                float cheek = Mathf.Exp(-Mathf.Pow((y - .909f) / .019f, 2));
                p.x *= 1 + (variation - 1) * (.085f * jaw - .033f * cheek);
                p.z -=
                    (variation - 1)
                    * .0024f
                    * height
                    * cheek
                    * Mathf.Exp(-Mathf.Abs(p.x) / (.032f * height));
            }
            else if (!extremity[i] && !bareForearm && !bareNeck)
            {
                float sleeve = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.52f, .72f, y));
                float thickness =
                    groups[i] == 3
                        ? .009f
                        : .014f + (role == 5 || role == 2 ? .012f : .006f) + sleeve * .004f;
                if (count[i] != 0)
                {
                    Vector3 relax = transform.MultiplyPoint3x4(neighbors[i] / count[i]) - p;
                    p += Vector3.ClampMagnitude(relax, height * .012f) * .86f;
                }
                var outward = transform.MultiplyVector(normals[i]).normalized;
                if (steward)
                    thickness *= Mathf.Abs(p.x) > .24f ? .45f : .64f;
                if (urban)
                {
                    float forearm = Mathf.SmoothStep(
                        0,
                        1,
                        Mathf.InverseLerp(.135f, .38f, Mathf.Abs(p.x))
                    );
                    thickness *= Mathf.Lerp(.63f, .22f, forearm);
                }
                p += outward * (thickness * height);
                float trunk =
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.49f, .58f, y))
                    * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.74f, .83f, y)))
                    * (
                        1
                        - Mathf.SmoothStep(
                            0,
                            1,
                            Mathf.InverseLerp(.112f, .151f, Mathf.Abs(p.x) / height)
                        )
                    );
                if (trunk > .001f)
                {
                    // A work jacket hangs across the ribs and belt. Its loose envelope bridges
                    // the abdomen instead of exposing the muscular anatomy under every fold.
                    Vector2 section = new Vector2(p.x, p.z - .012f * height);
                    float waist = Mathf.InverseLerp(.52f, .75f, y);
                    float halfWidth = height * Mathf.Lerp(.115f, .147f, waist) * (urban ? .92f : 1);
                    float halfDepth = height * Mathf.Lerp(.089f, .100f, waist);
                    float normalized = new Vector2(
                        section.x / halfWidth,
                        section.y / halfDepth
                    ).magnitude;
                    if (normalized > .10f && normalized < 1)
                    {
                        Vector2 drape = section * (1 / normalized - 1) * trunk * .82f;
                        p.x += drape.x;
                        p.z += drape.y;
                    }
                }
            }
            vertex[i] = inverse.MultiplyPoint3x4(p);
        }
        // Importers split vertices where UV islands, smooth normals or material slots meet.
        // A single physical point needs one displacement or an open cuff exposes the street.
        var welded = new Dictionary<Vector3Int, int>();
        var sums = new List<Vector3>();
        var samples = new List<int>();
        var vertexGroup = new int[vertex.Length];
        for (int i = 0; i < vertex.Length; i++)
        {
            Vector3 local = transform.MultiplyPoint3x4(bind[i]);
            var seamKey = Vector3Int.RoundToInt(local * 20000);
            if (!welded.TryGetValue(seamKey, out int group))
            {
                group = sums.Count;
                welded.Add(seamKey, group);
                sums.Add(Vector3.zero);
                samples.Add(0);
            }
            vertexGroup[i] = group;
            sums[group] += vertex[i] - bind[i];
            samples[group]++;
        }
        for (int i = 0; i < vertex.Length; i++)
            vertex[i] = bind[i] + sums[vertexGroup[i]] / samples[vertexGroup[i]];
        var sets = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        for (int j = 0; j < indices.Length; j += 3)
        {
            int a = indices[j],
                b = indices[j + 1],
                c = indices[j + 2];
            int group = groups[a] == groups[b] || groups[a] == groups[c] ? groups[a] : groups[b];
            sets[group].Add(a);
            sets[group].Add(b);
            sets[group].Add(c);
        }
        result.vertices = vertex;
        result.SetUVs(2, pattern);
        result.subMeshCount = sets.Length;
        for (int i = 0; i < sets.Length; i++)
            result.SetTriangles(sets[i], i);
        result.RecalculateBounds();
        tailoring.Add(key, result);
        return result;
    }

    public DawnportWorkwear(
        Transform actor,
        Animator animator,
        int id,
        bool seated,
        bool steward = false,
        LanternDuty duty = LanternDuty.None,
        Vector3 eyeLine = default
    )
    {
        root = actor;
        identity = id;
        role = id % 6;
        this.seated = seated;
        users++;
        if (coating == null)
            coating = new Material(Shader.Find("Orbit/RoverCoachwork"))
            {
                name = "Dawnport / cloth, glass and tool finishes",
            };
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        var chest =
            animator.GetBoneTransform(HumanBodyBones.UpperChest)
            ?? animator.GetBoneTransform(HumanBodyBones.Chest);
        exchangeSpine = animator.GetBoneTransform(HumanBodyBones.Spine);
        left = Arm(animator, true);
        right = Arm(animator, false);
        leftHand = new ToolHand(animator, true, left);
        rightHand = new ToolHand(animator, false, right);
        if (steward)
        {
            serviceClothes = new SennWorkwear(root, animator, coating);
            return;
        }
        if (DressLantern(duty, chest, eyeLine))
            return;
        attachments[0] = Attach("Work jacket / closures, pockets and collar", chest, 0);
        attachments[1] =
            duty == LanternDuty.Porter && role == 2
                ? FitReadingFrames(eyeLine)
                : Attach("Resident headwear", head, 1);
        attachments[2] = Attach("Occupation equipment", root, 2);
        if (attachments[2] != null)
            prop = attachments[2].transform;
    }

    static CharacterPerformance.Chain Arm(Animator a, bool left)
    {
        return new CharacterPerformance.Chain
        {
            upper = a.GetBoneTransform(
                left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm
            ),
            lower = a.GetBoneTransform(
                left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm
            ),
            end = a.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand),
        };
    }

    internal sealed class ToolHand
    {
        readonly CharacterPerformance.Chain arm;
        readonly Transform[] fingers = new Transform[12];
        readonly Quaternion[] openHand = new Quaternion[12];
        readonly bool left;

        public ToolHand(Animator animator, bool left, CharacterPerformance.Chain arm)
        {
            this.arm = arm;
            this.left = left;
            int first = (int)(
                left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal
            );
            for (int i = 0; i < fingers.Length; i++)
            {
                fingers[i] = animator.GetBoneTransform((HumanBodyBones)(first + i));
                if (fingers[i])
                    openHand[i] = fingers[i].localRotation;
            }
        }

        public Vector3 GripPoint =>
            fingers[3]
                ? Vector3.Lerp(arm.end.position, fingers[3].position, .74f)
                : arm.end.position;

        public void Hold(
            Vector3 grip,
            Vector3 direction,
            Vector3 backOfHand,
            Vector3 elbow,
            bool indexExtended,
            float gripWeight = 1
        )
        {
            if (arm.end == null || fingers[0] == null || fingers[3] == null || fingers[9] == null)
            {
                CharacterPerformance.Solve(arm, grip, elbow);
                return;
            }
            direction.Normalize();
            float palm = Vector3.Distance(arm.end.position, fingers[3].position);
            CharacterPerformance.Solve(arm, grip - direction * (palm * .74f), elbow);
            Vector3 natural = (fingers[3].position - arm.end.position).normalized;
            Vector3 dorsal =
                Vector3.Cross(fingers[0].position - fingers[9].position, natural) * (left ? -1 : 1);
            if (dorsal.sqrMagnitude < .000001f)
                return;
            Quaternion source = Quaternion.LookRotation(natural, dorsal);
            Quaternion dest = Quaternion.LookRotation(direction, backOfHand);
            arm.end.rotation = dest * Quaternion.Inverse(source) * arm.end.rotation;
            Vector3 curl = Vector3.Cross(backOfHand, direction).normalized;
            // The meter and ledger leave a freely pointing index. Other fingers curl around
            // the tool, rather than presenting an open palm with its wrist buried in the prop.
            for (int i = 0; i < fingers.Length; i++)
            {
                var finger = fingers[i];
                if (finger == null || indexExtended && i < 3)
                    continue;
                float bend =
                    i % 3 == 0 ? 16
                    : i % 3 == 1 ? 29
                    : 15;
                if (gripWeight < 1)
                    finger.localRotation = Quaternion.Slerp(
                        openHand[i],
                        finger.localRotation,
                        gripWeight
                    );
                finger.rotation = Quaternion.AngleAxis(bend * gripWeight, curl) * finger.rotation;
            }
        }
    }

    MeshRenderer Attach(string name, Transform bone, int part)
    {
        if (bone == null)
            return null;
        if (accessories[role, part] == null)
        {
            var geometry = new RoverMesh();
            if (part == 0)
                Jacket(geometry, role);
            else if (part == 1)
                Headwear(geometry, role);
            else
                Tool(geometry, role);
            accessories[role, part] = geometry.FinishMesh(name + " " + role);
        }
        var node = new GameObject(name);
        node.transform.SetParent(bone, false);
        node.transform.rotation = root.rotation;
        if (part == 0)
            node.transform.position += root.up * .124f + root.forward * .066f;
        if (part == 1)
            node.transform.position += root.up * .011f + root.forward * .054f;
        node.AddComponent<MeshFilter>().sharedMesh = accessories[role, part];
        var r = node.AddComponent<MeshRenderer>();
        r.sharedMaterial = coating;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return r;
    }

    static void Collar(
        RoverMesh m,
        float y,
        float bottomX,
        float topX,
        float bottomZ,
        float topZ,
        float rise,
        RoverMesh.Finish finish
    )
    {
        const int slices = 24;
        for (int i = 0; i < slices; i++)
        {
            float a = i * 2 * Mathf.PI / slices,
                b = (i + 1) * 2 * Mathf.PI / slices;
            Vector3 Low(float theta) =>
                new Vector3(Mathf.Sin(theta) * bottomX, y, Mathf.Cos(theta) * bottomZ);
            Vector3 High(float theta) =>
                new Vector3(Mathf.Sin(theta) * topX, y + rise, Mathf.Cos(theta) * topZ);
            m.Face(
                Low(a),
                Low(b),
                High(b),
                High(a),
                new Vector3(Mathf.Sin((a + b) * .5f), 0, Mathf.Cos((a + b) * .5f)),
                finish
            );
        }
    }

    static void Jacket(RoverMesh m, int r)
    {
        var fabric =
            r == 0 || r == 5 ? Teal
            : r == 1 || r == 3 ? Amber
            : Canvas;
        var lapel =
            r == 1 ? Paper
            : r == 0 || r == 5 ? Teal
            : Canvas;
        // The front panels open at the throat. They overlap the woven yoke and turn down
        // towards the actual center closure, leaving the shirt and chin unobstructed.
        for (int side = -1; side <= 1; side += 2)
            m.Face(
                new Vector3(side * .094f, .059f, .080f),
                new Vector3(side * .039f, .061f, .094f),
                new Vector3(side * .016f, -.007f, .103f),
                new Vector3(side * .052f, .007f, .103f),
                Vector3.forward,
                lapel
            );
        // Seams taper around the rib cage. Closures, reflective tabs and shoulder straps are
        // attached to the moving chest, with a separate skinned jacket underneath.
        for (int side = -1; side <= 1; side += 2)
        {
            m.Bar(
                new Vector3(side * .110f, .018f, .090f),
                new Vector3(side * .083f, -.148f, .128f),
                r == 5 ? .016f : .009f,
                r == 1 ? Paper : fabric,
                6
            );
            m.Box(
                new Vector3(side * .101f, -.085f, .132f),
                new Vector3(.073f, .069f, .022f),
                fabric,
                Quaternion.Euler(-8, side * 8, side * 5)
            );
            m.Box(
                new Vector3(side * .101f, -.059f, .145f),
                new Vector3(.073f, .015f, .009f),
                r == 1 || r == 3 ? Paper : Ink
            );
            m.Lens(new Vector3(side * .10f, -.063f, .151f), Vector3.forward, .0045f, Brass, 8);
        }
        m.Bar(new Vector3(0, .018f, .096f), new Vector3(0, -.176f, .135f), .004f, Steel, 6);
        if (r == 1 || r == 4)
            m.Box(
                new Vector3(-.086f, -.018f, .125f),
                new Vector3(.061f, .033f, .004f),
                Paper,
                Quaternion.Euler(0, -9, -4)
            );
        if (r == 0 || r == 5)
        {
            m.Oval(new Vector3(0, -.065f, -.166f), new Vector3(.276f, .276f, .125f), Ink);
            m.Oval(new Vector3(0, -.057f, -.218f), new Vector3(.225f, .215f, .057f), fabric);
            m.Bar(
                new Vector3(-.068f, -.065f, -.246f),
                new Vector3(.068f, -.065f, -.246f),
                .007f,
                Brass
            );
        }
    }

    static void Headwear(RoverMesh m, int r)
    {
        if (r == 1 || r == 3 || r == 4 || r == 5)
        {
            var top =
                r == 1 ? Amber
                : r == 4 ? Teal
                : r == 5 ? Canvas
                : F(.31f, .35f, .34f);
            m.Oval(new Vector3(0, .143f, -.010f), new Vector3(.220f, .146f, .242f), top);
            var brim = r == 5 ? new Vector3(.305f, .016f, .307f) : new Vector3(.196f, .012f, .138f);
            m.Oval(new Vector3(0, r == 3 ? .138f : .118f, r == 5 ? .013f : .081f), brim, top);
            Collar(m, .112f, .100f, .099f, .109f, .111f, .017f, r == 1 ? Paper : Ink);
            if (r == 1)
                m.Box(new Vector3(0, .135f, .109f), new Vector3(.049f, .022f, .014f), Light);
        }
        if (r == 0 || r == 2 || r == 3)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (r == 0)
                {
                    m.Oval(
                        new Vector3(side * .095f, .054f, -.008f),
                        new Vector3(.031f, .078f, .055f),
                        Ink
                    );
                    m.Oval(
                        new Vector3(side * .108f, .054f, -.008f),
                        new Vector3(.012f, .056f, .042f),
                        Teal
                    );
                }
                else
                {
                    float y = r == 3 ? .135f : .086f;
                    m.Oval(
                        new Vector3(side * .044f, y, .105f),
                        new Vector3(.069f, .037f, .010f),
                        r == 3 ? Glass : Brass
                    );
                    m.Oval(
                        new Vector3(side * .044f, y, .111f),
                        new Vector3(.058f, .027f, .007f),
                        Glass
                    );
                    m.Bar(
                        new Vector3(side * .079f, y, .100f),
                        new Vector3(side * .096f, y - .003f, .010f),
                        .0027f,
                        Brass
                    );
                }
            }
            if (r == 0)
                m.Bar(
                    new Vector3(-.1f, .037f, .017f),
                    new Vector3(-.054f, .019f, .108f),
                    .005f,
                    Ink
                );
            else
                m.Bar(
                    new Vector3(-.014f, r == 3 ? .138f : .089f, .105f),
                    new Vector3(.014f, r == 3 ? .138f : .089f, .105f),
                    .003f,
                    Brass
                );
        }
    }

    static void Tool(RoverMesh m, int r)
    {
        if (r == 2)
        {
            m.Box(Vector3.zero, new Vector3(.32f, .023f, .217f), Canvas);
            for (int side = -1; side <= 1; side += 2)
            {
                m.Box(new Vector3(side * .153f, .055f, 0), new Vector3(.017f, .12f, .22f), Canvas);
                for (int row = 0; row < 2; row++)
                    m.Box(
                        new Vector3(0, .026f + row * .056f, side * .102f),
                        new Vector3(.32f, .031f, .014f),
                        Brass
                    );
            }
            for (int i = 0; i < 6; i++)
                m.Oval(
                    new Vector3((i % 3 - 1) * .092f, .067f + i % 2 * .021f, (i / 3 - .5f) * .094f),
                    new Vector3(.086f, .09f, .08f),
                    i % 3 == 0 ? Amber
                        : i % 3 == 1 ? Teal
                        : Paper
                );
        }
        else if (r == 0 || r == 1 || r == 4)
        {
            float w = r == 0 ? .071f
                : r == 1 ? .115f
                : .230f,
                h = r == 0 ? .14f
                : r == 1 ? .172f
                : .185f;
            m.Box(Vector3.zero, new Vector3(w, .020f, h), Ink);
            m.Box(
                new Vector3(0, .012f, .008f),
                new Vector3(w * .83f, .007f, h * .67f),
                r == 4 ? Paper : Glass
            );
            for (int i = 0; i < 4; i++)
                m.Box(
                    new Vector3(-w * .26f + i * w * .16f, .018f, -h * .30f),
                    new Vector3(w * .095f, .004f, .008f),
                    i == 0 ? Amber : Teal
                );
            for (int j = 0; j < 3; j++)
                m.Box(
                    new Vector3(-w * .05f, .017f, j * .017f),
                    new Vector3(w * (.29f + j * .06f), .002f, .003f),
                    r == 4 ? Ink : Light
                );
            if (r == 0)
                m.Bar(new Vector3(-.024f, 0, .06f), new Vector3(-.026f, 0, .117f), .003f, Ink);
        }
        else if (r == 3)
        {
            m.Bar(new Vector3(-.084f, 0, 0), new Vector3(.105f, 0, 0), .014f, Steel, 12);
            m.Bar(new Vector3(-.11f, 0, 0), new Vector3(-.034f, 0, 0), .021f, Amber, 12);
            m.Bar(new Vector3(.096f, 0, -.011f), new Vector3(.126f, 0, -.029f), .009f, Steel, 9);
            m.Bar(new Vector3(.095f, 0, .010f), new Vector3(.124f, 0, .027f), .009f, Steel, 9);
        }
        else
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var x = Vector3.right * (side * .048f);
                m.Bar(x + Vector3.back * .050f, x + Vector3.forward * .085f, .038f, Ink, 16);
                m.Lens(x + Vector3.forward * .087f, Vector3.forward, .033f, Glass, 16);
                m.Bar(x + Vector3.back * .080f, x + Vector3.back * .048f, .025f, Steel, 12);
            }
            m.Bar(Vector3.left * .045f, Vector3.right * .045f, .016f, Canvas, 10);
        }
    }

    public void Pose(
        float dt,
        float speed,
        bool speaking,
        float distance,
        FirstLightCivic civic = null,
        int slot = -1,
        float gestureTime = -1
    )
    {
        for (int i = 0; i < attachments.Length; i++)
            if (attachments[i] != null)
                attachments[i].enabled =
                    distance
                    < (
                        i == 0 ? 65
                        : i == 1 ? 41
                        : 36
                    );
        if (dispatcher)
        {
            if (distance < 25)
                Dispatch(dt, gestureTime);
            return;
        }
        if (QuayHands(civic, slot, dt, distance))
            return;
        if (distance > 36 || prop == null || right.upper == null || left.upper == null)
        {
            HasHandContact = false;
            return;
        }
        clock += dt;
        work = Mathf.MoveTowards(
            work,
            seated ? 0
                : speed < .32f && !speaking ? 1
                : 0,
            dt * 1.8f
        );
        var f = root.forward;
        var u = root.up;
        var x = root.right;
        float height = Mathf.Clamp(Vector3.Dot(Eyes - root.position, u), 1.2f, 2.1f);
        Vector3 torso = root.position + u * (height * .68f);
        float beat = .5f + .5f * Mathf.Sin(clock * 2.45f + identity * .93f);
        bool carry = role == 2 || role == 4;
        Vector3 center =
            torso + f * (carry ? .27f : .18f) + x * (carry ? 0 : .16f) - u * (carry ? .01f : .18f);
        if (role == 5)
            center = Vector3.Lerp(
                center,
                Eyes + f * .112f + u * .012f,
                work * (.6f + .4f * Mathf.SmoothStep(0, 1, beat))
            );
        if (role == 0)
            center = Vector3.Lerp(center, Eyes - f * .012f - u * .054f + x * .11f, work * .81f);
        if (role == 1 || role == 4)
            center += u * work * .12f;
        if (role == 3)
            center += u * work * (.13f + beat * .037f) + f * work * .11f;
        prop.SetPositionAndRotation(
            center,
            root.rotation
                * Quaternion.Euler(
                    role == 0 ? -55
                        : role == 4 ? -17
                        : role == 3 ? beat * 20 - 10
                        : 0,
                    0,
                    role == 3 ? beat * 24 : 0
                )
        );
        Vector3 leftGrip =
            role == 2 ? center - x * .164f + u * .072f
            : role == 5 ? center - x * .078f
            : center - x * (role == 4 ? .094f : .046f);
        Vector3 rightGrip =
            role == 2 ? center + x * .164f + u * .072f
            : role == 5 ? center + x * .078f
            : role == 4 ? center + x * (.023f + beat * .062f) + u * .029f
            : role == 1 ? center + x * .031f + f * (.01f + beat * .036f) + u * .026f
            : role == 3 ? center - x * .064f
            : center;
        Vector3 direction = role == 5 ? f + u * .12f : f * .55f + u * .16f;
        if (carry || role == 5 || role == 1)
            leftHand.Hold(
                leftGrip,
                direction + x * .78f,
                role == 2 ? u - x * .70f : u,
                -x - u * .34f - f * .14f,
                false
            );
        rightHand.Hold(
            rightGrip,
            direction - x * .78f,
            role == 2 ? u + x * .70f : u,
            x - u * .45f - f * .2f,
            role == 1 || role == 4
        );
        HasHandContact =
            right.end != null && (right.end.position - rightGrip).sqrMagnitude < .11f * .11f;
        if (head != null && !seated && (role == 1 || role == 4) && work > .01f)
            head.rotation = Quaternion.AngleAxis(12f * work, x) * head.rotation;
    }

    public void Dispose()
    {
        serviceClothes?.Dispose();
        if (sleeve)
            Object.Destroy(sleeve);
        if (dispatcher)
            foreach (var renderer in attachments)
                if (renderer)
                    Object.Destroy(renderer.GetComponent<MeshFilter>().sharedMesh);
        if (--users != 0)
            return;
        foreach (var m in tailoring.Values)
            Object.Destroy(m);
        tailoring.Clear();
        foreach (var m in accessories)
            if (m != null)
                Object.Destroy(m);
        System.Array.Clear(accessories, 0, accessories.Length);
        foreach (var mesh in streetWear)
            if (mesh)
                Object.Destroy(mesh);
        System.Array.Clear(streetWear, 0, streetWear.Length);
        LanternCrop.Clear();
        if (coating != null)
            Object.Destroy(coating);
        coating = null;
    }
}
