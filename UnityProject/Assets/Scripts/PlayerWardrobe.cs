using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The serialized zero is deliberately the old expedition uniform.
internal enum FieldKit
{
    Astronaut,
    Street,
    Skyray,
}

// All the equipment uses the existing Humanoid. No extra animators or skin copies.
// Mounts have to be fitted before the playable graph leaves the neutral bind pose.
internal sealed class PlayerWardrobe : MonoBehaviour
{
    readonly List<GameObject>[] outfits = { new(), new(), new() };
    readonly List<Object> owned = new();
    readonly List<SkinnedMeshRenderer> bodies = new();
    readonly List<Material[]> uniforms = new();
    readonly Transform[] nozzles = new Transform[6],
        vanes = new Transform[2];
    readonly Transform[] plumes = new Transform[6];
    Material sea,
        street;
    internal SkyrayWake Wake { get; private set; }
    Renderer photo;
    SkinnedCharacterArt rig;
    public FieldKit Wearing { get; private set; }

    public int Parts(FieldKit kit) => outfits[(int)kit].Count;

    public bool Burning => plumes[0] && plumes[0].gameObject.activeInHierarchy;

    public static PlayerWardrobe Fit(SkinnedCharacterArt rig, Transform player)
    {
        var w = player.gameObject.AddComponent<PlayerWardrobe>();
        w.rig = rig;
        w.photo = player.Find("Runtime-only helmet photo")?.GetComponent<Renderer>();
        w.Build();
        w.Wear(FieldKit.Astronaut);
        return w;
    }

