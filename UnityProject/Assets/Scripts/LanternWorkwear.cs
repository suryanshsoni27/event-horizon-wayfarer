using UnityEngine;
using UnityEngine.Rendering;
using Finish = RoverMesh.Finish;

internal enum LanternDuty
{
    None,
    Dispatcher,
    Porter,
    Inspector,
    Photographer,
    Caller,
    Shopper,
    Commuter,
    Performer,
    Passenger,
}

internal sealed partial class DawnportWorkwear
{
    static readonly Mesh[] streetWear = new Mesh[5];
    static readonly Finish leather = F(0.39f, 0.19f, 0.089f),
        honey = F(0.79f, 0.40f, 0.117f),
        copper = F(0.91f, 0.51f, 0.23f, 0.66f),
        charcoal = F(0.061f, 0.076f, 0.093f),
        petrol = F(0.076f, 0.237f, 0.256f),
        snow = F(0.92f, 0.867f, 0.679f);
    bool dispatcher;
    Transform exchangeSpine;
    public float ClerkGap { get; private set; }
    float dispatchBlend;
    float offerTime = -1;
    int offerFrame = -10;
    Mesh sleeve;

    bool DressLantern(LanternDuty duty, Transform chest, Vector3 eyes)
    {
        if (duty == LanternDuty.Dispatcher)
        {
            dispatcher = true;
            // Neck and cornea move independently when Oran reaches over the desk.
            // Anchor the rolled lining to the neck in the garment's metric bind space.
            var rig = chest.GetComponentInParent<Animator>();
            var neck = rig.GetBoneTransform(HumanBodyBones.Neck);
            var seam = rig.transform.TransformPoint(new Vector3(0, 1.55f, 0.012f));
            attachments[0] = FitKit(DispatchCollar(), neck ? neck : chest, seam);
            attachments[1] = FitKit(Receiver(), head, eyes);
            var cuffs = new RoverMesh();
            cuffs.Turned(
                Vector3.zero,
                new[]
                {
                    new Vector2(0.022f, -0.020f),
                    new Vector2(0.049f, -0.019f),
                    new Vector2(0.056f, -0.008f),
                    new Vector2(0.058f, 0.049f),
                    new Vector2(0.054f, 0.058f),
                    new Vector2(0.038f, 0.058f),
                },
                24,
                petrol
            );
            cuffs.Turned(
                Vector3.zero,
                new[] { new Vector2(0.057f, 0.004f), new Vector2(0.057f, 0.014f) },
                24,
                honey
            );
            sleeve = cuffs.FinishMesh("Oran / copper striped gauntlet cuffs");
            foreach (var arm in new[] { left, right })
            {
                var renderer = FitKit(sleeve, arm.lower, arm.end.position);
                var axis = (arm.lower.position - arm.end.position).normalized;
                renderer.transform.rotation = Quaternion.FromToRotation(Vector3.up, axis);
            }
            return true;
        }
        if (
            duty == LanternDuty.None
            || duty == LanternDuty.Porter
            || duty == LanternDuty.Inspector
            || duty == LanternDuty.Photographer
            || duty == LanternDuty.Caller
        )
            return false;

        // Personal luggage follows the chest. The plain knit stays clear of the elbow arc.
        if (duty == LanternDuty.Shopper || duty == LanternDuty.Commuter)
        {
            int style = (identity / 3) % 3;
            if (!streetWear[style])
                streetWear[style] = TravelBag(style);
            attachments[0] = FitKit(streetWear[style], chest, root.position);
            if (identity == 74 || identity == 68)
            {
                if (!streetWear[3])
                    streetWear[3] = KnottedWrap();
                attachments[1] = FitKit(streetWear[3], head, eyes);
            }
        }
        return true;
    }

    MeshRenderer FitKit(Mesh mesh, Transform bone, Vector3 origin)
    {
        var kit = new GameObject(mesh.name);
        kit.transform.SetParent(root, false);
        kit.transform.position = origin;
        kit.transform.localScale = bone.GetComponentInParent<Animator>().transform.localScale;
        kit.transform.SetParent(bone, true);
        kit.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = kit.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = coating;
        renderer.shadowCastingMode = dispatcher ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return renderer;
    }

    static Vector3 Point(float x, float y, float z) => new Vector3(x, y, z);

