using System.Collections.Generic;
using UnityEngine;

// A face stays on the same authored skin and skeleton from the street to the counter.
// The lids, cheeks, lips and brows are deformed in the model's bind space.
internal sealed class DawnportExpression : System.IDisposable
{
    static readonly Dictionary<Mesh, Mesh> gazeMeshes = new Dictionary<Mesh, Mesh>();
    static int users;
    readonly Transform root,
        head,
        chest,
        eyeLine;
    readonly SkinnedMeshRenderer eyes,
        face,
        brow;
    readonly Mesh myFace;
    readonly Material myComplexion,
        myIris,
        myCoat;
    readonly Vector3 headForward;
    readonly int identity,
        gazeStart,
        faceStart;
    readonly int replyLids = -1;
    readonly HarbourGroom groom;
    readonly bool steward,
        keeper;
    float gazeImpulse,
        sweep;
    Vector3 interlocutor;
    float speechLevel,
        speechTime = -1;
    float clock,
        yaw,
        pitch;

    public Vector3 Eyes => eyeLine.position;

    public DawnportExpression(
        Transform actor,
        Transform model,
        Animator animator,
        SkinnedMeshRenderer[] skins,
        int id,
        bool principal,
        bool dispatcher = false,
        bool resident = false
    )
    {
        users++;
        identity = id;
        steward = principal;
        keeper = dispatcher;
        root = actor;
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        headForward = head ? head.InverseTransformDirection(actor.forward) : Vector3.forward;
        foreach (var r in skins)
        {
            if (r.name.Contains("brow"))
                brow = r;
            else if (r.name.Contains("Eye"))
                eyes = r;
            else if (r.sharedMesh && r.sharedMesh.subMeshCount >= 3)
                face = r;
        }
        Vector3 midpoint = new Vector3(0, DawnportWorkwear.Female(id) ? 1.656f : 1.695f, -.062f);
        if (eyes != null)
        {
            var source = eyes.sharedMesh;
            var m = model.worldToLocalMatrix * eyes.localToWorldMatrix;
            var v = source.vertices;
            Vector3 a = Vector3.zero,
                b = Vector3.zero;
            int na = 0,
                nb = 0;
            foreach (var vertex in v)
            {
                Vector3 p = m.MultiplyPoint3x4(vertex);
                if (p.x < 0)
                {
                    a += p;
                    na++;
                }
                else
                {
                    b += p;
                    nb++;
                }
            }
            a /= Mathf.Max(1, na);
            b /= Mathf.Max(1, nb);
            midpoint = (a + b) * .5f;
            gazeStart = source.blendShapeCount;
            if (!gazeMeshes.TryGetValue(source, out var mesh))
            {
                mesh = Object.Instantiate(source);
                mesh.name = "Dawnport / binocular gaze";
                string[] names = { "Look left", "Look right", "Look up", "Look down" };
                // The imported eyes have a shared UV pole, but the eyelid opening
                // sits below that pole. Register each iris to its own aperture in
                // millimetres. This also puts glints on matching sides of both eyes.
                var optical = new Vector2[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    var point = m.MultiplyPoint3x4(v[i]);
                    var pole = point.x < 0 ? a : b;
                    Vector3 offset = point - pole;
                    float down = DawnportWorkwear.Female(id) ? .0028f : .00194f;
                    optical[i] =
                        new Vector2(offset.x - Mathf.Sign(pole.x) * .00135f, offset.y + down)
                        / .00643f;
                }
                mesh.uv = optical;
                var inverse = m.inverse;
                for (int shape = 0; shape < names.Length; shape++)
                {
                    var displacement = new Vector3[v.Length];
                    var rotation = Quaternion.AngleAxis(
                        shape % 2 == 0 ? -19 : 19,
                        shape < 2 ? Vector3.up : Vector3.left
                    );
                    for (int i = 0; i < v.Length; i++)
                    {
                        var p = m.MultiplyPoint3x4(v[i]);
                        var centre = p.x < 0 ? a : b;
                        displacement[i] = inverse.MultiplyVector(
                            rotation * (p - centre) - (p - centre)
                        );
                    }
                    mesh.AddBlendShapeFrame(names[shape], 100, displacement, null, null);
                }
                gazeMeshes.Add(source, mesh);
            }
            eyes.sharedMesh = mesh;
        }
        eyeLine = new GameObject("Eye contact / corneal plane").transform;
        eyeLine.position = model.TransformPoint(midpoint + Vector3.back * .015f);
        eyeLine.SetParent(head ? head : root, true);
        if (!face)
            return;

        // The imported brow/eyeliner is a thick, hard-edged silhouette that floats off
        // the forehead. Embedded shaded fibers follow the skin and its expression instead.
        if (brow)
            brow.enabled = false;
        var fabric = face.sharedMaterials;
        // Some locations reuse a body number with a different job, e.g. the
        // ship pilot and Senn. Only the actual named performers use their kit.
        bool featured = HarbourPortrait.Featured(id) && (principal || dispatcher || resident);
        bool standardSkin = !fabric[1].HasProperty("_EyePlane");
        if (featured || standardSkin)
        {
            // No principal shares a mutable pigmentation or maturity parameter
            // with the commuter pool when the district streams in or out.
            // Market trades, rally and ship crew supply ordinary Lit materials.
            // Bring their original albedo and normal along when using corneal UVs.
            if (standardSkin)
            {
                myComplexion = new Material(Resources.Load<Shader>("DawnportPeople"));
                myComplexion.SetTexture("_BaseMap", fabric[1].GetTexture("_BaseMap"));
                myComplexion.SetTexture("_BumpMap", fabric[1].GetTexture("_BumpMap"));
                myComplexion.SetColor("_BaseColor", fabric[1].GetColor("_BaseColor"));
            }
            else
                myComplexion = new Material(fabric[1]);
            fabric[1] = myComplexion;
            if (featured && id == 67)
            {
                // Daya's straps, zipper and buckles are real sewn geometry. Do not
                // paint the shared commuter's illustrative harness beneath them.
                myCoat = new Material(fabric[0]);
                myCoat.SetFloat("_Pack", 0);
                myCoat.SetFloat("_Mode", 1);
                myCoat.SetColor("_Accent", new Color(.354f, .412f, .436f));
                myCoat.SetColor("_BaseColor", new Color(.775f, .482f, .218f));
                fabric[0] = myCoat;
            }
            face.sharedMaterials = fabric;
            if (eyes)
            {
                myIris = new Material(myComplexion.shader);
                myIris.SetFloat("_Mode", -5);
                myIris.SetColor(
                    "_BaseColor",
                    !featured
                            ? Color.Lerp(
                                new Color(.246f, .153f, .101f),
                                new Color(.369f, .417f, .322f),
                                Mathf.Repeat(id * .3534f, 1)
                            )
                        : id == 67 ? new Color(.294f, .370f, .336f)
                        : id == 78 ? new Color(.332f, .218f, .140f)
                        : new Color(.458f, .292f, .143f)
                );
                eyes.sharedMaterial = myIris;
            }
        }
        HarbourPortrait.SetSkin(fabric[1], midpoint, DawnportWorkwear.Female(id), id);
        if (!featured)
        {
            if (resident || standardSkin && (id == 9 || id == 12))
            {
                var shared = face.sharedMesh;
                replyLids = shared.GetBlendShapeIndex("Lantern lids");
                if (replyLids < 0)
                {
                    replyLids = shared.blendShapeCount;
                    Sculpt(shared, face, model, midpoint, DawnportWorkwear.Female(id), true);
                    face.sharedMesh = null;
                    face.sharedMesh = shared;
                }
            }
            return;
        }
        if (head)
            groom = new HarbourGroom(model, head, midpoint, id);
        myFace = HarbourPortrait.Refine(face, model, midpoint, id);
        faceStart = myFace.blendShapeCount;
        Sculpt(myFace, face, model, midpoint, DawnportWorkwear.Female(id), false);
        face.sharedMesh = myFace;
    }

