using System.Collections.Generic;
using UnityEngine;

// Original synthesized score and effects. Bounded voices, no downloaded music or runtime services.
public sealed partial class VoyagerAudio : MonoBehaviour
{
    public static VoyagerAudio Current { get; private set; }
    static readonly float[] SuccessNotes = { 330f, 415.3f, 493.9f, 659.3f };
    readonly bool[] fieldVoices = new bool[16];
    StormbreakAudio field;
    VoyagerSettings settings;
    public int FieldCueCount => field?.AvailableCues ?? 0;
    public int FieldBedCount => field?.AvailableBeds ?? 0;
    public float FieldWeatherGain => field?.WeatherGain ?? 0;
    public float FieldScoreGain => field?.ScoreGain ?? 0;
    public string LastFieldCue { get; private set; }
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    readonly List<AudioSource> voices = new List<AudioSource>();
    AudioSource ambience,
        combat,
        engine,
        wind,
        tires,
        motor,
        scrub,
        port;
    int voice;
    float footClock,
        battleMix;

    public void Initialize(VoyagerSettings options)
    {
        Current = this;
        settings = options;
        clips["engine"] = Noise("Plasma engine", 1, 76, .48f);
        clips["wind"] = Noise("Planetary wind", 2, 38, .84f);
        clips["tires"] = Noise("Regolith tire contact", 1, 115, .74f);
        clips["port"] = Noise("Dawnport ventilation and freight hum", 3, 108, .31f);
        foreach (
            string cue in new[]
            {
                "fire",
                "impact",
                "shield",
                "step",
                "count",
                "start",
                "timing",
                "ui",
                "success",
                "chapter",
                "launch",
                "alien",
            }
        )
            clips[cue] = Effect(cue);
        clips["music"] = Score(false);
        clips["combat"] = Score(true);
        ambience = Loop(clips["music"]);
        combat = Loop(clips["combat"]);
        engine = Loop(clips["engine"]);
        wind = Loop(clips["wind"]);
        tires = Loop(clips["tires"]);
        port = Loop(clips["port"]);
        motor = Loop(clips["motor"] = MotorLoop());
        scrub = Loop(clips["rubber"] = RubberLoop());
        field = new StormbreakAudio(gameObject);
        for (int i = 0; i < fieldVoices.Length; i++)
        {
            var go = new GameObject("Audio / pooled spatial voice " + i);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 6;
            source.maxDistance = 1200;
            voices.Add(source);
        }
    }

