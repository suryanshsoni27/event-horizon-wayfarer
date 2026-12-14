using System;
using UnityEngine;

// Borrow the existing directional key so scenery, faces and Gerstner crests share a sunrise.
public sealed class FirstLightLighting : IDisposable
{
    readonly Light key;
    readonly Quaternion orientation;
    readonly Color original;
    static readonly int Evening = Shader.PropertyToID("_LanternEvening");
    static readonly int DawnMap = Shader.PropertyToID("_TideDawnSky");
    static readonly int PortSun = Shader.PropertyToID("_TidePortSun");
    static readonly int PortUp = Shader.PropertyToID("_TidePortUp");

    static readonly int StraitWeather = Shader.PropertyToID("_StraitWeather");
    public bool Motion { get; set; } = true;

    public FirstLightLighting()
    {
        var source = GameObject.Find("Warm key");
        if (!source || !source.TryGetComponent(out key))
            return;
        orientation = key.transform.rotation;
        original = key.color;
        Shader.SetGlobalTexture(DawnMap, Resources.Load<Texture2D>("FirstLight/TideDawnSky"));
    }

    public void Tick(float minutes, float rain, bool acrossSound = false)
    {
        if (!key)
            return;
        float angle = (minutes - 360) * Mathf.PI / 720;
        var horizon = acrossSound
            ? (DawnportLayout.Forward * 0.33f + DawnportLayout.Right * 0.94f).normalized
            : (DawnportLayout.Forward * .73f + DawnportLayout.Right * .68f).normalized;
        var sun = (
            horizon * Mathf.Cos(angle) + DawnportLayout.Up * (.045f + .94f * Mathf.Sin(angle))
        ).normalized;
        // After sunset a cool oblique skylight keeps the lanes and faces readable. Its
        // intensity comes from the weather director, while the horizon retains solar time.
        float dusk = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1070, 1190, minutes));
        var eveningKey = (
            -horizon * .66f + DawnportLayout.Up * .62f + DawnportLayout.Right * .28f
        ).normalized;
        var direction = Vector3.Slerp(sun, eveningKey, dusk);
        key.transform.rotation = Quaternion.LookRotation(-direction, DawnportLayout.Up);
        Shader.SetGlobalFloat(Evening, dusk);
        key.color = Color.Lerp(
            new Color(1, .73f, .52f),
            new Color(.78f, .86f, .96f),
            Mathf.Clamp01(rain * .86f + Mathf.Abs(Mathf.Sin(angle)) * .33f)
        );
        key.color = Color.Lerp(key.color, new Color(.26f, .39f, .68f), dusk);
        // Slow, single diffuse pulses spaced widely apart. Motion-off removes the flash.
        var t = Time.time;
        float cycle = Mathf.Repeat(t + 6.5f, 14.3f);
        float charge = Motion ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.71f, .98f, rain)) : 0;
        float pulse = charge * Mathf.Exp(-Mathf.Abs(cycle - 8.24f) * 4.8f);
        key.color =
            Color.Lerp(key.color, new Color(.49f, .58f, .71f), rain * rain * .64f)
            + new Color(.31f, .40f, .49f) * pulse;
        Shader.SetGlobalVector(StraitWeather, new Vector4(rain, t, pulse, Motion ? 1 : 0));
        var up = DawnportLayout.Up;
        Shader.SetGlobalVector(PortUp, new Vector4(up.x, up.y, up.z, 1));
        Shader.SetGlobalVector(PortSun, new Vector4(sun.x, sun.y, sun.z, 1 - rain * .75f));
    }

    public void Dispose()
    {
        Shader.SetGlobalVector(StraitWeather, Vector4.zero);
        Shader.SetGlobalVector(PortUp, Vector4.zero);
        if (!key)
            return;
        Shader.SetGlobalFloat(Evening, 0);
        key.transform.rotation = orientation;
        key.color = original;
    }
}
