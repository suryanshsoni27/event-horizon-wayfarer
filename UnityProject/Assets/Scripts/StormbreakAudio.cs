using System.Collections.Generic;
using UnityEngine;

// Local stereo beds follow the camera. Rescue instruments and cabin radio stay in the cockpit.
public sealed class StormbreakAudio
{
    const int Pulse = 3;
    static readonly string[] Beds = { "rain", "sand", "snow", "pulse" };
    static readonly string[] Cues =
    {
        "field-radio",
        "field-gate",
        "field-link",
        "field-win",
        "field-fail",
    };

    readonly AudioSource[] beds = new AudioSource[Beds.Length];
    readonly float[] envelopes = new float[Beds.Length];
    readonly bool[] sounding = new bool[Beds.Length];
    readonly Dictionary<string, AudioClip> cues = new Dictionary<string, AudioClip>(Cues.Length);

    public int AvailableCues => cues.Count;
    public int AvailableBeds { get; private set; }
    public float WeatherGain =>
        Mathf.Max(beds[0].volume, Mathf.Max(beds[1].volume, beds[2].volume));
    public float ScoreGain => beds[Pulse].volume;

    public StormbreakAudio(GameObject host)
    {
        for (int i = 0; i < Beds.Length; i++)
        {
            var bed = host.AddComponent<AudioSource>();
            bed.playOnAwake = false;
            bed.loop = true;
            bed.spatialBlend = 0;
            bed.volume = 0;
            bed.clip = Resources.Load<AudioClip>("FieldSound/" + Beds[i]);
            bed.priority = i == Pulse ? 80 : 100;
            beds[i] = bed;
            if (bed.clip != null && bed.clip.channels == 2 && bed.clip.length >= 5)
                AvailableBeds++;
        }
        foreach (string cue in Cues)
        {
            var clip = Resources.Load<AudioClip>("FieldSound/" + cue);
            if (clip != null)
                cues.Add(cue, clip);
        }
    }

    public bool TryCue(string key, out AudioClip clip) => cues.TryGetValue(key, out clip);

    public void Mix(
        float weather,
        SurfaceEcology.Biome climate,
        StormbreakRun.Phase phase,
        float storm,
        float delta,
        VoyagerSettings settings
    )
    {
        float dt = Mathf.Clamp(delta, 0, 0.25f);
        float weatherTarget = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.04f, 0.94f, weather));
        float urgency;
        switch (phase)
        {
            case StormbreakRun.Phase.Corridor:
                urgency = 0.40f;
                break;
            case StormbreakRun.Phase.Rendezvous:
                urgency = 0.63f;
                break;
            case StormbreakRun.Phase.Escort:
                urgency = 1;
                break;
            default:
                urgency = 0;
                break;
        }
        float scoreTarget = urgency * Mathf.Lerp(0.47f, 1, Mathf.Clamp01(storm));
        float beatPitch = Mathf.Lerp(0.88f, 1.12f, scoreTarget);
        beds[Pulse].pitch = Mathf.MoveTowards(beds[Pulse].pitch, beatPitch, dt * 0.16f);
        for (int i = 0; i < beds.Length; i++)
        {
            float target =
                i == Pulse ? scoreTarget
                : i == (int)climate ? weatherTarget
                : 0;
            float fade = target > envelopes[i] ? 0.64f : 1.1f;
            envelopes[i] = Mathf.MoveTowards(envelopes[i], target, dt * fade);
            float gain =
                envelopes[i] * (i == Pulse ? settings.music * 0.58f : settings.effects * 0.50f);
            var bed = beds[i];
            bed.volume = gain;
            bool audible = gain > 0.001f && bed.clip != null;
            if (sounding[i] == audible)
                continue;
            if (audible)
                bed.Play();
            else
                bed.Stop();
            sounding[i] = audible;
        }
    }

    public void Silence()
    {
        for (int i = 0; i < beds.Length; i++)
        {
            envelopes[i] = 0;
            if (beds[i].volume > 0)
                beds[i].volume = 0;
            if (!sounding[i])
                continue;
            beds[i].Stop();
            sounding[i] = false;
        }
    }
}
