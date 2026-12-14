using UnityEngine;
using Fx = RiftEffects;
using Kind = RiftEffects.Shape;

public sealed partial class DefenseGame
{
    static readonly string[] OmenNames = { "ROOT SNARE", "GLASS FAULT", "RIME BLOOM", "ARK PULSE" };

    // Patterns are fixed at the start of a tell. The pilot can block at contact
    // or move clear. All hit tests use the same centers as the projected rings.
    void TrialHazards(Trial t, float dt)
    {
        if (!t.Orbit && t.wave != 2)
            return;
        Vector3 source = Vector3.zero;
        if (t.Orbit)
        {
            var ark = civilUnits.Find(unit => unit.enemy && unit.index == 0 && unit.HP > 0);
            if (ark == null)
            {
                t.omen = 0;
                return;
            }
            source = Pos(ark.state);
        }
        else
        {
            var boss = surface.Current.foes.Find(unit => !unit.dead && unit.kind == 2);
            if (boss == null)
            {
                t.omen = 0;
                return;
            }
            source =
                boss.dragon != null
                    ? boss.view.Mouth
                    : boss.view.torso.TransformPoint(new Vector3(0, .2f, .7f));
        }
        t.nextHazard -= dt;
        if (t.nextHazard > 0)
            return;
        var color = t.round switch
        {
            0 => Fx.Red,
            1 => Fx.Amber,
            2 => Fx.Cyan,
            _ => Fx.Violet,
        };
        float r =
            t.Orbit ? 31
            : t.round == 1 ? 2.1f
            : 2.65f;
        if (t.omen <= 0)
        {
            t.omen = 1.58f;
            t.patterns++;
            t.nodes = t.round switch
            {
                0 => 4,
                1 => 7,
                2 => 6,
                _ => 1,
            };
            var fore = PlanetExpedition.SurfaceTangent(t.up, PilotPoint - source);
            var side = Vector3.Cross(t.up, fore);
            for (int i = 0; i < t.nodes; i++)
            {
                Vector3 offset = t.round switch
                {
                    0 => i == 0
                        ? Vector3.zero
                        : Quaternion.AngleAxis(120 * (i - 1), t.up) * fore * 5.25f,
                    1 => side * ((i - 3) * 3.94f),
                    2 => i == 0
                        ? Vector3.zero
                        : Quaternion.AngleAxis(72 * (i - 1) + 17, t.up) * fore * 4.8f,
                    _ => Vector3.zero,
                };
                t.nodesAt[i] = t.Orbit
                    ? PilotPoint + Vel(player) * .38f
                    : surface.GroundPoint(PilotPoint + offset, .17f);
            }
            voyagerAudio?.Cue("receiver", PilotPoint);
        }
        t.omen -= dt;
        if (t.omen > 0)
        {
            if ((int)(t.omen * 7) != (int)((t.omen + dt) * 7))
            {
                for (int i = 0; i < t.nodes; i++)
                    Plasma.Emit(Kind.Ring, t.nodesAt[i], source, t.up, color, r, .51f);
                Plasma.Emit(
                    Kind.Corona,
                    source,
                    source,
                    t.up,
                    color,
                    (t.Orbit ? 11 : 1.3f) * (1.95f - t.omen * .47f),
                    .29f
                );
                if (t.Orbit)
                    Plasma.Emit(Kind.Bolt, source, t.nodesAt[0], t.up, Fx.Red, 1.21f, .21f);
            }
            return;
        }
        bool impact = false;
        for (int i = 0; i < t.nodes; i++)
        {
            var p = t.nodesAt[i];
            if (t.Orbit)
            {
                Plasma.Emit(Kind.Spiral, source, p, t.up, color, 11, .67f);
                Plasma.Emit(Kind.Break, p, p, t.up, Fx.Violet, 36, 1.13f);
                impact = Vector3.Distance(p, PilotPoint) < r;
            }
            else
            {
                var d = Vector3.ProjectOnPlane(p - PilotPoint, t.up);
                impact |= d.sqrMagnitude <= r * r;
                StrikeTerrain(p, t.up, r);
                switch (t.round)
                {
                    case 0:
                        Plasma.Emit(Kind.Spiral, p, p + t.up * 3.25f, t.up, color, .37f, .47f);
                        break;
                    case 1:
                        Plasma.Emit(Kind.Break, p + t.up * .4f, p, t.up, color, 1.73f, .47f);
                        if (i > 0)
                            Plasma.Emit(Kind.Conduit, p, t.nodesAt[i - 1], t.up, color, 1.3f, .55f);
                        break;
                    case 2:
                        Plasma.Emit(
                            Kind.Conduit,
                            p,
                            p + t.up * 4.5f + Vector3.ProjectOnPlane(p - t.nodesAt[0], t.up) * .28f,
                            t.up,
                            color,
                            .31f,
                            .36f
                        );
                        Plasma.Emit(Kind.Ring, p, p, t.up, color, r, .88f);
                        break;
                }
            }
        }
        voyagerAudio?.Cue("unjoint", PilotPoint);
        if (impact)
            GroundDamage(16 + t.round * 4);
        t.nextHazard = t.Orbit ? 3.7f : 3.1f;
    }
}
