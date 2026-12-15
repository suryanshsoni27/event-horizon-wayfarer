using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// The connected skin and its hard plates share one draw per pass. A palette in
// rib space keeps the pose independent of planet position, scale and origin shifts.
public sealed partial class SurfaceArt
{
    internal sealed partial class PredatorRig
    {
        internal readonly Vector3[] pivot;
        internal readonly Quaternion[] inverseRest;
        internal readonly Mesh[] shapes = new Mesh[2];
        internal readonly int[] connected = new int[2];

        internal PredatorRig(int joints, int legs)
        {
            pivot = new Vector3[joints];
            limbs = new Limb[legs];
            inverseRest = new Quaternion[joints];
        }
    }

    readonly Dictionary<int, PredatorRig> skeletons = new();
    Material movingSkin;

    static readonly VertexAttributeDescriptor[] weightedLayout =
    {
        new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
        new(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
        new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
        new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 4),
        new(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4),
        new(VertexAttribute.TexCoord2, VertexAttributeFormat.UNorm8, 4),
        new(VertexAttribute.TexCoord3, VertexAttributeFormat.Float16, 4),
    };

    PredatorRig LoadRig(SurfaceEcology.Species species, bool flying)
    {
        int key = species.Id * 2 + (flying ? 1 : 0);
        if (skeletons.TryGetValue(key, out var prior))
            return prior;
        string name = "Predators/fascia" + species.Id + (flying ? "d" : "");
        var src = Resources.Load<TextAsset>(name);
        if (!src || src.dataSize < 16)
            throw new InvalidDataException("Missing skin " + name);
        var compressed = src.bytes;
        int size = BitConverter.ToInt32(compressed, 0);
        if (size < 16 || size > 16 * 1024 * 1024)
            throw new InvalidDataException("Skin size " + name);
        byte[] buffer = ArrayPool<byte>.Shared.Rent(size);
        try
        {
            using (var input = new MemoryStream(compressed, 4, compressed.Length - 4, false))
            using (var unpack = new GZipStream(input, CompressionMode.Decompress))
            {
                int at = 0;
                while (at < size)
                {
                    int n = unpack.Read(buffer, at, size - at);
                    if (n <= 0)
                        throw new EndOfStreamException(name);
                    at += n;
                }
                if (unpack.ReadByte() != -1)
                    throw new InvalidDataException(name);
            }
            var rig = DecodeRig(buffer, size, species, flying);
            skeletons.Add(key, rig);
            return rig;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    // WFS2 adds the animated spine and shoulder sample bank before both mesh tiers.
    PredatorRig DecodeRig(byte[] bytes, int size, SurfaceEcology.Species species, bool flying)
    {
        using var reader = new BinaryReader(new MemoryStream(bytes, 0, size, false));
        uint magic = reader.ReadUInt32();
        bool animated = magic == 0x32534657;
        if (
            (!animated && magic != 0x31534657)
            || reader.ReadInt32() != species.Id
            || reader.ReadInt32() != (flying ? 1 : 0)
        )
            throw new InvalidDataException("Mismatched tissue " + species.name);
        int joints = reader.ReadInt32();
        int limbEnd = joints - (animated ? PredatorRig.ExtraBones : 0);
        if (limbEnd < 17 || limbEnd > 33 || (limbEnd - 1) % 8 != 0)
            throw new InvalidDataException("Invalid joint count");
        var rig = new PredatorRig(joints, (limbEnd - 1) / 4);
        for (int i = 0; i < joints; i++)
        {
            rig.pivot[i] = new Vector3(
                reader.ReadSingle(),
                reader.ReadSingle(),
                reader.ReadSingle()
            );
            var q = new Quaternion(
                reader.ReadSingle(),
                reader.ReadSingle(),
                reader.ReadSingle(),
                reader.ReadSingle()
            );
            if (
                !VoyagerState.Finite(rig.pivot[i].sqrMagnitude)
                || !(Mathf.Abs(Quaternion.Dot(q, q) - 1) < .001f)
            )
                throw new InvalidDataException("Invalid rest pose");
            rig.inverseRest[i] = Quaternion.Inverse(q);
        }
        rig.BindBody(reader, animated);
        using var raw = new NativeArray<byte>(
            size,
            Allocator.TempJob,
            NativeArrayOptions.UninitializedMemory
        );
        NativeArray<byte>.Copy(bytes, raw, size);
        for (int lod = 0; lod < 2; lod++)
        {
            int vertices = reader.ReadInt32(),
                indices = reader.ReadInt32();
            int tissue = reader.ReadInt32(),
                organic = reader.ReadInt32();
            int start = (int)reader.BaseStream.Position;
            if (
                vertices < 1
                || vertices > 180000
                || indices < 3
                || indices > 1200000
                || indices % 3 != 0
                || tissue < 1
                || tissue > vertices
                || organic < 3
                || organic > indices
                || organic % 3 != 0
                || start + vertices * 48 + indices * 4 > size
            )
                throw new InvalidDataException("Invalid tissue topology");
            if (lod == 0)
                rig.FindToes(bytes, start, vertices);
            int id = (flying ? 13 : 0) + lod * 16;
            var mesh = Own(new Mesh { name = species.name + " / anatomy " + id });
            mesh.SetVertexBufferParams(vertices, weightedLayout);
            mesh.SetVertexBufferData(raw.GetSubArray(start, vertices * 48), 0, 0, vertices * 48);
            start += vertices * 48;
            mesh.SetIndexBufferParams(indices, IndexFormat.UInt32);
            mesh.SetIndexBufferData(
                raw.GetSubArray(start, indices * 4).Reinterpret<uint>(1),
                0,
                0,
                indices
            );
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices));
            // Conservative envelope includes fully extended toes during a roll.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 8.8f);
            rig.shapes[lod] = mesh;
            rig.connected[lod] = tissue;
            reader.BaseStream.Position = start + indices * 4;
        }
        if (reader.BaseStream.Position != size)
            throw new InvalidDataException("Unconsumed tissue data");
        distant.Add(rig.shapes[0], rig.shapes[1]);
        return rig;
    }

