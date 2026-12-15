using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Project the actual tree sprays along the sunlight onto the ground plane.
// A single low-frequency map drives the shafts, the leaves and the soil lighting.
internal sealed partial class RiftBasin
{
    const int Atlas = 512;
    const float WorldSpan = 96;
    byte[] shade;
    Texture2D lightMap;
    Mesh mistMesh;
    Material shafts;
    Light daylight;
    Quaternion originalKey;
    Color originalTint;
    UniversalRenderPipelineAsset pipeline;
    float originalRange;
    bool scoped;
    static readonly int CanopyMap = Shader.PropertyToID("_CanopyMap");

    internal static Vector3 LocalSun(int biome) =>
        (
            biome == 0 ? new Vector3(-.469f, .473f, .785f)
            : biome == 1 ? new Vector3(-.661f, .434f, .614f)
            : new Vector3(-.71f, .621f, .361f)
        ).normalized;

    void ProjectCrown(Vector3 p, float span, float opacity)
    {
        var sun = LocalSun(0);
        var cast = p - sun * (p.y / sun.y);
        float x = (cast.x / WorldSpan + .5f) * Atlas,
            z = (cast.z / WorldSpan + .5f) * Atlas;
        float r = Mathf.Max(1, span * Atlas / WorldSpan);
        int hiX = Mathf.Min(Atlas - 1, (int)(x + r));
        int hiY = Mathf.Min(Atlas - 1, (int)(z + r));
        float inv = 1 / (r * r);
        for (int v = Mathf.Max(0, (int)(z - r)); v <= hiY; v++)
        for (int u = Mathf.Max(0, (int)(x - r)); u <= hiX; u++)
        {
            float dist = ((u - x) * (u - x) + (v - z) * (v - z)) * inv;
            if (dist >= 1)
                continue;
            int index = v * Atlas + u;
            float density = opacity * (1 - dist) * (1 - dist);
            shade[index] += (byte)((255 - shade[index]) * density);
        }
    }

    void PrepareSun()
    {
        var source = GameObject.Find("Warm key");
        if (source && source.TryGetComponent(out daylight))
        {
            originalKey = daylight.transform.rotation;
            originalTint = daylight.color;
            daylight.transform.rotation = Quaternion.LookRotation(
                -root.transform.TransformDirection(LocalSun(region)),
                site.Up
            );
            daylight.color =
                region == 0 ? new Color(1f, .873f, .66f)
                : region == 1 ? new Color(1f, .82f, .638f)
                : new Color(.89f, .951f, 1f);
        }
        pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        FocusShadows();
        scoped = true;
        if (region != 0)
            return;
        lightMap = new Texture2D(Atlas, Atlas, TextureFormat.R8, true, true)
        {
            name = "Talon Vale / crown projection",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
        };
        lightMap.SetPixelData(shade, 0);
        lightMap.Apply(true, true);
        shade = null;
        material.SetTexture(CanopyMap, lightMap);
        foliage.SetTexture(CanopyMap, lightMap);
        fragments.SetTexture(CanopyMap, lightMap);
        if (fidelity < 2 || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Depth))
            return;
        shafts = new Material(Resources.Load<Shader>("BasinLight"));
        shafts.SetTexture(CanopyMap, lightMap);
        shafts.SetInt(
            "_Samples",
            fidelity == 4 ? 15
                : fidelity == 3 ? 10
                : 6
        );
        mistMesh = new Mesh { name = "Talon Vale / sun columns" };
        mistMesh.vertices = new[] { V(-1, -1, 0), V(3, -1, 0), V(-1, 3, 0) };
        mistMesh.triangles = new[] { 0, 1, 2 };
        mistMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 300);
        mistMesh.UploadMeshData(true);
        var node = new GameObject("Light through crowns");
        node.transform.SetParent(root.transform, false);
        node.AddComponent<MeshFilter>().sharedMesh = mistMesh;
        var view = node.AddComponent<MeshRenderer>();
        view.sharedMaterial = shafts;
        view.shadowCastingMode = ShadowCastingMode.Off;
        view.receiveShadows = false;
        view.reflectionProbeUsage = ReflectionProbeUsage.Off;
        view.lightProbeUsage = LightProbeUsage.Off;
    }

    // A settings change can replace the effective range while the hunt is paused.
    const float LocalRange = 79;

    void FocusShadows()
    {
        if (!pipeline)
            return;
        if (!scoped || pipeline.shadowDistance != LocalRange)
        {
            originalRange = pipeline.shadowDistance;
            if (originalRange > LocalRange)
                pipeline.shadowDistance = LocalRange;
        }
    }

    internal bool CheckGrove(int expected)
    {
        long vertices = 0,
            triangles = 0;
        foreach (var mesh in groves)
        {
            vertices += mesh.vertexCount;
            triangles += mesh.GetIndexCount(0) / 3;
            if (mesh.bounds.size.sqrMagnitude <= 0 || mesh.isReadable)
                return false;
        }
        bool forest = region == 0;
        bool lighting = forest
            ? (
                lightMap
                && foliage.GetTexture(CanopyMap) == lightMap
                && material.GetTexture(CanopyMap) == lightMap
                && (
                    fidelity < 2
                    || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Depth)
                    || (shafts && mistMesh && shafts.shader.isSupported)
                )
            )
            : (!lightMap && !shafts);
        Debug.Log(
            $"HUNT_FLORA field={region} tier={fidelity} blades={blades} sectors={groves.Count} vertices={vertices} triangles={triangles} shafts={(shafts ? shafts.GetInt("_Samples") : 0)}"
        );
        return expected == region
            && blades > 1000
            && groves.Count == (forest ? 12 : 4)
            && lighting
            && vertices > 0
            && vertices < 1250000
            && triangles > 1000
            && triangles < 1200000
            && foliage.shader.isSupported
            && foliage.GetTexture("_Scars") == scar
            && daylight
            && Vector3.Dot(
                -daylight.transform.forward,
                root.transform.TransformDirection(LocalSun(region))
            ) > .999f;
    }

    void RestoreSun()
    {
        if (!scoped)
            return;
        scoped = false;
        if (daylight)
        {
            daylight.transform.rotation = originalKey;
            daylight.color = originalTint;
        }
        if (pipeline && pipeline.shadowDistance == LocalRange)
            pipeline.shadowDistance = originalRange;
        if (shafts)
            Object.Destroy(shafts);
        if (mistMesh)
            Object.Destroy(mistMesh);
        if (lightMap)
            Object.Destroy(lightMap);
    }
}
