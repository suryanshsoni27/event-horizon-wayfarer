using System.Collections.Generic;
using UnityEngine;
using F = RoverMesh.Finish;

// All anchors are in the same surveyed coordinates as the quay's walkable paving.
// The branch changes when the player loads a different campaign. Ordinary phase changes
// switch the live circuit and the removable reel without rebuilding geometry or crowds.
public sealed partial class FirstLightQuay
{
    public Vector3 ReliefTable => V(5.25f, 0, 18.95f);
    public Vector3 RecorderWinch => V(-11, 0, 40.65f);
    public bool SupplyGridLive => liveCircuit && liveCircuit.gameObject.activeInHierarchy;
    public bool WireReelPresent => wireReel && wireReel.gameObject.activeInHierarchy;
    public int ReliefCount => marketOutcome == 1 ? reliefStaff.Count : 0;

    readonly List<DawnportCrowd.Rig> reliefStaff = new List<DawnportCrowd.Rig>(4);
    readonly List<Light> reliefLights = new List<Light>(4);
    readonly List<UnityEngine.Object> reliefAssets = new List<UnityEngine.Object>();
    int marketOutcome,
        reliefBoundsStart,
        reliefBoundsCount,
        reliefTriangles;
    float afterSeconds;
    Transform aftermath,
        liveCircuit,
        deadCircuit,
        wireReel,
        rotor,
        stationNeedle;
    Transform firstAid,
        mealService;
    Material notices;

    static readonly F RescueOchre = Coat(225, 92, 46, 0.03f, 0.32f, 3),
        RescueTeal = Coat(30, 104, 95, 0.04f, 0.38f, 3),
        RescueBand = Coat(245, 183, 77, 0.22f, 0.65f),
        IndigoIron = Coat(29, 44, 54, 0.44f, 0.61f, 6),
        GreenBulb = Coat(120, 243, 191, 0.05f, 0.48f, 0, 2.4f),
        WarningBulb = Coat(244, 97, 38, 0.02f, 0.58f, 0, 1.9f),
        ColdIndicator = Coat(81, 193, 228, 0.03f, 0.53f, 0, 1.65f);

    public void ShowAftermath(int disposition, int phase)
    {
        int requested = disposition == 1 || disposition == 2 ? disposition : 0;
        if (marketOutcome != requested)
        {
            DisposeAftermath();
            if (requested == 0)
                return;
            marketOutcome = requested;
            reliefBoundsStart = solids.Count;
            int before = owned.Count;
            int baseTriangles = Triangles;
            aftermath = Node(
                Root,
                requested == 1 ? "Quay Mutual / relief station" : "Pier Seven / last watch",
                Vector3.zero
            );
            liveCircuit = Node(aftermath, "Grid restored", Vector3.zero);
            deadCircuit = Node(aftermath, "Standby supply", Vector3.zero);
            notices = Own(new Material(tradeMaterial));
            notices.SetTexture("_Prints", Resources.Load<Texture2D>("FirstLight/AftermathNotices"));
            if (requested == 1)
                BuildMutual();
            else
                BuildNightWatch();
            reliefBoundsCount = solids.Count - reliefBoundsStart;
            reliefTriangles = Triangles - baseTriangles;
            for (int i = before; i < owned.Count; i++)
                reliefAssets.Add(owned[i]);
            blocks.Clear();
            IndexSolids();
        }
        if (!aftermath)
            return;
        bool online = phase >= 3;
        if (liveCircuit.gameObject.activeSelf != online)
            liveCircuit.gameObject.SetActive(online);
        if (deadCircuit.gameObject.activeSelf == online)
            deadCircuit.gameObject.SetActive(!online);
        if (online && marketOutcome == 1)
            SetClinicCircuit(3);
        if (wireReel && wireReel.gameObject.activeSelf != (phase < 2))
            wireReel.gameObject.SetActive(phase < 2);
    }

    public void SetClinicCircuit(int completed)
    {
        if (marketOutcome != 1)
            return;
        if (firstAid.gameObject.activeSelf != (completed >= 1))
            firstAid.gameObject.SetActive(completed >= 1);
        if (mealService.gameObject.activeSelf != (completed >= 2))
            mealService.gameObject.SetActive(completed >= 2);
    }

    public void TickAftermath(float dt)
    {
        if (!aftermath)
            return;
        afterSeconds += Mathf.Max(0, dt);
        if (marketOutcome == 1)
        {
            TendClinic(dt);
            if (rotor && SupplyGridLive)
                rotor.localRotation = Quaternion.AngleAxis(-afterSeconds * 494, Z);
        }
        else
        {
            if (rotor)
                rotor.localRotation = Quaternion.AngleAxis(
                    32 + 20 * Mathf.Sin(afterSeconds * 0.47f),
                    U
                );
            TendReceivers(dt);
            if (wireReel && WireReelPresent)
                wireReel.localRotation = Quaternion.AngleAxis(-afterSeconds * 33, Z);
            if (stationNeedle)
            {
                float sweep =
                    Mathf.Sin(afterSeconds * 3.45f) + 0.42f * Mathf.Sin(afterSeconds * 9.67f);
                stationNeedle.localRotation = Quaternion.AngleAxis(
                    WireReelPresent ? sweep * 24 : 48,
                    Z
                );
            }
        }
    }

