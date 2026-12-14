using UnityEngine;
using Shape = RiftEffects.Shape;

// Every third star system has a wild temperate planet. The intervening systems
// host a desert or ice nest away from their inhabited first planets.
public static class DragonAtlas
{
    public static bool Nest(int system, int ordinal) =>
        system >= 1 && system <= 30 && ordinal == system % 3;

    public static bool Nest(string key)
    {
        if (string.IsNullOrEmpty(key) || key.Length < 4 || key[0] != 'S' || key[^2] != 'P')
            return false;
        return int.TryParse(key.Substring(1, key.Length - 3), out var id)
            && Nest(id, key[^1] - '0');
    }

    public static string Name(SurfaceEcology.Biome biome) =>
        biome switch
        {
            SurfaceEcology.Biome.Arid => "CALDERA REX",
            SurfaceEcology.Biome.Frozen => "VEILFROST",
            _ => "BRIARWING",
        };
}

public sealed partial class SurfaceOperations
{
    public sealed class Dragon
    {
        internal enum Motion
        {
            Climb,
            Bank,
            Dive,
            Rest,
        }

        internal Motion state;
        internal float clock,
            turn = 1,
            height,
            bank;
        internal Vector3 launch,
            approach;
        internal int dives;
    }

    public string CreatureName(Foe f) =>
        f.glider ? GliderName(Species(f).biome)
        : f.dragon != null ? DragonAtlas.Name(Species(f).biome)
        : Species(f).name;

    void EquipDragon(Foe f)
    {
        if (
            f.kind == 0
            || f.relayTarget
            || Species(f).humanoid
            || !(game.ArenaBattle ? game.RealmBattle : DragonAtlas.Nest(Planet.key))
        )
            return;
        if (f.kind == 1)
        {
            f.glider = true;
            f.attacking = false;
            f.omen = f.windup = 0;
            return;
        }
        if (f.dragon != null)
            return;
        // The saved position is planet-local. A restored airborne dragon resumes with a fresh
        // approach, never an invisible pending hit or a stale target in the old reference frame.
        f.dragon = new Dragon { turn = ((int)Planet.body.seed & 1) == 0 ? 1 : -1 };
        f.omen = f.windup = f.surge = 0;
        f.attacking = false;
        f.velocity = Vector3.zero;
    }