    void Build()
    {
        Material coating = null;
        foreach (var r in rig.Model.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!r.name.StartsWith("Tide Service ", System.StringComparison.Ordinal))
                continue;
            outfits[0].Add(r.gameObject);
            coating = r.sharedMaterial;
        }
        foreach (var body in rig.Model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mats = body.sharedMaterials;
            if (mats.Length != 3)
                continue;
            bodies.Add(body);
            uniforms.Add(mats);
        }
        sea = rig.Suit(new Color(0.064f, 0.11f, 0.15f), 0.38f, true);
        street = rig.Suit(new Color(0.185f, 0.216f, 0.25f), 0.02f, true);
        var lib = PerformanceLibrary.Current;
        var hair = Instantiate(lib.hairMale, rig.HeadSocket).transform;
        hair.name = "Quay / swept hair";
        hair.localPosition = new Vector3(0, -1.60f * 1.052f + 0.016f, 0.011f);
        hair.localRotation = Quaternion.identity;
        hair.localScale = new Vector3(1.075f, 1.052f, 1.072f);
        var strands = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        owned.Add(strands);
        strands.SetTexture("_BaseMap", lib.hairColor);
        strands.SetTexture("_BumpMap", lib.hairNormal);
        strands.EnableKeyword("_NORMALMAP");
        strands.SetColor("_BaseColor", new Color(0.22f, 0.145f, 0.088f));
        strands.SetFloat("_Smoothness", 0.35f);
        foreach (var r in hair.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterial = strands;
        foreach (var t in hair.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = gameObject.layer;
        outfits[1].Add(hair.gameObject);

        Transform Piece(FieldKit kit, Transform mount, string id, Mesh mesh)
        {
            var part = new GameObject(id);
            part.layer = gameObject.layer;
            part.transform.SetParent(mount, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = coating;
            owned.Add(mesh);
            outfits[(int)kit].Add(part);
            return part.transform;
        }
        var pattern = new PelagosSurveySuit.Tailor();
        Piece(FieldKit.Street, rig.ChestSocket, "Quay / storm jacket", pattern.Jacket());
        Piece(FieldKit.Skyray, rig.HeadSocket, "Skyray / horizon canopy", pattern.Canopy());
        Piece(FieldKit.Skyray, rig.ChestSocket, "Skyray / keel and fairings", pattern.Carapace());
        var pelvis = rig.Socket("Belt rail", HumanBodyBones.Hips);
        Piece(FieldKit.Street, pelvis, "Quay / cinch", pattern.Waist(false));
        Piece(FieldKit.Skyray, pelvis, "Skyray / pelvic guard", pattern.Waist(true));
        for (int i = 0; i < 2; i++)
        {
            bool left = i == 0;
            int s = left ? 1 : -1;
            var upper = rig.Socket(
                "Deltoid",
                left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm
            );
            var lower = rig.Socket(
                "Radius",
                left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm
            );
            var thigh = rig.Socket(
                "Cuisses",
                left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg
            );
            var shin = rig.Socket(
                "Greaves",
                left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg
            );
            var foot = rig.Socket(
                "Foot plate",
                left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot
            );
            foreach (var kit in new[] { FieldKit.Street, FieldKit.Skyray })
            {
                bool shell = kit == FieldKit.Skyray;
                Piece(kit, upper, "Shoulder", pattern.Sleeve(s, true, shell));
                Piece(kit, lower, "Cuff", pattern.Sleeve(s, false, shell));
                Piece(kit, thigh, "Thigh", pattern.Trousers(s, true, shell));
                Piece(kit, shin, "Calf", pattern.Trousers(s, false, shell));
                Piece(kit, foot, "Sole", pattern.Sole(shell));
            }
            var engine = Piece(
                FieldKit.Skyray,
                rig.ChestSocket,
                "Skyray / lift fan",
                pattern.Turbine()
            );
            engine.localPosition = new Vector3(s * 0.153f, 0.081f, 0.232f);
            engine.localRotation = Quaternion.Euler(0, 0, -s * 6);
            vanes[i] = Piece(
                FieldKit.Skyray,
                engine,
                "Skyray / retractable stabilizer",
                pattern.Vane(s)
            );
            vanes[i].localPosition = new Vector3(s * 0.046f, 0.013f, 0.066f);
            nozzles[i] = Anchor(engine, new Vector3(0, -0.306f, 0));
            nozzles[i + 2] = Anchor(foot, new Vector3(0, -0.073f, 0));
            nozzles[i + 4] = Anchor(lower, new Vector3(s * 0.212f, 0.048f, 0.014f));
        }
        Wake = new SkyrayWake(transform);
        var flame = new Material(Resources.Load<Shader>("SkyrayPlume"));
        var mesh = PlumeMesh();
        owned.Add(mesh);
        owned.Add(flame);
        for (int i = 0; i < plumes.Length; i++)
        {
            var plume = new GameObject("Vector exhaust");
            plume.layer = gameObject.layer;
            plume.transform.SetParent(transform, false);
            plume.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = plume.AddComponent<MeshRenderer>();
            r.sharedMaterial = flame;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            plumes[i] = plume.transform;
            plume.SetActive(false);
        }
    }

    Transform Anchor(Transform socket, Vector3 offset)
    {
        var anchor = new GameObject("Thrust centre").transform;
        anchor.SetParent(socket, false);
        anchor.localPosition = offset;
        return anchor;
    }

    public void Wear(FieldKit kit)
    {
        StopJets();
        Wearing = kit;
        for (int i = 0; i < outfits.Length; i++)
            foreach (var part in outfits[i])
                part.SetActive(i == (int)kit);
        for (int i = 0; i < bodies.Count; i++)
        {
            var m = uniforms[i];
            bodies[i].sharedMaterials =
                kit == FieldKit.Astronaut
                    ? m
                    : new[] { kit == FieldKit.Street ? street : sea, m[1], m[2] };
        }
        if (photo)
            photo.forceRenderingOff = kit != FieldKit.Astronaut;
    }

    public void StopJets()
    {
        Wake?.Clear();
        foreach (var plume in plumes)
            if (plume)
                plume.gameObject.SetActive(false);
        foreach (var vane in vanes)
            if (vane)
                vane.localRotation = Quaternion.identity;
    }

    public void Fire(
        Vector3 axis,
        Vector3 cross,
        float speed,
        float power,
        float t,
        Vector3 eye,
        bool motion
    )
    {
        if (Wearing != FieldKit.Skyray)
            return;
        Wake.Trace(nozzles, vanes, motion ? speed : 0, eye);
        for (int i = 0; i < plumes.Length; i++)
        {
            int side = i % 2 == 0 ? 1 : -1;
            if (i < 2)
                vanes[i].localRotation = Quaternion.Euler(0, 0, side * (18 + 36 * speed));
            float jitter = 1 + 0.044f * Mathf.Sin(45 * t + 1.71f * i);
            float radius =
                i < 2 ? 0.046f
                : i < 4 ? 0.039f
                : 0.026f;
            float length =
                (
                    i < 2 ? 0.72f
                    : i < 4 ? 0.69f
                    : 0.40f
                )
                * jitter
                * power;
            var jet = plumes[i];
            if (!jet.gameObject.activeSelf)
                jet.gameObject.SetActive(true);
            var dir = -axis - cross * side * (i < 4 ? 0.055f : 0.18f);
            jet.SetPositionAndRotation(
                nozzles[i].position,
                Quaternion.LookRotation(dir, Vector3.Cross(dir, cross))
            );
            jet.localScale = new Vector3(radius, radius, length);
        }
    }

    // Two axial sheets with a soft radial mask. Silhouettes stay thin at speed.
    static Mesh PlumeMesh()
    {
        var m = new Mesh { name = "Skyray / axial plasma" };
        var p = new Vector3[8];
        var uv = new Vector2[8];
        for (int i = 0; i < 8; i++)
        {
            var edge = i < 4 ? Vector3.right : Vector3.up;
            float t = (i % 4) / 2;
            p[i] = edge * ((i % 2 == 0 ? -1 : 1) * 2.4f) + Vector3.forward * t;
            uv[i] = new Vector2(i % 2, t);
        }
        m.vertices = p;
        m.uv = uv;
        m.triangles = new[] { 0, 1, 2, 2, 1, 3, 4, 5, 6, 6, 5, 7 };
        return m;
    }

    void OnDestroy()
    {
        Wake?.Dispose();
        foreach (var asset in owned)
            if (asset)
                Destroy(asset);
    }
}