    void AttachRig(CreatureView view, bool flying)
    {
        if (!movingSkin)
        {
            movingSkin = Own(new Material(Hide()));
            movingSkin.EnableKeyword("WF_SKIN");
        }
        var rig = LoadRig(view.species, flying);
        var body = MeshObject(
            "Continuous body, limbs and talons",
            view.torso,
            rig.shapes[0],
            movingSkin
        );
        view.skin = new MusclePalette(rig, body.GetComponent<MeshRenderer>());
    }

    internal sealed partial class MusclePalette
    {
        static readonly int Real = Shader.PropertyToID("_JointReal"),
            Dual = Shader.PropertyToID("_JointDual"),
            Effort = Shader.PropertyToID("_Effort"),
            Body = Shader.PropertyToID("_BodyLoad"),
            Paint = Shader.PropertyToID("_Morph"),
            Habitat = Shader.PropertyToID("_Habitat"),
            Flare = Shader.PropertyToID("_Flare"),
            Brood = Shader.PropertyToID("_Brood"),
            Hurt = Shader.PropertyToID("_Hurt"),
            Dissolve = Shader.PropertyToID("_Dissolve");
        readonly MaterialPropertyBlock pose = new();
        readonly Vector4[] real = new Vector4[PredatorRig.Capacity],
            dual = new Vector4[PredatorRig.Capacity],
            force = new Vector4[9];
        internal readonly MeshRenderer surface;
        internal readonly PredatorRig rig;
        internal readonly float[] curl;
        internal int Count => curl.Length;

        internal MusclePalette(PredatorRig rig, MeshRenderer surface)
        {
            this.rig = rig;
            this.surface = surface;
            curl = new float[rig.limbs.Length];
            // The torso is the mesh parent and therefore identity in this palette.
            for (int i = 0; i < real.Length; i++)
                real[i] = new Vector4(0, 0, 0, 1);
            pose.SetVectorArray(Real, real);
            pose.SetVectorArray(Dual, dual);
            pose.SetVectorArray(Effort, force);
            surface.SetPropertyBlock(pose);
        }

