using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Lives for the streamed quay only. A conversation borrows focus without touching the
// player's global photo settings, field of view, visual quality or permanent exposure.
internal sealed class LanternOptics : IDisposable
{
    readonly Volume layer;
    readonly VolumeProfile profile;
    readonly DepthOfField focus;
    readonly ColorAdjustments tint;
    readonly Light counterKey;
    readonly FirstLightQuay quay;
    readonly SphericalHarmonicsL2 originalProbe;
    readonly float originalIntensity;
    static readonly int ToQuay = Shader.PropertyToID("_LanternToQuay");
    static readonly int Lighting = Shader.PropertyToID("_LanternPower");
    static readonly int Closeup = Shader.PropertyToID("_LanternPortrait");
    readonly bool night;

    public LanternOptics(FirstLightQuay port, int result)
    {
        quay = port;
        night = result == 2;
        var host = new GameObject("Lantern Steps / local colour and portrait optics");
        host.transform.SetParent(port.Root, false);
        layer = host.AddComponent<Volume>();
        layer.priority = 16;
        layer.isGlobal = true;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        layer.sharedProfile = profile;
        focus = profile.Add<DepthOfField>();
        focus.mode.Override(DepthOfFieldMode.Gaussian);
        focus.gaussianStart.Override(1.64f);
        focus.gaussianEnd.Override(3.65f);
        focus.gaussianMaxRadius.Override(1.24f);
        focus.highQualitySampling.Override(true);
        focus.active = false;
        tint = profile.Add<ColorAdjustments>();
        tint.active = result != 0;
        tint.postExposure.Override(.04f);
        tint.contrast.Override(night ? 9 : 8);
        tint.saturation.Override(night ? 4 : 2);
        counterKey = host.AddComponent<Light>();
        counterKey.type = LightType.Point;
        counterKey.shadows = LightShadows.None;
        counterKey.range = 2.9f;
        counterKey.enabled = false;
        originalProbe = RenderSettings.ambientProbe;
        originalIntensity = RenderSettings.reflectionIntensity;
        if (night)
        {
            var probe = new SphericalHarmonicsL2();
            probe.AddAmbientLight(new Color(.069f, .098f, .153f));
            probe.AddDirectionalLight(port.Root.up, new Color(.25f, .43f, .77f), .28f);
            probe.AddDirectionalLight(-port.Root.up, new Color(.31f, .14f, .065f), .092f);
            RenderSettings.ambientProbe = probe;
            RenderSettings.reflectionIntensity = .66f;
        }
    }

    public void Frame(bool portrait, bool clerk, bool soften, bool powered, Vector3? resident)
    {
        Shader.SetGlobalMatrix(ToQuay, quay.Root.worldToLocalMatrix);
        Shader.SetGlobalFloat(Lighting, powered ? 1 : 0);
        Shader.SetGlobalFloat(Closeup, portrait ? 1 : 0);
        if (focus.active != (portrait && soften))
        {
            focus.active = portrait && soften;
            profile.isDirty = true;
        }
        counterKey.enabled = portrait;
        if (!portrait)
            return;
        counterKey.transform.localPosition =
            resident is Vector3 target ? target + new Vector3(.59f, .72f, .6f)
            : clerk ? quay.LanternDesk + new Vector3(-.96f, 2.18f, -.99f)
            : new Vector3(20.57f, 2.13f, 10.72f);
        counterKey.intensity = night ? 1.62f : 1.04f;
        counterKey.color = clerk ? new Color(.87f, .93f, 1) : new Color(1, .79f, .58f);
    }

    public void Dispose()
    {
        if (night)
        {
            RenderSettings.ambientProbe = originalProbe;
            RenderSettings.reflectionIntensity = originalIntensity;
        }
        Shader.SetGlobalFloat(Closeup, 0);
        Shader.SetGlobalFloat(Lighting, 0);
        if (layer)
        {
            layer.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(layer.gameObject);
        }
        if (profile)
        {
            foreach (var component in profile.components)
                UnityEngine.Object.Destroy(component);
            UnityEngine.Object.Destroy(profile);
        }
    }
}
