using UnityEngine;
using Shape = RiftEffects.Shape;

// On dragon worlds the ranged wildlife slot belongs to a ray. Relay attacks and
// inhabited settlements keep their original defenders and movement.
public sealed partial class SurfaceOperations
{
    static string GliderName(SurfaceEcology.Biome b) =>
        b switch
        {
            SurfaceEcology.Biome.Frozen => "GLASS MANTA",
            SurfaceEcology.Biome.Arid => "ASH KITE",
            _ => "ORCHID RAY",
        };

    bool CoverFlank(
        Foe f,
        SurfaceEcology.Species species,
        Vector3 p,
        Vector3 up,
        float gap,
        ref Vector3 motion
    )
    {
        if (
            f.kind != 0
            || !game.RealmBattle
            || f.stun > 0
            || f.attacking
            || f.omen > 0
            || f.surge > 0
            || gap < 3.1f
        )
            return false;
        foreach (var leader in Current.foes)
        {
            if (leader.dead || leader.dragon == null)
                continue;
            if (leader.dragon.state == Dragon.Motion.Rest && leader.dragon.clock > .56f)
                return false;
            var towards = PlanetExpedition.SurfaceTangent(up, World(leader) - ground.Focus);
            var wing = Vector3.Cross(up, towards);
            float flank = Vector3.Dot(wing, p - ground.Focus) > 0 ? 1 : -1;
            var post = ground.Focus + towards * 3 + flank * wing * 7.7f;
            motion = Vector3.ClampMagnitude(
                Vector3.ProjectOnPlane(post - p, up) * 1.86f,
                species.speed * 1.46f
            );
            return true;
        }
        return false;
    }

    void SentryStep(Foe f, Vector3 target, float dt)
    {
        var species = Species(f);
        Vector3 p = World(f),
            up = Up(p);
        var dir = PlanetExpedition.SurfaceTangent(up, target - p);
        float gap = Vector3.ProjectOnPlane(target - p, up).magnitude;
        float phase = Current.age + f.view.instinct * 9;
        var cross = Vector3.Cross(up, dir);
        bool fire = species.biome == SurfaceEcology.Biome.Arid;
        bool ice = species.biome == SurfaceEcology.Biome.Frozen;
        var weave =
            fire ? Mathf.Sin(phase * 2.27f)
            : ice ? Mathf.Cos(phase * .69f)
            : Mathf.Sin(phase * 1.14f);
        var drift =
            gap > 42
                ? Vector3.zero
                : dir * Mathf.Clamp((gap - 11) * .58f, -3, 5) + cross * (weave * 4.1f);
        if (f.stun > 0)
            f.attacking = false;
        if (!f.attacking && f.cooldown <= 0 && gap < 18 && f.stun <= 0 && Current.age > 6)
        {
            f.attacking = true;
            f.windup = species.windup;
            f.mark = target - Planet.body.P;
        }
        if (f.attacking || f.stun > 0)
            drift = Vector3.zero;
        var level =
            f.stun > 0 ? .82f
            : fire ? 1.94f + Mathf.Abs(weave) * 1.19f
            : ice ? 3.56f + weave * 1.22f
            : 2.62f + Mathf.Sin(phase * 2) * .77f;
        var floor = GroundPoint(p + drift * dt, 1.15f);
        float height = Mathf.MoveTowards(
            Mathf.Max(0, Vector3.Dot(p - floor, up)),
            level,
            dt * 4.7f
        );
        var next = floor + up * height;
        f.local = next - Planet.body.P;
        f.velocity = (next - p) / Mathf.Max(dt, .001f);
        f.view.root.position = Thorax(f);
        f.view.root.rotation = Quaternion.Slerp(
            f.view.root.rotation,
            Quaternion.LookRotation(dir, up),
            dt * 6
        );
        f.view.bank = weave * 22;
        f.view.Animate(
            Current.age,
            0,
            f.attacking ? 1 - f.windup / species.windup : 0,
            f.hurt,
            false
        );
        if (!f.attacking)
            return;
        f.windup -= dt;
        var point = f.mark + Planet.body.P;
        var at = f.view.Mouth;
        if ((int)((f.windup + dt) * 12) != (int)(f.windup * 12))
            game.Plasma.Emit(Shape.Corona, at, at, up, Strain(species), .53f, .21f);
        if (f.windup > 0)
            return;
        f.attacking = false;
        f.cooldown = species.cooldown;
        f.view.Strike();
        Volley(at, point, up, species, true);
    }

