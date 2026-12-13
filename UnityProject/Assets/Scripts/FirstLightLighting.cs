using System;
using UnityEngine;

// Borrow the existing directional key so scenery, faces and Gerstner crests share a sunrise.
public sealed class FirstLightLighting : IDisposable
{
    readonly Light key;
    readonly Quaternion orientation;
    readonly Color original;

    public FirstLightLighting()
    {
        var source = GameObject.Find("Warm key");
        if (!source || !source.TryGetComponent(out key))
            return;
        orientation = key.transform.rotation;
        original = key.color;
    }

    public void Tick(float minutes, float rain)
    {
        if (!key)
            return;
        float angle = (minutes - 360) * Mathf.PI / 720;
        var horizon = (DawnportLayout.Forward * .94f + DawnportLayout.Right * .34f).normalized;
        var sun = (
            horizon * Mathf.Cos(angle) + DawnportLayout.Up * Mathf.Max(.085f, Mathf.Sin(angle))
        ).normalized;
        key.transform.rotation = Quaternion.LookRotation(-sun, DawnportLayout.Up);
        key.color = Color.Lerp(
            new Color(1, .73f, .52f),
            new Color(.78f, .86f, .96f),
            Mathf.Clamp01(rain * .86f + Mathf.Abs(Mathf.Sin(angle)) * .33f)
        );
    }

    public void Dispose()
    {
        if (!key)
            return;
        key.transform.rotation = orientation;
        key.color = original;
    }
}
