using UnityEngine;
using UnityEngine.Rendering;

// Camera-facing ribbons sampled at the native physics rate, attached to the boots
// and vane tips. History is rebased explicitly with the pilot on sector crossings.
internal sealed class SkyrayWake : System.IDisposable
{
    const int Lines = 4,
        Samples = 14;
    readonly Vector3[] positions = new Vector3[Lines * Samples];
    readonly Vector3[] points = new Vector3[2 * Lines * Samples];
    readonly Mesh stream;
    readonly Material discharge;
    readonly MeshRenderer renderer;
    readonly Transform origin;
    int count,
        cursor;

    internal SkyrayWake(Transform pilot)
    {
        var o = new GameObject("Skyray / slipstream");
        o.layer = pilot.gameObject.layer;
        origin = o.transform;
        origin.SetParent(pilot, false);
        stream = new Mesh { name = "Skyray / paired vapor and ion ribbons" };
        stream.MarkDynamic();
        var uv = new Vector2[points.Length];
        var colors = new Color[points.Length];
        var faces = new int[6 * Lines * (Samples - 1)];
        int j = 0;
        for (int id = 0; id < Lines; id++)
        for (int k = 0; k < Samples; k++)
        {
            int n = 2 * (Samples * id + k);
            float u = k / (Samples - 1f);
            uv[n] = new Vector2(u, 0);
            uv[n + 1] = new Vector2(u, 1);
            colors[n] = colors[n + 1] =
                id < 2 ? new Color(0.088f, 0.62f, 1.22f) : new Color(0.089f, 0.17f, 0.28f);
            if (k == Samples - 1)
                continue;
            faces[j++] = n;
            faces[j++] = n + 1;
            faces[j++] = n + 2;
            faces[j++] = n + 2;
            faces[j++] = n + 1;
            faces[j++] = n + 3;
        }
        stream.vertices = points;
        stream.uv = uv;
        stream.colors = colors;
        stream.triangles = faces;
        discharge = new Material(Resources.Load<Shader>("SkyrayWake"));
        o.AddComponent<MeshFilter>().sharedMesh = stream;
        renderer = o.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = discharge;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        Clear();
    }

    internal void Clear()
    {
        count = 0;
        if (renderer)
            renderer.enabled = false;
    }

    internal void Shift(Vector3 d)
    {
        if (count == 0)
            return;
        for (int k = 0; k < positions.Length; k++)
            positions[k] -= d;
    }

    internal void Trace(Transform[] nozzles, Transform[] vanes, float boost, Vector3 eye)
    {
        if (boost < 0.045f)
        {
            Clear();
            return;
        }
        cursor = (cursor + 1) % Samples;
        count = Mathf.Min(Samples, count + 1);
        var local = origin.worldToLocalMatrix;
        for (int id = 0; id < Lines; id++)
        {
            bool main = id < 2;
            int first = id * Samples;
            var tip = main
                ? nozzles[id + 2].position
                : vanes[id - 2]
                    .TransformPoint(new Vector3(id == 2 ? 0.102f : -0.102f, -0.397f, 0.115f));
            positions[first + cursor] = tip;
            for (int k = 0; k < Samples; k++)
            {
                int n = (cursor + Samples - Mathf.Min(k, count - 1)) % Samples;
                var centre = positions[first + n];
                var tangent =
                    k == 0
                        ? centre - positions[first + (n + Samples - 1) % Samples]
                        : positions[first + (n + 1) % Samples] - centre;
                var normal = Vector3.Cross(eye - centre, tangent).normalized;
                float spread = boost * (main ? 0.087f : 0.048f) * (1 + k * 0.078f);
                var r = normal * spread;
                points[2 * (first + k)] = local.MultiplyPoint3x4(centre + r);
                points[2 * (first + k) + 1] = local.MultiplyPoint3x4(centre - r);
            }
        }
        stream.SetVertices(points);
        stream.RecalculateBounds();
        renderer.enabled = count >= 2;
    }

    public void Dispose()
    {
        Object.Destroy(stream);
        Object.Destroy(discharge);
    }
}
