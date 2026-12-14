using UnityEngine;

// One planet-local plume pool regardless of pack size. The cloud follows the
// planet across reference frames and is discarded with its expedition root.
public sealed partial class SurfaceOperations
{
    ParticleSystem grit;
    Material gritSurface;
    AudioClip footfall;

    void CreateGrit()
    {
        var shader = Shader.Find("Orbit/VoyagerParticle");
        if (!shader)
            return;
        if (!gritSurface)
            gritSurface = new Material(shader);
        var anchor = new GameObject("Titan ground displacement");
        anchor.transform.SetParent(root, false);
        grit = anchor.AddComponent<ParticleSystem>();
        grit.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = grit.main;
        m.playOnAwake = false;
        m.simulationSpace = ParticleSystemSimulationSpace.Local;
        m.maxParticles = 112;
        var source = grit.emission;
        source.enabled = false;
        var shape = grit.shape;
        shape.enabled = false;
        var size = grit.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .32f, 1, 1.63f));
        var fade = grit.colorOverLifetime;
        fade.enabled = true;
        var ramp = new Gradient();
        ramp.SetKeys(
            new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[]
            {
                new GradientAlphaKey(.18f, 0),
                new GradientAlphaKey(.92f, .12f),
                new GradientAlphaKey(0, 1),
            }
        );
        fade.color = ramp;
        var renderer = grit.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = gritSurface;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void Footfall(Foe f, bool landing)
    {
        var v = f.view;
        if (v == null || v.feet.Count == 0 || (!landing && v.footDown < 0))
            return;
        float distance = (ground.Focus - World(f)).magnitude;
        if (distance > 55)
            return;
        if (grit == null)
            CreateGrit();
        if (!footfall)
            footfall = Tone("Ground displacement", 78, 24, .54f, .14f);
        Sound(footfall, Mathf.Clamp01(1 - distance / 58) * (landing ? .92f : .39f));
        if (!grit)
            return;
        var tint = Species(f).biome switch
        {
            SurfaceEcology.Biome.Arid => new Color(.58f, .272f, .114f, .37f),
            SurfaceEcology.Biome.Frozen => new Color(.62f, .81f, .98f, .4f),
            _ => new Color(.26f, .228f, .148f, .44f),
        };
        int n = landing ? 40 : 11;
        for (int j = 0; j < n; j++)
        {
            var foot = v.feet[landing ? j % v.feet.Count : v.footDown].position;
            float a = j * 2.399963f + Current.age;
            var outward = v.root.right * Mathf.Cos(a) + v.root.forward * Mathf.Sin(a);
            var puff = new ParticleSystem.EmitParams
            {
                position = root.InverseTransformPoint(foot + outward * .53f),
                velocity = root.InverseTransformDirection(
                    outward * ((landing ? 4 : 2) + Mathf.Sin(a * 8))
                        + v.root.up * (.81f + .39f * Mathf.Cos(a * 3))
                ),
                startColor = tint,
                startLifetime = .78f + Mathf.Repeat(j * .171f, .58f),
                startSize = HuntSize(f) * (.32f + .108f * Mathf.Sin(a * 5)),
            };
            grit.Emit(puff, 1);
        }
    }
}
