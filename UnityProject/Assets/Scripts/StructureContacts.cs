using System.Collections.Generic;
using UnityEngine;

public static class StructureContacts
{
    public static Vector3 Resolve(
        Transform root,
        List<Bounds> obstacles,
        Vector3 world,
        float radius
    )
    {
        Vector3 p = root.InverseTransformPoint(world);
        Vector3 resolved = p;
        foreach (var obstacle in obstacles)
        {
            if (p.y < obstacle.min.y - radius || p.y > obstacle.max.y + radius)
                continue;
            Vector3 min = obstacle.min - Vector3.one * radius,
                max = obstacle.max + Vector3.one * radius;
            if (
                resolved.x <= min.x
                || resolved.x >= max.x
                || resolved.z <= min.z
                || resolved.z >= max.z
            )
                continue;
            float left = resolved.x - min.x,
                right = max.x - resolved.x;
            float back = resolved.z - min.z,
                front = max.z - resolved.z;
            if (Mathf.Min(left, right) < Mathf.Min(back, front))
                resolved.x = left < right ? min.x : max.x;
            else
                resolved.z = back < front ? min.z : max.z;
        }
        return (p - resolved).sqrMagnitude < 0.000001f ? world : root.TransformPoint(resolved);
    }

    public static Vector3 ClearCamera(
        Transform root,
        List<Bounds> obstacles,
        Vector3 focus,
        Vector3 camera
    )
    {
        Vector3 from = root.InverseTransformPoint(focus);
        Vector3 delta = root.InverseTransformPoint(camera) - from;
        float length = delta.magnitude;
        if (length < 0.1f)
            return camera;
        var ray = new Ray(from, delta / length);
        float nearest = length;
        foreach (Bounds obstacle in obstacles)
        {
            Bounds padded = obstacle;
            padded.Expand(0.35f);
            if (!padded.Contains(from) && padded.IntersectRay(ray, out float hit) && hit < nearest)
                nearest = hit;
        }
        return nearest >= length
            ? camera
            : Vector3.Lerp(focus, camera, Mathf.Max(0.1f, nearest - 0.13f) / length);
    }
}
