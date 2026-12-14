using System.Collections.Generic;
using UnityEngine;

internal sealed partial class CoastViaduct
{
    // Ship and crew use native coordinates. Keep the matching collision volumes in
    // the planet frame, never in rebased world metres or an unrelated PhysicsScene.
    readonly List<AirBlock> volumes = new List<AirBlock>(480);

    // The chart is stable across sector shifts. A chase test should touch only
    // the buildings adjoining the camera, even with hundreds in the skyline.
    readonly Dictionary<Vector2Int, List<int>> cityCells = new();

    static Vector2Int AirCell(Vector2 p) =>
        new Vector2Int(Mathf.FloorToInt(p.x / 64), Mathf.FloorToInt(p.y / 64));

    bool NearBlocks(Vector3 local, out List<int> list) =>
        cityCells.TryGetValue(AirCell(DawnportLayout.Coordinates(Planet, local)), out list);

    readonly struct AirBlock
    {
        internal readonly Vector3 bottom;
        readonly Quaternion facing,
            inverse;
        internal readonly float width,
            depth,
            height,
            taper,
            reach;

        internal AirBlock(Vector3 bottom, Quaternion facing, float x, float z, float h, float shave)
        {
            this.bottom = bottom;
            this.facing = facing;
            inverse = Quaternion.Inverse(facing);
            width = x;
            depth = z;
            height = h;
            taper = shave;
            reach = x * x + z * z + (h + 10) * (h + 10) + 256;
        }

        internal bool Query(Vector3 local, float radius, out Vector3 push, out float roof)
        {
            push = Vector3.zero;
            roof = float.PositiveInfinity;
            var d = local - bottom;
            if (d.sqrMagnitude > reach)
                return false;
            var p = inverse * d;
            if (p.y < -0.55f || p.y > height + 9)
                return false;
            float slope = 1 - Mathf.Clamp01(p.y / height) * taper;
            float x = width * slope + radius - Mathf.Abs(p.x);
            float z = depth * slope + radius - Mathf.Abs(p.z);
            if (x <= 0 || z <= 0)
                return false;
            roof = p.y - height;
            float y = radius > 0.3f ? 1.15f : radius;
            if (roof >= y)
                return false;
            float lift = y - roof;
            bool top = roof > -0.36f && lift < Mathf.Min(x, z) + 0.8f;
            push =
                facing
                * (
                    top ? Y * lift
                    : x < z ? X * (Mathf.Sign(p.x) * x)
                    : Z * (Mathf.Sign(p.z) * z)
                );
            return true;
        }
    }

    void RegisterAirBlock(
        Vector3 bottom,
        Quaternion rotation,
        float halfX,
        float halfZ,
        float height,
        float taper = 0
    )
    {
        int id = volumes.Count;
        volumes.Add(new AirBlock(bottom, rotation, halfX, halfZ, height, taper));
        var centre = DawnportLayout.Coordinates(Planet, bottom);
        Vector2 reach =
            Vector2.one * (1.32f * Mathf.Sqrt(halfX * halfX + halfZ * halfZ) + 6 + height * 0.08f);
        var lo = AirCell(centre - reach);
        var hi = AirCell(centre + reach);
        for (int x = lo.x; x <= hi.x; x++)
        for (int y = lo.y; y <= hi.y; y++)
        {
            var cell = new Vector2Int(x, y);
            if (!cityCells.TryGetValue(cell, out var bucket))
                cityCells[cell] = bucket = new List<int>();
            bucket.Add(id);
        }
    }

    internal float RoofClearance(Vector3 world, float normal)
    {
        Vector3 local = world - Planet.body.P;
        if (!NearBlocks(local, out var list))
            return normal;
        foreach (int id in list)
        {
            volumes[id].Query(local, 0.15f, out _, out float roof);
            if (roof >= -0.35f)
                normal = Mathf.Min(roof, normal);
        }
        return normal;
    }

    internal Vector3 ClearBuildings(Vector3 world)
    {
        Vector3 local = world - Planet.body.P,
            correction = Vector3.zero;
        if (!NearBlocks(local, out var list))
            return world;
        foreach (int id in list)
            if (volumes[id].Query(local + correction, 0.5f, out var move, out _))
                correction += move;
        return world + correction;
    }

    internal Vector3 ClearChase(Vector3 target, Vector3 eye)
    {
        // Walk the camera inward along its current view, including canopies.
        // Intersect the full line so thin signs still block a fast camera swing.
        if (HasSound)
            eye = ClearShopView(target, eye);
        Vector3 local = target - Planet.body.P,
            delta = eye - target;
        for (int i = 1; i <= 7; i++)
        {
            var point = local + delta * (i / 7f);
            if (!NearBlocks(point, out var list))
                continue;
            foreach (int id in list)
                if (volumes[id].Query(point, 0.155f, out _, out _))
                    return target + delta * Mathf.Max(0.14f, (i - 1) / 7f);
        }
        return eye;
    }
}