        internal void Load(
            int i,
            float flex,
            float bend,
            float bearing,
            float lift,
            float dt,
            bool dead
        )
        {
            float folded = Mathf.InverseLerp(20, 133, bend);
            var contact = Mathf.Clamp01(bearing);
            var target = dead ? Vector3.zero : new Vector3(flex, folded - .53f, contact);
            var current = force[i + 1];
            force[i + 1] = Vector3.Lerp(current, target, 1 - Mathf.Exp(-19 * dt));
            float angle = dead
                ? 20
                : Mathf.Lerp(-5.8f * contact, 35 + folded * 14, Mathf.Clamp01(lift * 4.2f));
            // A long claw needs vertical clearance before it can curl beneath a forepaw.
            float length = rig.pivot[4 * i + 4].z - rig.pivot[4 * i + 3].z;
            float room = Mathf.Clamp01(lift / (length * 6.4f));
            float limit = Mathf.Lerp(-4.4f, 33, room);
            if (!dead)
                angle = Mathf.Min(angle, limit);
            curl[i] = Mathf.Lerp(curl[i], angle, 1 - Mathf.Exp(-dt * (angle < curl[i] ? 31 : 14)));
        }

        void Write(int j, Vector3 joint, Quaternion orientation)
        {
            Quaternion q = orientation * rig.inverseRest[j];
            Vector3 offset = joint - q * rig.pivot[j];
            Vector3 v = new(q.x, q.y, q.z);
            Vector3 d = (offset * q.w + Vector3.Cross(offset, v)) * .5f;
            real[j] = new Vector4(q.x, q.y, q.z, q.w);
            dual[j] = new Vector4(d.x, d.y, d.z, -.5f * Vector3.Dot(offset, v));
        }

        internal void Upload(
            CreatureView actor,
            MaterialPropertyBlock appearance,
            float breath,
            float effort
        )
        {
            var origin = actor.torso.worldToLocalMatrix;
            var inverse = Quaternion.Inverse(actor.torso.rotation);
            for (int i = 0; i < Count; i++)
            {
                int j = 1 + 4 * i;
                Transform hip = actor.hips[i],
                    knee = actor.knees[i],
                    paw = actor.feet[i];
                Write(j, origin.MultiplyPoint3x4(hip.position), inverse * hip.rotation);
                Write(j + 1, origin.MultiplyPoint3x4(knee.position), inverse * knee.rotation);
                var wrist = origin.MultiplyPoint3x4(paw.position);
                var axis = inverse * paw.rotation;
                Write(j + 2, wrist, axis);
                var metacarpal = wrist + axis * (rig.pivot[j + 3] - rig.pivot[j + 2]);
                Write(j + 3, metacarpal, axis * Quaternion.AngleAxis(curl[i], Vector3.right));
            }
            pose.SetVectorArray(Real, real);
            pose.SetVectorArray(Dual, dual);
            pose.SetVectorArray(Effort, force);
            pose.SetVector(Body, new Vector4(breath, effort, clock, actor.flight));
            pose.SetVector(Habitat, appearance.GetVector(Habitat));
            pose.SetVector(Paint, actor.wings != null ? appearance.GetVector(Paint) : Vector4.one);
            pose.SetFloat(Flare, appearance.GetFloat(Flare));
            pose.SetFloat(Brood, actor.instinct);
            pose.SetFloat(Hurt, appearance.GetFloat(Hurt));
            pose.SetFloat(Dissolve, appearance.GetFloat(Dissolve));
            surface.SetPropertyBlock(pose);
        }

        internal bool CheckBindings()
        {
            var actual = new MaterialPropertyBlock();
            surface.GetPropertyBlock(actual);
            var transform = actual.GetVectorArray(Real);
            var duals = actual.GetVectorArray(Dual);
            var strain = actual.GetVectorArray(Effort);
            if (
                transform?.Length != PredatorRig.Capacity
                || duals?.Length != PredatorRig.Capacity
                || strain?.Length != 9
                || !surface.sharedMaterial.IsKeywordEnabled("WF_SKIN")
            )
                return false;
            bool flex = false,
                rotation = false;
            for (int j = 1; j < rig.pivot.Length; j++)
            {
                if (
                    !(Mathf.Abs(transform[j].sqrMagnitude - 1) < .01f)
                    || !(Mathf.Abs(Vector4.Dot(transform[j], duals[j])) < .01f)
                )
                    return false;
                rotation |= Mathf.Abs(transform[j].w) < .998f;
            }
            for (int i = 1; i <= Count; i++)
                flex |= strain[i].x > .03f;
            return flex && rotation;
        }
    }

    public sealed partial class CreatureView
    {
        internal MusclePalette skin;
    }
}
