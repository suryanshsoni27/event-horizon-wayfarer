using UnityEngine;

// Cabin-transmitted impacts and pressure noise. Work from short filtered noise
// buffers so a camera change or a floating-origin shift never changes the gain.
public sealed partial class VoyagerAudio
{
    public void PrepareSunward()
    {
        if (clips.ContainsKey("aurora"))
            return;
        clips["aurora"] = Pressure("Aurora / feed pumps and exhaust", 6.6f, 42);
        clips["petrel"] = Pressure("Petrel / turbine spool", 2.45f, 155);
        clips["collar"] = Pressure("Coupler / latch and vent", 0.68f, 343);
        clips["unjoint"] = Pressure("Coupler / separate", 1.19f, 557);
        clips["receiver"] = Pressure("Receiver / radio squelch", 0.39f, 777);
        clips["crossing"] = Pressure("Cabin / transfer", 2.33f, 873);
    }

    static AudioClip Pressure(string name, float span, int seed)
    {
        const int rate = 24000;
        int size = Mathf.CeilToInt(rate * span);
        var buffer = new float[size];
        var random = new System.Random(seed);
        float bass = 0,
            body = 0,
            air = 0,
            flicker = 0;
        for (int i = 0; i < size; i++)
        {
            float t = (float)i / rate,
                u = t / span;
            float sample = (float)random.NextDouble() * 2 - 1;
            bass += 0.020f * (sample - bass);
            body += (seed == 873 ? 0.033f + 0.09f * u : 0.13f) * (sample - body);
            air += 0.57f * (sample - air);
            flicker += 0.0021f * (Mathf.Abs(bass) * 16 - flicker);
            float thud = Mathf.Exp(-t * 20) + 0.64f * Mathf.Exp(-Mathf.Abs(t - 0.108f) * 51);
            float rush = bass * 2.05f + body * 0.54f + (air - body) * 0.083f;
            float output = seed switch
            {
                42 => rush * (0.59f + 0.21f * flicker) * (1 - 0.62f * u) + thud * body * 0.5f,
                155 => (0.76f * body + bass * 1.42f + 0.26f * u * air)
                    * Mathf.SmoothStep(0, 1, u * 3.9f)
                    * (1 - u),
                343 => (body + 0.49f * air) * thud + body * 0.38f * (1 - u),
                557 => rush * (thud * 1.3f + 0.52f * (1 - u)),
                777 => (air - body) * 0.2f * (1 - u) + body * 0.43f * thud,
                _ => (bass * 2.06f + body * 0.47f + 0.066f * air) * Mathf.Pow(1 - u, 1.7f),
            };
            float envelope = Mathf.Clamp01(t * 125) * Mathf.Clamp01((span - t) * 7);
            buffer[i] = envelope * output / (1 + Mathf.Abs(output));
        }
        var clip = AudioClip.Create(name, size, 1, rate, false);
        clip.SetData(buffer, 0);
        return clip;
    }
}
