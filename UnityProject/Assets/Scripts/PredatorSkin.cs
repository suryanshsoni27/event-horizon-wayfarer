using System.IO;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class SurfaceArt
{
    // See tools/predators/sculpt.py. Keep positions in rig space and preserve material ID
    // and jaw weights in UV.zw. All pieces share a single skinned-surface material.
    [StructLayout(LayoutKind.Sequential)]
    struct PackedTissue
    {
        public Vector3 point;
        public uint normalXY,
            normalZW,
            rgba,
            uv,
            layerAndWeight;
    }

    static readonly VertexAttributeDescriptor[] tissueLayout =
    {
        new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
        new(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
        new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
        new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 4),
    };

    readonly System.Collections.Generic.Dictionary<Mesh, Mesh> distant = new();

    public sealed partial class CreatureView
    {
        MeshFilter[] pieces;
        Mesh[] closeShapes,
            distantShapes;
        bool coarse;

        internal void DetailCache(System.Collections.Generic.Dictionary<Mesh, Mesh> models)
        {
            pieces = root.GetComponentsInChildren<MeshFilter>();
            closeShapes = new Mesh[pieces.Length];
            distantShapes = new Mesh[pieces.Length];
            for (int j = 0; j < pieces.Length; j++)
            {
                closeShapes[j] = pieces[j].sharedMesh;
                distantShapes[j] = models[closeShapes[j]];
            }
        }

        internal void SelectDetail(Vector3 eye, float lens)
        {
            if (pieces == null)
                return;
            float threshold = (coarse ? 12.5f : 15f) * root.lossyScale.y;
            bool far = (root.position - eye).sqrMagnitude * lens * lens > threshold * threshold;
            if (far == coarse)
                return;
            coarse = far;
            var shapes = far ? distantShapes : closeShapes;
            for (int j = 0; j < pieces.Length; j++)
                pieces[j].sharedMesh = shapes[j];
        }
    }

    Material predator;

    Material Hide()
    {
        if (predator)
            return predator;
        var shader = Resources.Load<Shader>("PredatorSkin");
        var data = Resources.Load<TextAsset>("Predators/relief");
        if (!shader || !data || data.dataSize != 1024 * 1024 * 4)
            throw new InvalidDataException("Missing predator shader or relief field");
        var relief = Own(
            new Texture2D(1024, 1024, TextureFormat.RGBA32, true, true)
            {
                name = "Overlapping scutes",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat,
                anisoLevel = 4,
            }
        );
        relief.SetPixelData(data.GetData<byte>(), 0);
        relief.Apply(true, true);
        predator = Own(new Material(shader));
        predator.SetTexture("_Relief", relief);
        return predator;
    }

    Mesh FaunaMesh(SurfaceEcology.Species species, int part)
    {
        int key = 32 * species.Id + part;
        if (faunaMeshes.TryGetValue(key, out var cached))
            return cached;
        var asset = Resources.Load<TextAsset>("Predators/brood" + species.Id);
        if (!asset)
            throw new InvalidDataException("Missing predator " + species.name);
        var bytes = asset.GetData<byte>();
        var words = bytes.Reinterpret<int>(1);
        if (
            words.Length < 3
            || words[0] != 0x32424657
            || words[1] != species.Id
            || words[2] < 14
            || words[2] > 30
        )
            throw new InvalidDataException("Invalid predator header " + species.name);
        int at = 12;
        uint seen = 0;
        for (int j = 0; j < words[2]; j++)
        {
            int type = words[at / 4],
                vertices = words[at / 4 + 1],
                indices = words[at / 4 + 2];
            at += 12;
            int bone = type % 16;
            if (
                type < 0
                || type > 31
                || vertices < 3
                || vertices > 65535
                || indices < 3
                || indices % 3 != 0
                || indices > 1000000
                || at + vertices * 32 + indices * 2 > bytes.Length
            )
                throw new InvalidDataException("Invalid predator geometry " + species.name);
            if ((seen & (1u << type)) != 0 || (type >= 16 && (seen & (1u << bone)) == 0))
                throw new InvalidDataException("Unpaired predator mesh " + species.name);
            seen |= 1u << type;
            // The connected mesh already contains these regions in both LODs.
            if (bone is 0 or 1 or 2 or 3 || (bone == 13 && species.role == 2))
            {
                at += vertices * 32 + ((indices * 2 + 3) & ~3);
                continue;
            }
            var m = Own(new Mesh { name = species.name + " / anatomy " + type });
            m.SetVertexBufferParams(vertices, tissueLayout);
            var v = bytes.GetSubArray(at, vertices * 32).Reinterpret<PackedTissue>(1);
            m.SetVertexBufferData(v, 0, 0, vertices);
            at += vertices * 32;
            m.SetIndexBufferParams(indices, IndexFormat.UInt16);
            var f = bytes.GetSubArray(at, indices * 2).Reinterpret<ushort>(1);
            m.SetIndexBufferData(f, 0, 0, indices);
            at += (indices * 2 + 3) & ~3;
            m.subMeshCount = 1;
            m.SetSubMesh(0, new SubMeshDescriptor(0, indices));
            m.RecalculateBounds();
            if (bone is 8 or 7 or 9 or 12 or 14)
            {
                var bounds = m.bounds;
                bounds.Expand(
                    bone == 9 ? 2.8f
                    : bone is 8 or 14 ? .69f
                    : .12f
                );
                m.bounds = bounds;
            }
            faunaMeshes.Add(species.Id * 32 + type, m);
            if (type >= 16)
                distant.Add(faunaMeshes[species.Id * 32 + bone], m);
        }
        return faunaMeshes[key];
    }
}