    static Mesh TravelBag(int style)
    {
        var pack = new RoverMesh();
        var tone =
            style == 0 ? leather
            : style == 1 ? petrol
            : Amber;
        var strap = style == 0 ? Canvas : Ink;
        float height = style == 1 ? 1.194f : 1.267f;
        var c = Point(0, height, -0.199f);
        // The body is an oval canvas roll with a stitched flap, leather bottom and two clasps.
        pack.Oval(c, Point(0.348f, 0.40f, 0.19f), tone);
        pack.Oval(c + Point(0, 0.059f, -0.063f), Point(0.336f, 0.226f, 0.124f), strap);
        for (int i = -1; i <= 1; i += 2)
        {
            Vector3 end = c + Point(0.091f * i, -0.076f, -0.295f - c.z);
            pack.Bar(c + Point(0.096f * i, 0.116f, -0.099f), end, 0.012f, strap, 6);
            pack.Box(end, Point(0.046f, 0.036f, 0.013f), Brass);
            // The long webbing is part of the skinned jacket. A narrow leather
            // handle only bridges the space between the bag and the wearer's back.
            pack.Bar(
                c + Point(0.079f * i, 0.108f, 0.026f),
                Point(0.111f * i, 1.408f, -0.102f),
                0.011f,
                strap,
                8
            );
        }
        if (style == 1)
        {
            pack.Bar(
                c + Point(-0.22f, 0.171f, -0.037f),
                c + Point(0.22f, 0.171f, -0.037f),
                0.065f,
                Paper,
                12
            );
            for (int i = -1; i <= 1; i += 2)
                pack.Bar(
                    c + Point(0.095f * i, 0.171f, -0.037f),
                    c + Point(0.122f * i, 0.171f, -0.037f),
                    0.067f,
                    leather,
                    12
                );
        }
        return pack.FinishMesh("Lantern Steps / canvas commuter bag " + style);
    }

    // A woven wrap with a raised selvedge. Its top edge follows the hairline and the
    // fabric falls towards the ear where the two knotted tails meet.
    static Mesh KnottedWrap()
    {
        var mesh = new RoverMesh();
        const int pieces = 42;
        var umber = F(0.55f, 0.186f, 0.056f);
        var amber = F(0.98f, 0.65f, 0.19f);
        var widths = new[] { 0f, 0.003f, 0.006f, 0.017f, 0.020f, 0.029f, 0.033f, 0.036f };
        var fabric = new[] { umber, amber, honey, umber, honey, amber, umber };
        Vector3 Edge(float a, float w)
        {
            float bulge = Mathf.Sin(w * 175) * 0.0013f;
            return Point(
                (0.107f + bulge) * Mathf.Sin(a),
                0.033f + 0.014f * Mathf.Cos(a) + 0.006f * Mathf.Sin(a) + w,
                -0.080f + (0.108f + bulge) * Mathf.Cos(a)
            );
        }
        for (int i = 0; i < pieces; i++)
        {
            float a = 2 * Mathf.PI * i / pieces,
                b = 2 * Mathf.PI * (i + 1) / pieces;
            Vector3 normal = Point(Mathf.Sin((a + b) * 0.5f), 0, Mathf.Cos((a + b) * 0.5f));
            for (int j = 0; j < fabric.Length; j++)
                mesh.Face(
                    Edge(a, widths[j]),
                    Edge(b, widths[j]),
                    Edge(b, widths[j + 1]),
                    Edge(a, widths[j + 1]),
                    normal,
                    fabric[j]
                );
        }
        var knot = Edge(-1.42f, 0.016f);
        mesh.Oval(knot, Point(0.039f, 0.041f, 0.044f), umber);
        mesh.Oval(knot + Point(-0.005f, 0.012f, -0.026f), Point(0.036f, 0.032f, 0.051f), honey);
        mesh.Lens(knot + Vector3.left * 0.019f, Vector3.left, 0.008f, Brass, 12);
        return mesh.FinishMesh("Lantern Steps / knotted saffron wrap");
    }

