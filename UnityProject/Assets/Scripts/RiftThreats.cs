using UnityEngine;
using Fx = RiftEffects;
using Kind = RiftEffects.Shape;

public sealed partial class DefenseGame
{
    RiftEffects fieldFX;
    internal RiftEffects Plasma => fieldFX ??= new RiftEffects();

    void EndRiftArt()
    {
        fieldFX?.Dispose();
        fieldFX = null;
        courier?.Dispose();
        courier = null;
        if (outsideFarPlane > 0 && cam)
            cam.farClipPlane = outsideFarPlane;
        outsideFarPlane = 0;
        if (terrainBelowBasin)
            terrainBelowBasin.CoverWithBasin(false);
        terrainBelowBasin = null;
        basin?.Dispose();
        basin = null;
    }

    void PresentRift(float dt)
    {
        fieldFX?.Tick(cam, paused ? 0 : dt, quality, preferences == null || preferences.motion);
    }

    // Native fleet positions are sampled after integration. The bright tail
    // follows actual velocity while the two engine wakes follow hull attitude.
    void ShowCivilWake(CivilUnit u, float dt)
    {
        if (dt <= 0)
            return;
        Vector3 p = Pos(u.state);
        if ((p - Pos(player)).sqrMagnitude > 850 * 850)
            return;
        bool ark = u.war.flagship && u.enemy && u.index == 0;
        float k = ark ? 2.1f : 1;
        Vector3 back = -u.root.forward;
        float length = k * (6 + Vel(u.state).magnitude * .47f);
        var color = u.enemy ? Fx.Violet : Fx.Cyan;
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var nozzle = p + k * (u.root.right * sign * 2.15f + back * 5.32f);
            Plasma.Emit(Kind.Bolt, nozzle + back * length, nozzle, u.root.up, color, k * 1.04f, dt);
        }
        if (
            u.HP < (ark ? 440 : 48)
            && Mathf.FloorToInt(u.war.nativeClock * 9)
                != Mathf.FloorToInt((u.war.nativeClock - dt) * 9)
        )
            Plasma.Emit(
                Kind.Impact,
                p + u.root.right * 4 * k,
                p,
                u.root.up,
                Fx.Amber,
                2.9f * k,
                .29f
            );
    }
}

public sealed partial class SurfaceOperations
{
    internal static Color Strain(SurfaceEcology.Species s) =>
        s.biome switch
        {
            SurfaceEcology.Biome.Frozen => Fx.Cyan,
            SurfaceEcology.Biome.Arid => Fx.Amber,
            _ => Fx.Red,
        };

    static float WarningSpan(Foe f, SurfaceEcology.Species s) =>
        f.kind == 2
            ? 1.48f
            : s.biome switch
            {
                SurfaceEcology.Biome.Arid => .86f,
                SurfaceEcology.Biome.Frozen => 1.33f,
                _ => 1.03f,
            };

