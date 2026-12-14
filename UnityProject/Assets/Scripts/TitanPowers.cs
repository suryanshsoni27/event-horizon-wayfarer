using UnityEngine;
using Biome = SurfaceEcology.Biome;
using Shape = RiftEffects.Shape;

public sealed partial class SurfaceOperations
{
    // A single cast survives a floating-origin shift. Its footprint is frozen at
    // impact, never recomputed under a dodging player. Stagger cancels the chain.
    internal sealed class Echo
    {
        internal readonly Vector3[] nodes = new Vector3[8];
        internal int count,
            fired;
        internal float remaining,
            radius,
            interval,
            refresh;
        internal bool hit;
        internal Biome biome;
        internal bool airborne;
        internal bool Active => fired < count;
        internal string Name =>
            airborne
                ? biome switch
                {
                    Biome.Arid => "FIRE WAKE",
                    Biome.Frozen => "ICE CAGE",
                    _ => "BACKDRAFT",
                }
                : biome switch
                {
                    Biome.Arid => "FAULT LINE",
                    Biome.Frozen => "ICE CAGE",
                    _ => "BRIAR LASH",
                };

        internal bool Contains(Vector3 point, Vector3 up, int node)
        {
            Vector3 delta = point - nodes[node];
            return Mathf.Abs(Vector3.Dot(delta, up)) < 3.6f
                && Vector3.ProjectOnPlane(delta, up).sqrMagnitude < radius * radius;
        }
    }

    void BeginEcho(Foe f, Vector3 mark, Vector3 direction, Vector3 up)
    {
        if (f.dead || f.stun > 0 || f.relayTarget)
            return;
        var e = f.echo ??= new Echo();
        e.biome = Species(f).biome;
        e.airborne = f.dragon != null;
        bool frost = e.biome == Biome.Frozen;
        bool sand = e.biome == Biome.Arid;
        e.count = frost ? 8 : 5;
        e.interval =
            frost ? 0
            : sand ? .158f
            : .215f;
        e.radius =
            frost ? 2.14f
            : sand ? 1.97f
            : 1.83f;
        e.remaining = frost ? 1.19f : .78f;
        e.refresh = 0;
        e.fired = 0;
        e.hit = false;
        var forward = PlanetExpedition.SurfaceTangent(up, direction);
        var side = Vector3.Cross(up, forward);
        for (int i = 0; i < e.count; i++)
        {
            // Step across the fissure, go inside the crown of ice, or
            // dodge away from the staggered scythe of the thorn family.
            Vector3 offset =
                frost ? Quaternion.AngleAxis(45 * i, up) * forward * 5.25f
                : sand ? forward * ((i - 1) * 3.23f)
                : side * ((i - 2) * 3.04f) + forward * (.53f * (i - 2) * (i - 2));
            if (e.airborne && !frost)
            {
                // A return stroke traverses the diagonal in reverse. A fire
                // wake instead sweeps the escape lanes behind the fan.
                float k = i - 2;
                offset = sand
                    ? side * (k * 2.77f) + forward * (3.85f - .34f * k * k)
                    : -side * (k * 2.52f * f.cast.hand) + forward * (k * 1.32f);
            }
            else if (!e.airborne && frost)
                offset = Quaternion.AngleAxis(45 * i, up) * forward * 6.05f;
            e.nodes[i] = GroundPoint(mark + offset, .17f) - Planet.body.P;
        }
    }

    void AdvanceEcho(Foe f, float dt)
    {
        var e = f.echo;
        if (e == null || !e.Active)
            return;
        if (f.stun > 0 || f.dead || f.view == null)
        {
            e.count = 0;
            return;
        }
        var species = Species(f);
        var tint = Strain(species);
        var origin = Planet.body.P;
        e.remaining -= dt;
        e.refresh -= dt;
        if (e.refresh <= 0)
        {
            for (int i = e.fired; i < e.count; i++)
            {
                var p = origin + e.nodes[i];
                var strength = e.interval == 0 || i == e.fired ? .78f : .37f;
                game.Plasma.Emit(Shape.Boundary, p, p, Up(p), tint * strength, e.radius, .27f);
            }
            e.refresh = .15f;
        }
        while (e.Active && e.remaining <= 0)
        {
            int i = e.fired++;
            e.remaining += e.interval;
            var p = origin + e.nodes[i];
            var normal = Up(p);
            game.StrikeTerrain(p, normal, e.radius);
            if (e.biome == Biome.Frozen)
                game.Plasma.Emit(Shape.Conduit, p, p + normal * 4.1f, normal, tint, .26f, .34f);
            else if (e.biome == Biome.Arid)
            {
                game.Plasma.Emit(Shape.Break, p, p, normal, tint, e.radius, .48f);
                if (i > 0)
                    game.Plasma.Emit(
                        Shape.Conduit,
                        origin + e.nodes[i - 1],
                        p,
                        normal,
                        tint,
                        .55f,
                        .38f
                    );
            }
            else
                game.Plasma.Emit(Shape.Spiral, p, p + normal * 3.1f, normal, tint, .35f, .41f);
            if (!e.hit && e.Contains(ground.Focus - origin, normal, i))
            {
                e.hit = true;
                game.GroundDamage(species.damage * .56f);
                if (f.stun > 0 || f.dead)
                    e.count = 0;
            }
        }
    }
}
