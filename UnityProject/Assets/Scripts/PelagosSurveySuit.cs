using System;
using UnityEngine;
using UnityEngine.Rendering;

// Bone-local tooling for the pressure garments worn by the four expedition crew.
// All four share the same shell meshes, material, woven patch and lighting response.
internal sealed partial class PelagosSurveySuit : MonoBehaviour
{
    enum Part
    {
        Helmet,
        Pack,
        Belt,
        ShoulderL,
        ShoulderR,
        WristL,
        WristR,
        ThighL,
        ThighR,
        Shin,
        Boot,
    }

    static readonly Mesh[] shells = new Mesh[Enum.GetValues(typeof(Part)).Length];
    static Material finish;
    static int users;
    bool fitted;
    static readonly RoverMesh.Finish Canvas = Coat(62, 82, 86, .02f, .43f, 3),
        Rubber = Coat(32, 40, 42, .04f, .40f),
        Chalk = Coat(198, 202, 190, .28f, .53f),
        Mist = Coat(153, 169, 163, .32f, .55f),
        Graphite = Coat(60, 69, 68, .64f, .48f),
        Alloy = Coat(147, 155, 146, .81f, .66f),
        Enamel = Coat(179, 81, 42, .24f, .53f),
        Webbing = Coat(152, 111, 64, .02f, .46f, 3),
        Glazing = Coat(25, 52, 56, .69f, .92f, 2),
        Badge = Coat(255, 255, 255, .02f, .36f, 1),
        Instrument = new RoverMesh.Finish(new Color32(131, 222, 195, 255), .18f, .76f, .66f);

    static RoverMesh.Finish Coat(
        byte r,
        byte g,
        byte b,
        float metal,
        float gloss,
        float kind = 0
    ) => new RoverMesh.Finish(new Color32(r, g, b, 255), metal, gloss, 0, kind);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Cross section: elevation, half width, half depth, centre fore/aft.
    static Vector4 R(float y, float w, float d, float z = 0) => new Vector4(y, w, d, z);

    static float Round(float x, float exponent) =>
        Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), exponent);

    public static void Attach(
        SkinnedCharacterArt rig,
        Func<string, HumanBodyBones, Transform> socket
    )
    {
        var owner = rig.gameObject.AddComponent<PelagosSurveySuit>();
        owner.fitted = true;
        users++;
        if (!finish)
        {
            finish = new Material(Resources.Load<Shader>("FirstLight/SurveySuit"));
            finish.name = "Pelagos tide service / ceramic, woven Kevlar and smoked laminate";
            finish.SetTexture("_Patch", Resources.Load<Texture2D>("FirstLight/TideServiceBadge"));
            finish.SetTexture("_Weave", Resources.Load<Texture2D>("Surfaces/suit_normal"));
        }
        void Fit(Part which, Transform mount)
        {
            if (!mount)
                return;
            int id = (int)which;
            if (!shells[id])
                shells[id] = Forge(which);
            var piece = new GameObject("Tide Service " + which);
            piece.transform.SetParent(mount, false);
            piece.layer = rig.gameObject.layer;
            piece.AddComponent<MeshFilter>().sharedMesh = shells[id];
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }
        Fit(Part.Helmet, rig.HeadSocket);
        Fit(Part.Pack, rig.ChestSocket);
        Fit(Part.Belt, socket("Tool belt", HumanBodyBones.Hips));
        for (int i = 0; i < 2; i++)
        {
            bool left = i == 0;
            Fit(
                left ? Part.ShoulderL : Part.ShoulderR,
                socket(
                    "Pressure sleeve",
                    left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm
                )
            );
            Fit(
                left ? Part.WristL : Part.WristR,
                socket(
                    "Wrist seal",
                    left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm
                )
            );
            Fit(
                left ? Part.ThighL : Part.ThighR,
                socket(
                    "Thigh gaiter",
                    left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg
                )
            );
            Fit(
                Part.Shin,
                socket(
                    "Boot gaiter",
                    left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg
                )
            );
            Fit(
                Part.Boot,
                socket("Magnetic sole", left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot)
            );
        }
    }

    static Mesh Forge(Part part)
    {
        var mesh = new RoverMesh();
        switch (part)
        {
            case Part.Helmet:
                Helmet(mesh);
                break;
            case Part.Pack:
                Torso(mesh);
                break;
            case Part.Belt:
                Belt(mesh);
                break;
            case Part.Boot:
                Boot(mesh);
                break;
            case Part.Shin:
                Shin(mesh);
                break;
            case Part.ThighL:
            case Part.ThighR:
                Thigh(mesh, part == Part.ThighL ? 1 : -1);
                break;
            case Part.ShoulderL:
            case Part.ShoulderR:
                Arm(mesh, part == Part.ShoulderL ? 1 : -1, true);
                break;
            case Part.WristL:
            case Part.WristR:
                Arm(mesh, part == Part.WristL ? 1 : -1, false);
                break;
        }
        return mesh.FinishMesh("Tide Service / " + part);
    }

    static Vector3 Section(
        Vector4[] profile,
        float fraction,
        float angle,
        float exponent,
        float offset
    )
    {
        float sample = Mathf.Clamp01(fraction) * (profile.Length - 1);
        int i = Mathf.Min((int)sample, profile.Length - 2);
        Vector4 s = Vector4.LerpUnclamped(profile[i], profile[i + 1], sample - i);
        float a = angle * Mathf.Deg2Rad;
        return V(
            Round(Mathf.Sin(a), exponent) * (s.y + offset),
            s.x,
            s.w - Round(Mathf.Cos(a), exponent) * (s.z + offset)
        );
    }

    static void Loft(
        RoverMesh m,
        Vector4[] profile,
        RoverMesh.Finish coating,
        float power = .78f,
        float from = -180,
        float to = 180,
        float offset = 0,
        float low = 0,
        float high = 1
    )
    {
        int columns = Mathf.Max(3, Mathf.CeilToInt((to - from) / 7.5f));
        m.Surface(
            columns,
            profile.Length - 1,
            (u, v) =>
                Section(profile, Mathf.Lerp(low, high, v), Mathf.Lerp(from, to, u), power, offset),
            coating,
            true,
            to - from >= 359.9f
        );
    }

    // A bent, corrugated pressure line. The frame follows the curve so it cannot
    // corkscrew as the tube turns from the neck ring into the pack valve.
    static void Hose(
        RoverMesh m,
        Vector3 start,
        Vector3 control,
        Vector3 end,
        float radius,
        RoverMesh.Finish coating,
        int ribs
    )
    {
        m.Surface(
            10,
            ribs * 3,
            (u, t) =>
            {
                Vector3 a = Vector3.Lerp(start, control, t),
                    b = Vector3.Lerp(control, end, t);
                Vector3 axis = (b - a).normalized;
                Vector3 right = Vector3.Cross(Vector3.right, axis).normalized;
                Vector3 up = Vector3.Cross(axis, right);
                float theta = 2 * Mathf.PI * u;
                float r = radius * (.92f + .08f * Mathf.Cos(t * ribs * 2 * Mathf.PI));
                return Vector3.Lerp(a, b, t)
                    + r * (right * Mathf.Cos(theta) + up * Mathf.Sin(theta));
            },
            coating,
            false,
            true
        );
    }

    void OnDestroy()
    {
        if (!fitted || --users > 0)
            return;
        foreach (var mesh in shells)
            if (mesh)
                Destroy(mesh);
        Array.Clear(shells, 0, shells.Length);
        if (finish)
            Destroy(finish);
        finish = null;
    }
}