    MeshRenderer FitReadingFrames(Vector3 eyes)
    {
        if (!streetWear[4])
        {
            var wire = new RoverMesh();
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Rim(float a) =>
                    Point(
                        side * (0.034f + 0.027f * Mathf.Cos(a)),
                        0.019f * Mathf.Sin(a),
                        0.012f - 0.0045f * Mathf.Cos(a)
                    );
                for (int i = 0; i < 22; i++)
                    wire.Bar(
                        Rim(2 * Mathf.PI * i / 22),
                        Rim(2 * Mathf.PI * (i + 1) / 22),
                        0.0019f,
                        Brass,
                        5
                    );
                wire.Bar(Rim(0), Point(0.084f * side, 0, -0.019f), 0.0024f, Brass);
                wire.Bar(
                    Point(0.084f * side, 0, -0.019f),
                    Point(0.092f * side, 0, -0.091f),
                    0.0037f,
                    leather
                );
            }
            wire.Bar(Point(-0.010f, 0.006f, 0.016f), Point(0.010f, 0.006f, 0.016f), 0.0023f, Brass);
            streetWear[4] = wire.FinishMesh("Quay porters / reading spectacles");
        }
        return FitKit(streetWear[4], head, eyes);
    }

    static Mesh Receiver()
    {
        var radio = new RoverMesh();
        var side = Vector3.right;
        var speaker = Point(0.102f, -0.018f, -0.076f);
        // A single copper earpiece and a sprung behind-the-ear cable leave the face clear.
        radio.Bar(speaker - side * 0.021f, speaker + side * 0.005f, 0.047f, charcoal, 20);
        radio.Bar(speaker + side * 0.004f, speaker + side * 0.012f, 0.041f, copper, 24);
        radio.Bar(speaker + side * 0.012f, speaker + side * 0.015f, 0.033f, leather, 24);
        radio.Lens(speaker + side * 0.0155f, side, 0.027f, petrol, 24);
        for (int i = 0; i < 7; i++)
        {
            float y = (i - 3) * 0.005f;
            radio.Bar(
                speaker + Point(0.016f, y, -0.018f),
                speaker + Point(0.016f, y, 0.018f),
                0.0012f,
                Brass,
                5
            );
        }
        radio.Lens(speaker + Point(0.017f, 0.025f, 0), side, 0.003f, Light, 9);
        Vector3 arc = speaker + Point(0.003f, -0.020f, 0.026f);
        for (int i = 1; i <= 10; i++)
        {
            float t = i / 10f;
            var next =
                speaker + Point(0.003f - 0.060f * t * t, -0.020f - 0.063f * t, 0.026f + 0.103f * t);
            radio.Bar(arc, next, 0.0036f, copper, 7);
            arc = next;
        }
        radio.Oval(arc, Point(0.029f, 0.014f, 0.015f), charcoal);
        for (int s = -1; s <= 1; s += 2)
        {
            var end = Point(0.086f * s, 0.022f, -0.073f);
            var last = end;
            for (int i = 1; i <= 7; i++)
            {
                float a = i * Mathf.PI / 14;
                var next = Point(
                    (0.094f + 0.012f * Mathf.Sin(a)) * s * Mathf.Cos(a),
                    0.023f + 0.100f * Mathf.Sin(a),
                    -0.071f + 0.008f * Mathf.Sin(a)
                );
                radio.Bar(last, next, 0.0055f, charcoal, 7);
                last = next;
            }
        }
        return radio.FinishMesh("Oran Vale / copper exchange receiver");
    }

    static Mesh DispatchCollar()
    {
        // Fold the canvas over the clavicle. The front eases down over the sternum,
        // then rolls tightly into a lined neck opening with a double copper welt.
        var collar = new RoverMesh();
        Vector3 Edge(float angle, float radius, float back, float y)
        {
            float x = Mathf.Sin(angle);
            float z = Mathf.Cos(angle);
            float front = Mathf.Max(0, z);
            float drape = front * front * (.023f + .014f * Mathf.Clamp01(-y / .062f));
            float crease = .0016f * Mathf.Sin(9 * angle + 23 * y) + .0009f * Mathf.Sin(17 * angle);
            return new Vector3(x * (radius + crease), y - drape, z * (back + crease));
        }
        void Fold(float a, float b, Vector3 start, Vector3 end, Finish finish, float up = 0)
        {
            Vector3 Join(float t, Vector3 p) => Edge(t, p.x, p.z, p.y);
            float mid = (a + b) * .5f;
            Vector3 n = new Vector3(Mathf.Sin(mid), up, Mathf.Cos(mid)).normalized;
            collar.Face(Join(a, start), Join(b, start), Join(b, end), Join(a, end), n, finish);
        }
        const int slices = 44;
        Vector3 hem = Point(.128f, -.067f, .123f);
        Vector3 pad = Point(.110f, -.042f, .107f);
        Vector3 lower = Point(.092f, -.020f, .095f);
        Vector3 inlay = Point(.088f, -.016f, .092f);
        Vector3 rolled = Point(.084f, -.006f, .089f);
        Vector3 seam = Point(.081f, -.002f, .086f);
        Vector3 inner = Point(.061f, .001f, .070f);
        Vector3 baseLine = Point(.053f, -.024f, .052f);
        for (int j = 0; j < slices; j++)
        {
            float a = j * 2 * Mathf.PI / slices,
                b = (j + 1) * 2 * Mathf.PI / slices;
            Fold(a, b, hem, pad, petrol, .8f);
            Fold(a, b, pad, lower, petrol, .66f);
            Fold(a, b, lower, inlay, copper, .65f);
            Fold(a, b, inlay, rolled, petrol, .43f);
            Fold(a, b, rolled, seam, honey, .53f);
            Fold(a, b, seam, inner, charcoal, 4);
            Fold(a, b, inner, baseLine, charcoal, 2);
        }
        return collar.FinishMesh("Oran Vale / brass trimmed collar");
    }

    // A single object changes hands. Its centre, both chrome handles and the palms
    // are evaluated against the same desk-relative trajectory and recorded line clock.
    Vector3 CellPath(float t)
    {
        float lift = FirstLightCivic.Rise(t, 0, 0.8f) * (1 - FirstLightCivic.Rise(t, 1.59f, 2.86f));
        float reach = FirstLightCivic.Rise(t, 1.27f, 2.57f);
        return root.position
            + root.up * (1.282f + lift * 0.103f)
            + root.forward * (0.514f + reach * 0.268f)
            - root.right * (0.035f * (1 - reach));
    }

    public Vector3 OfferCentre(float time)
    {
        offerTime = time;
        offerFrame = Time.frameCount;
        return CellPath(time);
    }

    void Dispatch(float dt, float t)
    {
        if (!left.upper || !right.upper)
            return;
        clock += dt;
        dispatchBlend = Mathf.MoveTowards(dispatchBlend, t >= 0 ? 1 : 0, dt * 3.25f);
        var f = root.forward;
        var x = root.right;
        var u = root.up;
        float accent = Mathf.SmoothStep(
            0,
            1,
            Mathf.Clamp01(1 - Mathf.Abs(Mathf.Repeat(t, 3.64f) - 1.12f) / 0.81f)
        );
        float point = accent * dispatchBlend;
        float breath = Mathf.Sin(clock * 2.15f) * 0.009f;
        float receiver =
            Mathf.SmoothStep(
                0,
                1,
                Mathf.Clamp01(1 - Mathf.Abs(Mathf.Repeat(clock, 10.31f) - 8.1f) / 1.43f)
            ) * (1 - dispatchBlend);
        var ear = Eyes + x * 0.115f - f * 0.08f;
        var resting = root.position + u * (1.157f + breath) + x * 0.19f + f * 0.50f;
        Vector3 working = Vector3.Lerp(resting, ear, receiver);
        var indicate = root.position + u * 1.376f + x * 0.16f + f * 0.46f;
        Vector3 r = Vector3.Lerp(working, indicate, point);
        Vector3 l =
            root.position + u * (1.161f + breath + 0.042f * dispatchBlend) - x * 0.21f + f * 0.491f;
        bool offered = Time.frameCount - offerFrame <= 1;
        float release = 1 - FirstLightCivic.Rise(t, 3.06f, 3.72f);
        float contact = offered || t > 3 && offerTime > 2.88f ? release : 0;
        if (exchangeSpine && contact > 0)
        {
            float lean = FirstLightCivic.Rise(offerTime, 1.18f, 2.55f) * contact;
            exchangeSpine.rotation = Quaternion.AngleAxis(lean * 22, x) * exchangeSpine.rotation;
            head.rotation = Quaternion.AngleAxis(-lean * 18, x) * head.rotation;
        }
        if (t < 0)
            offerTime = -1;
        if (contact > 0)
        {
            var grip = CellPath(offerTime) + u * 0.045f - f * LanternCargo.SendGrip;
            r = Vector3.Lerp(r, grip + x * LanternCargo.RailWidth, contact);
            l = Vector3.Lerp(l, grip - x * LanternCargo.RailWidth, contact);
        }
        var rightDirection = (f * 0.74f - x * 0.52f + u * (0.056f + receiver * 0.93f)).normalized;
        var rightBack = Vector3.Lerp(u + x * 0.16f, x - u * 0.57f, point);
        rightHand.Hold(
            r,
            Vector3.Slerp(rightDirection, f - x * 0.12f, contact),
            Vector3.Slerp(rightBack, u + x * 0.63f, contact),
            x * (1 - contact * .58f) - u * (0.74f + contact * .33f) - f * 0.22f,
            point > 0.18f && contact < 0.1f,
            0.13f + contact * 0.76f
        );
        leftHand.Hold(
            l,
            Vector3.Slerp(f * 0.87f + x * 0.39f, f + x * 0.12f, contact),
            u - x * (0.18f + contact * 0.47f),
            -x * (1 - contact * .58f) - u * (0.55f + contact * .52f) - f * 0.13f,
            false,
            0.16f + contact * 0.73f
        );
        HasHandContact = contact > 0.8f || receiver > 0.78f;
        work = 1;
        ClerkGap = Mathf.Max(
            Vector3.Distance(r, rightHand.GripPoint),
            Vector3.Distance(l, leftHand.GripPoint)
        );
    }
}
