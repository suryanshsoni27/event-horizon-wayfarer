using System;
using UnityEngine;
using Finish = RoverMesh.Finish;

// One object per visit. The hand targets and the visible handles share their model-space offset.
internal sealed class LanternCargo : IDisposable
{
    readonly Transform carrier;
    readonly Material coat;
    readonly Mesh model;
    readonly bool battery;
    DawnportWorkwear.ToolHand left,
        right;
    float age;
    public bool Offering { get; private set; }
    public bool Visible => carrier && carrier.gameObject.activeSelf;
    public float GripError { get; private set; }
    static readonly Finish Frame = new Finish(new Color32(32, 44, 48, 255), .68f, .41f),
        Chrome = new Finish(new Color32(185, 192, 182, 255), .83f, .64f),
        Copper = new Finish(new Color32(169, 82, 49, 255), .65f, .41f),
        Yellow = new Finish(new Color32(235, 157, 48, 255), .34f, .38f),
        Teal = new Finish(new Color32(31, 104, 113, 255), .4f, .36f),
        Ivory = new Finish(new Color32(243, 223, 184, 255), .2f, .33f),
        Indicator = new Finish(new Color32(98, 248, 175, 255), .18f, .60f, 1.45f);

    public LanternCargo(FirstLightQuay quay, bool publicBand)
    {
        battery = publicBand;
        var mesh = new RoverMesh();
        if (battery)
            PowerCell(mesh);
        else
            WireSpool(mesh);
        carrier = new GameObject(
            battery ? "Clinic / emergency cell" : "Ferry Nine / steel wire master"
        ).transform;
        carrier.SetParent(quay.Root, false);
        model = mesh.FinishMesh(carrier.name);
        coat = new Material(Resources.Load<Shader>("FirstLight/SaltglassInterior"));
        carrier.gameObject.AddComponent<MeshFilter>().sharedMesh = model;
        carrier.gameObject.AddComponent<MeshRenderer>().sharedMaterial = coat;
        Hide();
    }

    internal static void WireSpool(RoverMesh mesh)
    {
        Vector3 front = Vector3.forward;
        mesh.Bar(-front * .06f, front * .06f, .125f, Copper, 40);
        for (int i = 0; i < 14; i++)
        {
            var a = front * (-.054f + i * .008f);
            mesh.Bar(a, a + front * .003f, .127f, Chrome, 36);
        }
        foreach (int s in new[] { -1, 1 })
        {
            var face = s * front * .061f;
            mesh.Bar(face, face + s * front * .009f, .17f, Teal, 48);
            mesh.Lens(face, s * front, .17f, Teal, 48);
            mesh.Lens(face + s * front * .01f, s * front, .157f, Frame, 48);
            mesh.Lens(face + s * front * .011f, s * front, .132f, Copper, 48);
            mesh.Lens(face + s * front * .014f, s * front, .057f, Ivory, 32);
            mesh.Lens(face + s * front * .015f, s * front, .022f, Frame, 24);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                var r = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                mesh.Bar(
                    face + front * (s * .013f) + r * .048f,
                    face + front * (s * .013f) + r * .154f,
                    .012f,
                    Teal,
                    8
                );
                mesh.Lens(face + front * (s * .016f) + r * .145f, front * s, .005f, Chrome, 8);
            }
        }
    }

    internal static void PowerCell(RoverMesh mesh)
    {
        mesh.Box(Vector3.zero, new Vector3(.344f, .227f, .205f), Frame);
        for (int j = 0; j < 4; j++)
        {
            float x = -.125f + j * .0833f;
            mesh.Box(new Vector3(x, 0, 0), new Vector3(.071f, .193f, .221f), Yellow);
            mesh.Box(new Vector3(x, .022f, .111f), new Vector3(.045f, .035f, .003f), Ivory);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            mesh.Box(new Vector3(0, .103f * s, 0), new Vector3(.377f, .024f, .245f), Chrome);
            for (int z = -1; z <= 1; z += 2)
            {
                var a = new Vector3(.16f * s, .035f, .075f * z);
                var b = new Vector3(.221f * s, .045f, .075f * z);
                mesh.Bar(a, b, .013f, Chrome, 10);
                mesh.Box(
                    new Vector3(s * .168f, 0, z * .104f),
                    new Vector3(.035f, .23f, .035f),
                    Teal
                );
            }
            mesh.Bar(
                new Vector3(s * .221f, .045f, -.08f),
                new Vector3(s * .221f, .045f, .08f),
                .017f,
                Frame,
                14
            );
        }
        mesh.Box(new Vector3(0, .121f, 0), new Vector3(.196f, .021f, .09f), Frame);
        for (int j = 0; j < 5; j++)
            mesh.Box(
                new Vector3(-.066f + j * .033f, .134f, 0),
                new Vector3(.021f, .006f, .045f),
                Indicator
            );
    }

    public void Offer(Vector3 center, Vector3 facing, Vector3 up)
    {
        if (!Visible)
            carrier.gameObject.SetActive(true);
        Offering = true;
        carrier.SetPositionAndRotation(center, Quaternion.LookRotation(facing, up));
    }

    public void Collect() => age = 0;

    public void Hide()
    {
        if (Visible)
            carrier.gameObject.SetActive(false);
    }

    public void Carry(
        float dt,
        CharacterPerformance pose,
        Vector3 feet,
        Vector3 up,
        Vector3 forward,
        float speed
    )
    {
        if (!Visible)
            carrier.gameObject.SetActive(true);
        Offering = false;
        left ??= new DawnportWorkwear.ToolHand(pose.Art.Animator, true, pose.Arms[0]);
        right ??= new DawnportWorkwear.ToolHand(pose.Art.Animator, false, pose.Arms[1]);
        age += dt;
        var facing = Vector3.ProjectOnPlane(-pose.transform.forward, up).normalized;
        if (facing.sqrMagnitude < .1f)
            facing = forward;
        Vector3 across = Vector3.Cross(up, facing).normalized;
        float reach = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .52f));
        float bob = Mathf.Sin(pose.GaitPhase * Mathf.PI * 4) * .011f * Mathf.Clamp01(speed * .42f);
        Vector3 center =
            feet + up * (1.175f + bob - .032f * reach) + facing * (.385f + .133f * reach);
        carrier.SetPositionAndRotation(center, Quaternion.LookRotation(facing, up));
        float offset = battery ? .221f : .156f;
        var grip = center + up * (battery ? .045f : 0);
        var a = grip - across * offset;
        var b = grip + across * offset;
        left.Hold(a, facing * .85f + across * .25f, up - across * .67f, -across - up * .45f, false);
        right.Hold(b, facing * .85f - across * .25f, up + across * .67f, across - up * .45f, false);
        GripError = Mathf.Max(
            Vector3.Distance(a, pose.Arms[0].end.position),
            Vector3.Distance(b, pose.Arms[1].end.position)
        );
    }

    public void Dispose()
    {
        if (carrier)
            UnityEngine.Object.Destroy(carrier.gameObject);
        if (coat)
            UnityEngine.Object.Destroy(coat);
        if (model)
            UnityEngine.Object.Destroy(model);
    }
}
