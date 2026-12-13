using System;
using UnityEngine;

public sealed class FirstLightSound : IDisposable
{
    readonly GameObject root;
    readonly AudioSource[] sources = new AudioSource[3];
    readonly AudioClip interlock = Resources.Load<AudioClip>("FirstLight/LiftInterlock");
    readonly AudioClip counter = Resources.Load<AudioClip>("FirstLight/CounterCeramic");
    readonly AudioClip transport = Resources.Load<AudioClip>("FirstLight/RecorderTransport");
    readonly AudioClip carrier = Resources.Load<AudioClip>("FirstLight/PierHydrophone");

    public FirstLightSound()
    {
        root = new GameObject("First Light • diegetic sound");
        for (int i = 0; i < sources.Length; i++)
        {
            var point = new GameObject("Waterfront emitter " + (i + 1));
            point.transform.SetParent(root.transform, false);
            var source = point.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = i == 2 ? .22f : .80f;
            source.dopplerLevel = 0;
            source.minDistance = 2;
            source.maxDistance = 27;
            sources[i] = source;
        }
    }

    void Play(int channel, AudioClip sample, Vector3 p, float gain, float pitch = 1)
    {
        if (!sample || gain <= 0)
            return;
        var source = sources[channel];
        source.transform.position = p;
        source.volume = gain;
        source.pitch = pitch;
        source.clip = sample;
        source.Play();
    }

    public void Lift(Vector3 p, float gain) => Play(0, interlock, p, gain);

    public void Counter(Vector3 p, float gain) => Play(1, counter, p, gain);

    public void Recorder(float previous, float current, Vector3 at, float gain)
    {
        // The replay key bottoms out under Senn's left index finger, then the
        // recorded hydrophone comes up through the speaker over the capstan.
        if (previous < 1.63f && current >= 1.63f)
        {
            Play(1, transport, at, gain * .88f);
            Hydrophone(at, gain * .70f, 1);
        }
        if (previous < 3.47f && current >= 3.47f)
            Counter(at, gain * .42f);
    }

    public void Hydrophone(Vector3 p, float gain, float clock) => Play(2, carrier, p, gain, clock);

    public void MoveReceiver(Vector3 p)
    {
        if (sources[2].isPlaying)
            sources[2].transform.position = p;
    }

    public void Dispose()
    {
        if (root)
            UnityEngine.Object.Destroy(root);
    }
}
