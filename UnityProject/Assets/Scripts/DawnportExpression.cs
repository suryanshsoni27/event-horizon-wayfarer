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
    readonly Mesh myFace,
        myBrow;
    readonly Vector3 headForward;
    readonly int identity,
        gazeStart,
        faceStart,
        browStart;
    readonly int replyLids = -1;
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
        if (!principal && !dispatcher)
        {
            if (resident && face != null)
            {
                // Every wearer of this fitted mesh shares the same two channels. Only the
                // renderer's individual weights change as different speakers take the floor.
                var shared = face.sharedMesh;
                replyLids = shared.GetBlendShapeIndex("Lantern lids");
                if (replyLids < 0)
                {
                    replyLids = shared.blendShapeCount;
                    Sculpt(face, model, midpoint, false, true);
                    face.sharedMesh = null;
                    face.sharedMesh = shared;
                }
            }
            return;
        }
        if (face != null)
        {
            if (dispatcher)
            {
                // The garment's third UV channel holds normalized bind-space positions.
                // Calibrate the beard to the imported actor's actual eye plane and height.
                var map = model.worldToLocalMatrix * face.localToWorldMatrix;
                float baseY = float.MaxValue,
                    top = float.MinValue;
                foreach (var v in face.sharedMesh.vertices)
                {
                    float y = map.MultiplyPoint3x4(v).y;
                    baseY = Mathf.Min(baseY, y);
                    top = Mathf.Max(top, y);
                }
                face.sharedMaterials[1]
                    .SetVector(
                        "_EyePlane",
                        new Vector4(midpoint.x, midpoint.y - baseY, midpoint.z, top - baseY)
                    );
            }
            faceStart = face.sharedMesh.blendShapeCount;
            myFace = Sculpt(face, model, midpoint, false);
            face.sharedMesh = myFace;
        }
        if (brow != null)
        {
            browStart = brow.sharedMesh.blendShapeCount;
            myBrow = Sculpt(brow, model, midpoint, true);
            brow.sharedMesh = myBrow;
        }
    }

    static float Fall(float d, float radius) => Mathf.Exp(-(d * d) / (radius * radius));

    static Mesh Sculpt(
        SkinnedMeshRenderer r,
        Transform model,
        Vector3 eye,
        bool eyebrows,
        bool resident = false
    )
    {
        var mesh = resident ? r.sharedMesh : Object.Instantiate(r.sharedMesh);
        if (!resident)
            mesh.name = eyebrows
                ? "Dawnport / expressive brows"
                : "Dawnport / expressive skinned face";
        var toModel = model.worldToLocalMatrix * r.localToWorldMatrix;
        var toMesh = toModel.inverse;
        var v = mesh.vertices;
        if (eyebrows)
        {
            // The imported beauty mesh uses a strong wing and pronounced brows. Retain the
            // natural arch and soften its thickness for this character's close performance.
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = toModel.MultiplyPoint3x4(v[i]);
                float x = Mathf.Abs(p.x - eye.x),
                    side = Mathf.Sign(p.x - eye.x);
                float outer = Mathf.InverseLerp(.016f, .062f, x);
                if (p.y - eye.y > .010f)
                {
                    float arc = eye.y + .0151f + .0093f * Mathf.Sin(outer * 2.62f);
                    p.y = Mathf.Lerp(arc, p.y, .48f);
                    p.x = eye.x + side * (.037f + (x - .037f) * .91f);
                    p.z += .0025f;
                }
                else
                {
                    float edge = eye.y + .0028f - .002f * outer;
                    p.y = Mathf.Lerp(edge, p.y, .63f);
                    p.x -= side * .007f * outer * outer;
                    p.z += .0013f;
                }
                v[i] = toMesh.MultiplyPoint3x4(p);
            }
            mesh.vertices = v;
            mesh.RecalculateBounds();
        }
        string[] names =
            resident ? new[] { "Lantern lids", "Lantern reply" }
            : eyebrows ? new[] { "Questioning brow" }
            : new[] { "Upper and lower lids", "Questioning brow", "Speak", "Smile" };
        for (int s = 0; s < names.Length; s++)
        {
            var delta = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = toModel.MultiplyPoint3x4(v[i]);
                float x = Mathf.Abs(p.x - eye.x),
                    y = p.y - eye.y;
                if (x > .108f || y < -.138f || y > .085f || p.z > eye.z + .048f)
                    continue;
                float mask = Mathf.SmoothStep(
                    0,
                    1,
                    Mathf.InverseLerp(eye.z + .047f, eye.z - .005f, p.z)
                );
                Vector3 d = Vector3.zero;
                if (eyebrows || (s == 1 && !resident))
                {
                    float raise = eyebrows ? 1 : Fall(y - .020f, .019f) * Fall(x - .037f, .037f);
                    d.y = (.0058f + (p.x < eye.x ? .0042f : 0)) * raise;
                    d.x = (p.x < eye.x ? 1 : -1) * .0012f * raise;
                }
                else if (s == 0)
                {
                    float lid = -.001f + .0018f * Mathf.Clamp((x - .035f) / .02f, -1, 1);
                    float w = Fall(x - .035f, .021f) * Fall(y - lid, .013f);
                    d.y = (lid - y) * w * 1.8f;
                    d.z = -.0043f * w;
                }
                else if (s == 2 || resident)
                {
                    float mouth = -.072f;
                    float jaw = Fall(y - (mouth - .021f), .035f) * Fall(x, .052f);
                    float lowerLip = Fall(y - (mouth - .0055f), .0065f) * Fall(x, .028f);
                    d.y = -.0080f * jaw - .0031f * lowerLip;
                    d.z = .0025f * jaw - .0021f * lowerLip;
                }
                else
                {
                    float corner = Fall(y + .071f, .013f) * Fall(x - .028f, .015f);
                    float cheek = Fall(y + .032f, .021f) * Fall(x - .052f, .024f);
                    d.y = corner * .0063f + cheek * .0029f;
                    d.x = Mathf.Sign(p.x - eye.x) * corner * .0037f;
                    d.z = -.002f * cheek;
                }
                delta[i] = toMesh.MultiplyVector(d * (eyebrows ? 1 : mask));
            }
            mesh.AddBlendShapeFrame(names[s], 100, delta, null, null);
        }
        return mesh;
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
        if (myFace && civic == null)
        {
            // Oran looks over the counter instead of down the long axis of the building.
            Vector3 visitor = voiced ? (interlocutor - Eyes).normalized : front;
            look = Vector3.Slerp(front, visitor, .53f);
        }
        if (voiced)
        {
            float glance = Bell(Mathf.Repeat(line, 5.91f), 1.43f, .39f);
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
            float horizontal = Mathf.Clamp((desiredYaw - baseYaw - turn) / 19, -.88f, .88f);
            float vertical = Mathf.Clamp((desiredPitch - basePitch - nod) / 19, -.75f, .75f);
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
            face.SetBlendShapeWeight(replyLids + 1, mouth * 100);
        }
        if (myFace != null)
        {
            float blink = exchange
                ? Mathf.Max(Bell(t, .81f, .12f), Bell(t, 2.53f, .105f))
                : Bell(Mathf.Repeat(clock + .17f, 4.11f), 3.61f, .112f);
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
            face.SetBlendShapeWeight(faceStart + 2, speech * 100);
            face.SetBlendShapeWeight(faceStart + 3, warmth * 100);
            if (myBrow != null)
                brow.SetBlendShapeWeight(browStart, (emphasis + (called ? .16f : .05f)) * 80);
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
        if (myFace != null)
            Object.Destroy(myFace);
        if (myBrow != null)
            Object.Destroy(myBrow);
        if (--users != 0)
            return;
        foreach (var mesh in gazeMeshes.Values)
            Object.Destroy(mesh);
        gazeMeshes.Clear();
    }
}
