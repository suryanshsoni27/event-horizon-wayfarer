using System;
using UnityEngine;

// All dialogue uses local mono recordings. Timing comes from the audio playhead so lip and caption
// changes survive low frame rates and pauses without reading the device mix or allocating.
internal sealed class LanternDialogue : IDisposable
{
    [Serializable]
    public sealed class Card
    {
        public string cue,
            speaker,
            text;
        public float begin,
            end;
    }

    [Serializable]
    sealed class Script
    {
        public Card[] lines;
    }

    const string Library = "LanternVoices/";
    readonly AudioSource source;
    readonly Card[] cards;
    byte[] envelope,
        articulation;

    // One local speech bus owns the active 3D voice. No actor needs its own audio
    // listener, resource lookup or reference to a scene manager.
    static LanternDialogue audibleLine;
    public static bool OfferingCell => audibleLine?.Cue == "publicDesk";
    Vector4 shape;

    public static Vector4 Mouth(bool senn, bool oran)
    {
        var active = audibleLine;
        if (active == null || active.paused || active.articulation == null)
            return Vector4.zero;
        if (
            senn ? active.Senn
            : oran ? active.Oran
            : active.LocalReply
        )
            return active.shape;
        return Vector4.zero;
    }

    int line;
    bool paused,
        silentClock;
    public bool LocalReply { get; private set; }
    public string Cue { get; private set; }
    public float Clock { get; private set; }
    public bool Speaking => Cue != null;
    public float Length => source.clip ? source.clip.length : 0;
    public Card Caption => Speaking ? cards[line] : null;
    public float Voice { get; private set; }
    public bool Ready => source.clip && envelope != null && envelope.Length > 0 && Caption != null;
    public bool Audible => source && source.isPlaying && source.volume > 0 && !paused;
    public bool Senn => Caption?.speaker == "Senn";
    public bool Oran => Caption?.speaker == "Oran Vale";

    public LanternDialogue()
    {
        var script = Resources.Load<TextAsset>(Library + "Captions");
        cards = script
            ? JsonUtility.FromJson<Script>(script.text)?.lines ?? Array.Empty<Card>()
            : Array.Empty<Card>();
        var host = new GameObject("Lantern Steps / speaking voice");
        source = host.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.dopplerLevel = 0;
        source.priority = 8;
        source.minDistance = 2.2f;
        source.maxDistance = 21;
        source.rolloffMode = AudioRolloffMode.Linear;
    }

    public void Start(string cue, float gain, Vector3 point, string resident = null)
    {
        Stop();
        line = Array.FindIndex(
            cards,
            c => c.cue == cue && (resident == null || c.speaker == resident)
        );
        if (line < 0)
            return;
        Cue = cue;
        LocalReply = resident != null;
        Clock = LocalReply ? Caption.begin : 0;
        source.transform.position = point;
        source.clip = Resources.Load<AudioClip>(Library + cue);
        var mouth = Resources.Load<TextAsset>(Library + cue + "_motion");
        envelope = mouth ? mouth.bytes : null;
        var channels = Resources.Load<TextAsset>("HarbourSpeech/" + cue);
        articulation = channels ? channels.bytes : null;
        audibleLine = this;
        source.volume = gain;
        source.spatialBlend =
            LocalReply ? .66f
            : Senn || Oran ? .28f
            : 0;
        silentClock = !source.clip || AudioSettings.outputSampleRate == 0;
        if (!silentClock)
        {
            source.timeSamples = Mathf.Clamp(
                Mathf.RoundToInt(Clock * source.clip.frequency),
                0,
                source.clip.samples - 1
            );
            source.Play();
        }
    }

    public void Tick(float dt, float gain)
    {
        if (paused || Cue == null)
            return;
        source.volume = gain;
        if (silentClock)
            Clock += dt;
        else if (source.isPlaying)
            Clock = source.timeSamples / (float)source.clip.frequency;
        else if (source.clip.loadState == AudioDataLoadState.Loading)
            return;
        else if (Clock < (LocalReply ? Caption.begin : 0) + .1f)
        {
            // A device without an audio output must still deliver the full subtitle track.
            silentClock = true;
            Clock += dt;
        }
        else
        {
            Stop();
            return;
        }
        if (LocalReply && Clock >= Caption.end + .12f)
        {
            Stop();
            return;
        }
        while (
            line + 1 < cards.Length && cards[line + 1].cue == Cue && Clock >= cards[line + 1].begin
        )
            line++;
        if (
            silentClock
            && Clock >= Caption.end + .24f
            && (line + 1 >= cards.Length || cards[line + 1].cue != Cue)
        )
        {
            Stop();
            return;
        }
        int cursor = (int)(Clock * 50);
        if (articulation != null && articulation.Length >= 4)
        {
            int i = Mathf.Min(cursor * 4, articulation.Length - 4);
            int j = Mathf.Min(i + 4, articulation.Length - 4);
            float t = Clock * 50 - cursor;
            shape =
                Vector4.Lerp(
                    new Vector4(
                        articulation[i],
                        articulation[i + 1],
                        articulation[i + 2],
                        articulation[i + 3]
                    ),
                    new Vector4(
                        articulation[j],
                        articulation[j + 1],
                        articulation[j + 2],
                        articulation[j + 3]
                    ),
                    t
                ) / 255f;
        }
        Voice = envelope != null && cursor < envelope.Length ? envelope[cursor] / 255f : 0;
    }

    public void Pause(bool hold)
    {
        if (paused == hold || !Speaking)
            return;
        paused = hold;
        if (hold)
            source.Pause();
        else
            source.UnPause();
    }

    public void Stop()
    {
        if (source)
            source.Stop();
        LocalReply = false;
        Cue = null;
        if (audibleLine == this)
            audibleLine = null;
        articulation = null;
        shape = Vector4.zero;
        envelope = null;
        Voice = 0;
        paused = false;
    }

    public void Dispose()
    {
        if (audibleLine == this)
            audibleLine = null;
        if (source)
        {
            source.Stop();
            UnityEngine.Object.Destroy(source.gameObject);
        }
    }
}