    static float Fall(float d, float radius) => Mathf.Exp(-(d * d) / (radius * radius));

    static void Sculpt(
        Mesh mesh,
        SkinnedMeshRenderer r,
        Transform model,
        Vector3 eye,
        bool female,
        bool resident
    )
    {
        var toModel = model.worldToLocalMatrix * r.localToWorldMatrix;
        var toMesh = toModel.inverse;
        var verts = mesh.vertices;
        string[] names = resident
            ? new[]
            {
                "Lantern lids",
                "Lantern reply",
                "Rounded lips",
                "Wide vowels",
                "Lip closure",
            }
            : new[]
            {
                "Upper and lower lids",
                "Questioning brow",
                "Speak",
                "Smile",
                "Rounded lips",
                "Wide vowels",
                "Lip closure",
                "Thinking / asymmetric brow",
            };
        var channels = new Vector3[names.Length][];
        for (int s = 0; s < names.Length; s++)
            channels[s] = new Vector3[verts.Length];
        float lips = female ? -.07158f : -.07658f;
        float eyeCentre = female ? 0.03455f : 0.03378f;
        // The upper and lower lip loops are barely 0.15 mm apart in the base
        // rig. Identify them on the internal mouth UV island, then carry the
        // distinction across the duplicated vertices of the outer face island.
        // A simple height threshold would stretch a shut mouth during speech.
        var oral = new Dictionary<Vector3Int, float>();
        var uv = mesh.uv;
        for (int i = 0; i < verts.Length; i++)
        {
            var tex = uv[i];
            if (tex.y < .27f || tex.y > .39f || tex.x < .095f || tex.x > .176f)
                continue;
            var q = toModel.MultiplyPoint3x4(verts[i]) - eye;
            if (Mathf.Abs(q.x) > .032f || Mathf.Abs(q.y - lips) > .015f || q.z > .005f)
                continue;
            float line = female ? .14517f - tex.x : tex.x - .12445f - .38f * (tex.y - .3107f);
            oral[Vector3Int.RoundToInt(q * 200000)] = Mathf.SmoothStep(
                0,
                1,
                Mathf.InverseLerp(-.00034f, .00034f, line)
            );
        }
        for (int i = 0; i < verts.Length; i++)
        {
            var q = toModel.MultiplyPoint3x4(verts[i]) - eye;
            float x = Mathf.Abs(q.x),
                y = q.y,
                z = q.z,
                sign = Mathf.Sign(q.x);
            if (x > .105f || y < -.138f || y > .085f || z > .048f)
                continue;
            float mask = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.035f, -.008f, z));
            void Push(int j, Vector3 d) => channels[j][i] = toMesh.MultiplyVector(d * mask);
            float lid = -.0023f + .0011f * Mathf.Clamp((x - eyeCentre) / .016f, -1, 1);
            float zone = Mathf.SmoothStep(
                0,
                1,
                Mathf.InverseLerp(.023f, .011f, Mathf.Abs(x - eyeCentre))
            );
            float weight =
                zone * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.020f, .0055f, Mathf.Abs(y - lid)));
            Push(0, new Vector3(0, (lid - y) * weight * 1.08f, -.0038f * weight));
            // Upper/lower loops meet a fraction of a millimetre apart in both head meshes.
            float vertical = y - lips;
            float round = Fall(vertical, .015f) * Fall(x, .032f);
            float jaw = Fall(vertical + .020f, .033f) * Fall(x, .038f);
            float low = Mathf.SmoothStep(
                0,
                1,
                Mathf.InverseLerp(.001f, -.002f, vertical + .004f * x / .034f)
            );
            if (
                x < .032f
                && Mathf.Abs(vertical) < .015f
                && oral.TryGetValue(Vector3Int.RoundToInt(q * 200000), out float interior)
            )
                low = interior;
            float corner = Fall(vertical, .015f) * Fall(x - .027f, .017f);
            float smile = Fall(y + .036f, .023f) * Fall(x - .048f, .024f);
            float lowerLip = Fall(vertical + .005f, .007f) * Fall(x, .022f);
            int open = resident ? 1 : 2;
            int roundIndex = resident ? 2 : 4;
            if (!resident && uv[i].x < -.8f)
            {
                // Upper incisors stay fixed to the upper jaw. The tongue follows the lower
                // jaw and rises for a spread vowel, hidden when the lips close.
                if (uv[i].x < -1.5f)
                {
                    Push(open, new Vector3(0, -.0042f, .0011f));
                    Push(roundIndex + 1, new Vector3(0, .0013f, -.0011f));
                }
                continue;
            }
            Push(
                open,
                new Vector3(
                    0,
                    -.0091f * jaw * low - .0019f * lowerLip + .0017f * (1 - low) * round,
                    .0024f * low * jaw - .0018f * lowerLip
                )
            );
            Push(
                roundIndex,
                new Vector3(-.0084f * sign * corner, -.0006f * low * round, -.0052f * round)
            );
            Push(
                roundIndex + 1,
                new Vector3(sign * .0054f * corner, .0012f * corner, .0017f * round)
            );
            Push(roundIndex + 2, new Vector3(0, (low - .47f) * .0021f * round, -.0028f * round));
            if (resident)
                continue;
            float brow = Fall(y - .020f, .019f) * Fall(x - .037f, .037f);
            Push(
                1,
                new Vector3(
                    -sign * .0012f * brow,
                    (.0042f + (q.x < 0 ? .0015f : 0)) * brow,
                    .0003f * brow
                )
            );
            Push(
                3,
                new Vector3(
                    .0031f * sign * corner,
                    .0041f * corner + .0028f * smile,
                    -.002f * smile
                )
            );
            float thought = Fall(y - .018f, .014f) * Fall(x - .019f, .018f);
            Push(
                7,
                new Vector3(
                    -sign * .0019f * thought,
                    (q.x > 0 ? -.0014f : .0028f) * thought,
                    -.001f * thought
                )
            );
        }
        for (int s = 0; s < names.Length; s++)
            mesh.AddBlendShapeFrame(names[s], 100, channels[s], null, null);
    }

    void Articulate(int index, float level, bool voiced)
    {
        Vector4 lips = voiced ? LanternDialogue.Mouth(steward, keeper) : Vector4.zero;
        float opening = level;
        if (lips.sqrMagnitude > .0001f)
            opening =
                Mathf.Clamp01(.58f * lips.x + .62f * level) * (1 - Mathf.Clamp01(lips.w * 1.47f));
        face.SetBlendShapeWeight(index, 100 * opening);
        int channels = index + (myFace ? 2 : 1);
        face.SetBlendShapeWeight(channels, 100 * lips.y);
        face.SetBlendShapeWeight(channels + 1, 100 * lips.z);
        face.SetBlendShapeWeight(channels + 2, 100 * lips.w);
    }

    static float Bell(float t, float center, float width) =>
        Mathf.SmoothStep(0, 1, Mathf.Clamp01(1 - Mathf.Abs(t - center) / width));

    public void Attend(Vector3 listener, float voice, float time)
    {
        interlocutor = listener;
        speechLevel = Mathf.Clamp01(voice);
        speechTime = time;
    }

    public void Pose(
        float dt,
        float distance,
        float speed,
        bool talking,
        FirstLightCivic civic,
        Vector3? attention = null
    )
    {
        clock += dt;
        if (distance > 24 || !head)
            return;
        float t = civic?.ExchangeTime ?? -1;
        bool exchange = t >= 0 && t < FirstLightCivic.ExchangeLength;
        float line = civic?.SennSpeakingTime ?? speechTime;
        bool voiced = line >= 0;
        bool called = voiced || civic != null && civic.SennListening;
        float strength = voiced ? Mathf.Clamp01(civic?.SennVoice ?? speechLevel) : 0;
        float work = civic == null ? 0 : civic.Serving;
        float emphasis = exchange ? Bell(t, .72f, .42f) + Bell(t, 2.95f, .37f) * .7f : 0;
        if (voiced)
        {
            // The initial intake of breath and the reply each have a different accent.
            float phrase = Mathf.Repeat(line, 3.69f);
            emphasis = Bell(phrase, .42f, .33f) * .64f + Bell(phrase, 2.04f, .51f) * .49f;
        }
        float examine = exchange
            ? FirstLightCivic.Rise(t, .93f, 1.27f) * (1 - FirstLightCivic.Rise(t, 2.30f, 2.74f))
            : 0;
        float slide = exchange
            ? FirstLightCivic.Rise(t, 2.85f, 3.4f) * (1 - FirstLightCivic.Rise(t, 3.92f, 4.42f))
            : 0;
        Vector3 up = root.up,
            right = root.right,
            front = root.forward;
        if (chest && (called || exchange))
        {
            float lean = 3.2f + examine * 6.0f + slide * 12f + (voiced ? 1.85f * emphasis : 0);
            chest.rotation =
                Quaternion.AngleAxis(lean, right)
                * Quaternion.AngleAxis(-3 + slide * 6, up)
                * Quaternion.AngleAxis(2.0f + 2.5f * examine, front)
                * chest.rotation;
        }
        Vector3 look = front + right * (.095f * Mathf.Sin(clock * .63f + identity * 1.39f));
        if (called || exchange)
        {
            Vector3 visitor = ((civic?.Listener ?? interlocutor) - Eyes).normalized;
            if (Vector3.Dot(visitor, front) > .18f)
                look = visitor;
            Vector3 detail = (front * .42f + right * .085f - up * .38f).normalized;
            look = Vector3.Slerp(look, detail, examine * .89f + slide * .36f);
        }
        else if (civic != null)
            look = front - up * (.19f + .31f * Mathf.Sin(work * Mathf.PI)) + right * .075f;
        else if (attention.HasValue)
        {
            // A listening partner watches the speaker, occasionally nodding or glancing
            // to one side. A seated listener turns only the head and upper body.
            float cycle = Mathf.Repeat(clock + identity * .535f, 5.12f);
            float nodBeat = Bell(cycle, 1.84f, .27f) + .53f * Bell(cycle, 2.32f, .21f);
            float glance = Bell(cycle, 4.3f, .57f);
            look =
                (attention.Value - Eyes).normalized + right * glance * .20f - up * nodBeat * .093f;
            if (chest)
            {
                float angle = Mathf.Clamp(
                    Vector3.SignedAngle(front, Vector3.ProjectOnPlane(look, up), up),
                    -24,
                    24
                );
                chest.rotation = Quaternion.AngleAxis(angle * .36f, up) * chest.rotation;
            }
        }
        else if (talking)
            look += up * Mathf.Sin(clock * 3.3f + identity) * .055f;
        if (keeper && civic == null)
        {
            // Oran looks over the counter instead of down the long axis of the building.
            Vector3 visitor = voiced ? (interlocutor - Eyes).normalized : front;
            look = Vector3.Slerp(front, visitor, .63f);
            if (voiced && line < 3.5f && LanternDialogue.OfferingCell)
            {
                float dip =
                    FirstLightCivic.Rise(line, .50f, .75f)
                    * (1 - FirstLightCivic.Rise(line, 1.02f, 1.32f));
                float followLoad =
                    FirstLightCivic.Rise(line, 1.62f, 1.97f)
                    * (1 - FirstLightCivic.Rise(line, 2.43f, 2.76f));
                float acknowledge = Bell(line, 3.0f, .41f);
                look = Vector3.Slerp(
                    look,
                    (front * .46f - up * .43f).normalized,
                    Mathf.Max(dip * .80f, followLoad * .64f)
                );
                look -= up * .081f * acknowledge;
                emphasis = Mathf.Max(emphasis, acknowledge);
            }
        }
        if (voiced)
        {
            float glance =
                keeper && LanternDialogue.OfferingCell
                    ? 0
                    : Bell(Mathf.Repeat(line, 5.91f), 1.43f, .39f);
            look += (right * .21f - up * .135f) * glance;
            look += up * (.012f * Mathf.Sin(7.5f * line) - .044f * emphasis);
        }
        var desired = root.InverseTransformDirection(look.normalized);
        float desiredYaw = Mathf.Clamp(Mathf.Atan2(desired.x, desired.z) * Mathf.Rad2Deg, -42, 42);
        float desiredPitch = Mathf.Clamp(
            -Mathf.Asin(Mathf.Clamp(desired.y, -1, 1)) * Mathf.Rad2Deg,
            -19,
            39
        );
        float follow =
            1
            - Mathf.Exp(
                -dt
                    * (
                        voiced ? 8f
                        : exchange ? 6
                        : 3.8f
                    )
            );
        yaw = Mathf.Lerp(yaw, desiredYaw * .73f, follow);
        pitch = Mathf.Lerp(pitch, desiredPitch * .70f + (exchange ? emphasis * 2.8f : 0), follow);
        var current = root.InverseTransformDirection(head.TransformDirection(headForward));
        float baseYaw = Mathf.Atan2(current.x, current.z) * Mathf.Rad2Deg;
        float basePitch = -Mathf.Asin(Mathf.Clamp(current.y, -1, 1)) * Mathf.Rad2Deg;
        float influence =
            myFace != null || called || civic != null || attention.HasValue ? .92f
            : talking ? .43f
            : .19f;
        float turn = Mathf.Clamp(Mathf.DeltaAngle(baseYaw, yaw), -32, 32) * influence;
        float nod = Mathf.Clamp(Mathf.DeltaAngle(basePitch, pitch), -22, 22) * influence;
        head.rotation =
            Quaternion.AngleAxis(turn, up)
            * Quaternion.AngleAxis(nod, right)
            * Quaternion.AngleAxis((exchange ? -3.1f : -1.2f) + emphasis * 2, front)
            * head.rotation;
        if (eyes != null)
        {
            // Stagger fixation changes. A saccade is quick, but it must settle and
            // leave head motion room to catch up at conversation distance.
            float pulse = Mathf.Repeat(clock + identity * .671f, 5.19f);
            float glance = .10f * Bell(pulse, 1.1f, .33f) - .076f * Bell(pulse, 3.8f, .27f);
            float chase = 1 - Mathf.Exp(-dt * 27f);
            gazeImpulse = Mathf.Lerp(
                gazeImpulse,
                (desiredYaw - baseYaw - turn) / 19 + glance,
                chase
            );
            sweep = Mathf.Lerp(sweep, (desiredPitch - basePitch - nod) / 19 + glance * .24f, chase);
            float horizontal = Mathf.Clamp(gazeImpulse, -.62f, .62f);
            float vertical = Mathf.Clamp(sweep, -.61f, .61f);
            eyes.SetBlendShapeWeight(gazeStart, 100 * Mathf.Max(0, -horizontal));
            eyes.SetBlendShapeWeight(gazeStart + 1, 100 * Mathf.Max(0, horizontal));
            eyes.SetBlendShapeWeight(gazeStart + 2, 100 * Mathf.Max(0, -vertical));
            eyes.SetBlendShapeWeight(gazeStart + 3, 100 * Mathf.Max(0, vertical));
        }
        if (replyLids >= 0)
        {
            float beat = Mathf.Repeat(clock + identity * 0.61f, 3.87f + identity % 5 * 0.24f);
            float blink = Bell(beat, 1.36f, 0.11f);
            float mouth =
                voiced ? strength
                : talking ? Syllables(Mathf.Repeat(clock, 3.47f))
                : 0;
            face.SetBlendShapeWeight(replyLids, blink * 100);
            Articulate(replyLids + 1, mouth, voiced);
        }
        if (myFace != null)
        {
            float blink = exchange
                ? Mathf.Max(Bell(t, .81f, .12f), Bell(t, 2.53f, .105f))
                : Bell(
                    Mathf.Repeat(clock + identity * .17f, 4.11f + identity % 5 * .13f),
                    3.61f,
                    .112f
                );
            float speech =
                voiced ? Mathf.Clamp01(strength * 1.17f)
                : exchange ? Syllables(t)
                : talking ? Mathf.Abs(Mathf.Sin(clock * 8)) * .62f
                : 0;
            float warmth =
                voiced ? .18f + emphasis * .58f
                : exchange ? .23f + emphasis * .70f
                : called ? .44f
                : .12f;
            face.SetBlendShapeWeight(faceStart, blink * 100);
            face.SetBlendShapeWeight(faceStart + 1, (emphasis + (called ? .16f : .05f)) * 80);
            Articulate(faceStart + 2, speech, voiced || exchange);
            face.SetBlendShapeWeight(faceStart + 3, warmth * 100);
            float concern = voiced
                ? .32f + .55f * Bell(Mathf.Repeat(line, 4.7f), 2.9f, .68f)
                : .10f;
            face.SetBlendShapeWeight(faceStart + 7, concern * 100);
        }
        if (civic != null)
            civic.MarkSteward(Eyes, front);
    }

    static float Syllables(float t)
    {
        float phrase = Mathf.Max(
            Mathf.Max(Bell(t, .62f, .52f), Bell(t, 1.66f, .49f)),
            Bell(t, 2.99f, .71f)
        );
        return phrase
            * (.22f + .78f * Mathf.Abs(Mathf.Sin(t * 10.9f + .53f * Mathf.Sin(t * 5.4f))));
    }

    public void Dispose()
    {
        groom?.Dispose();
        if (myComplexion)
            Object.Destroy(myComplexion);
        if (myIris)
            Object.Destroy(myIris);
        if (myCoat)
            Object.Destroy(myCoat);
        if (myFace != null)
            Object.Destroy(myFace);
        if (--users != 0)
            return;
        foreach (var mesh in gazeMeshes.Values)
            Object.Destroy(mesh);
        gazeMeshes.Clear();
    }
}