    void Volley(Vector3 at, Vector3 point, Vector3 up, SurfaceEcology.Species species, bool glider)
    {
        // Each projectile uses the native gravity solver. Freeze the aim on windup.
        var side = Vector3.Cross(up, PlanetExpedition.SurfaceTangent(up, point - at));
        switch (species.biome)
        {
            case SurfaceEcology.Biome.Arid:
                float span = glider ? 2.47f : 3.2f;
                AcidShot(at, point, species);
                AcidShot(at, point + side * span, species);
                AcidShot(at, point - side * span, species);
                break;
            case SurfaceEcology.Biome.Frozen:
                // Crossing trajectories. A lateral dodge must clear both tusks.
                AcidShot(at - side * .47f, point + side * .71f, species);
                AcidShot(at + side * .47f, point - side * .71f, species);
                break;
            default:
                AcidShot(at, point, species);
                break;
        }
    }
}

public sealed partial class SurfaceArt
{
    void GrowFins(CreatureView view)
    {
        view.skull.localScale = new Vector3(.67f, .59f, .706f);
        view.skull.localPosition = new Vector3(0, .015f, .473f);
        view.fins = new Transform[2];
        for (int j = 0; j < 2; j++)
        {
            int sign = j == 0 ? -1 : 1;
            var fin = JointMotion.Joint(
                "Pectoral sail",
                view.torso,
                new Vector3(sign * .34f, .031f, .088f)
            );
            MeshObject(
                "Scalloped ray fin",
                fin,
                FaunaMesh(view.species, 12),
                Hide()
            ).transform.localScale = new Vector3(sign, 1, 1);
            view.fins[j] = fin;
        }
        var baseJoint = view.torso;
        for (int j = 0; j < 7; j++)
        {
            var link = JointMotion.Joint(
                "Ray rudder",
                baseJoint,
                Vector3.back * (j == 0 ? 1.102f : .519f)
            );
            MeshObject("Caudal vane", link, FaunaMesh(view.species, 11), Hide());
            link.localScale = Vector3.one * (j == 0 ? .814f : .872f);
            view.tail.Add(link);
            baseJoint = link;
        }
    }

    public sealed partial class CreatureView
    {
        internal Transform[] fins;

        internal void AdaptToNest(int seed)
        {
            // Stable per planet. Preserve both telegraph colours and the gameplay body radius.
            float k = Mathf.Repeat(seed * .618034f, 1);
            block.SetVector(
                "_Morph",
                new Vector4(.73f + .57f * k, 1.13f - .36f * k, .82f + .41f * Mathf.Sin(seed), 0)
            );
            foreach (var member in wings ?? fins)
                member.localScale = new Vector3(.91f + .19f * k, 1, 1.124f - .21f * k);
            skull.localScale *= .94f + .16f * k;
        }

        void Swim(float time, float windup, float collapse)
        {
            float beat =
                time
                    * (
                        species.biome == SurfaceEcology.Biome.Frozen ? 3.31f
                        : species.biome == SurfaceEcology.Biome.Arid ? 7.43f
                        : 5.64f
                    )
                + instinct * 8;
            torso.localRotation = Quaternion.Euler(
                6 + Mathf.Cos(beat) * 3,
                0,
                bank + 76 * collapse
            );
            for (int j = 0; j < 2; j++)
                fins[j].localRotation = Quaternion.Euler(
                    0,
                    0,
                    (j == 0 ? -1 : 1) * (Mathf.Sin(beat) * 26 + windup * 27)
                );
            for (int i = 0; i < tail.Count; i++)
                tail[i].localRotation = Quaternion.Euler(
                    Mathf.Sin(beat - i * .8f) * 12,
                    Mathf.Sin(time * 2.1f - i * .54f) * 13,
                    0
                );
        }
    }
}