    void DragonStep(Foe f, Vector3 target, float dt)
    {
        var d = f.dragon;
        var species = Species(f);
        var p = World(f);
        var up = Up(p);
        var scale = HuntSize(f);
        var heading = PlanetExpedition.SurfaceTangent(up, target - p);
        var side = Vector3.Cross(up, heading) * d.turn;
        var color = Strain(species);
        float orbit = game.RealmBattle ? 15f : 12f;
        float climb = scale * 2.61f;
        float altitude = Vector3.Dot(p - GroundPoint(p, 1.15f), up);
        float radius =
            species.biome == SurfaceEcology.Biome.Frozen ? 3.8f
            : species.biome == SurfaceEcology.Biome.Arid ? 3.45f
            : 3.12f;
        d.clock += dt;
        Vector3 next = p;
        float roll = 0;

        // A charged stagger during the tell wins a grounded damage window.
        if (d.state == Dragon.Motion.Dive && (f.stun > 0 || f.omen <= 0))
        {
            d.state = Dragon.Motion.Rest;
            d.clock = 0;
            f.omen = 0;
        }
        switch (d.state)
        {
            case Dragon.Motion.Climb:
            case Dragon.Motion.Bank:
                bool rising = d.state == Dragon.Motion.Climb;
                var offset = Vector3.ProjectOnPlane(target - p, up);
                float sign = Mathf.Clamp((offset.magnitude - orbit) * .74f, -6, 7);
                var drift = heading * sign + side * (rising ? 3.1f : 7.8f);
                float level = climb + Mathf.Sin(Current.age * 1.95f) * .78f;
                next += drift * dt + up * Mathf.Clamp((level - altitude) * 2.9f, -7, 8) * dt;
                roll = d.turn * (rising ? 7 : 19);
                if (rising && d.clock > 1.41f)
                {
                    d.state = Dragon.Motion.Bank;
                    d.clock = 0;
                }
                if (!rising && d.clock > 1.83f && f.stun <= 0 && offset.magnitude < 23)
                {
                    d.state = Dragon.Motion.Dive;
                    f.omen = 1.48f;
                    f.mark = GroundPoint(target, .13f) - Planet.body.P;
                    d.launch = next - Planet.body.P;
                    d.approach = heading;
                    d.clock = 0;
                    d.dives++;
                }
                break;
            case Dragon.Motion.Dive:
                f.omen = Mathf.Max(0, f.omen - dt);
                float a = 1 - f.omen / 1.48f;
                Vector3 aim = f.mark + Planet.body.P;
                var finish = GroundPoint(aim - d.approach * (scale * 1.72f), 1.15f);
                next = Vector3.Lerp(
                    d.launch + Planet.body.P,
                    finish,
                    Mathf.SmoothStep(0, 1, a * a)
                );
                heading = d.approach;
                if ((int)(d.clock * 12) != (int)((d.clock - dt) * 12))
                {
                    game.Plasma.Emit(Shape.Ring, aim, aim, up, color, radius, .24f);
                    game.Plasma.Emit(
                        Shape.Corona,
                        f.view.Mouth,
                        aim,
                        up,
                        color,
                        .37f + .89f * a,
                        .22f
                    );
                }
                if (f.omen <= 0)
                {
                    f.view.Strike();
                    game.Plasma.Emit(Shape.Conduit, f.view.Mouth, aim, up, color, 1.22f, .39f);
                    game.Plasma.Emit(Shape.Break, aim + up * .48f, aim, up, color, radius, .72f);
                    if (
                        Vector3.ProjectOnPlane(target - aim, up).magnitude < radius
                        && Vector3.Distance(target, aim) < radius + 1.7f
                    )
                        game.GroundDamage(species.damage * .83f);
                    d.state = Dragon.Motion.Rest;
                    d.clock = 0;
                }
                break;
            case Dragon.Motion.Rest:
                next -= up * Mathf.Min(altitude, dt * 10);
                if (d.clock > 2.08f && f.stun <= 0)
                {
                    d.state = Dragon.Motion.Climb;
                    d.turn *= -1;
                    d.clock = 0;
                }
                break;
        }
        // Track the local terrain even where the archive sits on a ridge.
        var floor = GroundPoint(next, 1.15f);
        d.height = Mathf.Max(0, Vector3.Dot(next - floor, up));
        next = floor + up * d.height;
        f.local = next - Planet.body.P;
        f.velocity = (next - p) / Mathf.Max(.001f, dt);
        d.bank = Mathf.Lerp(d.bank, roll, dt * 5);
        f.view.root.position = Thorax(f);
        f.view.root.rotation = Quaternion.Slerp(
            f.view.root.rotation,
            Quaternion.LookRotation(heading, up),
            dt * 6.9f
        );
        f.view.flight = Mathf.SmoothStep(0, 1, Mathf.Clamp01(d.height / (scale * 1.04f)));
        f.view.bank = d.bank;
        f.view.Animate(Current.age, 0, f.omen > 0 ? 1 - f.omen / 1.48f : 0, f.hurt, false);
    }

    void SettleDragon(Foe f, float dt)
    {
        var p = World(f);
        var floor = GroundPoint(p, 1.15f);
        var next = Vector3.MoveTowards(p, floor, dt * (4 + f.deadAge * 19));
        f.local = next - Planet.body.P;
        f.view.root.position = Thorax(f);
        f.view.flight = Mathf.MoveTowards(f.view.flight, 0, dt * 1.8f);
    }
}
