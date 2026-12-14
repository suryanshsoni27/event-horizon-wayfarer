using UnityEngine;

// Independent one-roost encounters. All long-lived state is the best clear count.
// The ordinary world, encounter objects and FX are torn down between planets by StartTrial.
public sealed partial class DefenseGame
{
    const string DragonRecord = "Wayfarer.DragonRealms.best";
    int reviewRecord;
    int BestRealm => voyagerQA ? reviewRecord : PlayerPrefs.GetInt(DragonRecord, 0);

    void RecordRealm(int depth)
    {
        if (depth <= BestRealm)
            return;
        if (voyagerQA)
        {
            reviewRecord = depth;
            return;
        }
        PlayerPrefs.SetInt(DragonRecord, depth);
        PlayerPrefs.Save();
    }

    static int RealmIndex(int depth)
    {
        // Coprime strides make each 30-stop circuit a permutation. Rotate the entry point per circuit.
        int stop = depth - 1;
        int climate = stop % 3;
        int group = (stop % 30 / 3 * 7 + 1 + stop / 30 % 10 * 3) % 10;
        int system = 3 * group + (climate == 0 ? 3 : climate);
        return system * 4 + climate;
    }

    void BeginRoost(Trial t)
    {
        t.wave = 2;
        var foe = surface.Spawn(2, t.center + t.forward * 9);
        if (foe == null || foe.dragon == null)
        {
            Debug.LogError("Failed to populate dragon nest on " + surface.Planet.key);
            LeaveTrial();
            return;
        }
        t.mark = foe;
        foe.view.root.rotation = Quaternion.LookRotation(-t.forward, t.up);
        foe.hp = foe.maxHp *= 1.33f + Mathf.Min(1.38f, (t.realm - 1) * .066f);
        // Give the dive and its delayed footprint a clear first reading.
        t.nextHazard = 6.55f;
        if (t.realm > 1)
            Escort(t, 0, -1);
        if (t.realm > 4)
            Escort(t, 1, 1);
    }

    void Escort(Trial t, int role, int flank)
    {
        var side = Vector3.Cross(t.up, t.forward) * flank;
        var f = surface.Spawn(
            role,
            t.center + side * (8 + t.realm % 4) + t.forward * (role == 0 ? 0 : 6)
        );
        if (f == null)
            return;
        f.view.root.rotation = Quaternion.LookRotation(-t.forward, t.up);
        f.cooldown = 1.21f;
        f.nextOmen = 1.84f;
        f.hp = f.maxHp *= 1.24f + Mathf.Min(t.realm * .036f, .73f);
        Plasma.Emit(
            RiftEffects.Shape.Rift,
            surface.World(f),
            t.center,
            t.up,
            RiftEffects.Violet,
            3,
            .78f
        );
    }

    void Reinforce(Trial t)
    {
        if (t.reinforced)
            return;
        foreach (var f in surface.Current.foes)
        {
            if (f.dragon == null || f.dead || f.hp > f.maxHp * .56f)
                continue;
            t.reinforced = true;
            Escort(t, t.realm % 2, t.realm % 2 == 1 ? 1 : -1);
            if (t.realm >= 7)
                Escort(t, 1 - t.realm % 2, t.realm % 2 == 1 ? -1 : 1);
            TrialCaption("NEST GUARD", 0);
            break;
        }
    }
}