    void DisposeAftermath()
    {
        if (marketOutcome == 0)
            return;
        foreach (var worker in reliefStaff)
            worker.Dispose();
        reliefStaff.Clear();
        mutualWardrobe?.Dispose();
        mutualWardrobe = null;
        foreach (var light in reliefLights)
            lamps.Remove(light);
        reliefLights.Clear();
        if (aftermath)
        {
            aftermath.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(aftermath.gameObject);
        }
        foreach (var asset in reliefAssets)
        {
            owned.Remove(asset);
            if (asset)
                UnityEngine.Object.Destroy(asset);
        }
        reliefAssets.Clear();
        solids.RemoveRange(reliefBoundsStart, reliefBoundsCount);
        Triangles -= reliefTriangles;
        blocks.Clear();
        IndexSolids();
        marketOutcome = 0;
        afterSeconds = 0;
        aftermath = liveCircuit = deadCircuit = wireReel = rotor = stationNeedle = null;
        firstAid = mealService = null;
        notices = null;
    }

    void Practical(Transform parent, Vector3 at, Color tint, float range, float output)
    {
        Lamp(at, tint, range, output);
        var lamp = lamps[lamps.Count - 1];
        lamp.transform.SetParent(parent, false);
        reliefLights.Add(lamp);
    }

    // All 16 physical labels share one atlas and the same trade-quarter material.
    static void Notice(
        RoverMesh m,
        Vector3 center,
        Vector3 facing,
        float w,
        float h,
        int tile,
        float light = 0
    )
    {
        var right = Vector3.Cross(U, facing).normalized;
        m.Box(
            center - facing * 0.035f,
            V(w + 0.052f, h + 0.052f, 0.058f),
            IndigoIron,
            Quaternion.LookRotation(facing)
        );
        m.Mark(
            center,
            right * (w * 0.5f),
            U * (h * 0.5f),
            tile % 4,
            tile / 4,
            Coat(255, 255, 255, 0.07f, 0.43f, 5, light)
        );
    }

    // Lamp sizes and pitch change between spans. Both the cable and lantern bodies
    // are batched into one mesh, with only a few nearby shadowless light sources.
    static void Garland(RoverMesh m, Vector3 a, Vector3 b, int count, float sag, bool coast)
    {
        Vector3 At(float t) => Vector3.Lerp(a, b, t) - U * (4 * sag * t * (1 - t));
        for (int i = 0; i < count * 2; i++)
            m.Bar(At(i / (count * 2f)), At((i + 1) / (count * 2f)), 0.014f, Ink, 5);
        for (int i = 0; i < count; i++)
        {
            var anchor = At((i + 0.5f) / count);
            float size = 0.135f + 0.023f * (i % 3);
            var center = anchor - U * (0.31f + 0.065f * Mathf.Sin(i * 1.8f));
            m.Bar(anchor, center + U * size, 0.012f, Ink, 5);
            F glaze = coast
                ? i % 3 == 1
                    ? Warm
                    : WarningBulb
                : i % 3 == 1
                    ? GreenBulb
                    : ColdIndicator;
            m.Turned(
                center,
                new[]
                {
                    new Vector2(size * 0.52f, -size * 1.08f),
                    new Vector2(size * 0.92f, -size * 0.61f),
                    new Vector2(size, 0.15f * size),
                    new Vector2(size * 0.96f, 0.59f * size),
                    new Vector2(size * 0.54f, size * 1.07f),
                },
                10,
                glaze
            );
            foreach (int side in new[] { -1, 1 })
            {
                var cap = center + U * (size * side * 1.10f);
                m.Bar(cap - U * 0.022f, cap + U * 0.022f, size * 0.55f, DarkCopper, 9);
                m.Lens(cap + U * (side * 0.023f), U * side, size * 0.55f, Brass, 9);
            }
            m.Bar(
                center - U * size * 1.17f,
                center - U * size * 1.66f,
                0.02f,
                coast ? Coral : Aqua,
                5
            );
        }
    }

    static void HungMessage(
        RoverMesh m,
        Vector3 hinge,
        Vector3 face,
        int tile,
        float width,
        float height,
        float light = 0
    )
    {
        Vector3 side = Vector3.Cross(U, face);
        foreach (float sign in new[] { -1f, 1f })
        {
            var at = hinge + side * sign * width * 0.39f;
            m.Bar(at, at - U * 0.29f, 0.019f, Brass, 6);
        }
        Notice(m, hinge - U * (height * 0.5f + 0.22f), face, width, height, tile, light);
    }
}
