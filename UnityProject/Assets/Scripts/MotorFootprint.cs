using UnityEngine;
using UnityEngine.Rendering;

// One shared volume per running-gear layout. Its visible result is entirely
// reconstructed from scene depth, so no decal plane intersects roads or rims.
internal sealed class MotorFootprint : System.IDisposable
{
    readonly Mesh bounds;
    readonly Material falloff;

    public MotorFootprint(float trackHalf, float lastAxle, float radius, int axleCount)
    {
        var shape = new RoverMesh();
        shape.Box(
            Vector3.zero,
            new Vector3(trackHalf + radius * 1.37f, radius, lastAxle + radius * 2.5f) * 2,
            MotorPanels.Seam
        );
        bounds = shape.FinishMesh("Motor pool / depth bounds");
        falloff = new Material(Resources.Load<Shader>("MotorFootprint"));
        falloff.SetVector("_Axle", new Vector4(trackHalf, lastAxle, radius, axleCount));
    }

    public MeshRenderer Place(Transform parent, float road)
    {
        var t = new GameObject("Road / underbody occlusion");
        t.transform.SetParent(parent, false);
        t.transform.localPosition = Vector3.up * road;
        t.AddComponent<MeshFilter>().sharedMesh = bounds;
        var r = t.AddComponent<MeshRenderer>();
        r.sharedMaterial = falloff;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        return r;
    }

    public void Dispose()
    {
        Object.Destroy(bounds);
        Object.Destroy(falloff);
    }
}
