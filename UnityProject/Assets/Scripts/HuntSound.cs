using UnityEngine;

// Inharmonic, noise-excited throat and debris effects. Render once per encounter
// species and reuse on each cast. No live audio callbacks or network dependencies.
public sealed partial class SurfaceOperations
{
    readonly AudioClip[] beastClips = new AudioClip[12];

    void CallBeast(Foe f, bool impact)
    {
        var move = f.cast.move;
        int slot = (int)move + (impact ? 6 : 0);
        float distance = Vector3.Distance(World(f), ground.Focus);
        if (distance > 62)
            return;
        if (!beastClips[slot])
            beastClips[slot] = Growl(move, impact);
        Sound(beastClips[slot], Mathf.Lerp(1f, .16f, Mathf.InverseLerp(5, 62, distance)));
    }

    static AudioClip Growl(HuntMove move, bool impact)
    {
        const int rate = 24000;
        var noise = new System.Random(9151 + 37 * (int)move + (impact ? 17 : 0));
        bool winged = (int)move >= (int)HuntMove.Scissor;
        int region = (int)move % 3;
        float length =
            impact ? .78f
            : region == 2 ? 1.52f
            : region == 1 ? 1.12f
            : 1.25f;
        float[] pcm = new float[(int)(length * rate)];
        float rasp = 0,
            body = 0,
            air = 0,
            pulse = 0,
            flutter = 0,
            jitter = 0,
            slow = 0,
            membrane = 0;
        float roughness =
            region == 0 ? .19f
            : region == 1 ? .32f
            : .12f;
        for (int j = 0; j < pcm.Length; j++)
        {
            float t = j / (float)pcm.Length;
            float n = (float)noise.NextDouble() * 2 - 1;
            slow += .0027f * (n - slow);
            jitter += .044f * (n - jitter);
            air += .37f * (n - air);
            rasp += (winged ? .106f : .061f) * (n - rasp);
            float throat =
                (
                    region == 0 ? 65
                    : region == 1 ? 43
                    : 56
                ) * (winged ? 1.56f : 1);
            float pressure = Mathf.Sin(t * Mathf.PI);
            flutter += (throat * (.68f + .59f * pressure + slow * 3.7f + jitter * .47f)) / rate;
            if (flutter > 1)
            {
                flutter -= 1;
                pulse = .92f + n * .41f;
            }
            pulse *= .875f;
            float burst = impact ? Mathf.Max(0, n - .81f) * Mathf.Sin(t * 54) * 3.7f : 0;
            float drive = impact
                ? n * 1.56f + burst
                : rasp * 1.7f + pulse * (.9f + slow * 6) * pressure;
            membrane += .011f * (drive - body) - .078f * membrane;
            body += membrane;
            float value = body + roughness * (air - rasp) + burst;
            float env = impact
                ? Mathf.Exp(-5 * t) * Mathf.Clamp01(t * 160)
                : Mathf.Min(1, t * 12)
                    * Mathf.Pow(1 - t, .65f)
                    * (.84f + .16f * Mathf.Cos(t * (winged ? 31 : 18)));
            if (region == 2)
                value += .13f * air * pressure;
            if (region == 1)
                value += rasp * .41f;
            pcm[j] = Mathf.Clamp(value * 1.76f, -.93f, .93f) * env;
        }
        // Suppress DC from the asymmetric glottal pulses.
        float mean = 0;
        for (int j = 0; j < pcm.Length; j++)
        {
            mean += .006f * (pcm[j] - mean);
            pcm[j] = Mathf.Clamp(pcm[j] - mean, -.96f, .96f);
        }
        var clip = AudioClip.Create(
            move + (impact ? " / break" : " / call"),
            pcm.Length,
            1,
            rate,
            false
        );
        clip.SetData(pcm, 0);
        return clip;
    }
}
