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

    internal const float RailWidth = .221f,
        SendGrip = .246f,
        ReceiveGrip = .218f;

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
            // A braced rescue rail gives two operators independent grip zones. The black
            // centre pad is also the one-person carry point after the transfer.
            Vector3 axis = new Vector3(s * RailWidth, .045f, 0);
            Vector3 along = Vector3.forward;
            mesh.Bar(axis - along * .302f, axis + along * .302f, .013f, Chrome, 16);
            mesh.Bar(axis - along * .093f, axis + along * .093f, .019f, Frame, 16);
            for (int end = -1; end <= 1; end += 2)
            {
                Vector3 run = along * end;
                var shoe = new Vector3(.161f * s, 0, .104f * end);
                var corner = axis + run * .307f;
                mesh.Box(shoe, new Vector3(.042f, .227f, .033f), Teal);
                mesh.Bar(shoe + Vector3.up * .089f, corner, .013f, Chrome, 10);
                mesh.Bar(shoe - Vector3.up * .084f, corner, .013f, Copper, 10);
                mesh.Bar(axis + run * .139f, axis + run * .283f, .019f, Frame, 14);
                mesh.Bar(axis + run * .283f, axis + run * .303f, .022f, Yellow, 14);
                mesh.Bar(axis + run * .119f, axis + run * .137f, .019f, Yellow, 14);
                for (int notch = 0; notch < 7; notch++)
                {
                    var groove = axis + run * (.149f + .0194f * notch);
                    mesh.Bar(groove, groove + run * .0029f, .0194f, Teal, 12);
                }
                var cornerplate = new Vector3(.146f * s, -.091f, end * .115f);
                mesh.Bar(cornerplate, cornerplate + run * .010f, .016f, Chrome, 6);
                mesh.Lens(cornerplate + run * .010f, run, .009f, Frame, 6);
            }
            for (int vent = 0; vent < 6; vent++)
                mesh.Box(
                    new Vector3(s * .173f, -.067f + vent * .020f, .008f),
                    new Vector3(.005f, .009f, .126f),
                    Chrome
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

    float DeckHeight(Vector3 feet)
    {
        if (!battery)
            return 1.175f;
        // Keep the underside above the counter until both rails clear its lip.
        var p = carrier.parent.InverseTransformPoint(feet);
        float close = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-40.20f, -39.7f, p.z));
        return 1.175f + (Mathf.Abs(p.x + 1.5f) < 4.22f ? .145f * close : 0);
    }

    public void Offer(Vector3 center, Vector3 facing, Vector3 up)
    {
        if (!Visible)
            carrier.gameObject.SetActive(true);
        Offering = true;
        carrier.SetPositionAndRotation(center, Quaternion.LookRotation(facing, up));
    }

    public bool Exchanging { get; private set; }
    public bool JointGrip { get; private set; }
    public float PalmGap { get; private set; }
    public Vector3 HandleOffset { get; private set; }
    public Vector3 ReachOffset { get; private set; }

    public void Collect()
    {
        age = 0;
        Exchanging = battery;
    }

    // The audio clock drives intent, contact, release, and load. The carrier stays the
    // same transform. The two people take opposite ends of each of its two handles.
    public void Receive(
        float t,
        Vector3 offered,
        Vector3 normal,
        Vector3 up,
        Vector3 feet,
        CharacterPerformance pose
    )
    {
        float reach = FirstLightCivic.Rise(t, 1.56f, 2.55f);
        float curl = FirstLightCivic.Rise(t, 2.29f, 2.69f);
        float take = FirstLightCivic.Rise(t, 3.08f, 3.85f);
        float lift = Mathf.Sin(take * Mathf.PI);
        Vector3 center =
            Vector3.Lerp(offered, feet + up * DeckHeight(feet) - normal * .385f, take)
            + up * (.067f * lift);
        Offer(center, normal, up);
        Offering = t < 3.08f;
        JointGrip = t >= 2.69f && Offering;
        age = .52f * take;
        if (reach <= 0)
            return;
        left ??= new DawnportWorkwear.ToolHand(pose.Art.Animator, true, pose.Arms[0]);
        right ??= new DawnportWorkwear.ToolHand(pose.Art.Animator, false, pose.Arms[1]);
        var spine = pose.Art.Animator.GetBoneTransform(HumanBodyBones.Spine);
        var head = pose.Art.Animator.GetBoneTransform(HumanBodyBones.Head);
        var side = Vector3.Cross(up, -normal).normalized;
        if (spine)
            spine.rotation = Quaternion.AngleAxis(reach * (1 - take) * 17, side) * spine.rotation;
        if (head)
            head.rotation = Quaternion.AngleAxis(-reach * (1 - take) * 14, side) * head.rotation;
        // Roll weight through the hips without dragging the boots. Shoulder and elbow
        // lengths remain those of the imported rig. Replant each ankle after the lean.
        var hips = pose.Art.Animator.GetBoneTransform(HumanBodyBones.Hips);
        float load = reach * (1 - take);
        if (hips && load > .001f)
        {
            Vector3 leftBoot = pose.Legs[0].end.position,
                rightBoot = pose.Legs[1].end.position;
            hips.position -= (normal * .109f + up * .036f) * load;
            CharacterPerformance.Solve(pose.Legs[0], leftBoot, -normal - side * .1f);
            CharacterPerformance.Solve(pose.Legs[1], rightBoot, -normal + side * .1f);
        }
        GripError = PalmGap = 0;
        for (int i = 0; i < 2; i++)
        {
            Vector3 outboard = i == 0 ? -side : side;
            Vector3 handle =
                center + outboard * RailWidth + up * .045f + normal * ((1 - take) * ReceiveGrip);
            var wrist = pose.Arms[i].end;
            var target =
                Vector3.Lerp(wrist.position, handle, reach)
                + up * (Mathf.Sin(reach * Mathf.PI) * .09f);
            (i == 0 ? left : right).Hold(
                target,
                -normal - outboard * .19f,
                up + outboard * .64f,
                outboard - up * .54f + normal * .15f,
                false,
                curl
            );
            GripError = Mathf.Max(GripError, Vector3.Distance(handle, wrist.position));
            var palm = (i == 0 ? left : right).GripPoint;
            var error = Vector3.Distance(handle, palm);
            if (error > PalmGap)
            {
                PalmGap = error;
                HandleOffset = carrier.InverseTransformDirection(handle - palm);
                ReachOffset = carrier.InverseTransformDirection(
                    handle - pose.Arms[i].upper.position
                );
            }
        }
    }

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
        Exchanging = false;
        JointGrip = false;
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
            feet + up * (DeckHeight(feet) + bob - .032f * reach) + facing * (.385f + .133f * reach);
        // The faceplate still points away from the receiver after the handover.
        carrier.SetPositionAndRotation(
            center,
            Quaternion.LookRotation(battery ? -facing : facing, up)
        );
        float offset = battery ? RailWidth : .156f;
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