    // Lock the position at the start of the warning. A sidestep stays useful
    // through the entire buildup, and an interrupt cancels the attack.
    bool PredatorStep(
        Foe f,
        SurfaceEcology.Species s,
        Vector3 p,
        Vector3 up,
        float range,
        float dt,
        ref Vector3 motion
    )
    {
        if (f.stun > 0 || f.relayTarget || f.attacking)
        {
            f.omen = 0;
            return false;
        }
        if (f.cast != null && f.view != null)
            return HeavyHunt(f, p, up, range, dt, ref motion);
        bool ice = s.biome == SurfaceEcology.Biome.Frozen,
            sand = s.biome == SurfaceEcology.Biome.Arid;
        float span = WarningSpan(f, s);
        if (f.surge > 0)
        {
            f.surge -= dt;
            var d = Vector3.ProjectOnPlane(f.mark + Planet.body.P - p, up);
            // The stinger accelerates straight through. Ice stops slowly, while
            // the stalker hooks back towards the opening after its shoulder feint.
            motion = Vector3.ClampMagnitude(
                d * (ice ? 3.1f : 6),
                sand ? 17
                    : ice ? 9
                    : 13
            );
            if (!sand && !ice)
                motion +=
                    Vector3.Cross(up, motion)
                    * (.88f * f.surge * (f.view?.instinct > .5f ? 1 : -1));
            return true;
        }
        if (f.omen <= 0)
        {
            if (
                f.kind == 1
                || f.cooldown > 0
                || f.nextOmen > 0
                || range > 23
                || range < (f.kind == 2 ? 5.4f : 4.8f)
            )
                return false;
            f.omen = span;
            f.mark = ground.Focus - Planet.body.P;
        }
        float t = Mathf.Clamp01(1 - f.omen / span);
        var point = GroundPoint(f.mark + Planet.body.P, 0.19f);
        if (f.kind == 0)
        {
            var face = PlanetExpedition.SurfaceTangent(up, point - p);
            float weight = Mathf.Sin(Mathf.PI * t);
            float hand = f.view?.instinct > .5f ? 1 : -1;
            motion =
                sand ? face * (-weight * 2.8f)
                : ice ? face * (1.5f * weight)
                : Vector3.Cross(up, face) * (hand * 4.1f * weight);
        }
        float radius =
            f.kind == 0
                ? (
                    sand ? 1.91f
                    : ice ? 2.76f
                    : 2.35f
                )
            : ice ? 4.5f
            : sand ? 3.5f
            : 3.95f;
        var color = Strain(s);
        if ((int)(f.omen * 10) != (int)((f.omen - dt) * 10))
        {
            game.Plasma.Emit(Kind.Ring, point, point, up, color, radius, .35f);
            game.Plasma.Emit(
                Kind.Intake,
                f.view != null ? f.view.Mouth : p,
                p,
                up,
                color,
                0.45f + t,
                .24f
            );
        }
        f.omen -= dt;
        if (f.omen > 0)
            return true;
        f.nextOmen = f.kind == 2 ? 5 : 7;
        f.cooldown = 1.32f;
        f.view?.Strike();
        var mouth = f.view != null ? f.view.Mouth : p;
        if (f.kind == 0)
        {
            var lunge = Vector3.ProjectOnPlane(point - p, up);
            f.velocity += Vector3.ClampMagnitude(
                lunge * 2.8f,
                sand ? 17
                    : ice ? 8
                    : 13
            );
            f.surge =
                sand ? .54f
                : ice ? .66f
                : .45f;
        }
        game.Plasma.Emit(
            ice ? Kind.Spiral
                : sand ? Kind.Conduit
                : Kind.Volley,
            mouth,
            point,
            up,
            color,
            f.kind == 2 ? 1.12f : .55f,
            .46f
        );
        game.Plasma.Emit(Kind.Break, point + up * .62f, point, up, color, radius, .78f);
        if (f.kind == 2)
        {
            BeginEcho(f, point, point - p, up);
            for (int j = 0; j < 6; j++)
            {
                Vector3 a =
                    point
                    + Quaternion.AngleAxis(j * 60, up)
                        * PlanetExpedition.SurfaceTangent(up, Vector3.right)
                        * radius
                        * .72f;
                a = GroundPoint(a, .08f);
                game.Plasma.Emit(
                    Kind.Conduit,
                    a,
                    a
                        + up
                            * (
                                ice ? 4.85f
                                : sand ? 1.6f
                                : 2.74f
                            ),
                    up,
                    color,
                    .41f,
                    .52f
                );
            }
        }
        if (
            Vector3.ProjectOnPlane(ground.Focus - point, up).magnitude < radius
            && Vector3.Distance(ground.Focus, point) < radius + 1.7f
        )
            game.GroundDamage(s.damage * (f.kind == 2 ? 0.86f : 0.72f));
        return true;
    }
}