    AudioSource Loop(AudioClip clip)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.volume = 0;
        source.playOnAwake = false;
        source.Play();
        return source;
    }

    AudioClip Noise(string name, int seconds, float hz, float noise)
    {
        int rate = 22050,
            n = rate * seconds;
        float[] data = new float[n];
        var rng = new System.Random(227);
        float smooth = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            smooth = Mathf.Lerp(smooth, (float)rng.NextDouble() * 2 - 1, .12f);
            data[i] = (Mathf.Sin(t * hz * Mathf.PI * 2) * .12f + smooth * noise) * .55f;
        }
        var clip = AudioClip.Create(name, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip Effect(string cue)
    {
        float duration =
            cue == "start" ? 0.42f
            : cue == "count" ? 0.12f
            : cue == "timing" ? 0.16f
            : cue == "chapter" ? 2.2f
            : cue == "launch" ? 2.4f
            : cue == "success" ? 1
            : cue == "impact" ? .55f
            : cue == "step" ? .13f
            : .22f;
        int rate = 22050,
            n = Mathf.RoundToInt(duration * rate);
        float[] data = new float[n];
        var rng = new System.Random(1151);
        float phase = 0,
            smooth = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate,
                u = t / duration,
                envelope = Mathf.Pow(1 - u, cue == "chapter" ? 1 : 2) * Mathf.Min(1, t * 80);
            float hz =
                cue == "fire" ? Mathf.Lerp(950, 95, u)
                : cue == "shield" ? Mathf.Lerp(430, 140, u)
                : cue == "step" ? 78
                : cue == "impact" ? Mathf.Lerp(95, 28, u)
                : cue == "launch" ? Mathf.Lerp(45, 90, u)
                : cue == "alien" ? Mathf.Lerp(110, 220, Mathf.Sin(u * 7))
                : cue == "count" ? 440
                : cue == "start" ? 880
                : cue == "timing" ? (t < 0.07f ? 494 : 659)
                : cue == "ui" ? 660
                : cue == "success"
                    ? SuccessNotes[
                        Mathf.Min(SuccessNotes.Length - 1, (int)(u * SuccessNotes.Length))
                    ]
                : 220;
            phase += Mathf.PI * 2 * hz / rate;
            smooth = Mathf.Lerp(smooth, (float)rng.NextDouble() * 2 - 1, .22f);
            float noise = (cue == "impact" || cue == "launch" || cue == "step") ? .65f : .08f;
            float melody =
                cue == "chapter"
                    ? (
                        Mathf.Sin(t * 220 * Mathf.PI * 2)
                        + Mathf.Sin(t * 329.63f * Mathf.PI * 2) * .5f
                        + Mathf.Sin(t * 440 * Mathf.PI * 2) * .3f
                    ) * .32f
                    : Mathf.Sin(phase) * .32f;
            data[i] = Mathf.Clamp((melody + smooth * noise) * envelope, -.85f, .85f);
        }
        var clip = AudioClip.Create("Wayfarer / " + cue, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip Score(bool fighting)
    {
        int rate = 22050,
            seconds = 16,
            n = rate * seconds;
        float[] data = new float[n * 2];
        float[][] chords =
        {
            new[] { 110f, 164.8138f, 220f, 261.6256f },
            new[] { 87.3071f, 130.8128f, 174.6141f, 220f },
            new[] { 130.8128f, 195.9977f, 261.6256f, 329.6276f },
            new[] { 97.9989f, 146.8324f, 195.9977f, 246.9417f },
        };
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate,
                local = t % 4;
            int chord = (int)(t / 4);
            float env = Mathf.Sin(local / 4 * Mathf.PI);
            float left = 0,
                right = 0;
            foreach (float hz in chords[chord])
            {
                left += Mathf.Sin(t * hz * Mathf.PI * 2) * .031f;
                right += Mathf.Sin(t * (hz + .13f) * Mathf.PI * 2) * .031f;
            }
            if (fighting)
            {
                float beat = t % .5f,
                    kick =
                        Mathf.Sin(beat * (65 - 35 * beat) * Mathf.PI * 2)
                        * Mathf.Exp(-beat * 20)
                        * .09f;
                left += kick;
                right += kick;
                int note = (int)(t * 4) % 4;
                left +=
                    Mathf.Sin(t * chords[chord][note] * 2 * Mathf.PI * 2)
                    * Mathf.Exp(-(t % .25f) * 15)
                    * .045f;
                right += left * .18f;
            }
            data[i * 2] = left * env;
            data[i * 2 + 1] = right * env;
        }
        var clip = AudioClip.Create(
            fighting ? "Wayfarer / frontier conflict" : "Wayfarer / horizons",
            n,
            2,
            rate,
            false
        );
        clip.SetData(data, 0);
        return clip;
    }

    public void Tick(
        float dt,
        bool running,
        bool boots,
        bool sprint,
        float walkSpeed,
        bool rover,
        float shipSpeed,
        float thrust,
        float atmosphere,
        bool fighting,
        Vector3 listener,
        float portPresence = 0
    )
    {
        if (settings == null)
            return;
        AudioListener.volume = settings.master;
        battleMix = Mathf.MoveTowards(battleMix, fighting ? 1 : 0, dt * .4f);
        ambience.volume = settings.music * (1 - battleMix * .8f) * (running ? .45f : .22f);
        combat.volume = settings.music * battleMix * (running ? .65f : .10f);
        engine.volume =
            running && !boots && !rover ? settings.effects * Mathf.Clamp01(thrust) * .26f : 0;
        engine.pitch = .7f + Mathf.Clamp01(thrust) * .7f;
        wind.volume = running
            ? settings.effects
                * atmosphere
                * (boots ? .12f : .20f)
                * Mathf.Clamp01(.2f + shipSpeed / 40)
            : 0;
        tires.volume =
            running && rover && !boots
                ? settings.effects * Mathf.Clamp01(shipSpeed / 10) * .23f
                : 0;
        tires.pitch = .7f + shipSpeed * .04f;
        port.volume = running ? settings.effects * portPresence * .18f : 0;
        footClock -= dt;
        if (running && boots && walkSpeed > .8f && footClock <= 0)
        {
            Cue("step", listener);
            footClock = sprint ? .27f : .43f;
        }
    }

    // A two-stage electric reduction drive. All tones span whole cycles for seamless looping.
    static AudioClip MotorLoop()
    {
        const int rate = 24000;
        var samples = new float[rate];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i * (2 * Mathf.PI / rate);
            float carrier = t * 72 + 0.17f * Mathf.Sin(t * 12);
            samples[i] =
                0.21f * Mathf.Sin(carrier)
                + 0.11f * Mathf.Sin(carrier * 2)
                + 0.07f * Mathf.Sin(t * 222)
                + 0.023f * Mathf.Sin(t * 576) * (1 + 0.4f * Mathf.Sin(t * 24));
        }
        var clip = AudioClip.Create("Wheel motor and reduction gears", rate, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    static AudioClip RubberLoop()
    {
        const int rate = 22050;
        var rng = new System.Random(73);
        var samples = new float[rate];
        float slow = 0,
            fast = 0;
        for (int i = 0; i < rate; i++)
        {
            float n = (float)rng.NextDouble() * 2 - 1;
            slow += (n - slow) * 0.08f;
            fast += (n - fast) * 0.52f;
            float t = i * (2 * Mathf.PI / rate);
            samples[i] =
                ((fast - slow) * 0.49f + 0.075f * Mathf.Sin(612 * t + 2 * Mathf.Sin(7 * t)))
                * Mathf.Clamp01(Mathf.Min(i, rate - 1 - i) / 128f);
        }
        var clip = AudioClip.Create("Loaded tire contact patch", rate, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    public void DriveMix(bool driving, float speed, float drive, float slip, int surface, float dt)
    {
        if (motor == null || settings == null)
            return;
        float pace = Mathf.Clamp01(speed / 23);
        float gain = driving ? settings.effects : 0;
        motor.pitch = Mathf.Lerp(
            motor.pitch,
            0.63f + pace * 1.75f + Mathf.Abs(drive) * 0.16f,
            1 - Mathf.Exp(-12 * dt)
        );
        motor.volume = gain * (0.09f + pace * 0.22f + Mathf.Abs(drive) * 0.17f);
        scrub.pitch =
            (
                surface == 3 ? 0.78f
                : surface == 0 ? 1.10f
                : 0.62f
            )
            + 0.30f * pace;
        scrub.volume = gain * Mathf.Clamp01(slip) * (surface == 0 ? 0.59f : 0.37f);
    }

    public void FieldMix(
        bool playing,
        float weatherIntensity,
        SurfaceEcology.Biome climate,
        StormbreakRun.Phase phase,
        float storm,
        float dt
    )
    {
        if (field == null)
            return;
        AudioListener.volume = settings.master;
        if (!playing)
        {
            SilenceField();
            return;
        }
        field.Mix(weatherIntensity, climate, phase, storm, dt, settings);
        for (int i = 0; i < voices.Count; i++)
            if (fieldVoices[i])
                voices[i].volume = settings.effects * 0.72f;
    }

    void SilenceField()
    {
        field?.Silence();
        for (int i = 0; i < voices.Count; i++)
            if (fieldVoices[i])
            {
                voices[i].Stop();
                fieldVoices[i] = false;
            }
    }

    public void Silence()
    {
        SilenceField();
        if (engine != null)
            engine.volume = 0;
        if (motor != null)
            motor.volume = 0;
        if (scrub != null)
            scrub.volume = 0;
        if (wind != null)
            wind.volume = 0;
        if (tires != null)
            tires.volume = 0;
        if (port != null)
            port.volume = 0;
        if (combat != null)
            combat.volume = 0;
        if (ambience != null)
            ambience.volume = settings.music * .2f;
    }

    public void Cue(string cue, Vector3 world)
    {
        if (settings == null || voices.Count == 0)
            return;
        bool fieldCue = false;
        if (!clips.TryGetValue(cue, out var clip))
        {
            if (field == null || !field.TryCue(cue, out clip))
                return;
            fieldCue = true;
            LastFieldCue = cue;
        }
        var source = voices[voice];
        fieldVoices[voice] = fieldCue;
        voice = (voice + 1) % voices.Count;
        source.Stop();
        source.transform.position = world;
        source.spatialBlend =
            fieldCue
            || cue == "start"
            || cue == "count"
            || cue == "timing"
            || cue == "chapter"
            || cue == "success"
            || cue == "ui"
            || cue is "aurora" or "petrel" or "collar" or "unjoint" or "receiver" or "crossing"
                ? 0
                : 1;
        source.volume =
            settings.effects
            * (
                fieldCue ? .72f
                : cue == "step" ? .32f
                : cue == "fire" ? .42f
                : .7f
            );
        source.pitch = 1;
        source.clip = clip;
        source.Play();
    }

    public void Shift(Vector3 shift)
    {
        foreach (var source in voices)
            source.transform.position -= shift;
    }

    void OnDestroy()
    {
        if (Current == this)
            Current = null;
        foreach (var clip in clips.Values)
            if (clip != null)
                Destroy(clip);
    }
}
